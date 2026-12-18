using _App.AppAssets.Tools.ToolFactory;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>
    /// Counts how many of its snap zones are occupied — "all ten parts placed" without counting events yourself.
    /// Works from the zones' shared state, so it is right for everyone, also for people who join later.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Derived, SdkPersist.Follows, Group = "Logic & Values", Order = 11,
        Description = "Counts occupied snap zones (\"all ten parts placed\").")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Logic & Values/Snap Zone Group")]
    public partial class SnapZoneGroup : MonoBehaviour
    {
        [Tooltip("The snap zones (Spawner_SnapDropZone) of this group. Empty = every snap zone below this object, " +
                 "also inactive ones.")]
        public SnapDropZoneSpawner[] zones = new SnapDropZoneSpawner[0];

        [Tooltip("How many occupied zones count as done for On Required Reached / On Required Lost. 0 = all zones. On " +
                 "All Occupied always means every zone.")]
        [Min(0)]
        public int requiredCount = 0;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("Number of occupied zones — on every change, and once at start (also for people who join later).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnCountChanged = new UnityEvent<int>();

        [Tooltip("Every zone of the group is occupied — on change, and once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnAllOccupied = new UnityEvent();

        [Tooltip("Not every zone is occupied (any more) — on change, and once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnNotAllOccupied = new UnityEvent();

        [Tooltip("At least Required Count zones are occupied (0 = all) — on change, and once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnRequiredReached = new UnityEvent();

        [Tooltip("Fewer than Required Count zones are occupied (again) — on change, and once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnRequiredLost = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private int _occupiedCount;
        private bool _allOccupied;
        private bool _requiredReached;
#pragma warning restore CS0649

        /// <summary>Number of occupied zones.</summary>
        public int OccupiedCount => _occupiedCount;

        /// <summary>True while every zone of the group is occupied.</summary>
        public bool AllOccupied => _allOccupied;

        /// <summary>True while at least Required Count zones are occupied (0 = all).</summary>
        public bool RequiredReached => _requiredReached;
        /// <summary>True once this copy has reported its shared state — its own at start, the room's for people joining later. Before that, readings are the editor values.</summary>
        public bool HasState { get { var v = false; HasStateImpl(ref v); return v; } }
        partial void HasStateImpl(ref bool value);
    }
}
