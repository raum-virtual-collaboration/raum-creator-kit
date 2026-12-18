using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Output, SdkPersist.None)]
    [DisallowMultipleComponent]
    public partial class TeleportDestinationSpawner : ToolSpawnerBase
    {
        [Tooltip("Where people land (exact height, no floor snapping) and which way they face (its blue Z arrow). The " +
                 "prefab's child sits at the placeholder: placeholder on the floor = people arrive standing on it. " +
                 "In-scene teleporter: move it to the arrival point. Empty = this object.")]
        public Transform teleportDestination;

        [Tooltip("The area people point at: a sphere at this transform's position, as wide as its largest scale. Empty = " +
                 "this object (1 m wide at scale 1).")]
        public Transform teleportCollider;

        [Tooltip("Where the round marker shows. Empty = this object.")]
        public Transform teleportVisual;

        [Tooltip("A seat: standing people land 0.4 m below Teleport Destination (seated eye height), people who use " +
                 "RAUM in seated mode land on it (they already sit for real), and the marker hovers over the seat - like " +
                 "RAUM's chairs. Off = a stand point, everyone lands at Teleport Destination.")]
        public bool adjustToSeated;

        /// <summary>
        /// Moves the person whose device runs it to this destination, exactly as pointing at it would (seat drop,
        /// seated mode, a moving Ride Area). Acts for that person only: from On Clicked, or an "On Local …" event
        /// (Hit Target On Local Hit, Group Value On Mine Reached Min) — never from a shared state event.
        /// </summary>
        [ActsFor(SdkReach.ThisPerson), SetCall]
        public void TeleportMe() => TeleportMeImpl();

        partial void TeleportMeImpl();

        private void OnDrawGizmos()
        {
            // Collider
            var colliderPosition = teleportCollider != null ? teleportCollider.position : transform.position;
            var colliderRadius = teleportCollider != null ? Mathf.Max(teleportCollider.transform.lossyScale.x, teleportCollider.transform.lossyScale.y, teleportCollider.transform.lossyScale.z) * 0.5f : 0.5f;
                
            Gizmos.DrawWireSphere(colliderPosition, colliderRadius);
            

            // Destination
            var arrowLength = 0.3f;
            var destinationRadius = 0.2f;
                
            var destinationPosition = teleportDestination != null ? teleportDestination.position : transform.position;
            var destinationRotation = teleportDestination != null ? teleportDestination.rotation : transform.rotation;
            // A seat lands standing people 0.4 m lower (see the internal part): draw where they actually arrive
            if (adjustToSeated) destinationPosition += Vector3.down * 0.4f;
                
            Gizmos.DrawLine(destinationPosition, transform.position);

            Gizmos.matrix = Matrix4x4.TRS(destinationPosition, destinationRotation, Vector3.one);

            GizmoHelper.DrawCircle(Vector3.zero, destinationRadius);
            GizmoHelper.DrawArrow(Vector3.zero, Vector3.forward, arrowLength);

            
            // Visual
            var visualRadius = 0.2f;

            Gizmos.matrix = Matrix4x4.TRS(teleportVisual != null ? teleportVisual.position : transform.position, Quaternion.identity, Vector3.one);
            
            GizmoHelper.DrawCircle(Vector3.zero, visualRadius);
            GizmoHelper.DrawSquare(Vector3.zero, visualRadius / 2f);

        }
    }
}