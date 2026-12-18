using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        /// <summary>
        /// Sound Groups and Sound Zones (README #sound-zones): a group without sources; a source in two groups (they
        /// would fight over its volume); a source whose volume an event sets (unscaled until the group's next change);
        /// a zone without an area, with solid or concave colliders, without groups, or with a Shape Tag nothing carries.
        /// </summary>
        private static void CheckSoundZones(List<SdkFinding> findings)
        {
            var groups = FindAll<SoundGroup>();
            var zones = FindAll<SoundZone>();
            if (groups.Count == 0 && zones.Count == 0) return;

            var owner = new Dictionary<AudioSource, SoundGroup>();
            foreach (var group in groups)
            {
                var members = group.Members().Where(s => s != null).ToArray();
                if (members.Length == 0)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "sound-group-no-sources",
                        Message = $"Sound Group '{group.name}' has no Audio Source: list sources or put them below the group.",
                        Target = group
                    });
                }

                foreach (var source in members)
                {
                    if (owner.TryGetValue(source, out var first) && first != group)
                    {
                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Content",
                            Code = "sound-source-two-groups",
                            Message = $"Audio Source '{source.name}' is in two Sound Groups ('{first.name}', '{group.name}'): both write its volume, the last one wins. Keep each source in one group (a nested group: list its sources in Sources).",
                            Target = source
                        });
                        continue;
                    }

                    owner[source] = group;
                }
            }

            if (owner.Count > 0) _checkVolumeFromEvents(findings, owner);

            foreach (var zone in zones)
            {
                var own = new List<Collider>();
                zone.CollectOwnShape(own);
                var shape = SoundCheckWindow.ShapeOf(zone);

                if (shape.Count == 0)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = string.IsNullOrEmpty(zone.shapeTag) ? SdkFindingSeverity.Error : SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "sound-zone-no-area",
                        Message = string.IsNullOrEmpty(zone.shapeTag)
                            ? $"Sound Zone '{zone.name}' has no collider: add a Box/Sphere/Capsule Collider (Is Trigger on) to it or below it — the colliders are the area."
                            : $"Sound Zone '{zone.name}': no collider on it and none with the Shape Tag '{zone.shapeTag}' in this scene. In placed content tagged colliders count only inside the same content.",
                        Target = zone
                    });
                }

                if (shape.Count > 0) _soundZoneBelowHead(findings, zone, shape);

                var solid = own.Where(c => c != null && !c.isTrigger).ToList();
                if (solid.Count > 0)
                {
                    var targets = solid;
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "sound-zone-solid-collider",
                        Message = $"Sound Zone '{zone.name}' has {solid.Count} solid collider(s) in its area ('{solid[0].name}'): people would bump into it. Turn Is Trigger on, or move a solid part out from under the zone.",
                        Target = solid[0],
                        FixLabel = "Is Trigger on",
                        Fix = () =>
                        {
                            foreach (var c in targets)
                            {
                                if (c == null) continue;
                                if (c is MeshCollider mesh && !mesh.convex)
                                {
                                    Undo.RecordObject(mesh, "Sound Zone trigger");
                                    mesh.convex = true;
                                }
                                Undo.RecordObject(c, "Sound Zone trigger");
                                c.isTrigger = true;
                                EditorUtility.SetDirty(c);
                            }
                        }
                    });
                }

                var concave = shape.OfType<MeshCollider>().FirstOrDefault(m => m != null && !m.convex);
                if (concave != null)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Info,
                        Area = "Content",
                        Code = "sound-zone-concave",
                        Message = $"Sound Zone '{zone.name}': the concave Mesh Collider '{concave.name}' counts by its bounds box, not its shape. Use boxes, or set Convex.",
                        Target = concave
                    });
                }

                if (zone.groupLevels == null || !zone.groupLevels.Any(e => e != null && e.group != null))
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning,
                        Area = "Content",
                        Code = "sound-zone-no-groups",
                        Message = $"Sound Zone '{zone.name}' changes no Sound Group: add an entry to Group Levels (group + its level inside).",
                        Target = zone
                    });
                }
            }
        }

        /// <summary>
        /// A person counts by where their head is, about StandingHeadHeight above the floor: a zone whose colliders all end
        /// lower than that above the floor under them never holds a standing person (a flat box laid on the floor).
        /// The floor under a collider is the highest solid surface at or just under its bottom (else the lowest one inside
        /// it, for a box centered on the floor); no floor found = no statement. Own and trigger colliders are no floor.
        /// </summary>
        private static void _soundZoneBelowHead(List<SdkFinding> findings, SoundZone zone, List<Collider> shape)
        {
            const float bottomTolerance = 0.25f;
            var counted = 0;
            var tallest = 0f;
            foreach (var zoneCollider in shape)
            {
                if (zoneCollider == null || !zoneCollider.enabled || !zoneCollider.gameObject.activeInHierarchy) continue;

                var bounds = zoneCollider.bounds;
                var origin = new Vector3(bounds.center.x, bounds.max.y + 0.01f, bounds.center.z);
                var hits = Physics.RaycastAll(origin, Vector3.down, bounds.size.y + 50f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

                var under = float.NegativeInfinity;    // highest surface at or just under the bottom
                var inside = float.PositiveInfinity;   // lowest surface between bottom and top
                foreach (var hit in hits)
                {
                    if (shape.Contains(hit.collider)) continue;
                    var y = hit.point.y;
                    if (y <= bounds.min.y + bottomTolerance) under = Mathf.Max(under, y);
                    else if (y < bounds.max.y) inside = Mathf.Min(inside, y);
                }

                var floor = !float.IsNegativeInfinity(under) ? under : inside;
                if (float.IsInfinity(floor)) return;   // nothing to measure from

                counted++;
                tallest = Mathf.Max(tallest, bounds.max.y - floor);
            }

            if (counted == 0 || tallest >= StandingHeadHeight) return;

            findings.Add(new SdkFinding
            {
                Severity = SdkFindingSeverity.Info,
                Area = "Content",
                Code = "sound-zone-below-head-height",
                Message = $"Sound Zone '{zone.name}': its area reaches only {tallest:0.##} m above the floor it stands on. A person counts by where their head is, about {StandingHeadHeight:0.#} m above the floor, so nobody standing is ever inside it. Make the collider at least 2 m tall from the floor up.",
                Target = zone
            });
        }

        // A persistent call that sets AudioSource.volume on a grouped source: the group takes it as the source's full
        // loudness only at its next change, until then it plays unscaled
        private static void _checkVolumeFromEvents(List<SdkFinding> findings, Dictionary<AudioSource, SoundGroup> owner)
        {
            foreach (var mb in FindAll<MonoBehaviour>())
            {
                if (mb == null) continue;
                foreach (var field in mb.GetType().GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                {
                    if (!typeof(UnityEngine.Events.UnityEventBase).IsAssignableFrom(field.FieldType)) continue;
                    if (!(field.GetValue(mb) is UnityEngine.Events.UnityEventBase evt)) continue;
                    for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                    {
                        if (!(evt.GetPersistentTarget(i) is AudioSource source) || evt.GetPersistentMethodName(i) != "set_volume") continue;
                        if (!owner.TryGetValue(source, out var group)) continue;
                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Content",
                            Code = "sound-volume-from-event",
                            Message = $"{ObjectNames.NicifyVariableName(field.Name)} on '{mb.name}' sets the volume of '{source.name}', a source of Sound Group '{group.name}': it plays at that volume unscaled until the group changes next. Call the group's SetLevel / FadeTo instead.",
                            Target = mb
                        });
                    }
                }
            }
        }
    }
}
