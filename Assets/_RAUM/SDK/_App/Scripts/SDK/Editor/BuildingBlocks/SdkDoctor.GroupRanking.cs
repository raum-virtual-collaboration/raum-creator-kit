using System;
using System.Collections.Generic;
using System.Linq;
using Raum.Sdk;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        /// <summary>
        /// Group Ranking: missing Group Value or badges, teams that overlap or are filtered away by the Group Value's
        /// Badge, departed people, names on a board, step calls from its shared events (state events run on every device
        /// and again for late joiners) and more row events than rows.
        /// </summary>
        private static void CheckGroupRanking(List<SdkFinding> findings)
        {
            var rankings = FindAll<GroupRanking>();
            if (rankings.Count == 0) return;

            void Add(SdkFindingSeverity severity, string code, string message, UnityEngine.Object target) =>
                findings.Add(new SdkFinding { Severity = severity, Area = "Content", Code = code, Message = message, Target = target });

            foreach (var ranking in rankings)
            {
                if (ranking == null) continue;
                var teamsMode = ranking.rows == GroupRankingRows.Teams;
                var value = ranking.groupValue;

                if (value == null)
                {
                    Add(SdkFindingSeverity.Error, "group-team-no-value",
                        $"Group Ranking '{ranking.name}' has no Group Value: nothing is ranked and the board stays empty. Drag the Group Value whose numbers should be compared into Group Value.", ranking);
                }

                if (teamsMode) GroupRankingTeamChecks(ranking, value, Add);

                if (!teamsMode && ranking.person == RecordTablePerson.Names)
                {
                    Add(SdkFindingSeverity.Info, "group-team-names",
                        $"Group Ranking '{ranking.name}' shows the names of people (Person: Names). Names are personal data — use You Only, or put the sign below a Role Visibility / Badge Visibility.", ranking);
                }

                var rowEvents = ranking.OnRowTextChanged != null ? ranking.OnRowTextChanged.Length : 0;
                if (rowEvents > ranking.maxRows)
                {
                    Add(SdkFindingSeverity.Info, "group-team-row-events",
                        $"Group Ranking '{ranking.name}' has {rowEvents} On Row Text Changed entries but shows at most {ranking.maxRows} rows (Max Rows): the extra entries stay empty. Raise Max Rows or remove the extra entries.", ranking);
                }
            }

            GroupRankingStepCalls(findings, rankings);
            GroupRankingResetNotOrdered(findings);
        }

        /// <summary>
        /// "First to N": a Fire Once gate with a Group Ranking source (35 / 36) below a Reset Area without Ordered Reset
        /// is re-evaluated before the new round reached the device — also on the device that pressed Reset — and fires
        /// the winner again.
        /// </summary>
        private static void GroupRankingResetNotOrdered(List<SdkFinding> findings)
        {
            foreach (var gate in FindAll<EventGate>())
            {
                if (gate == null || !gate.fireOnce || gate.sources == null) continue;

                GroupRanking ranking = null;
                foreach (var source in gate.sources)
                {
                    if (source == null) continue;
                    if (source.state != EventGateSourceState.RankingLeaderIs && source.state != EventGateSourceState.RankingTopAtLeast) continue;
                    ranking = source.component as GroupRanking;
                    if (ranking != null) break;
                }
                if (ranking == null) continue;

                foreach (var area in ResettingAreas(gate))
                {
                    if (area.orderedReset) continue;
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "group-team-reset-not-ordered",
                        Message = $"Event Gate '{gate.name}' (Fire Once) follows Group Ranking '{ranking.name}' and is reset by Reset Area '{area.name}' without Ordered Reset: right after a reset the gate decides before the reset has reached the device — also on the device that pressed Reset — and the winner fires again. Turn Ordered Reset on in the Reset Area.",
                        Target = gate
                    });
                }
            }
        }

        private static void GroupRankingTeamChecks(GroupRanking ranking, GroupValue value, Action<SdkFindingSeverity, string, string, UnityEngine.Object> add)
        {
            var teams = ranking.teams ?? new GroupRankingTeam[0];

            if (teams.Length > 8)
            {
                add(SdkFindingSeverity.Warning, "group-team-too-many",
                    $"Group Ranking '{ranking.name}' has {teams.Length} teams, but only the first 8 are read. Remove the extra teams, or use a second Group Ranking.", ranking);
            }

            if (teams.Length < 2)
            {
                add(SdkFindingSeverity.Info, "group-team-one-team",
                    $"Group Ranking '{ranking.name}' has {teams.Length} team{(teams.Length == 1 ? "" : "s")}: there is nothing to compare, no team can lead against another. Add a second team, or use Persons.", ranking);
            }

            var badges = new List<PlayerBadge>();
            for (var i = 0; i < Mathf.Min(teams.Length, 8); i++)
            {
                var badge = teams[i] != null ? teams[i].badge : null;
                if (badge == null)
                {
                    add(SdkFindingSeverity.Warning, "group-team-no-badge",
                        $"Group Ranking '{ranking.name}' team {i + 1} has no Player Badge: nobody can be in it. Drag the team's Player Badge into Badge, or remove the team.", ranking);
                    continue;
                }

                if (badges.Contains(badge))
                {
                    add(SdkFindingSeverity.Warning, "group-team-no-badge",
                        $"Group Ranking '{ranking.name}' team {i + 1} uses the badge '{badge.name}' that an earlier team already uses: both teams show the same people. Give every team its own Player Badge.", ranking);
                    continue;
                }
                badges.Add(badge);
            }

            if (badges.Count >= 2)
            {
                var first = badges[0].group ?? "";
                if (first.Length == 0 || badges.Any(b => (b.group ?? "") != first))
                {
                    add(SdkFindingSeverity.Info, "group-team-overlap",
                        $"The team badges of Group Ranking '{ranking.name}' do not all share one Group: a person can hold two of them and is then counted in both teams. Give the badges the same Group (e.g. \"team\") so a person holds at most one.", ranking);
                }
            }

            if (value == null) return;

            if (value.badge != null && badges.Count > 0)
            {
                var group = value.badge.group ?? "";
                var conflict = badges.Contains(value.badge) || (group.Length > 0 && badges.Any(b => (b.group ?? "") == group));
                if (conflict)
                {
                    add(SdkFindingSeverity.Warning, "group-team-filter-conflict",
                        $"Group Value '{value.name}' counts only holders of its Badge '{value.badge.badgeName}', which belongs to the team badges of Group Ranking '{ranking.name}': only the team of that badge can have members, every other team stays empty. Clear the Group Value's Badge, or filter with a badge outside the team group.", ranking);
                }
            }

            if (value.keepWhenLeft && !ranking.keepWhenLeft)
            {
                add(SdkFindingSeverity.Info, "group-team-keep-departed",
                    $"Group Value '{value.name}' keeps values of people who left: they count in its total but in no team of Group Ranking '{ranking.name}' (a team is the badge a person holds now). Turn Keep When Left on at the Group Ranking so a leaver stays in the team they last held, or use a Synced Value per team when points must stay with the team.", ranking);
            }

            if (ranking.keepWhenLeft && (!value.keepWhenLeft || value.badge != null))
            {
                var reason = !value.keepWhenLeft
                    ? "does not keep the values of people who left (Keep When Left is off)"
                    : $"counts only present holders of its Badge '{value.badge.badgeName}'";
                add(SdkFindingSeverity.Warning, "group-ranking-keep-without-value-keep",
                    $"Group Ranking '{ranking.name}' has Keep When Left on, but its Group Value '{value.name}' {reason}: nobody who left is ranked. Turn Keep When Left on at the Group Value and clear its Badge, or turn it off here.", ranking);
            }
        }

        private static void GroupRankingStepCalls(List<SdkFinding> findings, List<GroupRanking> rankings)
        {
            // SDK-150: one table for every step-call rule (SdkDoctor.StepCalls + the Synced Value steps)
            var stepCalls = StepCallsWithValueSteps;

            foreach (var ranking in rankings)
            {
                if (ranking == null) continue;
                foreach (var (source, eventName, evt) in GroupRankingSharedEvents(ranking))
                {
                    if (evt == null) continue;
                    for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                    {
                        var target = evt.GetPersistentTarget(i);
                        if (target == null) continue;
                        var method = evt.GetPersistentMethodName(i);
                        if (!stepCalls.TryGetValue((target.GetType(), method), out var call)) continue;

                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Content",
                            Code = "group-team-step-from-state",
                            Message = StepFromStateMessage(call.target, target.name, method, $"Group Ranking '{source.name}' → {eventName}", call.alternative),
                            Target = source
                        });
                    }
                }
            }
        }

        /// <summary>The events of a Group Ranking that run on every device: the shared ones and every team's four (not the two "this person" events).</summary>
        private static List<(Component source, string eventName, UnityEngine.Events.UnityEventBase evt)> GroupRankingSharedEvents(GroupRanking ranking)
        {
            var events = new List<(Component source, string eventName, UnityEngine.Events.UnityEventBase evt)>
            {
                (ranking, "On Leader Changed", ranking.OnLeaderChanged),
                (ranking, "On Tie", ranking.OnTie),
                (ranking, "On No Tie", ranking.OnNoTie),
                (ranking, "On Top Value Changed", ranking.OnTopValueChanged),
                (ranking, "On Text Changed", ranking.OnTextChanged),
                (ranking, "On Row Count Changed", ranking.OnRowCountChanged)
            };

            if (ranking.OnRowTextChanged != null)
            {
                for (var i = 0; i < ranking.OnRowTextChanged.Length; i++)
                    events.Add((ranking, $"On Row Text Changed [{i}]", ranking.OnRowTextChanged[i]));
            }

            if (ranking.teams != null)
            {
                for (var i = 0; i < ranking.teams.Length; i++)
                {
                    var team = ranking.teams[i];
                    if (team == null) continue;
                    var prefix = $"Team {i + 1} ";
                    events.Add((ranking, prefix + "On Value Changed", team.OnValueChanged));
                    events.Add((ranking, prefix + "On Members Changed", team.OnMembersChanged));
                    events.Add((ranking, prefix + "On Leading", team.OnLeading));
                    events.Add((ranking, prefix + "On Not Leading", team.OnNotLeading));
                }
            }

            return events;
        }
    }
}
