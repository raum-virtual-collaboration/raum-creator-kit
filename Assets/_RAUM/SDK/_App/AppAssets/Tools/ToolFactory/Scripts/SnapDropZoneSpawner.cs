using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;
using UnityEngine.Events;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.Everyone, SdkRole.Input, SdkPersist.Never)]
    [DisallowMultipleComponent]
    public partial class SnapDropZoneSpawner : ToolSpawnerBase, ISyncIdentity
    {
        [Tooltip("World-space size of the snap trigger box.")]
        public Vector3 size = new Vector3(0.3f, 0.3f, 0.3f);

        [Tooltip("Only objects whose collider carries one of these TagComponent tags can snap. Empty = everything can snap.")]
        public string[] allowedTags = new string[0];

        [Tooltip("Objects whose collider carries one of these TagComponent tags never snap (\"all except\"). Works " +
                 "together with Allowed Tags.")]
        public string[] excludedTags = new string[0];

        [Tooltip("A part without one of the Allowed Tags snaps too, but counts as wrong: On Snapped Wrong instead of " +
                 "On Snapped, for everyone, also for people who join later. It is never locked and does not count for " +
                 "a Snap Zone Group. Excluded Tags still never snap.")]
        public bool acceptWrongParts = false;

        [Tooltip("Seconds the snapped object takes to move into place. 0 = instant.")]
        public float snapDuration = 0f;

        [Tooltip("Whether objects can snap at start. Switch it with SetSnapEnabled — e.g. step 2 opens after step 1. " +
                 "While off nothing hovers or snaps; an object already snapped stays.")]
        public bool snapEnabled = true;

        [Tooltip("While snapping is off, On Object Entered / On Object Exited still report a held object that may snap " +
                 "here coming in and going out again (let go inside, it counts as inside until it is moved out) — the " +
                 "zone as a work area without snapping, e.g. a tool held at the work piece. No outline, no snap.")]
        public bool reportWhileSnapOff = false;

        [Tooltip("Once snapped, the object cannot be grabbed out until SetLocked(false), Unsnap() or a reset.")]
        public bool lockSnappedObject = false;

        [Tooltip("Off: the snapped object keeps the rotation it was let go with; only its position snaps.")]
        public bool applyRotation = true;

        [Tooltip("A placed model (Spawnable Object, e.g. a magazine) lands with its prefab's origin on the arrow, like " +
                 "a Grabbable Spawner lands with its pivot (default). Off: it lands with the centre of its renderer " +
                 "bounds, the behaviour before 2026-11-24 — only for content whose placeholder was raised by that " +
                 "centre. Older RAUM apps always use the bounds centre.")]
        public bool snapPlacedModelAtOrigin = true;

        [Tooltip("A part let go inside the box that does not snap — a wrong part (Allowed / Excluded Tags), a part let " +
                 "go while another one is snapped, the later of two parts let go at the same moment — moves just out " +
                 "of the box towards the person who let it go, instead of floating inside. Only parts without gravity; " +
                 "the device of that person moves it, everyone sees it. Off: it stays where it was let go (e.g. parts " +
                 "laid down next to a slot on a workbench).")]
        public bool pushOutRefusedParts = false;

        [Tooltip("The snapped object moves along when the zone moves — e.g. a zone on an Interactive Slide, an " +
                 "Interactive Hinge or a Ride Area. Off: the object stays where it snapped while the zone moves away.")]
        public bool carrySnappedObject = false;

        [Tooltip("Moves the trigger box away from the snap position (meters, along this object's axes): an object " +
                 "let go at the box snaps to this object's position.")]
        public Vector3 triggerOffset = Vector3.zero;

        [Tooltip("Optional: a Grabbable Spawner whose object starts snapped in this zone (and is snapped again by a reset).")]
        public GrabbableSpawner startSnapped;

        [Header("Appearance")]
        [Tooltip("Optional: your own outline shown where the object will snap (mesh + material only). Empty = RAUM's indicator.")]
        public GameObject highlightPrefab;

        [Tooltip("Tints the outline. Fully transparent (default) = the outline's own colour.")]
        public Color highlightColor = Color.clear;

        [Tooltip("Show the outline all the time while the zone is empty and snapping is on, not only while an object hovers.")]
        public bool alwaysShowHighlight = false;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("Fires when an object snaps into the zone — for everyone, also once at start and for people who join " +
                 "later if something is snapped. With Accept Wrong Parts: only for a right part.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnSnapped = new UnityEvent();

        [Tooltip("Fires when the snapped object is taken out or released by Unsnap() — for everyone, also once at start " +
                 "if the zone is empty. With Accept Wrong Parts also for a wrong part. A wrong part has to be taken out " +
                 "before a right one fits; when two people snap at once, the loser's part is pushed out — then On " +
                 "Unsnapped comes before the new On Snapped / On Snapped Wrong.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnUnsnapped = new UnityEvent();

        [Tooltip("Accept Wrong Parts: a wrong part (none of the Allowed Tags) snapped into the zone — for everyone, " +
                 "also once at start and for people who join later if a wrong part is in.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnSnappedWrong = new UnityEvent();

        [Header(SdkHeaders.OneDevice + " — the one holding the object")]
        [Tooltip("An object that may snap here was brought into the zone (it would snap if let go). While snapping is " +
                 "off only with Report While Snap Off.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnObjectEntered = new UnityEvent();

        [Tooltip("That object was taken out of the zone again without snapping — also when snapping is switched off " +
                 "while it is held inside (unless Report While Snap Off keeps reporting it).")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnObjectExited = new UnityEvent();

        [Tooltip("An object that may NOT snap here (Allowed / Excluded Tags) was brought into the zone — e.g. a wrong " +
                 "part. With Accept Wrong Parts also a wrong part that will snap as wrong (On Object Entered / Exited " +
                 "then report only right parts).")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnWrongObjectEntered = new UnityEvent();

        [Tooltip("A wrong object was let go inside the zone (it does not snap). With Accept Wrong Parts only an object " +
                 "with one of the Excluded Tags — a wrong part snaps as wrong instead.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnWrongObjectReleased = new UnityEvent();

        [SerializeField, HideInInspector] private string syncId;

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _isSnapped;
        private bool _isSnappedWrong;
        private bool _isSnapEnabled = true;
        private bool _isLocked;
#pragma warning restore CS0649

        /// <summary>
        /// Whether an object is snapped in the zone (as known to everyone in the session). With Accept Wrong Parts: the
        /// right part — a wrong part does not count.
        /// </summary>
        public bool IsSnapped => _isSnapped;

        /// <summary>Accept Wrong Parts: whether a wrong part is snapped in the zone (same for everyone).</summary>
        public bool IsSnappedWrong => _isSnappedWrong;

        /// <summary>Whether any part is snapped in the zone, right or wrong (same for everyone).</summary>
        public bool IsOccupied => _isSnapped || _isSnappedWrong;

        /// <summary>Whether objects can snap right now (same for everyone).</summary>
        public bool IsSnapEnabled => _isSnapEnabled;

        /// <summary>Whether the snapped object is locked in the zone right now (same for everyone).</summary>
        public bool IsLocked => _isLocked;

        /// <summary>Releases the snapped object for everyone (e.g. from a reset button). It stays where it is.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void Unsnap() => UnsnapImpl();

        /// <summary>Switches snapping on or off for everyone. An object already snapped stays.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void SetSnapEnabled(bool enabled) => SetSnapEnabledImpl(enabled);

        /// <summary>Locks (true) or frees (false) the snapped object for everyone — locked, nobody can grab it out. Also named SetLockedForEveryone.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void SetLocked(bool locked) => SetLockedImpl(locked);

        /// <summary>Locks or frees the snapped object for everyone — the same as SetLocked, named for what it does: a lock on an Interactive Hinge / Slide is for this person only.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void SetLockedForEveryone(bool locked) => SetLockedImpl(locked);

        /// <summary>Back to the start state for everyone — what a Reset Area does to this zone: the snapped object is released,
        /// the zone is empty, snapping and the lock are back at the editor values. App from API level 6.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();

        partial void UnsnapImpl();
        partial void SetSnapEnabledImpl(bool enabled);
        partial void SetLockedImpl(bool locked);
        partial void ResetToStartImpl();

        string ISyncIdentity.SyncId => syncId;

#if UNITY_EDITOR
        void ISyncIdentity.AssignNewSyncId() => syncId = SyncIds.New();
#endif

        protected override void OnValidate()
        {
            base.OnValidate();
            if (string.IsNullOrEmpty(syncId)) syncId = SyncIds.New();
        }

        private void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);

            // Trigger box (moved by Trigger Offset) and the snap pose (arrow at the origin)
            GizmoHelper.DrawWireCube(triggerOffset, new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)), selectable: true);
            GizmoHelper.DrawArrow(Vector3.zero, new Vector3(0, 0, 1), 0.1f, Color.green);
            if (triggerOffset != Vector3.zero) Gizmos.DrawLine(Vector3.zero, triggerOffset);
        }
    }
}
