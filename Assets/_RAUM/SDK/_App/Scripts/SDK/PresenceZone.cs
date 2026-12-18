using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>
    /// An area that knows how many people are inside — the same number for everyone, also for people joining later.
    /// The area is made of your own colliders on this object (Box, Sphere, Capsule or convex Mesh Collider; Is Trigger
    /// on so nobody bumps into it). A person counts by where their head is, after staying Min Dwell Seconds.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Input, SdkPersist.Never, Group = "People & Zones", Order = 0,
        Description = "How many people are in an area (\"3 people at the station\").")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/People & Zones/Presence Zone")]
    public partial class PresenceZone : SyncedBehaviour
    {
        [Tooltip("Seconds a person must stay inside before they count — people just walking through do not.")]
        public float minDwellSeconds = 1f;

        [Tooltip("On Count Reached fires when at least this many people are inside, On Count Dropped when fewer.")]
        [Min(1)]
        public int requiredCount = 1;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("The number of people inside — on every change, and once at start / when the zone is shown.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnCountChanged = new UnityEvent<int>();

        [Tooltip("At least Required Count people are inside. Also once at start / when shown, if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnCountReached = new UnityEvent();

        [Tooltip("Fewer than Required Count people are inside. Also once at start / when shown, if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnCountDropped = new UnityEvent();

        [Header(SdkHeaders.Moments)]
        [Tooltip("The first person entered an empty zone.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnFirstEntered = new UnityEvent();

        [Tooltip("The last person left.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnAllLeft = new UnityEvent();

        [Header(SdkHeaders.ThisPerson)]
        [Tooltip("This person entered (after Min Dwell Seconds). Local — call synced things to reach everyone.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent OnLocalEntered = new UnityEvent();

        [Tooltip("This person left (or the zone was hidden while they were inside).")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent OnLocalExited = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private int _count;
        private bool _isLocalInside;
#pragma warning restore CS0649

        /// <summary>Number of people inside (same for everyone).</summary>
        public int Count => _count;

        /// <summary>Whether anyone is inside.</summary>
        public bool IsAnyoneInside => _count > 0;

        /// <summary>Whether THIS person is inside (counted).</summary>
        public bool IsLocalInside => _isLocalInside;
        /// <summary>True once this copy has reported its shared state — its own at start, the room's for people joining later. Before that, readings are the editor values.</summary>
        public bool HasState { get { var v = false; HasStateImpl(ref v); return v; } }
        partial void HasStateImpl(ref bool value);

        protected override void OnValidate()
        {
            base.OnValidate();
            minDwellSeconds = Mathf.Max(0f, minDwellSeconds);
            requiredCount = Mathf.Max(1, requiredCount);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 0.9f, 0.5f, 0.8f);
            foreach (var zoneCollider in GetComponents<Collider>())
            {
                if (zoneCollider == null) continue;

                var bounds = zoneCollider.bounds;
                Gizmos.DrawWireCube(bounds.center, bounds.size);
            }
        }
    }
}
