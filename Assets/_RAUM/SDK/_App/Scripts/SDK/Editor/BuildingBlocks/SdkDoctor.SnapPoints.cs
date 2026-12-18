using System.Collections.Generic;
using System.Linq;
using _App.AppAssets.Tools.ToolFactory;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        /// <summary>
        /// A snapped part must keep touching its zone's own trigger box: VRTK unsnaps an object at once when none of its
        /// colliders overlaps the box any more (SDK-98, Night Castle marble funnel: the box was lowered to hand height
        /// with Trigger Offset, the snap point stayed up in the funnel — the marble was pulled out of the box on release
        /// and never stayed in). Checked for the parts the scene knows: the Start Snapped spawner and every Grabbable
        /// Spawner whose colliders carry one of the zone's Allowed Tags, put at the snap pose (their pivot on the zone,
        /// turned like the zone). Zones without Apply Rotation are skipped (the landing rotation is not known).
        /// </summary>
        private static void CheckSnapPointsInBoxes(List<SdkFinding> findings)
        {
            var spawners = FindAll<GrabbableSpawner>();
            if (spawners.Count == 0) return;
            var tagsBySpawner = spawners.ToDictionary(s => s, SpawnerTags);

            foreach (var zone in FindAll<SnapDropZoneSpawner>())
            {
                if (!zone.applyRotation) continue;
                var allowed = (zone.allowedTags ?? new string[0]).Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()).ToList();
                var half = new Vector3(Mathf.Abs(zone.size.x), Mathf.Abs(zone.size.y), Mathf.Abs(zone.size.z)) * 0.5f;
                var boxMin = zone.triggerOffset - half;
                var boxMax = zone.triggerOffset + half;

                foreach (var spawner in spawners)
                {
                    var candidate = spawner == zone.startSnapped || allowed.Any(t => tagsBySpawner[spawner].Contains(t));
                    if (!candidate || !TryLocalColliderBounds(spawner, out var min, out var max)) continue;

                    // pivot on the zone, turned like the zone: the part's collider bounds in its own frame are its bounds in the zone's frame
                    var touches = min.x <= boxMax.x && max.x >= boxMin.x && min.y <= boxMax.y && max.y >= boxMin.y && min.z <= boxMax.z && max.z >= boxMin.z;
                    if (touches) continue;

                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "snap-point-outside-box",
                        Message = $"Snapped into {zone.name}, {spawner.name} would not touch the zone's trigger box: it is pulled out of the box and unsnapped at once. Keep the snap point inside the box (move the zone, not only Trigger Offset).",
                        Target = zone
                    });
                }
            }
        }

        private static HashSet<string> SpawnerTags(GrabbableSpawner spawner)
        {
            var tags = new HashSet<string>();
            foreach (var tagComponent in spawner.GetComponentsInChildren<_BLX.Lib.Util.TagComponent>(true))
            {
                var list = new SerializedObject(tagComponent).FindProperty("tags");
                if (list == null) continue;
                for (var i = 0; i < list.arraySize; i++) tags.Add(list.GetArrayElementAtIndex(i).stringValue.Trim());
            }

            return tags;
        }

        /// <summary>The colliders below a spawner as bounds in the spawner's frame (no scale), also for inactive objects.</summary>
        private static bool TryLocalColliderBounds(GrabbableSpawner spawner, out Vector3 min, out Vector3 max)
        {
            min = Vector3.one * float.MaxValue;
            max = Vector3.one * float.MinValue;
            var pivot = spawner.transform;
            var inverse = Quaternion.Inverse(pivot.rotation);
            var any = false;
            foreach (var collider in spawner.GetComponentsInChildren<Collider>(true))
            {
                Bounds local;
                switch (collider)
                {
                    case BoxCollider box: local = new Bounds(box.center, box.size); break;
                    case SphereCollider sphere: local = new Bounds(sphere.center, Vector3.one * sphere.radius * 2f); break;
                    case CapsuleCollider capsule:
                        var size = Vector3.one * capsule.radius * 2f;
                        size[capsule.direction] = Mathf.Max(capsule.height, capsule.radius * 2f);
                        local = new Bounds(capsule.center, size);
                        break;
                    case MeshCollider mesh when mesh.sharedMesh != null: local = mesh.sharedMesh.bounds; break;
                    default: continue;
                }

                for (var i = 0; i < 8; i++)
                {
                    var corner = local.center + Vector3.Scale(local.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = inverse * (collider.transform.TransformPoint(corner) - pivot.position);
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                    any = true;
                }
            }

            return any;
        }
    }
}
