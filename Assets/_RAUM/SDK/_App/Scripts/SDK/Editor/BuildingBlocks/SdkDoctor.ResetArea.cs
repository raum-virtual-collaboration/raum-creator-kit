using System.Collections.Generic;
using System.Linq;
using _App.AppAssets.Tools.ToolFactory;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        /// <summary>Calls that only repeat what a Reset Area does for the components below it (and keeps).</summary>
        private static readonly (System.Type type, string method)[] ResetDuplicatedCalls =
        {
            (typeof(SnapDropZoneSpawner), nameof(SnapDropZoneSpawner.Unsnap)),
            (typeof(GrabbableSpawner), nameof(GrabbableSpawner.ResetPosition)),
            (typeof(EventGate), nameof(EventGate.ResetGate)),
            (typeof(SyncedTimer), nameof(SyncedTimer.ResetTimer)),
            (typeof(HoldAction), nameof(HoldAction.ResetAction)),
            (typeof(SyncedValue), nameof(SyncedValue.ResetValue)),
            (typeof(RecordStore), nameof(RecordStore.ClearAll)),
            (typeof(PlayerBadge), nameof(PlayerBadge.TakeFromEveryone)),
            (typeof(MotionRecorder), nameof(MotionRecorder.ClearPaths))
        };

        /// <summary>
        /// Reset Area profile and order (SDK-84). Info: an event that calls ResetAll() (or a Reset Area's On Reset) and
        /// also resets single components below the same area — the area does that already (the Werkbank wiring: Unsnap
        /// before ResetAll, ResetPosition twice per round); the same reset call twice in one event. Warning: a Keep On
        /// Reset no Reset Area above it sees. Info: with Ordered Reset, an Event Gate outside the area whose sources lie
        /// inside it — the area does not hold it, so it reports the in-between states of the reset.
        /// </summary>
        private static void CheckResetArea(List<SdkFinding> findings)
        {
            var areas = FindAll<ResetArea>();

            foreach (var keep in FindAll<KeepOnReset>())
            {
                var seen = keep.transform.parent != null && keep.transform.parent.GetComponentInParent<ResetArea>(true) != null;
                if (seen) continue;

                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Content",
                    Code = "reset-keep-no-area",
                    Message = keep.GetComponent<ResetArea>() != null
                        ? $"Keep On Reset '{keep.name}' sits on the Reset Area's own object: it keeps nothing. Put it on the object to keep, below the area."
                        : $"Keep On Reset '{keep.name}' has no Reset Area above it: it keeps nothing. Remove it, or move the object below the Reset Area it should survive.",
                    Target = keep
                });
            }

            if (areas.Count == 0) return;

            CheckResetCalls(findings, areas);
            CheckGatesOutsideOrderedReset(findings, areas);
        }

        /// <summary>The Reset Areas that reset this component (not kept by a Keep On Reset or a Keep flag).</summary>
        private static List<ResetArea> ResettingAreas(Component component)
        {
            var result = new List<ResetArea>();
            foreach (var area in component.GetComponentsInParent<ResetArea>(true))
            {
                if (area.keepRecordStores && (component is RecordStore || component is MotionRecorder)) continue;
                if (area.keepPlayerBadges && component is PlayerBadge) continue;

                var kept = false;
                for (var t = component.transform; t != null && t != area.transform; t = t.parent)
                {
                    if (t.GetComponent<KeepOnReset>() == null) continue;
                    kept = true;
                    break;
                }

                if (!kept) result.Add(area);
            }

            return result;
        }

        private static void CheckResetCalls(List<SdkFinding> findings, List<ResetArea> areas)
        {
            foreach (var behaviour in FindAll<MonoBehaviour>())
            {
                if (behaviour == null) continue;

                var so = new SerializedObject(behaviour);
                var it = so.GetIterator();
                var enter = true;
                while (it.Next(enter))
                {
                    enter = it.propertyType == SerializedPropertyType.Generic;
                    if (!enter || !it.isArray || it.name != "m_Calls") continue;

                    // The areas this event resets: ResetAll() calls in it, or the area itself for its On Reset
                    var eventAreas = new HashSet<ResetArea>();
                    if (behaviour is ResetArea owner && it.propertyPath.StartsWith(nameof(ResetArea.OnReset) + ".")) eventAreas.Add(owner);

                    var calls = new List<(Component target, string method)>();
                    for (var i = 0; i < it.arraySize; i++)
                    {
                        var call = it.GetArrayElementAtIndex(i);
                        var target = call.FindPropertyRelative("m_Target")?.objectReferenceValue as Component;
                        var method = call.FindPropertyRelative("m_MethodName")?.stringValue;
                        if (target == null || string.IsNullOrEmpty(method)) continue;

                        if (target is ResetArea area && method == nameof(ResetArea.ResetAll)) eventAreas.Add(area);
                        else if (ResetDuplicatedCalls.Any(c => c.type.IsInstanceOfType(target) && c.method == method)) calls.Add((target, method));
                    }

                    var label = $"'{behaviour.name}' ({ObjectNames.NicifyVariableName(it.propertyPath.Split('.')[0])})";
                    var reported = new HashSet<(Component, string)>();
                    foreach (var (target, method) in calls)
                    {
                        if (!reported.Add((target, method)))
                        {
                            findings.Add(new SdkFinding
                            {
                                Severity = SdkFindingSeverity.Info,
                                Area = "Content",
                                Code = "reset-call-duplicate",
                                Message = $"{label} calls {method}() of '{target.name}' more than once: one call is enough.",
                                Target = behaviour
                            });
                            continue;
                        }

                        var area = ResettingAreas(target).FirstOrDefault(eventAreas.Contains);
                        if (area == null) continue;

                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Info,
                            Area = "Content",
                            Code = "reset-call-not-needed",
                            Message = area.orderedReset
                                ? $"{label} calls {method}() of '{target.name}', which Reset Area '{area.name}' resets anyway (in order): remove the call."
                                : $"{label} calls {method}() of '{target.name}', which Reset Area '{area.name}' resets anyway: remove the call. If it is there for the order (release before the gates), turn on Ordered Reset on the area instead.",
                            Target = behaviour
                        });
                    }
                }
            }
        }

        private static void CheckGatesOutsideOrderedReset(List<SdkFinding> findings, List<ResetArea> areas)
        {
            var ordered = areas.Where(a => a.orderedReset).ToList();
            if (ordered.Count == 0) return;

            foreach (var gate in FindAll<EventGate>())
            {
                var gateAreas = ResettingAreas(gate);
                foreach (var area in ordered)
                {
                    if (gateAreas.Contains(area)) continue;

                    var inside = (gate.sources ?? new EventGateSource[0])
                        .Where(s => s != null && s.IsSet && s.component != null)
                        .Any(s => ResettingAreas(s.component).Contains(area));
                    if (!inside) continue;

                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Info,
                        Area = "Content",
                        Code = "reset-gate-outside-area",
                        Message = $"Event Gate '{gate.name}' follows sources below Reset Area '{area.name}' (Ordered Reset) but is not below it: the reset does not hold it, so it reports the in-between states of the reset. Move it below the area if it belongs to the station.",
                        Target = gate
                    });
                    break;
                }
            }
        }
    }
}
