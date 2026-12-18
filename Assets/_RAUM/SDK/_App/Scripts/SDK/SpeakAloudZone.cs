using UnityEngine;

namespace Raum.Sdk
{
    /// <summary>
    /// A speaker area (stage, podium, lectern): people standing inside it are heard across the location, not only by
    /// those nearby. The zone is made of your own trigger colliders on this object (Box, Sphere, Capsule or convex
    /// Mesh Collider with Is Trigger on) — several colliders form one zone. Works for everyone without networking:
    /// every device sees who stands inside.
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Output, SdkPersist.None, Group = "People & Zones", Order = 2,
        Description = "Stage or podium: people inside are heard across the location.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/People & Zones/Speak Aloud Zone")]
    public partial class SpeakAloudZone : MonoBehaviour
    {
        [Tooltip("How far (meters) the voices of people inside the zone carry. Voices outside keep their normal range.")]
        public float hearingDistance = 500f;

        [Tooltip("Switches the microphone on for a person who steps into the zone (e.g. a presenter entering the stage).")]
        public bool unmuteOnEnter = true;

        [Tooltip("Switches the microphone off when the person leaves the zone (and is in no other Speak Aloud Zone).")]
        public bool muteOnExit;

        private void OnValidate()
        {
            hearingDistance = Mathf.Max(0f, hearingDistance);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.8f);
            foreach (var zoneCollider in GetComponents<Collider>())
            {
                if (zoneCollider == null || !zoneCollider.isTrigger) continue;

                var bounds = zoneCollider.bounds;
                Gizmos.DrawWireCube(bounds.center, bounds.size);
            }
        }
    }
}
