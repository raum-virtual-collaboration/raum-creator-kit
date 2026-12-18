using _App.AppAssets.Tools.ToolFactory;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>What a person does to make a Hold Action count.</summary>
    public enum HoldActionSource
    {
        /// <summary>Holds an Interactive Button pressed (Hold or Button mode).</summary>
        Button = 0,
        /// <summary>Uses (or holds) a tool: an object with a Grabbable Spawner or Grab Events.</summary>
        Tool = 1,
        /// <summary>Stands inside a Presence Zone.</summary>
        PresenceZone = 2,
        /// <summary>Your own events call SetHolding(true) / SetHolding(false).</summary>
        Calls = 3
    }

    /// <summary>What an interruption does to the time held so far.</summary>
    public enum HoldActionInterruption
    {
        /// <summary>The time held so far is kept; the next hold continues from it.</summary>
        KeepProgress = 0,
        /// <summary>The time held so far is lost; the next hold starts from zero.</summary>
        StartOver = 1
    }

    /// <summary>State of a Hold Action (On State Changed passes it as int: Waiting 0, Running 1, Interrupted 2, Done 3).</summary>
    public enum HoldActionState
    {
        /// <summary>Nobody has held it yet (or it was reset).</summary>
        Waiting = 0,
        /// <summary>Someone holds it and the time counts.</summary>
        Running = 1,
        /// <summary>The person let go before the time was reached.</summary>
        Interrupted = 2,
        /// <summary>The required time was reached.</summary>
        Done = 3
    }

    /// <summary>
    /// "Do it for N seconds": holding a button, using a tool at a work area, or standing in a zone for the required
    /// time completes the action. Everyone sees the progress, also people joining later; On Completed fires once per
    /// run, on the device of the person who did it — the place for a Record Store mark.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Input, SdkPersist.Saved, Group = "Logic & Values", Order = 8,
        Description = "Do something for N seconds: hold a button, use a tool at a spot, stay in a zone.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Logic & Values/Hold Action")]
    public partial class HoldAction : SyncedBehaviour
    {
        [Header("Source")]
        [Tooltip("What a person does to make it count. Button: holds the Button pressed. Tool: uses the Tool (or holds " +
                 "it). Presence Zone: stands inside the zone. Calls: your events call SetHolding(true/false).")]
        public HoldActionSource source = HoldActionSource.Button;

        [Tooltip("Source Button: the Interactive Button to hold (Hold or Button mode).")]
        public InteractiveButton button;

        [Tooltip("Source Tool: the object with the Grabbable Spawner, or the root of a model with Grab Events.")]
        public GameObject tool;

        [Tooltip("Source Tool: on = counts while the tool is used (trigger, needs Enable Use on the tool). Off = counts " +
                 "while it is held.")]
        public bool toolNeedsUse = true;

        [Tooltip("Source Tool, optional: a Snap Drop Zone with Report While Snap Off on and Snap Enabled off — the time " +
                 "counts only while the tool is held inside its box. Empty = anywhere.")]
        public SnapDropZoneSpawner workZone;

        [Tooltip("Source Presence Zone: the zone to stand in (counts after the zone's Min Dwell Seconds).")]
        public PresenceZone presenceZone;

        [Header("Timing")]
        [Tooltip("Seconds the person has to hold.")]
        public float requiredSeconds = 3f;

        [Tooltip("Letting go before the time is reached. Keep Progress: the next hold continues. Start Over: the next " +
                 "hold starts from zero.")]
        public HoldActionInterruption whenInterrupted = HoldActionInterruption.KeepProgress;

        [Tooltip("After Done, the next hold starts a new run from zero (let go first). Off: stays Done until " +
                 "ResetAction() or a Reset Area.")]
        public bool repeatable;

        [Tooltip("One action for everyone: everyone sees the progress, one person holds at a time. Off = each person " +
                 "has their own.")]
        public bool networked = true;

        [Tooltip("Keep Done and the progress in the workspace's saved state; a run going on at a save comes back " +
                 "Interrupted. Off (default): every session starts Waiting.")]
        public bool saveWithSession;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("0 → 1: share of the required time held so far. Every frame while running, and once on every change.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnProgressChanged = new UnityEvent<float>();

        [Tooltip("Seconds still to hold. Same timing as On Progress Changed — e.g. → Timer Display SetSeconds.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnRemainingChanged = new UnityEvent<float>();

        [Tooltip("State as number — Waiting 0, Running 1, Interrupted 2, Done 3 — on every change and once at start " +
                 "(also for people joining later). E.g. → Synced Selector Select (one panel per state).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnStateChanged = new UnityEvent<int>();

        [Tooltip("The required time was reached — on change, and once at start if so. E.g. a check mark. An Event Gate " +
                 "or Value Formula can follow Done and Running without wiring.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnDone = new UnityEvent();

        [Tooltip("Not done (any more: reset, a new run) — on change, and once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnNotDone = new UnityEvent();

        [Header(SdkHeaders.Moments)]
        [Tooltip("Someone began holding: a new run, or continuing an interrupted one. Synced things called from here " +
                 "change once (from the device of the person holding).")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnStarted = new UnityEvent();

        [Tooltip("The person let go (or left the session) before the time was reached.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnInterrupted = new UnityEvent();

        [Header(SdkHeaders.OneDevice)]
        [Tooltip("The required time was reached — exactly once per run, only on the device of the person who held it " +
                 "to the end. The place for Record Store Mark / Complete, a badge, a sound for that person.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnCompleted = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private HoldActionState _actionState;
        private float _progress;
        private bool _isLocalRunning;
#pragma warning restore CS0649
        [System.NonSerialized] private bool _allowed = true;

        /// <summary>Waiting, Running, Interrupted or Done (the same for everyone).</summary>
        public HoldActionState State => _actionState;

        /// <summary>0..1: share of the required time held so far.</summary>
        public float Progress => _progress;

        /// <summary>True when the required time was reached.</summary>
        public bool IsDone => _actionState == HoldActionState.Done;

        /// <summary>True while someone holds it and the time counts.</summary>
        public bool IsRunning => _actionState == HoldActionState.Running;

        /// <summary>True while THIS person holds it and the time counts for them.</summary>
        public bool IsLocalRunning => _isLocalRunning;

        /// <summary>False while SetAllowed(false) is in effect on this device.</summary>
        public bool IsAllowed => _allowed;

        /// <summary>
        /// Back to Waiting with no progress, for everyone; a person still holding has to let go and start again.
        /// Also done by a Reset Area.
        /// </summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetAction() => ResetActionImpl();

        /// <summary>
        /// Source Calls: this person starts (true) or stops (false) holding. Calls from a networked button's events on
        /// the other devices are ignored — only the presser's device holds.
        /// </summary>
        [ActsFor(SdkReach.ThisPerson), SetCall]
        public void SetHolding(bool holding) => SetHoldingImpl(holding);

        /// <summary>
        /// Allows or forbids holding on this device (e.g. only while the work piece is in place — from an Event Gate's
        /// On Satisfied / On Unsatisfied). Forbidding interrupts a run of this person; allowing again continues while
        /// they still hold.
        /// </summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void SetAllowed(bool allowed) => _allowed = allowed;

        /// <summary>
        /// Whether this copy has its state: its own at start, or the room's for a person joining later. Before that,
        /// <see cref="State"/>, <see cref="IsDone"/> and <see cref="Progress"/> show the start values, not the shared state.
        /// An Event Gate or Value Formula reading the Hold Action waits for it.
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

        partial void ResetActionImpl();
        partial void SetHoldingImpl(bool holding);
        partial void HasStateImpl(ref bool value);
        partial void ResetToStartImpl();

        protected override void OnValidate()
        {
            base.OnValidate();
            requiredSeconds = Mathf.Max(0.1f, requiredSeconds);
        }
    }
}
