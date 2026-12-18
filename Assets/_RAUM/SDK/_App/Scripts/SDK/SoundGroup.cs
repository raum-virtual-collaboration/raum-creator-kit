using UnityEngine;

namespace Raum.Sdk
{
    /// <summary>
    /// The kind of sound a Sound Group plays. The workspace can turn each kind down for everyone (README Sound Zones).
    /// </summary>
    public enum SoundCategory
    {
        /// <summary>The background of a place: wind, birds, traffic, the hum of a hall.</summary>
        Ambience = 0,
        /// <summary>Music from the content's own Audio Sources (the RAUM Music Box is the Music Speaker Group's).</summary>
        Music = 1,
        /// <summary>Sounds of things: a machine, a fountain, a bell.</summary>
        Effects = 2
    }

    /// <summary>
    /// A set of Audio Sources whose loudness changes together — "outside", "the fountain", "the hall music". Each
    /// source keeps the volume set in its Inspector as its full loudness; the group scales it:
    /// volume × group level × the level a Sound Zone sets × the workspace's factor for the category.
    /// Everything is local: each person hears the group by where they stand (Sound Zones) and by the calls their own
    /// device runs — drive SetLevel / FadeTo from shared state (a door, a Toggle) so everyone agrees.
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Output, SdkPersist.None, Group = "Audio", Order = 1,
        Description = "Audio Sources whose loudness changes together: level, mute, fades.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Audio/Sound Group")]
    public partial class SoundGroup : MonoBehaviour
    {
        [Tooltip("The Audio Sources of this group. Empty = every Audio Source below this object, also inactive ones. " +
                 "The volume in a source's Inspector is its full loudness; the group only scales it down.")]
        public AudioSource[] sources = new AudioSource[0];

        [Tooltip("What kind of sound the group plays. The workspace can turn each kind down for everyone.")]
        public SoundCategory category = SoundCategory.Ambience;

        [Tooltip("The group's level at the start (0 = silent, 1 = the sources' own volume). SetLevel and FadeTo change it.")]
        [Range(0f, 1f)]
        public float startLevel = 1f;

        [Tooltip("Seconds Fade In and Fade Out take. 0 = switch at once.")]
        [Min(0f)]
        public float fadeSeconds = 1f;

        [Tooltip("Pause the sources while the group is silent (level 0, muted, or a Sound Zone at 0) and go on where " +
                 "they stopped — saves work on the headset. Off: they play on silently and stay in time.")]
        public bool pauseWhenSilent = true;

        private bool _hasLevel;
        private float _level;
        private bool _muted;

        /// <summary>The group's level (the target of a running fade): 0 = silent, 1 = the sources' own volume.</summary>
        public float Level => _hasLevel ? _level : startLevel;

        /// <summary>Whether the group is muted (SetMuted); the level is kept.</summary>
        public bool IsMuted => _muted;

        /// <summary>Sets the group's level at once (0 … 1).</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void SetLevel(float level) => _setLevel(level, 0f);

        /// <summary>Fades the group's level to <paramref name="level"/> over <paramref name="seconds"/>.</summary>
        public void FadeTo(float level, float seconds) => _setLevel(level, Mathf.Max(0f, seconds));

        /// <summary>Fade to level 1 over Fade Seconds (for UnityEvents without parameters).</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void FadeIn() => FadeTo(1f, fadeSeconds);

        /// <summary>Fade to silence over Fade Seconds (for UnityEvents without parameters).</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void FadeOut() => FadeTo(0f, fadeSeconds);

        /// <summary>Mutes or unmutes the group at once; the level is kept.</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void SetMuted(bool muted)
        {
            _muted = muted;
            LevelChangedImpl(0f);
        }

        /// <summary>
        /// Looks for the group's sources again (Sources empty: every Audio Source below this object) — call it after
        /// adding a source at runtime. A new source's volume at that moment is its full loudness.
        /// </summary>
        [ActsFor(SdkReach.ThisDevice)]
        public void RefreshSources() => RefreshSourcesImpl();

        /// <summary>The group's Audio Sources: Sources, or every Audio Source below this object when it is empty.</summary>
        public AudioSource[] Members()
        {
            return sources != null && sources.Length > 0 ? sources : GetComponentsInChildren<AudioSource>(true);
        }

        private void _setLevel(float level, float seconds)
        {
            _hasLevel = true;
            _level = Mathf.Clamp01(level);
            LevelChangedImpl(seconds);
        }

        partial void LevelChangedImpl(float seconds);
        partial void RefreshSourcesImpl();

        private void OnValidate()
        {
            startLevel = Mathf.Clamp01(startLevel);
            fadeSeconds = Mathf.Max(0f, fadeSeconds);
        }
    }
}
