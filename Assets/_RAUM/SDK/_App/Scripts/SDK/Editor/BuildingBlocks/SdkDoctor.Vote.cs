using System.Collections.Generic;
using Raum.Sdk;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        /// <summary>
        /// Vote (SDK-103): fewer than two options, a Correct Option or a wired VoteFor(n) that names no option, Vote For
        /// / Withdraw from events that run on every device (every present person would vote the same), Close / Reset
        /// Votes from shared state events, Required Votes that can never be reached, Save With Session without Keep
        /// When Left.
        /// </summary>
        private static void CheckVote(List<SdkFinding> findings)
        {
            var votes = FindAll<Vote>();
            if (votes.Count == 0) return;

            void Add(SdkFindingSeverity severity, string code, string message, Object target) =>
                findings.Add(new SdkFinding { Severity = severity, Area = "Content", Code = code, Message = message, Target = target });

            foreach (var vote in votes)
            {
                if (vote == null) continue;
                var optionCount = vote.options != null ? vote.options.Length : 0;

                if (optionCount < 2)
                    Add(SdkFindingSeverity.Error, "vote-options",
                        $"Vote '{vote.name}' has {optionCount} option{(optionCount == 1 ? "" : "s")}: a vote needs at least two. Add options (Yes / No, A / B / C).",
                        vote);

                if (vote.correctOption >= optionCount)
                    Add(SdkFindingSeverity.Error, "vote-correct-option",
                        $"Vote '{vote.name}' has Correct Option {vote.correctOption}, but its options are numbered 0 to {Mathf.Max(0, optionCount - 1)}: nobody can be right. Set it to an existing option, or -1 for no quiz.",
                        vote);

                if (vote.saveWithSession && !vote.keepWhenLeft)
                    Add(SdkFindingSeverity.Warning, "vote-save-without-keep",
                        $"Vote '{vote.name}' has Save With Session on but Keep When Left off: nothing is saved. Turn Keep When Left on, or Save With Session off.",
                        vote);
            }

            // Every persistent call of VoteFor(n): n must name an option
            foreach (var behaviour in FindAll<MonoBehaviour>())
            {
                if (behaviour == null) continue;
                using (var serialized = new SerializedObject(behaviour))
                {
                    var property = serialized.GetIterator();
                    var enter = true;
                    while (property.Next(enter))
                    {
                        enter = property.propertyType == SerializedPropertyType.Generic;
                        if (property.name != "m_Calls" || !property.isArray || !property.propertyPath.EndsWith("m_PersistentCalls.m_Calls")) continue;

                        for (var i = 0; i < property.arraySize; i++)
                        {
                            var call = property.GetArrayElementAtIndex(i);
                            if (!(call.FindPropertyRelative("m_Target")?.objectReferenceValue is Vote vote)) continue;
                            if (call.FindPropertyRelative("m_MethodName")?.stringValue != nameof(Vote.VoteFor)) continue;
                            // Mode 3 = int argument; a dynamic call (mode 1) takes the event's own int
                            if (call.FindPropertyRelative("m_Mode")?.intValue != 3) continue;

                            var option = call.FindPropertyRelative("m_Arguments.m_IntArgument")?.intValue ?? 0;
                            var optionCount = vote.options != null ? vote.options.Length : 0;
                            if (option >= 0 && option < optionCount) continue;

                            Add(SdkFindingSeverity.Error, "vote-for-unknown-option",
                                $"'{behaviour.name}' calls Vote '{vote.name}' VoteFor({option}), but its options are numbered 0 to {Mathf.Max(0, optionCount - 1)}: the call does nothing.",
                                behaviour);
                        }
                    }
                }
            }

            // Calls from events that run on every device
            foreach (var (source, eventName, evt) in SharedStateEvents())
            {
                if (evt == null) continue;

                for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                {
                    if (!(evt.GetPersistentTarget(i) is Vote vote)) continue;
                    var method = evt.GetPersistentMethodName(i);
                    var origin = $"{source.name} → {eventName}";

                    if (method == nameof(Vote.VoteFor) || method == nameof(Vote.WithdrawMyVote))
                        Add(SdkFindingSeverity.Warning, "vote-for-from-state",
                            $"Vote '{vote.name}' gets {method}() from {origin}, which runs on every device: every person present votes the same, and every late joiner too. A vote is a personal choice: use On Clicked of a networked button, or an On Local … event.",
                            source);
                    else if (method == nameof(Vote.ResetVotes))
                        Add(SdkFindingSeverity.Warning, "vote-reset-from-state",
                            $"Vote '{vote.name}' gets ResetVotes() from {origin}, which runs on every device: a late joiner clears everyone's votes. Use On Clicked, an On Local … event or a Reset Area.",
                            source);
                }
            }
        }
    }
}
