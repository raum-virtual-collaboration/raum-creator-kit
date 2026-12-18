using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    public enum SlideAxis
    {
        X,
        Y,
        Z
    }

    /// <summary>
    /// A part that people slide along one straight line by hand: drawer, sliding tray, height-adjustable table, machine
    /// feed. Put this component on the fixed guide; its children are the moving part. Position 0 is the pose you built
    /// in the editor. Only one person can hold it at a time; everyone sees it move live, people who join later see the
    /// current position.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Input, SdkPersist.Saved, Group = "Interact", Order = 2,
        Description = "Drawer, sliding tray, height-adjustable table: slid by hand along one line.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Interact/Interactive Slide")]
    public partial class InteractiveSlide : SyncedBehaviour
    {
        [Tooltip("Local axis of this object along which the part slides (Z = forward, like a drawer; Y = up, like a table).")]
        public SlideAxis axis = SlideAxis.Z;

        [Tooltip("Lower limit relative to the pose in the editor (0), in this object's local units (metres at scale 1). " +
                 "0 or below.")]
        public float minPosition = 0f;

        [Tooltip("Upper limit relative to the pose in the editor (0), in local units. 0 or above. A drawer pulled out " +
                 "30 cm: Min 0 / Max 0.3; a table 10 cm down and up: Min -0.1 / Max 0.1.")]
        public float maxPosition = 0.3f;

        [Tooltip("Optional. A moving part that cannot be a child of this object (e.g. part of an imported model). " +
                 "It is moved under the slide at runtime, keeping its placement. Children always move too.")]
        public GameObject target;

        [Tooltip("Colliders of the moving part that start a grab (handles). Other colliders keep their collision but do " +
                 "not grab, and objects below with their own interaction (buttons, grabbables, slides) keep it. " +
                 "Empty = the whole moving part is the handle.")]
        public Collider[] grabColliders = new Collider[0];

        [Tooltip("Cannot be moved by hand (SetPosition / SetNormalized from events still work). Local to this person.")]
        public bool locked;

        [Tooltip("Keep the grab when the slide itself moves (it sits on something that is carried, e.g. a bow's string " +
                 "while the other hand holds the bow): the hand keeps pulling relative to the moved slide. Off = the grab " +
                 "ends when the slide moves (a tray on a table that someone pushes).")]
        public bool keepGrabWhenMoved;

        [Tooltip("Local units per second when it moves by SetPosition / SetNormalized / reset (seen the same by everyone). " +
                 "0 = jumps. Moving by hand is not limited.")]
        [Min(0f)]
        public float moveSpeed = 0.25f;

        [Tooltip("Keep the position, saved with the workspace; the next session starts from it. Off = every session " +
                 "starts from the editor pose.")]
        public bool saveWithSession = true;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("Current position (local units, 0 = editor pose) while it changes, and once at start (state).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnPositionChanged = new UnityEvent<float>();

        [Tooltip("Current position as 0 (Min) … 1 (Max) while it changes, and once at start (state).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnNormalizedChanged = new UnityEvent<float>();

        [Tooltip("true when the part reaches Min, false when it leaves it — also once at start (state).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<bool> OnAtMinChanged = new UnityEvent<bool>();

        [Tooltip("true when the part reaches Max, false when it leaves it — also once at start (state).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<bool> OnAtMaxChanged = new UnityEvent<bool>();

        [Header(SdkHeaders.OneDevice + " — the person holding it")]
        [Tooltip("This person took hold of the part (after it was confirmed that nobody else holds it).")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnLocalGrabbed = new UnityEvent();

        [Tooltip("This person let go of the part normally.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnLocalReleased = new UnityEvent();

        [Tooltip("This person's grab was ended by something else instead of letting go: reset, lock, an Interaction " +
                 "Scope closing (End When Not Usable), hidden, taken over, or the slide itself was moved. Fires instead of " +
                 "On Local Released.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnLocalCancelled = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private float _position;
        private bool _heldLocally;
#pragma warning restore CS0649

        /// <summary>Current position in local units (0 = pose in the editor).</summary>
        public float CurrentPosition => _position;

        /// <summary>Current position as 0 (Min) … 1 (Max).</summary>
        public float NormalizedPosition => maxPosition - minPosition > 1e-6f ? Mathf.Clamp01((_position - minPosition) / (maxPosition - minPosition)) : 0f;

        /// <summary>True while this person holds the part (after the grab was confirmed).</summary>
        public bool IsHeldLocally => _heldLocally;
        /// <summary>True once this copy has reported its shared state — its own at start, the room's for people joining later. Before that, readings are the editor values.</summary>
        public bool HasState { get { var v = false; HasStateImpl(ref v); return v; } }
        partial void HasStateImpl(ref bool value);

        /// <summary>Moves the part to this position (local units, clamped to Min…Max) for everyone. Refused while someone holds it.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void SetPosition(float position) => SetPositionImpl(position);

        /// <summary>Moves the part to 0 (Min) … 1 (Max) for everyone. Refused while someone holds it.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void SetNormalized(float normalized) => SetPositionImpl(Mathf.Lerp(minPosition, maxPosition, Mathf.Clamp01(normalized)));
        /// <summary>Back to the start state — what a Reset Area does to this component. The start state is written for everyone; Keep On Reset does not apply to a direct call. Back to the editor pose (position 0); an ongoing grab is ended.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();
        partial void ResetToStartImpl();

        /// <summary>Locks/unlocks moving by hand (local to this person). Locking ends this person's grab.</summary>
        [ActsFor(SdkReach.ThisPerson)]
        public void SetLocked(bool isLocked)
        {
            locked = isLocked;
            SetLockedImpl(isLocked);
        }

        partial void SetPositionImpl(float position);
        partial void SetLockedImpl(bool isLocked);

        protected override void OnValidate()
        {
            base.OnValidate();
            minPosition = Mathf.Min(minPosition, 0f);
            maxPosition = Mathf.Max(maxPosition, 0f);
            moveSpeed = Mathf.Max(0f, moveSpeed);
        }

        private void OnDrawGizmosSelected()
        {
            var localAxis = axis == SlideAxis.X ? Vector3.right : axis == SlideAxis.Y ? Vector3.up : Vector3.forward;
            var from = transform.TransformPoint(localAxis * minPosition);
            var to = transform.TransformPoint(localAxis * maxPosition);
            var size = Mathf.Max(0.005f, Vector3.Distance(from, to) * 0.04f);

            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(from, to);
            Gizmos.DrawWireCube(from, Vector3.one * size);
            Gizmos.DrawWireCube(to, Vector3.one * size);

            // Editor pose (0)
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(transform.position, size * 0.6f);

            if (grabColliders == null) return;
            Gizmos.color = new Color(0.2f, 0.85f, 1f);
            foreach (var handle in grabColliders)
            {
                if (handle != null) Gizmos.DrawWireCube(handle.bounds.center, handle.bounds.size);
            }
        }
    }
}
