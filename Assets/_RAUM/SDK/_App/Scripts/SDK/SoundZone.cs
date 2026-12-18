using System;
using System.Collections.Generic;
using UnityEngine;

namespace Raum.Sdk
{
    /// <summary>One entry of a Sound Zone: the level a Sound Group gets for a person inside.</summary>
    [Serializable]
    public class SoundGroupLevel
    {
        [Tooltip("The Sound Group this zone turns down (or back up).")]
        public SoundGroup group;

        [Tooltip("The group's level for a person inside the zone (0 = silent, 1 = unchanged).")]
        [Range(0f, 1f)]
        public float level = 0.3f;
    }

    /// <summary>
    /// An area that sets the level of Sound Groups for the person standing in it — e.g. "inside the hall": Outside
    /// 0.2. Leaving it, the groups fade back. The area is made of the colliders on this object and below it (Box,
    /// Sphere, Capsule or convex Mesh Collider, Is Trigger on); several colliders form one area (an L-shaped hall from
    /// two boxes). With Shape Tag, colliders that carry that tag (Tag Component) also belong to it. A person counts
    /// by where their head is. Where zones overlap, per group the zone with the higher Priority wins; at the same
    /// Priority the lower level. Local: each person hears it by where they stand, nothing is synchronized.
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Output, SdkPersist.None, Group = "Audio", Order = 2,
        Description = "An area that turns Sound Groups down for the person in it (inside / outside).")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Audio/Sound Zone")]
    public partial class SoundZone : MonoBehaviour
    {
        [Tooltip("The Sound Groups this zone changes, each with its level for a person inside (0 = silent, 1 = unchanged).")]
        public SoundGroupLevel[] groupLevels = new SoundGroupLevel[0];

        [Tooltip("Where zones overlap, the zone with the higher Priority sets a group's level (a room inside a hall: " +
                 "the room higher). At the same Priority the lower level wins. Not multiplied.")]
        public int priority;

        [Tooltip("Seconds the groups take to fade when a person enters or leaves the zone. 0 = switch at once.")]
        [Min(0f)]
        public float fadeSeconds = 1.5f;

        [Tooltip("Optional: colliders that carry this tag (Tag Component) also belong to the area — in the same placed " +
                 "content, else in the same scene. Empty = only the colliders on this object and below it.")]
        public string shapeTag;

        [Tooltip("Active at the start. SetZoneActive() switches it later (e.g. from a door: open = off).")]
        public bool startActive = true;

        private bool _hasRequestedState;
        private bool _requestedActive;

        /// <summary>Whether the zone is (requested to be) active for this person.</summary>
        public bool IsZoneActive => _hasRequestedState ? _requestedActive : startActive;

        /// <summary>Switches the zone on/off locally. Drive it from synchronized state (a door, a Toggle) so everyone agrees.</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void SetZoneActive(bool active)
        {
            _hasRequestedState = true;
            _requestedActive = active;
            SetZoneActiveImpl(active);
        }

        /// <summary>The level this zone sets for <paramref name="group"/>; false when the zone does not name the group.</summary>
        public bool TryGetLevel(SoundGroup group, out float level)
        {
            level = 1f;
            if (group == null || groupLevels == null) return false;
            foreach (var entry in groupLevels)
            {
                if (entry == null || entry.group != group) continue;
                level = Mathf.Clamp01(entry.level);
                return true;
            }

            return false;
        }

        /// <summary>
        /// The colliders on this object and below it, without those below a nested Sound Zone (that one's own area).
        /// Shape Tag colliders are not included (they are found at runtime, in the editor by the Sound Check).
        /// </summary>
        public void CollectOwnShape(List<Collider> into)
        {
            _collect(transform, into);
        }

        private void _collect(Transform node, List<Collider> into)
        {
            into.AddRange(node.GetComponents<Collider>());
            foreach (Transform child in node)
            {
                if (child.GetComponent<SoundZone>() != null) continue;
                _collect(child, into);
            }
        }

        /// <summary>
        /// Whether <paramref name="point"/> lies in one of the colliders (enabled, on an active object). A concave Mesh
        /// Collider counts by its bounds box (Unity finds the closest point only on convex shapes).
        /// </summary>
        public static bool AnyHolds(List<Collider> shape, Vector3 point)
        {
            foreach (var zoneCollider in shape)
            {
                if (zoneCollider == null || !zoneCollider.enabled || !zoneCollider.gameObject.activeInHierarchy) continue;
                if (zoneCollider is MeshCollider mesh && !mesh.convex)
                {
                    if (mesh.bounds.Contains(point)) return true;
                    continue;
                }

                // Inside (or on the surface): the closest point is the point itself
                if ((zoneCollider.ClosestPoint(point) - point).sqrMagnitude < 1e-6f) return true;
            }

            return false;
        }

        /// <summary>
        /// Which of <paramref name="zonesHoldingThePerson"/> sets <paramref name="group"/>'s level: the highest Priority,
        /// at the same Priority the lower level; null (level 1) when none names the group.
        /// </summary>
        public static SoundZone Winner(SoundGroup group, IEnumerable<SoundZone> zonesHoldingThePerson, out float level)
        {
            SoundZone best = null;
            level = 1f;
            foreach (var zone in zonesHoldingThePerson)
            {
                if (zone == null || !zone.TryGetLevel(group, out var zoneLevel)) continue;
                if (best != null && (zone.priority < best.priority || (zone.priority == best.priority && zoneLevel >= level))) continue;
                best = zone;
                level = zoneLevel;
            }

            return best;
        }

        partial void SetZoneActiveImpl(bool active);

        private void OnValidate()
        {
            fadeSeconds = Mathf.Max(0f, fadeSeconds);
        }

        private static readonly List<Collider> GizmoShape = new List<Collider>();

        private void OnDrawGizmos()
        {
            GizmoShape.Clear();
            CollectOwnShape(GizmoShape);
            Gizmos.color = startActive ? new Color(0.95f, 0.6f, 0.2f, 0.8f) : new Color(0.5f, 0.5f, 0.5f, 0.6f);
            foreach (var zoneCollider in GizmoShape)
            {
                if (zoneCollider == null) continue;
                var bounds = zoneCollider.bounds;
                Gizmos.DrawWireCube(bounds.center, bounds.size);
            }
        }
    }
}
