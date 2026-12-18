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
        /// Step Sequence: steps exist, sourced steps follow a real shared component that can turn on, no sequence follows
        /// itself, Step() is not wired from a sensor button, and the sequence and its sources are never switched off.
        /// </summary>
        private static void CheckStepSequence(List<SdkFinding> findings)
        {
            var sequences = FindAll<StepSequence>();
            if (sequences.Count == 0) return;

            HashSet<GameObject> stateTargets = null;
            foreach (var sequence in sequences)
            {
                if (sequence == null) continue;

                void Add(SdkFindingSeverity severity, string code, string message)
                {
                    findings.Add(new SdkFinding { Severity = severity, Area = "Content", Code = code, Message = message, Target = sequence });
                }

                if (sequence.StepCount == 0)
                {
                    Add(SdkFindingSeverity.Warning, "sequence-no-steps",
                        $"Step Sequence '{sequence.name}' has no steps: it is complete from the start. Add a step or remove the sequence.");
                    continue;
                }

                stateTargets = stateTargets ?? ScopeStateTargets();
                var hiddenWhy = ScopeHiddenReason(sequence.transform, stateTargets);
                if (hiddenWhy != null)
                {
                    Add(SdkFindingSeverity.Warning, "sequence-hidden",
                        $"Step Sequence '{sequence.name}': {hiddenWhy}. On a device where it has not started it cannot decide: the master decides while it runs it there, otherwise another device takes over after about 1.5 s — reactions come later. Keep the sequence and its sources always active, outside switched areas.");
                }

                for (var i = 0; i < sequence.StepCount; i++)
                {
                    var step = sequence.steps[i];
                    var source = step?.source;
                    if (source == null || !source.IsSet) continue;

                    var label = $"Step Sequence '{sequence.name}', step {i} ('{step.name}')";
                    var stateName = ObjectNames.NicifyVariableName(source.state.ToString());
                    var expected = EventGateSource.ComponentTypeOf(source.state);
                    if (source.component == null || expected == null || !expected.IsInstanceOfType(source.component))
                    {
                        Add(SdkFindingSeverity.Error, "sequence-source-missing", source.component == null
                            ? $"{label} follows '{stateName}' but its Source is empty (deleted?): the step never counts as done."
                            : $"{label} follows '{stateName}', which needs a {ObjectNames.NicifyVariableName(expected?.Name ?? "?")}, but its Source is a {ObjectNames.NicifyVariableName(source.component.GetType().Name)}: the step never counts as done.");
                        continue;
                    }

                    var neverOn = _gateSourceNeverOn(source);
                    if (neverOn != null)
                        Add(SdkFindingSeverity.Warning, "sequence-source-never-on", $"{label} follows '{source.component.name}': {neverOn}");

                    if (sequence.networked && source.IsLocal)
                    {
                        var why = EventGateSource.IsLocalState(source.state)
                            ? "a state of this device only (\"this person …\")"
                            : "a component with Networked off";
                        Add(SdkFindingSeverity.Warning, "sequence-local-source",
                            $"{label} follows {source.component.name} → '{stateName}', {why}, but the sequence is Networked: the device that decides sees something other people do not. Use a shared state, or turn Networked off.");
                    }

                    var sourceHidden = ScopeHiddenReason(source.component.transform, stateTargets);
                    if (sourceHidden != null)
                        Add(SdkFindingSeverity.Warning, "sequence-hidden",
                            $"{label} reads '{source.component.name}', but {sourceHidden}: the step reads as not done on a device where its source has not started. Keep the source always active, outside switched areas.");
                }
            }

            _checkSequenceCycles(findings, sequences);
            _checkSequenceStepFromSensor(findings);
        }

        /// <summary>A sequence that follows itself (directly or through other sequences' states 19/20) can never advance.</summary>
        private static void _checkSequenceCycles(List<SdkFinding> findings, List<StepSequence> sequences)
        {
            IEnumerable<StepSequence> Followed(StepSequence s)
            {
                if (s.steps == null) yield break;
                foreach (var step in s.steps)
                {
                    var source = step?.source;
                    if (source == null) continue;
                    if ((source.state == EventGateSourceState.SequenceAtStep || source.state == EventGateSourceState.SequenceCompleted) &&
                        source.component is StepSequence other)
                        yield return other;
                }
            }

            foreach (var sequence in sequences)
            {
                if (sequence == null) continue;

                var seen = new HashSet<StepSequence>();
                var stack = new Stack<StepSequence>(Followed(sequence));
                var onCycle = false;
                while (stack.Count > 0)
                {
                    var next = stack.Pop();
                    if (next == null) continue;
                    if (next == sequence) { onCycle = true; break; }
                    if (!seen.Add(next)) continue;
                    foreach (var f in Followed(next)) stack.Push(f);
                }

                if (!onCycle) continue;
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Error,
                    Area = "Content",
                    Code = "sequence-self-source",
                    Message = $"Step Sequence '{sequence.name}' follows itself (a step's source is this sequence, or a chain of sequences leads back to it): it can never advance past that step. Remove the loop.",
                    Target = sequence
                });
            }
        }

        /// <summary>A sensor button (Trigger Object Names / Tags) runs its events on every device; Step() then counts once per device.</summary>
        private static void _checkSequenceStepFromSensor(List<SdkFinding> findings)
        {
            foreach (var button in FindAll<InteractiveButton>())
            {
                if (button == null) continue;
                var isSensor = (button.triggerObjectNames != null && button.triggerObjectNames.Any(n => !string.IsNullOrWhiteSpace(n))) ||
                               (button.triggerTags != null && button.triggerTags.Any(t => !string.IsNullOrWhiteSpace(t)));
                if (!isSensor) continue;

                foreach (var field in button.GetType().GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                {
                    if (!typeof(UnityEngine.Events.UnityEventBase).IsAssignableFrom(field.FieldType)) continue;
                    if (!(field.GetValue(button) is UnityEngine.Events.UnityEventBase evt)) continue;

                    for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                    {
                        if (!(evt.GetPersistentTarget(i) is StepSequence sequence) || evt.GetPersistentMethodName(i) != nameof(StepSequence.Step)) continue;

                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Content",
                            Code = "sequence-step-from-sensor",
                            Message = $"Step Sequence '{sequence.name}' gets Step() from {button.name} → {ObjectNames.NicifyVariableName(field.Name)}, a sensor button: it runs its events on every device — each device counts its own Step(). Use SetStepDone(i) from it, or a hand-pressed button's On Clicked.",
                            Target = sequence
                        });
                    }
                }
            }
        }
    }
}
