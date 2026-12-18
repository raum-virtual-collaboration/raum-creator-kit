using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    public enum MoverEasing
    {
        /// <summary>Fast start, gentle stop.</summary>
        EaseOut,
        /// <summary>Constant speed.</summary>
        Linear,
        /// <summary>Gentle start and stop.</summary>
        EaseInOut
    }

    /// <summary>
    /// Moves an object between its placement in the editor ("rest") and a destination — a drawer that opens, a
    /// part that lifts out, an exploded view. Where it is (rest or destination) is kept for everyone in the session,
    /// including people who join later; the motion itself plays on every client.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Store, SdkPersist.Saved, Group = "Interact", Order = 8,
        Description = "Moves an object between two poses: drawer, sliding door, exploded view.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Interact/Synced Mover")]
    public partial class SyncedMover : SyncedBehaviour
    {
        [Tooltip("Object to move. Empty = this object.")]
        public Transform target;

        [Header("Destination")]
        [Tooltip("Optional marker object: the destination is its position and rotation (read once at start, so the " +
                 "marker may also be a child of the moving object). Empty = use the offsets below.")]
        public Transform destination;

        [Tooltip("Without a marker: destination position = rest position + this offset (in the parent's space, like " +
                 "the Position field in the Inspector).")]
        public Vector3 positionOffset;

        [Tooltip("Without a marker: destination rotation = rest rotation + these angles (degrees).")]
        public Vector3 rotationOffset;

        [Tooltip("Scale at the destination relative to rest (1,1,1 = unchanged). Applies with and without a marker.")]
        public Vector3 scaleFactor = Vector3.one;

        [Header("Motion")]
        [Tooltip("Seconds from rest to destination. 0 = jump.")]
        public float duration = 0.5f;

        [Tooltip("How the motion speeds up and slows down. Ease Out: fast start, gentle stop. Linear: constant speed. " +
                 "Ease In Out: gentle start and stop.")]
        public MoverEasing easing = MoverEasing.EaseOut;

        [Tooltip("Start the session at the destination instead of at rest.")]
        public bool startAtDestination;

        [Tooltip("Synchronize with everyone in the session. Off = each person moves it for themselves.")]
        public bool networked = true;

        [Tooltip("Keep the state, saved with the workspace; the next session starts from it. Off = every session " +
                 "starts from the editor values.")]
        public bool saveWithSession = true;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("Fires when the object arrives at the destination — also once at start and for people who join " +
                 "later if it is there.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnReachedDestination = new UnityEvent();

        [Tooltip("Fires when the object arrives back at rest — also once at start if it is there.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnReachedRest = new UnityEvent();

        [Tooltip("true when the object arrives at the destination, false when it arrives at rest — same timing as On " +
                 "Reached Destination / On Reached Rest.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<bool> OnAtDestinationChanged = new UnityEvent<bool>();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _atDestination;
#pragma warning restore CS0649

        /// <summary>True when at (or on the way to) the destination.</summary>
        public bool IsAtDestination => _atDestination;

        /// <summary>Moves to the destination for everyone.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void MoveToDestination() => SetAtDestinationImpl(true);

        /// <summary>Moves back to rest for everyone.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void MoveToRest() => SetAtDestinationImpl(false);

        /// <summary>True = destination, false = rest (for everyone). Handy for a toggle button's state.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void SetAtDestination(bool atDestination) => SetAtDestinationImpl(atDestination);

        /// <summary>Moves to the other end. Safe from any button's On Clicked; from a state event (On Toggle On/Off …) use Set At Destination(bool) instead.</summary>
        [ActsFor(SdkReach.Everyone), StepCall("MoveToDestination() / MoveToRest()")]
        public void Toggle() => ToggleImpl();
        /// <summary>Back to the start state — what a Reset Area does to this component. The start state is written for everyone (rest, or the destination with Start At Destination); Keep On Reset does not apply to a direct call.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();
        partial void ResetToStartImpl();

        partial void SetAtDestinationImpl(bool atDestination);
        partial void ToggleImpl();

        private void OnDrawGizmosSelected()
        {
            var moving = target != null ? target : transform;
            Vector3 end;
            if (destination != null) end = destination.position;
            else if (moving.parent != null) end = moving.parent.TransformPoint(moving.localPosition + positionOffset);
            else end = moving.position + positionOffset;

            Gizmos.color = new Color(1f, 0.6f, 0.1f);
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.DrawLine(moving.position, end);
            Gizmos.DrawWireSphere(end, 0.02f);
        }
    }
}
