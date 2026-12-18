using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>How a SyncedTimer counts.</summary>
    public enum SyncedTimerMode
    {
        /// <summary>Counts from 0 to Duration, then stops and fires On Completed.</summary>
        Countdown,
        /// <summary>Counts up without end.</summary>
        Stopwatch,
        /// <summary>Repeats Duration forever — for cycles (progress 0→1, again and again).</summary>
        Loop
    }

    /// <summary>State of a SyncedTimer (On State Changed passes it as int: Ready 0, Running 1, Paused 2, Completed 3).</summary>
    public enum SyncedTimerState
    {
        /// <summary>Not started yet, or reset.</summary>
        Ready = 0,
        Running = 1,
        Paused = 2,
        /// <summary>Countdown reached its end.</summary>
        Completed = 3
    }

    /// <summary>
    /// A timer that runs the same for everyone in the session, also for people who join later: a countdown for a
    /// station, a stopwatch, or an endless cycle that drives an animation. Start/Pause/Resume from buttons; the
    /// progress events drive Animator values, fill bars and the like.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Input, SdkPersist.Saved, Group = "Logic & Values", Order = 6,
        Description = "Countdown, stopwatch or endless cycle, the same for everyone.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Logic & Values/Synced Timer")]
    public partial class SyncedTimer : SyncedBehaviour
    {
        [Tooltip("Countdown: 0 → Duration, then On Completed. Stopwatch: counts up. Loop: repeats Duration forever.")]
        public SyncedTimerMode mode = SyncedTimerMode.Countdown;

        [Tooltip("Seconds. Countdown: length. Loop: length of one cycle. Stopwatch: only scales On Progress Changed.")]
        public float duration = 60f;

        [Tooltip("Starts by itself at session start (and after a Reset Area reset).")]
        public bool autoStart;

        [Tooltip("Countdown: when the time is up, the next run starts by itself where the last one ended — a round clock " +
                 "(\"every 60 s\"). On Completed and On Started fire once per run; people joining later see the current " +
                 "run. Off: the countdown stops at Completed.")]
        public bool autoReset;

        [Tooltip("Same timer for everyone in the session. Off = each person has their own.")]
        public bool networked = true;

        [Tooltip("Keep the timer, saved with the workspace; the next session starts from it: a running timer continues " +
                 "where it was when the session was saved (time without a session does not count). Off = every session " +
                 "starts from the editor values.")]
        public bool saveWithSession = true;

        [Header(SdkHeaders.Moments)]
        [Tooltip("Fires when a new run starts (StartTimer from Ready, Restart). Not for people joining later, not for " +
                 "Auto Start. Note: StartTimer does nothing while paused — call Resume to continue.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnStarted = new UnityEvent();

        [Tooltip("Countdown: fires once when the time is up — on every device present, not again for people joining later.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnCompleted = new UnityEvent();

        [Header(SdkHeaders.SharedState)]
        [Tooltip("Seconds counted so far. Every frame while running, and once on every change (also for people joining later).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnElapsedChanged = new UnityEvent<float>();

        [Tooltip("Countdown: seconds left (Stopwatch/Loop: 0). Same timing as On Elapsed Changed.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnRemainingChanged = new UnityEvent<float>();

        [Tooltip("0 → 1. Countdown: share of the time. Loop: position in the cycle. Stopwatch: elapsed / Duration (max 1).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnProgressChanged = new UnityEvent<float>();

        [Tooltip("State as number — Ready 0, Running 1, Paused 2, Completed 3 — on every change and once at start (also " +
                 "for people joining later). E.g. → Synced Selector Select (one panel per state) or Animator Set Int.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnStateChanged = new UnityEvent<int>();

        [Tooltip("Countdown: the time is up (State Completed) — on change, once at start if so, and for people joining " +
                 "later. Stopwatch and Loop never complete: this never fires. E.g. a check mark.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnDone = new UnityEvent();

        [Tooltip("Countdown: not completed — a run starts, or after a reset — on change, and once at start if so. " +
                 "Stopwatch and Loop: once at start.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnNotDone = new UnityEvent();

        [Tooltip("true while the timer is paused, false otherwise — on every change and once at start (also for people " +
                 "joining later). E.g. for the look of a Pause/Resume button.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<bool> OnPausedChanged = new UnityEvent<bool>();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _isRunning;
        private float _elapsedSeconds;
        private SyncedTimerState _timerState;
#pragma warning restore CS0649

        /// <summary>True while the timer is counting.</summary>
        public bool IsRunning => _isRunning;

        /// <summary>Ready, Running, Paused or Completed.</summary>
        public SyncedTimerState State => _timerState;

        /// <summary>Seconds counted so far (Countdown: at most Duration).</summary>
        public float ElapsedSeconds => _elapsedSeconds;

        /// <summary>Countdown: seconds left; otherwise 0.</summary>
        public float RemainingSeconds => mode == SyncedTimerMode.Countdown ? Mathf.Max(0f, duration - _elapsedSeconds) : 0f;
        /// <summary>True once this copy has reported its shared state — its own at start, the room's for people joining later. Before that, readings are the editor values.</summary>
        public bool HasState { get { var v = false; HasStateImpl(ref v); return v; } }
        partial void HasStateImpl(ref bool value);

        /// <summary>
        /// Starts from 0 for everyone — only in state Ready (not started yet, or reset). While it runs, is PAUSED or
        /// completed, nothing happens: use Resume() to continue a paused timer, Restart() to start over. That makes it
        /// fine to call from every grab or from a networked button.
        /// </summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void StartTimer() => StartTimerImpl();

        /// <summary>Stops counting for everyone and keeps the time.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void Pause() => PauseImpl();

        /// <summary>Continues a paused timer for everyone.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void Resume() => ResumeImpl();

        /// <summary>
        /// One button for pause and resume, for everyone: pauses a running timer, continues a paused one, and starts a
        /// timer that is Ready; a completed countdown stays completed. A step call: fine from a button's On Clicked,
        /// never from state events.
        /// </summary>
        [ActsFor(SdkReach.Everyone), StepCall("Pause() / Resume()")]
        public void TogglePause() => TogglePauseImpl();

        /// <summary>Back to 0, not running, for everyone (StartTimer works again).</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetTimer() => ResetTimerImpl();

        /// <summary>Starts again from 0 for everyone, whatever the timer is doing.</summary>
        [ActsFor(SdkReach.Everyone), StepCall("StartTimer() (only when idle) / ResetTimer()")]
        public void Restart() => RestartImpl();

        /// <summary>
        /// Countdown: adds seconds to the time left, for everyone — bonus seconds; negative takes time away. Stopwatch and
        /// Loop: adds seconds to the time counted. Only while the timer runs or is paused; a Ready or completed timer
        /// ignores it. Every call moves the end, so it is a step call: from On Clicked or an On Local … event, never from
        /// a state event.
        /// </summary>
        [ActsFor(SdkReach.Everyone), StepCall("Restart() / ResetTimer()")]
        public void AddTime(float seconds) => AddTimeImpl(seconds);
        /// <summary>Back to the start state — what a Reset Area does to this component. The start state is written for everyone; Keep On Reset does not apply to a direct call. Back to Idle, or running again with Auto Start.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();
        partial void ResetToStartImpl();

        partial void StartTimerImpl();
        partial void PauseImpl();
        partial void ResumeImpl();
        partial void TogglePauseImpl();
        partial void ResetTimerImpl();
        partial void RestartImpl();
        partial void AddTimeImpl(float seconds);

        protected override void OnValidate()
        {
            base.OnValidate();
            duration = Mathf.Max(0.01f, duration);
        }
    }
}
