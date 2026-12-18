using System;
using System.Collections.Generic;
using System.Linq;
using _App.AppAssets.Tools.ToolFactory;
using Raum.Sdk;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        // UnityEngine.Events.PersistentListenerMode, as stored in m_Mode
        private const int GateSourceListenerModeEventDefined = 0;
        private const int GateSourceListenerModeInt = 3;

        /// <summary>
        /// Event Gate inputs with a source (SDK-82): the source must exist and be able to turn on; a local source makes
        /// the result differ between devices (the README rule "the same for everyone only when every input is
        /// shared"); a sourced input must have exactly one writer — Set Input On / Off wired to it is ignored at runtime.
        /// </summary>
        private static void CheckEventGateSources(List<SdkFinding> findings)
        {
            var sourcedGates = new List<EventGate>();
            foreach (var gate in FindAll<EventGate>())
            {
                if (gate.sources == null || gate.sources.Length == 0) continue;

                var inputCount = Mathf.Max(1, gate.inputs != null ? gate.inputs.Length : 0);
                var any = false;
                for (var i = 0; i < gate.sources.Length; i++)
                {
                    var source = gate.sources[i];
                    if (source == null || !source.IsSet) continue;

                    if (i >= inputCount)
                    {
                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Info,
                            Area = "Content",
                            Code = "event-gate-source-unused",
                            Message = $"Event Gate '{gate.name}' has a source at position {i}, but only {inputCount} input(s): it is ignored. Add an input or remove the source.",
                            Target = gate
                        });
                        continue;
                    }

                    any = true;
                    _checkGateSource(findings, gate, i, source);
                }

                if (any) sourcedGates.Add(gate);
            }

            if (sourcedGates.Count > 0) _checkGateSourcedInputsWired(findings, sourcedGates);
        }

        private static void _checkGateSource(List<SdkFinding> findings, EventGate gate, int index, EventGateSource source)
        {
            var label = _gateInputLabel(gate, index);
            var expected = EventGateSource.ComponentTypeOf(source.state);
            if (source.component == null || expected == null || !expected.IsInstanceOfType(source.component))
            {
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Error,
                    Area = "Content",
                    Code = "event-gate-source-missing",
                    Message = source.component == null
                        ? $"Event Gate '{gate.name}' {label} follows '{ObjectNames.NicifyVariableName(source.state.ToString())}' but its Source is empty (deleted?): the input stays off."
                        : $"Event Gate '{gate.name}' {label} follows '{ObjectNames.NicifyVariableName(source.state.ToString())}', which needs a {ObjectNames.NicifyVariableName(expected?.Name ?? "?")}, but its Source is a {ObjectNames.NicifyVariableName(source.component.GetType().Name)}: the input stays off.",
                    Target = gate
                });
                return;
            }

            var neverOn = _gateSourceNeverOn(source);
            if (neverOn != null)
            {
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Content",
                    Code = "event-gate-source-never-on",
                    Message = $"Event Gate '{gate.name}' {label} follows '{source.component.name}': {neverOn}",
                    Target = gate
                });
            }

            if (source.IsLocal)
            {
                var why = EventGateSource.IsLocalState(source.state)
                    ? "a state of this device only (\"this person …\")"
                    : source.component is ValueFormula
                        ? "a formula that reads a local value (\"this person …\" or Networked off)"
                        : "a component with Networked off";
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Content",
                    Code = "event-gate-local-source",
                    Message = $"Event Gate '{gate.name}' {label} follows {source.component.name} → '{ObjectNames.NicifyVariableName(source.state.ToString())}', {why}: the gate's result differs between people. Fine for something only this person sees; for shared things use a shared state.",
                    Target = gate
                });
            }
        }

        /// <summary>Why a source can never turn its input on (without Invert: never; with Invert: always on); null when it can.</summary>
        private static string _gateSourceNeverOn(EventGateSource source)
        {
            switch (source.state)
            {
                case EventGateSourceState.ButtonOn when source.component is InteractiveButton button && button.mode == InteractiveButtonMode.Button:
                    return "the button is in Button mode and has no on/off state. Set its Mode to Toggle or Hold.";
                case EventGateSourceState.TimerCompleted when source.component is SyncedTimer timer && timer.mode != SyncedTimerMode.Countdown:
                    return $"only a Countdown completes, this timer is a {timer.mode}.";
                case EventGateSourceState.SelectorAtOption when source.component is SyncedSelector selector:
                    var option = Mathf.RoundToInt(source.number);
                    var count = selector.options != null ? selector.options.Length : 0;
                    return option < -1 || option >= count ? $"option {option} does not exist ({count} options)." : null;
                case EventGateSourceState.ValueAtLeast when source.component is SyncedValue atLeast && source.number > atLeast.max:
                    return $"the limit {source.number} is above the value's Max ({atLeast.max}).";
                case EventGateSourceState.ValueAtMost when source.component is SyncedValue atMost && source.number < atMost.min:
                    return $"the limit {source.number} is below the value's Min ({atMost.min}).";
                case EventGateSourceState.SequenceAtStep when source.component is StepSequence sequence:
                    var step = Mathf.RoundToInt(source.number);
                    return step < 0 || step > sequence.StepCount ? $"step {step} does not exist ({sequence.StepCount} steps; the step count = completed)." : null;
                case EventGateSourceState.GroupAverageAtLeast when source.component is GroupValue average && source.number > average.max + 1e-5f:
                    return $"the limit {source.number} is above the Group Value's Max ({average.max}).";
                case EventGateSourceState.GroupMineAtLeast when source.component is GroupValue mine && source.number > mine.max + 1e-5f:
                    return $"the limit {source.number} is above the Group Value's Max ({mine.max}).";
                case EventGateSourceState.RankingLeaderIs when source.component is GroupRanking rankingLeader:
                    var leaderNumber = Mathf.RoundToInt(source.number);
                    if (leaderNumber < 0) return $"team {leaderNumber} does not exist (0 = no leader, 1, 2 … = a team).";
                    if (rankingLeader.rows == GroupRankingRows.Teams && leaderNumber > rankingLeader.TeamCount)
                        return $"team {leaderNumber} does not exist ({rankingLeader.TeamCount} teams).";
                    return rankingLeader.rows == GroupRankingRows.Persons && leaderNumber >= 2 ? "Persons: use 1 (one person leads alone) or 0 (no leader)." : null;
                case EventGateSourceState.RideAtStop when source.component is RideArea clipRide && clipRide.motion == RideMotion.Clip:
                    return "the Ride Area plays a clip and has no stops. Use 'Moving' to follow a clip.";
                case EventGateSourceState.RideAtStop when source.component is RideArea stopRide:
                    var rideStop = Mathf.RoundToInt(source.number);
                    var rideStopCount = stopRide.stops != null ? stopRide.stops.Length : 0;
                    return rideStop < 0 || rideStop >= rideStopCount ? $"stop {rideStop} does not exist ({rideStopCount} stops, the first is 0)." : null;
                default:
                    return null;
            }
        }

        /// <summary>
        /// One writer per input: Set Input On / Off wired to an input that has a source fights it (ignored at runtime,
        /// so the wiring silently does nothing). Reads the persistent calls' arguments through SerializedObject, so
        /// events nested in lists (a Synced Selector option's On Selected) count too.
        /// </summary>
        private static void _checkGateSourcedInputsWired(List<SdkFinding> findings, List<EventGate> gates)
        {
            var writeMethods = new HashSet<string> { nameof(EventGate.SetInputOn), nameof(EventGate.SetInputOff) };
            var reported = new HashSet<(EventGate, int, Component)>();

            foreach (var behaviour in FindAll<MonoBehaviour>())
            {
                if (behaviour == null) continue;

                var serialized = new SerializedObject(behaviour);
                var property = serialized.GetIterator();
                var enter = true;
                while (property.Next(enter))
                {
                    enter = property.propertyType == SerializedPropertyType.Generic;
                    if (property.name != "m_Calls" || !property.isArray || !property.propertyPath.EndsWith("m_PersistentCalls.m_Calls")) continue;

                    for (var c = 0; c < property.arraySize; c++)
                    {
                        var call = property.GetArrayElementAtIndex(c);
                        if (!(call.FindPropertyRelative("m_Target")?.objectReferenceValue is EventGate gate) || !gates.Contains(gate)) continue;
                        if (!writeMethods.Contains(call.FindPropertyRelative("m_MethodName")?.stringValue)) continue;

                        var mode = call.FindPropertyRelative("m_Mode")?.intValue ?? -1;
                        var eventName = _gateSourceEventName(property.propertyPath);
                        if (mode == GateSourceListenerModeInt)
                        {
                            var index = call.FindPropertyRelative("m_Arguments.m_IntArgument")?.intValue ?? -1;
                            if (gate.GetSource(index) == null || !reported.Add((gate, index, behaviour))) continue;

                            findings.Add(new SdkFinding
                            {
                                Severity = SdkFindingSeverity.Warning,
                                Area = "Content",
                                Code = "event-gate-source-wired",
                                Message = $"Event Gate '{gate.name}' {_gateInputLabel(gate, index)} has a Source and is also wired from {behaviour.name} → {eventName}. An input with a source ignores Set Input On / Off: remove that wiring (or the source).",
                                Target = gate
                            });
                        }
                        else if (mode == GateSourceListenerModeEventDefined && reported.Add((gate, -1, behaviour)))
                        {
                            // Dynamic index (e.g. On Selection Changed → Set Input On): may hit a sourced input
                            findings.Add(new SdkFinding
                            {
                                Severity = SdkFindingSeverity.Warning,
                                Area = "Content",
                                Code = "event-gate-source-wired",
                                Message = $"Event Gate '{gate.name}' has inputs with a Source and gets Set Input On / Off with a dynamic index from {behaviour.name} → {eventName}. Calls that reach an input with a source are ignored: use a fixed index of an input without a source.",
                                Target = gate
                            });
                        }
                    }
                }
            }
        }

        private static string _gateInputLabel(EventGate gate, int index)
        {
            var name = gate.inputs != null && index >= 0 && index < gate.inputs.Length ? gate.inputs[index] : null;
            return string.IsNullOrEmpty(name) ? $"input {index}" : $"input {index} ('{name}')";
        }

        /// <summary>"OnSnapped.m_PersistentCalls.m_Calls" → "On Snapped"; nested: "options.Array.data[2].OnSelected…" → "Options [2] On Selected".</summary>
        private static string _gateSourceEventName(string callsPath)
        {
            var path = callsPath.Substring(0, Math.Max(0, callsPath.Length - ".m_PersistentCalls.m_Calls".Length));
            var parts = path.Replace(".Array.data[", " [").Split('.');
            return string.Join(" ", parts.Select(p => ObjectNames.NicifyVariableName(p)));
        }
    }
}
