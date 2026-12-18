using System.Collections.Generic;
using System.Linq;
using _App.AppAssets.Tools.ToolFactory;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        /// <summary>
        /// Position Value (SDK-138): no target, a volume without size, Exponential with a value of 0 or less, a target that
        /// is an asset or a spawner, change events that write to the network, step calls from the state events, nothing
        /// wired, and Value Formula rows that read the wrong kind of value.
        /// </summary>
        private static void CheckPositionValue(List<SdkFinding> findings)
        {
            var values = FindAll<PositionValue>();
            var formulas = FindAll<ValueFormula>();
            var readers = new HashSet<PositionValue>();
            foreach (var formula in formulas)
            {
                if (formula == null || formula.variables == null) continue;
                foreach (var row in formula.variables)
                {
                    if (row != null && row.source is PositionValue read) readers.Add(read);
                }
            }

            if (values.Count == 0 && readers.Count == 0) return;

            var seen = new HashSet<string>();
            void Add(SdkFindingSeverity severity, string code, string message, UnityEngine.Object target)
            {
                if (!seen.Add(code + "|" + (target != null ? target.GetInstanceID().ToString() : "") + "|" + message)) return;
                findings.Add(new SdkFinding { Severity = severity, Area = "Content", Code = code, Message = message, Target = target });
            }

            foreach (var pv in values)
            {
                if (pv == null) continue;

                var n = pv.name;
                var isBox = pv.shape == PositionShape.Box;

                if (pv.source == PositionSource.Object && pv.target == null)
                    Add(SdkFindingSeverity.Error, "position-value-no-source",
                        $"Position Value '{n}': Source is Object but Target is empty — nothing is measured. Drag the object (or the model below a Grabbable Spawner) into Target.", pv);

                if (isBox)
                {
                    var axes = new List<string>();
                    if (Mathf.Abs(pv.size.x) < 0.001f) axes.Add("X");
                    if (Mathf.Abs(pv.size.y) < 0.001f) axes.Add("Y");
                    if (Mathf.Abs(pv.size.z) < 0.001f) axes.Add("Z");
                    if (axes.Count > 0)
                        Add(SdkFindingSeverity.Error, "position-value-zero-size",
                            $"Position Value '{n}': the box has no size on {string.Join(", ", axes)} — nobody can be inside. Give every side a size.", pv);
                }
                else if (pv.minDistance < 0f || pv.maxDistance <= pv.minDistance || (pv.distanceTo == PositionDistanceTo.Line && pv.lineLength < 0f))
                {
                    Add(SdkFindingSeverity.Error, "position-value-zero-size",
                        $"Position Value '{n}': Max Distance must be greater than Min Distance (and both 0 or more).", pv);
                }

                foreach (var (axisName, axis) in UsedAxes(pv))
                {
                    if (PositionValueMath.ExponentialInvalid(axis))
                        Add(SdkFindingSeverity.Error, "position-value-exp-nonpositive",
                            $"Position Value '{n}': {axisName} is Exponential but a value is 0 or less — Exponential needs both values greater than 0 (it falls back to Linear). Use e.g. 0.01 instead of 0, or Linear.", pv);
                }

                if (pv.source == PositionSource.Object && pv.target != null)
                {
                    if (EditorUtility.IsPersistent(pv.target) && !EditorUtility.IsPersistent(pv))
                        Add(SdkFindingSeverity.Error, "position-value-source-asset",
                            $"Position Value '{n}': Target is a prefab or asset in the project, not an object in the scene — nothing moves it. Drag the object from the Hierarchy.", pv);

                    if (pv.target.GetComponent<GrabbableSpawner>() != null)
                        Add(SdkFindingSeverity.Warning, "position-value-object-spawner",
                            $"Position Value '{n}': Target is the Grabbable Spawner itself — it stays at the spawn spot while the model moves. Drag the model below it into Target.", pv);
                    else
                    {
                        var placeholder = pv.target.GetComponentInParent<ToolSpawnerBase>(true);
                        if (placeholder != null)
                            Add(SdkFindingSeverity.Warning, "position-value-object-spawner",
                                $"Position Value '{n}': Target is part of a RAUM placeholder ('{placeholder.name}'), which RAUM replaces — it is never measured. Measure your own object.", pv);
                    }
                }

                foreach (var (eventName, evt) in ChangeEvents(pv))
                {
                    for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                    {
                        var target = evt.GetPersistentTarget(i);
                        if (target == null || !_isNetworkedTarget(target)) continue;

                        var extra = pv.IsLocal ? "" : " — and every device writes it";
                        Add(SdkFindingSeverity.Warning, "position-value-to-synced-value",
                            $"Position Value '{n}': {eventName} calls {ObjectNames.NicifyVariableName(target.GetType().Name)} '{target.name}'.{evt.GetPersistentMethodName(i)} — the value changes many times a second and every change goes over the network{extra}. Drive local things from it (Audio Source, Animator Set Float, Music Speaker Group Set Level, a light), or use Only Me and a set call from a moment.", pv);
                    }
                }

                foreach (var (eventName, evt) in new[] { ("On Entered", (UnityEventBase)pv.OnEntered), ("On Exited", pv.OnExited) })
                {
                    for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                    {
                        var target = evt.GetPersistentTarget(i);
                        if (target == null || !_isNetworkedTarget(target)) continue;

                        var method = evt.GetPersistentMethodName(i);
                        if (!StepCallsWithPersonSteps.TryGetValue((target.GetType(), method), out var call)) continue;

                        Add(SdkFindingSeverity.Warning, "position-value-entered-step",
                            StepFromStateMessage(call.target, target.name, method, $"Position Value '{n}' → {eventName}", call.alternative), pv);
                    }
                }

                if (!readers.Contains(pv) && AllEvents(pv).All(e => e.GetPersistentEventCount() == 0))
                    Add(SdkFindingSeverity.Info, "position-value-not-wired",
                        $"Position Value '{n}': no event is wired and no Value Formula reads it — it measures but changes nothing. Wire On X Changed / On Distance Changed to e.g. an Audio Source's pitch (Dynamic float).", pv);
            }

            foreach (var formula in formulas)
            {
                if (formula == null || formula.variables == null) continue;
                foreach (var row in formula.variables)
                {
                    if (row == null || !(row.source is PositionValue pv) || pv == null) continue;

                    var axisMember = row.member >= FormulaSourceMember.PositionX && row.member <= FormulaSourceMember.PositionZ;
                    var distanceMember = row.member == FormulaSourceMember.PositionDistance;
                    if (axisMember && pv.shape != PositionShape.Box)
                        Add(SdkFindingSeverity.Error, "position-value-wrong-axis",
                            $"Value Formula '{formula.name}': '{row.name}' reads {FormulaSourceMembers.Label(row.member)} of Position Value '{pv.name}', which is a Distance — read 'Distance value'.", formula);
                    else if (distanceMember && pv.shape != PositionShape.Distance)
                        Add(SdkFindingSeverity.Error, "position-value-wrong-axis",
                            $"Value Formula '{formula.name}': '{row.name}' reads {FormulaSourceMembers.Label(row.member)} of Position Value '{pv.name}', which is a Box — read 'X value', 'Y value' or 'Z value'.", formula);
                }
            }
        }

        private static IEnumerable<(string name, PositionAxis axis)> UsedAxes(PositionValue pv)
        {
            if (pv.shape == PositionShape.Box)
            {
                yield return ("X", pv.x);
                yield return ("Y", pv.y);
                yield return ("Z", pv.z);
            }
            else
            {
                yield return ("Distance", pv.distance);
            }
        }

        /// <summary>The value events the shape uses (X / Y / Z on a Box, Distance on a Distance).</summary>
        private static IEnumerable<(string name, UnityEventBase evt)> ChangeEvents(PositionValue pv)
        {
            if (pv.shape == PositionShape.Box)
            {
                yield return ("On X Changed", pv.OnXChanged);
                yield return ("On Y Changed", pv.OnYChanged);
                yield return ("On Z Changed", pv.OnZChanged);
            }
            else
            {
                yield return ("On Distance Changed", pv.OnDistanceChanged);
            }
        }

        private static IEnumerable<UnityEventBase> AllEvents(PositionValue pv)
        {
            yield return pv.OnXChanged;
            yield return pv.OnYChanged;
            yield return pv.OnZChanged;
            yield return pv.OnDistanceChanged;
            yield return pv.OnEntered;
            yield return pv.OnExited;
        }

        /// <summary>A call target whose change goes over the network: shared components, or ones with Networked on.</summary>
        private static bool _isNetworkedTarget(UnityEngine.Object target)
        {
            switch (target)
            {
                case SyncedAnimator _:
                case GroupValue _:
                case InteractiveHinge _:
                case RecordStore _:
                case InteractiveSlide _: return true; // no networked field: always shared
                case SyncedValue syncedValue: return syncedValue.networked;
                case SyncedSelector selector: return selector.networked;
                case InteractiveButton button: return button.networked;
                case SyncedMover mover: return mover.networked;
                case SyncedTimer timer: return timer.networked;
                case StepSequence sequence: return sequence.networked;
                default: return false; // Audio Source, Animator Set Float, Music Speaker Group, Light, Image: local sinks
            }
        }
    }
}
