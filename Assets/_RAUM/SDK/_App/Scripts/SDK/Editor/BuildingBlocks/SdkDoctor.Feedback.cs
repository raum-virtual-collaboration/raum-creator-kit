using System.Collections.Generic;
using System.Linq;
using _App.AppAssets.Tools.ToolFactory;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        /// <summary>
        /// Feedback (SDK-122): nothing calls it, nothing to show, nothing to flash (a place's outline is hidden while a
        /// part is in), heard everywhere, never quiet.
        /// </summary>
        private static void CheckFeedback(List<SdkFinding> findings)
        {
            var feedbacks = FindAll<Feedback>();
            if (feedbacks.Count == 0) return;

            var seen = new HashSet<string>();
            void Add(SdkFindingSeverity severity, string code, string message, UnityEngine.Object target)
            {
                if (!seen.Add(code + "|" + (target != null ? target.GetInstanceID().ToString() : "") + "|" + message)) return;
                findings.Add(new SdkFinding { Severity = severity, Area = "Content", Code = code, Message = message, Target = target });
            }

            var wired = FeedbackWired();
            foreach (var feedback in feedbacks)
            {
                if (feedback == null) continue;

                if (!wired.Contains(feedback))
                    Add(SdkFindingSeverity.Info, "feedback-not-wired",
                        $"Feedback '{feedback.name}': no event calls Play Success, Play Fail or Play Result — it never plays. Wire it from an event, e.g. a place's On Snapped → Play Success.",
                        feedback);

                var hasSound = feedback.successSound != FeedbackSound.None || feedback.failSound != FeedbackSound.None ||
                               feedback.successClip != null || feedback.failClip != null;
                if (!hasSound && !feedback.flash && feedback.vibrate == null)
                    Add(SdkFindingSeverity.Warning, "feedback-nothing-to-show",
                        $"Feedback '{feedback.name}': both sounds are None, there is no clip, Flash is off and no Vibrate is set — nobody notices anything. Pick a sound or switch Flash on.",
                        feedback);

                if (feedback.flash && (feedback.flashRenderers == null || feedback.flashRenderers.All(r => r == null)))
                {
                    var hasRenderer = feedback.GetComponentInChildren<Renderer>(true) != null;
                    var zone = feedback.GetComponentInParent<SnapDropZoneSpawner>(true);
                    if (zone != null && (zone.gameObject == feedback.gameObject || !hasRenderer))
                        Add(SdkFindingSeverity.Info, "feedback-no-renderers",
                            $"Feedback '{feedback.name}' is on the Snap Drop Zone '{zone.name}' with Flash Renderers empty: the zone's outline is hidden while a part is in, and the snapped part is not below the zone — the flash shows nothing. Set Flash Renderers to the place's visible geometry, or put the Feedback there.",
                            feedback);
                    else if (!hasRenderer)
                        Add(SdkFindingSeverity.Warning, "feedback-no-renderers",
                            $"Feedback '{feedback.name}': Flash is on, but Flash Renderers is empty and there is no Renderer on this object or below it — nothing flashes. Set Flash Renderers, or put the Feedback on a visible object.",
                            feedback);
                }

                if (feedback.heardEverywhere)
                    Add(SdkFindingSeverity.Info, "feedback-heard-everywhere",
                        $"Feedback '{feedback.name}' is Heard Everywhere: everyone in the room hears it at the same loudness, wherever they are. Leave it on only for announcements.",
                        feedback);

                if (feedback.quietSeconds <= 0f)
                    Add(SdkFindingSeverity.Info, "feedback-never-quiet",
                        $"Feedback '{feedback.name}': Quiet Seconds is 0 — people who join later, and everyone after a reset, hear a burst of the start events (every stored state plays at once). Keep it at 1.",
                        feedback);
            }
        }

        /// <summary>Feedbacks that some persistent event calls Play Success / Play Fail / Play Result on.</summary>
        private static HashSet<Feedback> FeedbackWired()
        {
            var methods = new HashSet<string> { nameof(Feedback.PlaySuccess), nameof(Feedback.PlayFail), nameof(Feedback.PlayResult) };
            var wired = new HashSet<Feedback>();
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
                            if (call.FindPropertyRelative("m_Target")?.objectReferenceValue is Feedback feedback &&
                                methods.Contains(call.FindPropertyRelative("m_MethodName")?.stringValue ?? ""))
                                wired.Add(feedback);
                        }
                    }
                }
            }
            return wired;
        }

        /// <summary>
        /// Snap Drop Zone Accept Wrong Parts (SDK-123): nothing can be wrong without Allowed Tags; a wrong part nobody
        /// hears about; a Start Snapped object that would start as a wrong part.
        /// </summary>
        private static void CheckSnapWrong(List<SdkFinding> findings)
        {
            List<EventGate> gates = null;
            foreach (var zone in FindAll<SnapDropZoneSpawner>())
            {
                if (zone == null || !zone.acceptWrongParts) continue;

                var allowed = (zone.allowedTags ?? new string[0]).Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()).ToList();
                if (allowed.Count == 0)
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "snap-wrong-no-allowed-tags",
                        Message = $"Snap Drop Zone '{zone.name}' accepts wrong parts, but Allowed Tags is empty: every part is right, nothing is ever wrong. Set Allowed Tags.",
                        Target = zone
                    });

                gates = gates ?? FindAll<EventGate>();
                var gateWatches = gates.Any(g => g != null && g.sources != null &&
                                                 g.sources.Any(s => s != null && s.state == EventGateSourceState.SnapZoneWrong && s.component == zone));
                if (zone.OnSnappedWrong.GetPersistentEventCount() == 0 && !gateWatches)
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Info,
                        Area = "Content",
                        Code = "snap-wrong-not-reported",
                        Message = $"Snap Drop Zone '{zone.name}' accepts wrong parts, but On Snapped Wrong calls nothing and no Event Gate watches 'Holds a wrong part': a wrong part just sits there silently. Wire On Snapped Wrong, e.g. to a Feedback's Play Fail.",
                        Target = zone
                    });

                if (zone.startSnapped != null && allowed.Count > 0)
                {
                    var tags = StartObjectTags(zone.startSnapped);
                    if (tags != null && !tags.Any(allowed.Contains))
                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Content",
                            Code = "snap-wrong-start-object",
                            Message = $"Snap Drop Zone '{zone.name}': its Start Snapped object '{zone.startSnapped.name}' has none of the Allowed Tags ({string.Join(", ", allowed)}) — with Accept Wrong Parts it starts as a wrong part. Give it an allowed tag or pick another start object.",
                            Target = zone
                        });
                }
            }
        }

        /// <summary>The tags of the TagComponent on the spawner's own object; null when it has none (not resolvable).</summary>
        private static List<string> StartObjectTags(GrabbableSpawner spawner)
        {
            var tagComponent = spawner.GetComponent<_BLX.Lib.Util.TagComponent>();
            if (tagComponent == null) return null;

            var tags = new List<string>();
            using (var serialized = new SerializedObject(tagComponent))
            {
                var list = serialized.FindProperty("tags");
                if (list == null || !list.isArray) return null;
                for (var i = 0; i < list.arraySize; i++)
                {
                    var tag = list.GetArrayElementAtIndex(i).stringValue;
                    if (!string.IsNullOrWhiteSpace(tag)) tags.Add(tag.Trim());
                }
            }
            return tags;
        }
    }
}
