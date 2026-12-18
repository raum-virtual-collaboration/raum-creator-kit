using System;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>What a Step Sequence does when a step is done out of order. Stored as the number — never renumber.</summary>
    public enum WrongStepAction
    {
        /// <summary>Count the wrong step; the progress stays.</summary>
        CountOnly = 0,

        /// <summary>Count the wrong step and go back one step.</summary>
        BackOneStep = 1,

        /// <summary>Count the wrong step and start again at the first step.</summary>
        ResetAll = 2
    }

    /// <summary>One step of a Step Sequence: done while its Source is on, or by SetStepDone(index) / Step(id).</summary>
    [Serializable]
    public class SequenceStep
    {
        [Tooltip("Name for your own overview, e.g. 'Wall'.")]
        public string name;

        [Tooltip("Optional: a component and which of its states marks this step done — read at start and on every " +
                 "change. Empty = done by SetStepDone(index) or Step(id).")]
        public EventGateSource source = new EventGateSource();

        [Tooltip("Step(id) matches this. Several steps may share an id (a code 1-9-1-9). Ignored for a step with a " +
                 "Source.")]
        public int id;
    }

    /// <summary>
    /// Steps that must happen in their order — assembly in order, escape-room chains, keypad codes: the order is the
    /// condition. A step with a Source (a component and one of its states, as an Event Gate input) is done while that
    /// state is on; a step without one is done by SetStepDone(index) or Step(id). One device decides for everyone
    /// (current step, error count, completed), every device fires the events; synced calls from the moments (On Wrong
    /// Step, On Regressed, Fire Once On Completed) run once.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Store, SdkPersist.Saved, Group = "Logic & Values", Order = 10,
        Description = "Steps in a set order: assembly order, escape-room chain, code lock — wrong steps counted, a removed part sets it back.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Logic & Values/Step Sequence")]
    public partial class StepSequence : SyncedBehaviour
    {
        [Tooltip("The steps in their order (first = 0). A step with a Source is done while that state is on; a step " +
                 "without one is done by SetStepDone(index) or Step(id).")]
        public SequenceStep[] steps =
        {
            new SequenceStep { name = "Step 1", id = 0 },
            new SequenceStep { name = "Step 2", id = 1 },
            new SequenceStep { name = "Step 3", id = 2 }
        };

        [Tooltip("What a step done out of order does. Count Only: count it, the progress stays. Back One Step: count " +
                 "it and go back one step. Reset All: count it and start again at the first step. A step whose Source " +
                 "is still on counts as done again at once.")]
        public WrongStepAction onWrongStep = WrongStepAction.CountOnly;

        [Tooltip("A done step whose Source turns off (a part taken out) sets the sequence back to that step (On " +
                 "Regressed). Off: done stays done.")]
        public bool regression = true;

        [Tooltip("Once completed, stay completed — ignore every step, no wrong steps, no regression — until " +
                 "ResetSequence() or a Reset Area. On Completed then fires only at that moment, not again for people " +
                 "joining later.")]
        public bool fireOnce;

        [Tooltip("On: one sequence for everyone — one device decides, everyone sees the same. Off: each device runs " +
                 "its own (nothing shared or saved).")]
        public bool networked = true;

        [Tooltip("Keep the current step, the error count and Fire Once's 'completed' in the workspace's saved state; " +
                 "the next session starts from it.")]
        public bool saveWithSession = true;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("n steps are done, step n is next (n = the number of steps when completed). Also once at start and " +
                 "for people joining later.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnStepReached = new UnityEvent<int>();

        [Tooltip("Current step / number of steps, 0 to 1.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnProgressChanged = new UnityEvent<float>();

        [Tooltip("How many wrong steps were counted.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnErrorCountChanged = new UnityEvent<int>();

        [Tooltip("Every step is done. Without Fire Once also once at start when it already is (state). With Fire Once " +
                 "only at the moment it happens.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnCompleted = new UnityEvent();

        [Tooltip("No longer completed (a part taken out, a reset), and once at start when it is not.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnUncompleted = new UnityEvent();

        [Header(SdkHeaders.Moments)]
        [Tooltip("A step was done out of order. Argument: the step that was expected. Synced calls from it run once " +
                 "for everyone.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent<int> OnWrongStep = new UnityEvent<int>();

        [Tooltip("A done step was undone (its part taken out). Argument: the step the sequence went back to. Synced " +
                 "calls from it run once for everyone.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent<int> OnRegressed = new UnityEvent<int>();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private int _currentStep;
        private int _errorCount;
        private int _lastWrongStep = -1;
        private bool _completed;
        private bool[] _stepDone = new bool[0];
        private bool _decidesHere;
#pragma warning restore CS0649

        /// <summary>How many steps are done: step CurrentStep is next (= StepCount when completed). First step = 0.</summary>
        public int CurrentStep => _currentStep;

        /// <summary>Number of steps.</summary>
        public int StepCount => steps != null ? steps.Length : 0;

        /// <summary>How many wrong steps were counted since the start or the last reset.</summary>
        public int ErrorCount => _errorCount;

        /// <summary>Whether every step is done (with Fire Once: completed once and not reset since).</summary>
        public bool IsCompleted => _completed;
        /// <summary>True once this copy has reported its shared state — its own at start, the room's for people joining later. Before that, readings are the editor values.</summary>
        public bool HasState { get { var v = false; HasStateImpl(ref v); return v; } }
        partial void HasStateImpl(ref bool value);

        /// <summary>Current step / number of steps, 0 to 1 (0 without steps).</summary>
        public float Progress
        {
            get
            {
                var count = StepCount;
                return count > 0 ? Mathf.Clamp01((float)_currentStep / count) : 0f;
            }
        }

        /// <summary>The step of the last wrong step done out of order, or -1 (none, or a Step(id) that matches no later step).</summary>
        public int LastWrongStep => _lastWrongStep;

        /// <summary>Whether step <paramref name="index"/> counts as done: before the current step, or a step without a Source set done by SetStepDone / Step.</summary>
        public bool IsStepDone(int index)
        {
            if (index < 0 || index >= StepCount) return false;
            if (index < _currentStep) return true;
            return GetSource(index) == null && index < _stepDone.Length && _stepDone[index];
        }

        /// <summary>The source of step <paramref name="index"/>, or null when it has none (done by SetStepDone / Step).</summary>
        public EventGateSource GetSource(int index)
        {
            if (steps == null || index < 0 || index >= steps.Length) return null;
            var source = steps[index]?.source;
            return source != null && source.IsSet ? source : null;
        }

        /// <summary>Step <paramref name="index"/> (without a Source) counts as done — a set call, no order check. Wire state events, e.g. On Toggle On.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void SetStepDone(int index) => SetStepDoneImpl(index, true);

        /// <summary>Step <paramref name="index"/> (without a Source) no longer counts as done. With Regression the sequence goes back to it.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void SetStepUndone(int index) => SetStepDoneImpl(index, false);

        /// <summary>The next step by its id (a keypad key): the current step without a Source with this id is done; anything else is a wrong step.</summary>
        [ActsFor(SdkReach.Everyone), StepCall("SetStepDone(i)")]
        public void Step(int id) => StepImpl(id);

        /// <summary>Back to the first step for everyone: errors 0, Fire Once's 'completed' cleared. Also done by a Reset Area.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetSequence() => ResetSequenceImpl();
        /// <summary>Back to the first step for everyone — the same as ResetSequence, named like on the other components that a Reset Area resets. Keep On Reset does not apply to a direct call.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetSequenceImpl();

        /// <summary>Jumps to step <paramref name="index"/> for everyone (operator help): no wrong step, no moments.</summary>
        [ActsFor(SdkReach.Everyone), SetCall] // a fixed result: the same step on every device, safe from a state event
        public void SkipToStep(int index) => SkipToStepImpl(index);

        partial void SetStepDoneImpl(int index, bool done);
        partial void StepImpl(int id);
        partial void ResetSequenceImpl();
        partial void SkipToStepImpl(int index);

        protected override void OnValidate()
        {
            base.OnValidate();
            if (steps == null) steps = new SequenceStep[0];
        }
    }
}
