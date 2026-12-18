using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>
    /// Lets the person who did an attempt at a station see how they moved: records the paths of their head and hands
    /// on their own device while the Record Store's attempt is theirs (Begin starts, Complete or Abort ends). The paths
    /// stay in memory on that device (the last few attempts) and are shown with a Motion Path Display.
    /// This version: only that person sees their paths — a trainer or onlookers see nothing, and the paths are gone
    /// after leaving or reloading. Positions are relative to this object.
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Input, SdkPersist.Never, Group = "Stations", Order = 2,
        Description = "Records the head and hand paths of the person doing an attempt.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Stations/Motion Recorder")]
    public partial class MotionRecorder : SyncedBehaviour
    {
        [Tooltip("The station's Record Store. Recording runs while its open attempt belongs to this person: Begin starts " +
                 "it, Complete or Abort ends it.")]
        public RecordStore recordStore;

        [Header("What to record")]
        [Tooltip("Record the head's path.")]
        public bool head = true;

        [Tooltip("Record the left hand's path while it is tracked (controller or hand tracking).")]
        public bool leftHand = true;

        [Tooltip("Record the right hand's path while it is tracked (controller or hand tracking).")]
        public bool rightHand = true;

        [Tooltip("Also keep where the head pointed at every head point (in the export; not drawn in this version).")]
        public bool recordHeadRotation = true;

        [Header("Detail and limits")]
        [Tooltip("Points per second while recording (5–30). Fewer points are kept after simplification.")]
        [Range(5, 30)]
        public int sampleRate = 20;

        [Tooltip("Points closer than this many millimetres to a straight line are dropped (1–50). Higher = smaller " +
                 "paths, coarser lines.")]
        [Range(1f, 50f)]
        public float simplifyMm = 5f;

        [Tooltip("Recording stops after this many seconds (10–1800); the attempt itself continues. On Limit Reached fires.")]
        [Range(10f, 1800f)]
        public float maxSeconds = 300f;

        [Tooltip("Paths this device keeps (1–10); the oldest goes first. Paths of deleted records go too.")]
        [Range(1, 10)]
        public int keepPaths = 5;

        [Header(SdkHeaders.OneDevice + " — this person's own attempt")]
        [Tooltip("This device started recording (its person's attempt opened) — e.g. switch on a 'recording' lamp.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnRecordingStarted = new UnityEvent();

        [Tooltip("Recording ended: attempt completed or aborted, limit reached, recorder switched off, left the session.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnRecordingStopped = new UnityEvent();

        [Tooltip("Max Seconds or the size limit (64 KB per path) was reached — the path is kept up to here and marked " +
                 "as cut short.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnLimitReached = new UnityEvent();

        [Tooltip("A hand is selected but no hand was tracked during the first 3 seconds (desktop, controllers off) — " +
                 "only the head is recorded.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnNoHandSource = new UnityEvent();

        [Header(SdkHeaders.ThisDevice)]
        [Tooltip("Number of paths kept on this device — on change and once at start.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent<int> OnPathCountChanged = new UnityEvent<int>();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _isRecording;
        private float _recordingSeconds;
        private int _pathCount;
        private bool _lastPathCutShort;
#pragma warning restore CS0649

        /// <summary>True while this device records.</summary>
        public bool IsRecording => _isRecording;

        /// <summary>Seconds recorded in the running attempt (0 when not recording).</summary>
        public float RecordingSeconds => _recordingSeconds;

        /// <summary>Paths kept on this device.</summary>
        public int PathCount => _pathCount;

        /// <summary>The newest kept path was cut short by Max Seconds or the size limit.</summary>
        public bool LastPathCutShort => _lastPathCutShort;

        /// <summary>Removes the paths kept on this device.</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void ClearPaths() => ClearPathsImpl();
        /// <summary>Removes the paths kept on this device — what a Reset Area does to this component (the same as ClearPaths); Keep On Reset does not apply to a direct call.</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void ResetToStart() => ResetToStartImpl();
        partial void ResetToStartImpl();

        /// <summary>The kept paths as JSON (for scripts and tests; layout in the SDK docs). Empty list without paths.</summary>
        public string ExportJson()
        {
            var json = "{\"format\":1,\"kind\":\"raum.motion\",\"traces\":[]}";
            ExportJsonImpl(ref json);
            return json;
        }

        partial void ClearPathsImpl();
        partial void ExportJsonImpl(ref string json);

        protected override void OnValidate()
        {
            base.OnValidate();
            sampleRate = Mathf.Clamp(sampleRate, 5, 30);
            simplifyMm = Mathf.Clamp(simplifyMm, 1f, 50f);
            maxSeconds = Mathf.Clamp(maxSeconds, 10f, 1800f);
            keepPaths = Mathf.Clamp(keepPaths, 1, 10);
        }
    }
}
