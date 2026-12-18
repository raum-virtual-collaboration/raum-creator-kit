using _App.AppAssets.Tools.ToolFactory;
using UnityEngine;

namespace Raum.Sdk
{
    /// <summary>
    /// Controls several music speaker placeholders at once — "the hall", "the lobby", "the doorway" — with one call:
    /// SetLevel, SetMuted, FadeTo. Everything acts for the person whose device runs it; drive it from shared state
    /// (a Synced Selector for the mood, an Interactive Hinge's On Opened / On Closed, an Event Gate for "any door open").
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Output, SdkPersist.None, Group = "Audio", Order = 0,
        Description = "Level, mute and fades for a set of music speaker placeholders.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Audio/Music Speaker Group")]
    public class MusicSpeakerGroup : MonoBehaviour
    {
        [Tooltip("The speaker placeholders of this group. Empty = every Spawner_MusicSpeaker below this object, also inactive ones.")]
        public MusicSpeakerSpawner[] speakers = new MusicSpeakerSpawner[0];

        [Tooltip("Seconds Fade In and Fade Out take. 0 = switch at once.")]
        [Min(0f)]
        public float fadeSeconds = 1f;

        /// <summary>Loudness factor for every speaker of the group (0 = silent, 1 = as loud as the music station).</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void SetLevel(float level)
        {
            foreach (var speaker in _members())
                if (speaker != null) speaker.SetLevel(level);
        }

        /// <summary>Mutes or unmutes every speaker of the group.</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void SetMuted(bool muted)
        {
            foreach (var speaker in _members())
                if (speaker != null) speaker.SetMuted(muted);
        }

        /// <summary>Fades every speaker of the group to <paramref name="level"/> over <paramref name="seconds"/>.</summary>
        public void FadeTo(float level, float seconds)
        {
            foreach (var speaker in _members())
                if (speaker != null) speaker.FadeTo(level, seconds);
        }

        /// <summary>Fade to full loudness over Fade Seconds (for UnityEvents without parameters).</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void FadeIn() => FadeTo(1f, Mathf.Max(0f, fadeSeconds));

        /// <summary>Fade to silence over Fade Seconds (for UnityEvents without parameters).</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void FadeOut() => FadeTo(0f, Mathf.Max(0f, fadeSeconds));

        private MusicSpeakerSpawner[] _members()
        {
            return speakers != null && speakers.Length > 0 ? speakers : GetComponentsInChildren<MusicSpeakerSpawner>(true);
        }
    }
}
