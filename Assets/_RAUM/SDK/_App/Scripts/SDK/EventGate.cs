using _App.AppAssets.Tools.ToolFactory;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>How an Event Gate combines its inputs.</summary>
    public enum EventGateMode
    {
        /// <summary>Satisfied while every input is on.</summary>
        AllOf,

        /// <summary>Satisfied while at least one input is on.</summary>
        AnyOf,

        /// <summary>Satisfied while at least Required Count inputs are on.</summary>
        AtLeast
    }

    /// <summary>
    /// Which state of its source component an Event Gate input follows. The input is on while the state is true
    /// (with Invert: while it is not). Stored as the number — never renumber.
    /// </summary>
    public enum EventGateSourceState
    {
        /// <summary>No source: the input is set with Set Input On / Off.</summary>
        None = 0,

        /// <summary>Snap Drop Zone (Spawner_SnapDropZone): an object is snapped in. Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SnapZoneOccupied = 1,

        /// <summary>Snap Zone Group: every zone is occupied. Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SnapGroupAllOccupied = 2,

        /// <summary>Snap Zone Group: at least its Required Count zones are occupied. Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SnapGroupRequiredReached = 3,

        /// <summary>Interactive Button (Toggle or Hold): the button is on. Shared when Networked, else this device.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        ButtonOn = 4,

        /// <summary>Synced Selector: option Number is selected (-1 = nothing). Shared when Networked, else this device.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SelectorAtOption = 5,

        /// <summary>Synced Value: the value is Number or more. Shared when Networked, else this device.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        ValueAtLeast = 6,

        /// <summary>Synced Value: the value is Number or less. Shared when Networked, else this device.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        ValueAtMost = 7,

        /// <summary>Player Badge: THIS person holds it. This device only.</summary>
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        BadgeHeldByMe = 8,

        /// <summary>Player Badge: at least one person holds it. Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        BadgeHeldByAnyone = 9,

        /// <summary>Presence Zone: at least Number people are inside. Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        ZoneCountAtLeast = 10,

        /// <summary>Presence Zone: THIS person is inside. This device only.</summary>
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        ZoneLocalInside = 11,

        /// <summary>Record Store: an attempt is running. Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        AttemptRunning = 12,

        /// <summary>Grab Events: anyone holds the object. Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        GrabHeldByAnyone = 13,

        /// <summary>Grab Events: THIS person holds the object. This device only.</summary>
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        GrabHeldByMe = 14,

        /// <summary>Interactive Hinge: the part is open. Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        HingeOpen = 15,

        /// <summary>Synced Timer: the countdown has completed. Shared when Networked, else this device.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        TimerCompleted = 16,

        /// <summary>Synced Timer: the timer is running (not ready, paused or completed). Shared when Networked, else this device.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        TimerRunning = 17,

        // 18 is reserved: GateSatisfied (an Event Gate is satisfied) — planned for SDK-114 v1.1. Do not use.

        /// <summary>Step Sequence: at step Number or later (Number steps done; the step count = completed). Shared when Networked, else this device.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SequenceAtStep = 19,

        /// <summary>Step Sequence: completed. Shared when Networked, else this device.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SequenceCompleted = 20,

        /// <summary>Record Store: THIS person's attempt is running. This device only.</summary>
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        MyAttemptRunning = 21,

        /// <summary>Group Value: the average of the counted values is at least Number (only while someone counts). Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        GroupAverageAtLeast = 22,

        /// <summary>Group Value: the sum of the counted values is at least Number. Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        GroupSumAtLeast = 23,

        /// <summary>Group Value: at least Number people count. Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        GroupCountAtLeast = 24,

        /// <summary>Group Value: at least Number counted people are at Count Threshold or above. Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        GroupCountAtThresholdAtLeast = 25,

        /// <summary>Group Value: everyone counted is at Count Threshold or above (and someone counts). Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        GroupAllAtThreshold = 26,

        /// <summary>Group Value: THIS person's own value is at least Number. This device only.</summary>
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        GroupMineAtLeast = 27,

        /// <summary>Group Value: THIS person's own value is counted (e.g. they voted). This device only.</summary>
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        GroupMineCounted = 28,

        /// <summary>Hit Target: hit at least Number times (all shooters, since the last reset). Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        HitCountAtLeast = 30,

        /// <summary>Value Formula: the value is Number or more (off while the formula has an error or no value). Shared when all its sources are.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        FormulaAtLeast = 31,

        /// <summary>Value Formula: the value is Number or less (off while the formula has an error or no value). Shared when all its sources are.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        FormulaAtMost = 32,

        // 33-34 reserved (wave 2026-10-10: B 33/34)

        /// <summary>Group Ranking: the leading team is team Number (1, 2 …; 0 = no leader: a tie or nothing ranked). Persons: 1 = one person leads alone. Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RankingLeaderIs = 35,

        /// <summary>Group Ranking: something is ranked and the value at place 1 is at least Number. Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RankingTopAtLeast = 36,

        /// <summary>Snap Drop Zone: a wrong part is snapped in (Accept Wrong Parts). Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SnapZoneWrong = 37,

        /// <summary>Hold Action: the required time was reached (Done). Shared when Networked, else this device.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        HoldDone = 38,

        /// <summary>Hold Action: someone holds it and the time counts (Running). Shared when Networked, else this device.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        HoldRunning = 39,

        /// <summary>Ride Area: it stands at stop Number (0 = first) and is not moving or waiting to leave. Shared when Networked, else this device.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RideAtStop = 40,

        /// <summary>Ride Area: a ride is under way (from the request, including Departure Delay) or a clip plays. Shared when Networked, else this device.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RideMoving = 41,

        /// <summary>Synced Delay: it waits (started, the time is not up yet). Shared when Networked, else this device.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        DelayWaiting = 42,

        /// <summary>Vote: the vote is closed (the counts are final). Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        VoteClosed = 43,

        /// <summary>Vote: option Number leads alone (the most votes, no tie); never while Secret and open. Shared.</summary>
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        VoteOptionLeads = 44,

        /// <summary>Vote: THIS person has voted. This device only.</summary>
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        VoteMineCast = 45
    }

    /// <summary>
    /// Optional source of one Event Gate input: a component and which of its states the input follows. The gate reads
    /// the state at start and follows every change itself — no On X → Set Input On / On Not X → Set Input Off pair.
    /// </summary>
    [System.Serializable]
    public class EventGateSource
    {
        [Tooltip("The component the input follows: Snap Drop Zone, Snap Zone Group, Interactive Button, Synced " +
                 "Selector, Synced Value, Player Badge, Presence Zone, Record Store, Grab Events, Interactive Hinge, " +
                 "Synced Timer, Step Sequence, Group Value, Hit Target, Group Ranking, Value Formula, Hold Action, " +
                 "Ride Area or Synced Delay. Drag its object here.")]
        public Component component;

        [Tooltip("Which state of the component turns the input on. None = no source (Set Input On / Off).")]
        public EventGateSourceState state = EventGateSourceState.None;

        [Tooltip("Selector: the option index (-1 = nothing selected). Value: the limit. Presence Zone: how many people. " +
                 "Step Sequence: the step (that many steps done; the step count = completed). Group Value: the limit, " +
                 "or how many people. Hit Target: how many hits. Group Ranking: the team number (0 = no leader) or the limit. Value Formula: the limit. " +
                 "Ride Area: the stop (0 = first).")]
        public float number;

        [Tooltip("The input is on while the state is NOT true — e.g. the zone is empty, nobody holds the badge.")]
        public bool invert;

        /// <summary>Whether this input has a source (State is not None).</summary>
        public bool IsSet => state != EventGateSourceState.None;

        /// <summary>
        /// Whether the state can differ between devices: "this person …" states, and a button, selector or timer with
        /// Networked off. A gate with such an input is not the same for everyone.
        /// </summary>
        public bool IsLocal
        {
            get
            {
                if (IsLocalState(state)) return true;

                switch (state)
                {
                    case EventGateSourceState.ButtonOn: return component is InteractiveButton button && !button.networked;
                    case EventGateSourceState.SelectorAtOption: return component is SyncedSelector selector && !selector.networked;
                    case EventGateSourceState.ValueAtLeast:
                    case EventGateSourceState.ValueAtMost: return component is SyncedValue value && !value.networked;
                    case EventGateSourceState.TimerCompleted:
                    case EventGateSourceState.TimerRunning: return component is SyncedTimer timer && !timer.networked;
                    case EventGateSourceState.FormulaAtLeast:
                    case EventGateSourceState.FormulaAtMost: return component is ValueFormula formula && formula.IsLocal;
                    case EventGateSourceState.SequenceAtStep:
                    case EventGateSourceState.SequenceCompleted: return component is StepSequence sequence && !sequence.networked;
                    case EventGateSourceState.HoldDone:
                    case EventGateSourceState.HoldRunning: return component is HoldAction hold && !hold.networked;
                    case EventGateSourceState.RideAtStop:
                    case EventGateSourceState.RideMoving: return component is RideArea ride && !ride.networked;
                    case EventGateSourceState.DelayWaiting: return component is SyncedDelay delay && !delay.networked;
                    default: return false;
                }
            }
        }

        /// <summary>The "this person …" states — local whatever the component's settings.</summary>
        public static bool IsLocalState(EventGateSourceState state)
        {
            return SdkFacts.RunsOn(state)?.Reach == SdkReach.ThisDevice;
        }

        /// <summary>Whether the state uses Number (selector option, value limit, people count).</summary>
        public static bool UsesNumber(EventGateSourceState state)
        {
            return state == EventGateSourceState.SelectorAtOption || state == EventGateSourceState.ValueAtLeast ||
                   state == EventGateSourceState.ValueAtMost || state == EventGateSourceState.ZoneCountAtLeast ||
                   state == EventGateSourceState.SequenceAtStep || state == EventGateSourceState.GroupAverageAtLeast ||
                   state == EventGateSourceState.GroupSumAtLeast || state == EventGateSourceState.GroupCountAtLeast ||
                   state == EventGateSourceState.GroupCountAtThresholdAtLeast ||
                   state == EventGateSourceState.GroupMineAtLeast ||
                   state == EventGateSourceState.HitCountAtLeast ||
                   state == EventGateSourceState.FormulaAtLeast || state == EventGateSourceState.FormulaAtMost ||
                   state == EventGateSourceState.RankingLeaderIs || state == EventGateSourceState.RankingTopAtLeast ||
                   state == EventGateSourceState.RideAtStop;
        }

        /// <summary>The component type a state belongs to (null for None).</summary>
        public static System.Type ComponentTypeOf(EventGateSourceState state)
        {
            switch (state)
            {
                case EventGateSourceState.SnapZoneOccupied:
                case EventGateSourceState.SnapZoneWrong: return typeof(SnapDropZoneSpawner);
                case EventGateSourceState.SnapGroupAllOccupied:
                case EventGateSourceState.SnapGroupRequiredReached: return typeof(SnapZoneGroup);
                case EventGateSourceState.ButtonOn: return typeof(InteractiveButton);
                case EventGateSourceState.SelectorAtOption: return typeof(SyncedSelector);
                case EventGateSourceState.ValueAtLeast:
                case EventGateSourceState.ValueAtMost: return typeof(SyncedValue);
                case EventGateSourceState.BadgeHeldByMe:
                case EventGateSourceState.BadgeHeldByAnyone: return typeof(PlayerBadge);
                case EventGateSourceState.ZoneCountAtLeast:
                case EventGateSourceState.ZoneLocalInside: return typeof(PresenceZone);
                case EventGateSourceState.AttemptRunning:
                case EventGateSourceState.MyAttemptRunning: return typeof(RecordStore);
                case EventGateSourceState.GrabHeldByAnyone:
                case EventGateSourceState.GrabHeldByMe: return typeof(GrabEvents);
                case EventGateSourceState.HingeOpen: return typeof(InteractiveHinge);
                case EventGateSourceState.TimerCompleted:
                case EventGateSourceState.TimerRunning: return typeof(SyncedTimer);
                case EventGateSourceState.SequenceAtStep:
                case EventGateSourceState.SequenceCompleted: return typeof(StepSequence);
                case EventGateSourceState.GroupAverageAtLeast:
                case EventGateSourceState.GroupSumAtLeast:
                case EventGateSourceState.GroupCountAtLeast:
                case EventGateSourceState.GroupCountAtThresholdAtLeast:
                case EventGateSourceState.GroupAllAtThreshold:
                case EventGateSourceState.GroupMineAtLeast:
                case EventGateSourceState.GroupMineCounted: return typeof(GroupValue);
                case EventGateSourceState.HitCountAtLeast: return typeof(HitTarget);
                case EventGateSourceState.FormulaAtLeast:
                case EventGateSourceState.FormulaAtMost: return typeof(ValueFormula);
                case EventGateSourceState.RankingLeaderIs:
                case EventGateSourceState.RankingTopAtLeast: return typeof(GroupRanking);
                case EventGateSourceState.HoldDone:
                case EventGateSourceState.HoldRunning: return typeof(HoldAction);
                case EventGateSourceState.RideAtStop:
                case EventGateSourceState.RideMoving: return typeof(RideArea);
                case EventGateSourceState.DelayWaiting: return typeof(SyncedDelay);
                case EventGateSourceState.VoteClosed:
                case EventGateSourceState.VoteOptionLeads:
                case EventGateSourceState.VoteMineCast: return typeof(Vote);
                default: return null;
            }
        }
    }

    /// <summary>
    /// Combines several conditions into one — "all three parts placed AND the timer is done", "any of the doors open".
    /// Give an input a Source (a component and one of its states) and the gate follows it by itself; or wire state
    /// events of other components to an input without a source (On Toggle On → Set Input On(0), On Toggle Off → Set
    /// Input Off(0)). It fires On Satisfied / On Unsatisfied. It derives its result on every device from its inputs,
    /// so it is the same for everyone only when every input is shared — one input from a local state or event ("this
    /// person holds the badge", On Grabbed, On Local Entered) makes the result local on that device.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Derived, SdkPersist.Saved, Group = "Logic & Values", Order = 9,
        Description = "Combines conditions: all of, any of, or at least N — inputs follow snap zones, buttons, badges, zones … by themselves.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Logic & Values/Event Gate")]
    public partial class EventGate : SyncedBehaviour
    {
        [Tooltip("Names of the inputs, for your own overview — the number of entries is the number of inputs. " +
                 "Set Input On/Off take the index (first = 0).")]
        public string[] inputs = { "A", "B" };

        [Tooltip("Optional, one per input in the same order: a component and which of its states the input follows " +
                 "— read at start and on every change, so the input needs no wiring. An input with a source ignores " +
                 "Set Input On / Off. Empty = every input is set by Set Input On / Off.")]
        public EventGateSource[] sources = new EventGateSource[0];

        [Tooltip("All Of: every input on. Any Of: at least one. At Least: Required Count or more.")]
        public EventGateMode mode = EventGateMode.AllOf;

        [Tooltip("At Least: how many inputs must be on.")]
        [Min(1)]
        public int requiredCount = 1;

        [Tooltip("Fire On Satisfied only the first time in the session (for everyone, also not again for people " +
                 "joining later) and stay satisfied until Reset Gate. Off: follows the inputs both ways.")]
        public bool fireOnce;

        [Tooltip("Fire Once: keep 'already fired', saved with the workspace; the next session starts from it and does " +
                 "not fire again.")]
        public bool saveWithSession = true;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("Fires when the gate becomes satisfied. Without Fire Once also once at start when it already is " +
                 "(state, like On Toggle On). With Fire Once only at the moment it first happens.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnSatisfied = new UnityEvent();

        [Tooltip("Fires when the gate stops being satisfied, and once at start when it is not (not with Fire Once).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnUnsatisfied = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _satisfied;
        private bool[] _inputStates = new bool[0];
#pragma warning restore CS0649

        /// <summary>Whether the gate is satisfied (with Fire Once: has fired and was not reset).</summary>
        public bool IsSatisfied => _satisfied;

        /// <summary>Number of inputs that are on.</summary>
        public int ActiveCount
        {
            get
            {
                var count = 0;
                foreach (var on in _inputStates)
                {
                    if (on) count++;
                }
                return count;
            }
        }

        /// <summary>Whether input <paramref name="index"/> is on.</summary>
        public bool GetInput(int index) => index >= 0 && index < _inputStates.Length && _inputStates[index];

        /// <summary>The source of input <paramref name="index"/>, or null when it has none (set by Set Input On / Off).</summary>
        public EventGateSource GetSource(int index)
        {
            if (sources == null || index < 0 || index >= sources.Length) return null;
            var source = sources[index];
            return source != null && source.IsSet ? source : null;
        }

        /// <summary>Turns input <paramref name="index"/> on (first input = 0). Wire state events, e.g. On Toggle On. Ignored for an input with a source.</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void SetInputOn(int index) => SetInputImpl(index, true);

        /// <summary>Turns input <paramref name="index"/> off. Wire the matching state event, e.g. On Toggle Off. Ignored for an input with a source.</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void SetInputOff(int index) => SetInputImpl(index, false);

        /// <summary>Sets input <paramref name="index"/> (from code). Ignored for an input with a source.</summary>
        public void SetInput(int index, bool on) => SetInputImpl(index, on);

        /// <summary>Fire Once: clears "already fired" for everyone, so the gate can fire again. Also done by a Reset Area.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetGate() => ResetGateImpl();

        /// <summary>
        /// Whether the gate has reported its first result on this device. Before that, <see cref="IsSatisfied"/> and
        /// <see cref="GetInput"/> show the start values, not the gate's real state.
        /// </summary>
        public bool HasState
        {
            get
            {
                var value = false;
                HasStateImpl(ref value);
                return value;
            }
        }

        /// <summary>Back to the start state, what a Reset Area does to this component — for everyone.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();

        partial void SetInputImpl(int index, bool on);
        partial void ResetGateImpl();
        partial void HasStateImpl(ref bool value);
        partial void ResetToStartImpl();

        protected override void OnValidate()
        {
            base.OnValidate();
            if (inputs == null || inputs.Length == 0) inputs = new[] { "A" };
            requiredCount = Mathf.Clamp(requiredCount, 1, inputs.Length);
        }
    }
}
