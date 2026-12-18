using System.Collections.Generic;
using System.Linq;
using Raum.Sdk;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        // ------------------------------------------------------------------------------------------------------
        // SDK-79: a Grabbable Spawner with Physics needs solid, convex colliders and still ground.
        // ------------------------------------------------------------------------------------------------------

        /// <summary>
        /// Physics works with solid colliders only: a Mesh Collider is made convex at runtime, which needs a readable mesh;
        /// triggers (or no collider at all) leave only the box around the model. A physics object below a moving part is
        /// not carried along (the simulation knows nothing of the platform) and comes to rest in the air.
        /// </summary>
        private static void CheckGrabbablePhysics(List<SdkFinding> findings)
        {
            foreach (var spawner in FindAll<GrabbableSpawner>())
            {
                if (spawner.physics == GrabbablePhysics.Off) continue;

                var roots = new List<Transform> { spawner.transform };
                if (spawner.target != null && spawner.target.scene.IsValid() && spawner.target.transform != spawner.transform)
                    roots.Add(spawner.target.transform);

                var colliders = roots.SelectMany(r => r.GetComponentsInChildren<Collider>(true))
                    .Where(c => c.gameObject != spawner.gameObject).Distinct().ToList();

                var unreadable = colliders.OfType<MeshCollider>()
                    .Where(m => m.sharedMesh != null && !m.sharedMesh.isReadable).ToList();
                foreach (var mesh in unreadable)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "grab-physics-mesh-unreadable",
                        Message = $"Grabbable Spawner '{spawner.name}' has Physics, but the mesh of '{mesh.name}' is not readable: it cannot be a physics collider, only the box around the model carries the physics. Enable Read/Write in the mesh's import settings, or give the part a Box or Sphere Collider.",
                        Target = mesh
                    });
                }

                var solid = colliders.Any(c => !c.isTrigger && !(c is MeshCollider m && unreadable.Contains(m)));
                if (!solid)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Info,
                        Area = "Content",
                        Code = "grab-physics-no-solid-collider",
                        Message = $"Grabbable Spawner '{spawner.name}' has Physics, but its model has no solid collider (only triggers, or none): a solid box around the model is used, so a round ball rolls like a box. Give the model a collider that matches its shape.",
                        Target = spawner
                    });
                }

                var mover = (Component)spawner.GetComponentInParent<RideArea>(true)
                            ?? (Component)spawner.GetComponentInParent<SyncedMover>(true)
                            ?? spawner.GetComponentInParent<SyncedAnimator>(true);
                if (mover != null)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "grab-physics-on-mover",
                        Message = $"Grabbable Spawner '{spawner.name}' has Physics below '{mover.name}' ({mover.GetType().Name}): a physics object is not carried along by a moving part and comes to rest in the air when the platform leaves. Put the spawner on still ground, or switch Physics off.",
                        Target = spawner
                    });
                }
            }
        }
    }
}
