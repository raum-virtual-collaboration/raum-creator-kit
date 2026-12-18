using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    /// <summary>
    /// Placeholder for a RAUM music speaker. The music itself comes from the workspace's music station; this
    /// placeholder sets where the speaker is, how far it reaches and — for your content — how loud it plays
    /// (SetLevel / SetMuted / FadeTo act for the person whose device runs them; drive them from shared state).
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Output, SdkPersist.None)]
    [DisallowMultipleComponent]
    public partial class MusicSpeakerSpawner : ToolSpawnerBase
    {
        [SerializeField] private bool isDirectional = false;
        [SerializeField] private float behindDistance = 0;
        [SerializeField] private float forwardDistance = 4.8f;
#pragma warning disable CS0414 // read by the internal part, unused in the SDK-only build
        [SerializeField] private bool isVisible = true;

        [Tooltip("Optional: where the reflection probe of the spawned tool is anchored.")]
        public Transform probePivot;

        [Header("Content control")]
        [Tooltip("How far (meters) the music is heard from this speaker. 0 = RAUM default (30 m). The volume falls off " +
                 "over this distance.")]
        [SerializeField] private float range = 0f;

        [Tooltip("Loudness this speaker starts with, 0..1 (1 = as loud as the music station plays). Your content can " +
                 "change it later with SetLevel / FadeTo.")]
        [SerializeField] [Range(0f, 1f)] private float startLevel = 1f;

        [Tooltip("Start silent (your content unmutes it later with SetMuted(false)).")]
        [SerializeField] private bool startMuted = false;

        [Tooltip("Optional: the music station placeholder (Spawner_MusicStation / MusicStationDouble) this speaker plays. " +
                 "Empty = the first station in the location. Needed for different music in different rooms.")]
        [SerializeField] private ToolSpawnerBase station;
#pragma warning restore CS0414

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private float _level = 1f;
        private bool _muted;
#pragma warning restore CS0649

        /// <summary>Current loudness factor of this speaker for this person, 0..1.</summary>
        public float Level => _level;

        /// <summary>Whether this speaker is muted for this person.</summary>
        public bool IsMuted => _muted;

        /// <summary>Sets the loudness factor (0 = silent, 1 = as loud as the music station) — for this person; drive it from shared state.</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void SetLevel(float level) => SetLevelImpl(Mathf.Clamp01(level));

        /// <summary>Mutes or unmutes this speaker — for this person; drive it from shared state.</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void SetMuted(bool muted) => SetMutedImpl(muted);

        /// <summary>Fades the loudness factor to <paramref name="level"/> over <paramref name="seconds"/> — for this person.</summary>
        public void FadeTo(float level, float seconds) => FadeToImpl(Mathf.Clamp01(level), Mathf.Max(0f, seconds));

        partial void SetLevelImpl(float level);
        partial void SetMutedImpl(bool muted);
        partial void FadeToImpl(float level, float seconds);

        protected override void OnValidate()
        {
            base.OnValidate();
            range = Mathf.Max(0f, range);
            behindDistance = Mathf.Max(0f, behindDistance);
            forwardDistance = Mathf.Max(0f, forwardDistance);
        }

        private void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            GizmoHelper.DrawWireCube(new Vector3(0, 0.0f, 0.08f), new Vector3(0.20f,0.38f,0.13f), selectable: true);

            if (isDirectional)
            {
                GizmoHelper.DrawArrow(new Vector3(0, 0.0f, 0.12f), new Vector3(0, 0, 1), forwardDistance, Color.white);
                GizmoHelper.DrawArrow(new Vector3(0, 0.0f, 0.12f), new Vector3(0, 0, -1), behindDistance, Color.white);
            }
            else
            {
                GizmoHelper.DrawArrow(new Vector3(0, 0.0f, 0.12f), new Vector3(0, 0, 1), 0.2f, Color.white);
            }

            if (range > 0f)
            {
                Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.35f);
                Gizmos.DrawWireSphere(Vector3.zero, range);
            }
        }
    }
}
