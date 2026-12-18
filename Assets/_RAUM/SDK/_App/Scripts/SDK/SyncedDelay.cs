using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>
    /// Wait N seconds, then call — once, at the same moment for everyone: doors close 5 s after the request, a hint 10 s
    /// after the station reset, the next question after a pause. One shared start time on the session's clock; people
    /// joining during the wait fire with the others, people joining after it fire nothing.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Input, SdkPersist.Never, Group = "Logic & Values", Order = 8,
        Description = "Wait N seconds, then call — once, at the same moment for everyone.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Logic & Values/Synced Delay")]
    public partial class SyncedDelay : SyncedBehaviour
    {
        [Tooltip("Seconds from Start Delay to On Elapsed.")]
        [Min(0.01f)]
        public float seconds = 3f;

        [Tooltip("Starts by itself at session start and after a Reset Area reset.")]
        public bool autoStart;

        [Tooltip("One delay for everyone, the same moment on every device. Off = each person has their own.")]
        public bool networked = true;

        [Header(SdkHeaders.Moments)]
        [Tooltip("A run started — Start Delay, Restart Delay, or Auto Start after a Reset Area reset. Seen live, not for " +
                 "people joining later and not for Auto Start at session start.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnStarted = new UnityEvent();

        [Tooltip("The time is up — once per run, on every device present at that moment (also someone who joined during " +
                 "the wait). Not for people joining after it; a delay that ended while hidden fires it when shown again.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnElapsed = new UnityEvent();

        [Header(SdkHeaders.SharedState)]
        [Tooltip("true while it waits, false otherwise — on every change and once at start (also for people joining " +
                 "later). E.g. a 'doors closing' lamp.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<bool> OnWaitingChanged = new UnityEvent<bool>();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _isWaiting;
        private float _remaining;
#pragma warning restore CS0649

        /// <summary>True while the delay waits (started, time not up yet).</summary>
        public bool IsWaiting => _isWaiting;

        /// <summary>Seconds left while it waits; otherwise 0.</summary>
        public float RemainingSeconds => _remaining;

        /// <summary>True once this copy has reported its shared state — its own at start, the room's for people joining later. Before that, readings are the editor values.</summary>
        public bool HasState { get { var v = false; HasStateImpl(ref v); return v; } }
        partial void HasStateImpl(ref bool value);

        /// <summary>
        /// Starts the wait for everyone — only when idle (never started, cancelled, or reset). While it waits or after it
        /// elapsed nothing happens (one-shot: Cancel Delay or a reset makes it ready again). Fine to call from any event,
        /// also a state event.
        /// </summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void StartDelay() => StartDelayImpl();

        /// <summary>A new wait from now, whatever it is doing — the end moves. A step call: from On Clicked only, never from a state event.</summary>
        [ActsFor(SdkReach.Everyone), StepCall("StartDelay() (only when idle) / CancelDelay()")]
        public void RestartDelay() => RestartDelayImpl();

        /// <summary>Stops the wait for everyone; On Elapsed does not fire. Start Delay works again.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void CancelDelay() => CancelDelayImpl();

        /// <summary>Back to the start state — what a Reset Area does to this component: idle, or waiting again with Auto Start.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();

        partial void StartDelayImpl();
        partial void RestartDelayImpl();
        partial void CancelDelayImpl();
        partial void ResetToStartImpl();

        protected override void OnValidate()
        {
            base.OnValidate();
            seconds = Mathf.Max(0.01f, seconds);
        }
    }
}
