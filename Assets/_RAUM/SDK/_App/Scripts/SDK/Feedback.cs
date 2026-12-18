using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>Built-in sounds of the Feedback component, generated on first use (no audio files).</summary>
    public enum FeedbackSound
    {
        None = 0,
        Chime = 1,
        Ding = 2,
        Coin = 3,
        Buzz = 4,
        Thud = 5,
        Click = 6,
    }

    /// <summary>
    /// A sound and a colour flash for success or fail — wire Play Success / Play Fail from any event (On Snapped, On
    /// Satisfied, On Pressed …); no clip, Audio Source or material needed. Local: each device plays its own feedback for
    /// the events that run on it — a shared event gives feedback to everyone present, a local one only to that person.
    /// Silent for a moment after start, joining, content shown and reset, so stored states do not play as a burst.
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Output, SdkPersist.None, Group = "Interact", Order = 10,
        Description = "A sound and a colour flash for success or fail, wired from any event.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Interact/Feedback")]
    public partial class Feedback : MonoBehaviour
    {
        [Header("Sound")]
        [Tooltip("Sound of Play Success. None = no sound.")]
        public FeedbackSound successSound = FeedbackSound.Chime;

        [Tooltip("Sound of Play Fail. None = no sound.")]
        public FeedbackSound failSound = FeedbackSound.Buzz;

        [Tooltip("Optional: your own clip for Play Success instead of the built-in sound.")]
        public AudioClip successClip;

        [Tooltip("Optional: your own clip for Play Fail instead of the built-in sound.")]
        public AudioClip failClip;

        [Tooltip("How loud, 0 … 1.")]
        [Range(0f, 1f)]
        public float volume = 0.6f;

        [Tooltip("Off (default): the sound comes from this object, in 3D. On: same loudness everywhere in the room — " +
                 "only for announcements.")]
        public bool heardEverywhere;

        [Header("Flash")]
        [Tooltip("A short colour pulse on the renderers; afterwards everything looks exactly as before.")]
        public bool flash = true;

        [Tooltip("The renderers that flash. Empty = every renderer below this object. On a Snap Drop Zone place: set " +
                 "the place's visible geometry here — the outline is hidden while a part is in.")]
        public Renderer[] flashRenderers = new Renderer[0];

        [Tooltip("Pulse colour of Play Success.")]
        public Color successColor = new Color(0x3C / 255f, 0xE0 / 255f, 0x7A / 255f, 1f);

        [Tooltip("Pulse colour of Play Fail.")]
        public Color failColor = new Color(1f, 0x4B / 255f, 0x4B / 255f, 1f);

        [Tooltip("How long the pulse takes, in seconds.")]
        [Range(0.1f, 2f)]
        public float flashSeconds = 0.35f;

        [Header("Hands")]
        [Tooltip("Optional: a Tool Vibration that gives one short pulse on every feedback — only the person holding " +
                 "that tool feels it.")]
        public ToolVibration vibrate;

        [Header("Timing")]
        [Tooltip("Calls of the same kind closer than this (seconds) are dropped, so an event that fires often does " +
                 "not stack sounds. The other kind always plays.")]
        [Range(0f, 2f)]
        public float minInterval = 0.15f;

        [Tooltip("Silent for this many seconds after start, joining, content shown and a reset — stored states do " +
                 "not play as a burst. 0 = never silent (people who join later hear the start events).")]
        [Range(0f, 5f)]
        public float quietSeconds = 1f;

        [Header(SdkHeaders.ThisDevice + " — when a feedback really plays")]
        [Tooltip("A success feedback played on this device (not while silent or dropped by Min Interval).")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent OnSuccessPlayed = new UnityEvent();

        [Tooltip("A fail feedback played on this device (not while silent or dropped by Min Interval).")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent OnFailPlayed = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private int _successCount;
        private int _failCount;
        private bool _isQuiet;
        private bool _isMuted;
#pragma warning restore CS0649

        /// <summary>Success feedbacks played on this device since start or the last reset.</summary>
        public int SuccessCount => _successCount;

        /// <summary>Fail feedbacks played on this device since start or the last reset.</summary>
        public int FailCount => _failCount;

        /// <summary>True while calls are ignored (right after start, joining, content shown or a reset).</summary>
        public bool IsQuiet
        {
            get
            {
                RefreshQuietImpl();
                return _isQuiet;
            }
        }

        /// <summary>True while sounds are off on this device (Set Muted).</summary>
        public bool IsMuted => _isMuted;

        /// <summary>Sound + flash (+ pulse) for a success.</summary>
        [ActsFor(SdkReach.ThisDevice)]
        public void PlaySuccess() => PlaySuccessImpl();

        /// <summary>Sound + flash (+ pulse) for a fail.</summary>
        [ActsFor(SdkReach.ThisDevice)]
        public void PlayFail() => PlayFailImpl();

        /// <summary>Success for true, fail for false — for events that pass a bool.</summary>
        [ActsFor(SdkReach.ThisDevice)]
        public void PlayResult(bool success)
        {
            if (success) PlaySuccess();
            else PlayFail();
        }

        /// <summary>Sounds off (true) or on (false) on this device; flash and pulse still run.</summary>
        [ActsFor(SdkReach.ThisDevice)]
        public void SetMuted(bool muted) => SetMutedImpl(muted);
        /// <summary>Counters back to 0, sound and flash stopped, quiet again for Quiet Seconds — what a Reset Area does to this component. A direct call acts on this device only (a Reset Area calls it on every device); Keep On Reset does not apply to a direct call.</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void ResetToStart() => ResetToStartImpl();
        partial void ResetToStartImpl();

        partial void PlaySuccessImpl();
        partial void PlayFailImpl();
        partial void SetMutedImpl(bool muted);
        partial void RefreshQuietImpl();

        private void OnValidate()
        {
            volume = Mathf.Clamp01(volume);
            flashSeconds = Mathf.Clamp(flashSeconds, 0.1f, 2f);
            minInterval = Mathf.Clamp(minInterval, 0f, 2f);
            quietSeconds = Mathf.Clamp(quietSeconds, 0f, 5f);
        }
    }
}
