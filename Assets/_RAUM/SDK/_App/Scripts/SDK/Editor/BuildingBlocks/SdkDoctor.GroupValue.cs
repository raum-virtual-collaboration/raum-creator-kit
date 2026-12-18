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
        private const float GroupValueLiveKb = 8.5f;

        private const string GroupValueTombstoneClause = "plus ≈ 55 B for every person who ever left (until the room closes) only in rooms made by a RAUM app older than 2026-10-10 (newer apps delete emptied room state)";

        /// <summary>
        /// Group Value: Mine / Reset calls from events that run on every device, step calls from its shared aggregates,
        /// the room budget of Keep When Left, and Save With Session / Badge combinations.
        /// </summary>
        private static void CheckGroupValue(List<SdkFinding> findings)
        {
            var values = FindAll<GroupValue>();
            if (values.Count == 0) return;

            GroupValueSharedCalls(findings);
            GroupValueStepFromAggregate(findings);
            GroupValueBudgetAndSettings(findings, values);
        }

        /// <summary>The nine shared events of a Group Value (not the Mine events, which are this device's own).</summary>
        private static List<(Component source, string eventName, UnityEngine.Events.UnityEventBase evt)> GroupValueAggregateEvents(GroupValue group) =>
            new List<(Component source, string eventName, UnityEngine.Events.UnityEventBase evt)>
            {
                (group, "On Count Changed", group.OnCountChanged),
                (group, "On Sum Changed", group.OnSumChanged),
                (group, "On Average Changed", group.OnAverageChanged),
                (group, "On Average Normalized Changed", group.OnAverageNormalizedChanged),
                (group, "On Min Changed", group.OnMinChanged),
                (group, "On Max Changed", group.OnMaxChanged),
                (group, "On Count At Threshold Changed", group.OnCountAtThresholdChanged),
                (group, "On All At Threshold", group.OnAllAtThreshold),
                (group, "On Not All At Threshold", group.OnNotAllAtThreshold)
            };

        private static void GroupValueSharedCalls(List<SdkFinding> findings)
        {
            foreach (var (source, eventName, evt) in SharedStateEvents())
            {
                if (evt == null) continue;

                for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                {
                    if (!(evt.GetPersistentTarget(i) is GroupValue value)) continue;
                    var method = evt.GetPersistentMethodName(i);
                    var origin = $"{source.name} → {eventName}";

                    void Add(SdkFindingSeverity severity, string code, string message) =>
                        findings.Add(new SdkFinding { Severity = severity, Area = "Content", Code = code, Message = message, Target = source });

                    if (method == nameof(GroupValue.SetMine) || method == nameof(GroupValue.ResetMine))
                    {
                        Add(SdkFindingSeverity.Info, "group-setmine-from-state",
                            $"Group Value '{value.name}' gets {method}() from {origin}, which runs on every device: every person present sets their own value, and every late joiner does it again. Fine when the result is the same for everyone (SetMine(n) has a fixed result); for a personal choice use On Clicked or an On Local … event.");
                    }
                    else if (method == nameof(GroupValue.AddMine) || method == nameof(GroupValue.IncrementMine) || method == nameof(GroupValue.DecrementMine))
                    {
                        Add(SdkFindingSeverity.Warning, "group-addmine-from-state",
                            $"Group Value '{value.name}' gets {method}() from {origin}, which runs on every device: each device adds to its own person once per event, and late joiners again. Use On Clicked or an On Local … event, or a call with a fixed result (SetMine(n) has a fixed result).");
                    }
                    else if (method == nameof(GroupValue.ResetAll))
                    {
                        Add(SdkFindingSeverity.Warning, "group-reset-from-state",
                            $"Group Value '{value.name}' gets ResetAll() from {origin}, which runs on every device: a late joiner resets everyone's values. Use On Clicked, an On Local … event or a Reset Area.");
                    }
                }
            }
        }

        private static void GroupValueStepFromAggregate(List<SdkFinding> findings)
        {
            // SDK-150: one table for every step-call rule (SdkDoctor.StepCalls + the Synced Value steps)
            var stepCalls = StepCallsWithValueSteps;

            foreach (var group in FindAll<GroupValue>())
            {
                foreach (var (source, eventName, evt) in GroupValueAggregateEvents(group))
                {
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
                            Code = "group-step-from-aggregate",
                            Message = StepFromStateMessage(call.target, target.name, method, $"Group Value '{source.name}' → {eventName}", call.alternative),
                            Target = source
                        });
                    }
                }
            }
        }

        private static void GroupValueBudgetAndSettings(List<SdkFinding> findings, List<GroupValue> values)
        {
            var keeping = values.Where(v => v.keepWhenLeft).ToList();
            foreach (var value in keeping)
            {
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Info,
                    Area = "Content",
                    Code = "group-keep-budget",
                    Message = $"Group Value '{value.name}' keeps values of people who left: up to 100 people ≈ 8.5 KB live of the room's 32 KB, {GroupValueTombstoneClause}.",
                    Target = value
                });
            }

            if (keeping.Count * GroupValueLiveKb > 16f)
            {
                var stores = FindAll<RecordStore>().Count;
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Content",
                    Code = "group-keep-budget",
                    Message = $"{keeping.Count} Group Values keep values of people who left: ≈ {(keeping.Count * GroupValueLiveKb).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)} KB live for 100 people, more than half of the room's 32 KB, {GroupValueTombstoneClause}, plus {stores} Record Store{(stores == 1 ? "" : "s")} up to 32 KB each. Keep When Left only where the result must survive leaving.",
                    Target = keeping[0]
                });
            }

            foreach (var value in values)
            {
                if (value.saveWithSession && !value.keepWhenLeft)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "group-save-without-keep",
                        Message = $"Group Value '{value.name}' has Save With Session on but Keep When Left off: nothing is saved. Turn Keep When Left on, or Save With Session off.",
                        Target = value
                    });
                }

                if (value.keepWhenLeft && value.badge != null)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Info,
                        Area = "Content",
                        Code = "group-keep-with-badge",
                        Message = $"Group Value '{value.name}' keeps values of people who left and has a Badge ('{value.badge.badgeName}'): people who left do not count, only present holders of the badge do.",
                        Target = value
                    });
                }
            }
        }
    }
}
