using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        private static readonly (VoiceLevels level, string name)[] VoiceLevelNames =
        {
            (VoiceLevels.WholeLocation, "Whole Location"),
            (VoiceLevels.FloorsOrAreas, "Floors Or Areas"),
            (VoiceLevels.Sectors, "Sectors"),
        };

        private const VoiceLevels AllVoiceLevels = VoiceLevels.WholeLocation | VoiceLevels.FloorsOrAreas | VoiceLevels.Sectors;
        private const float BigLocationSize = 40f;
        private const float GapSampleStep = 2f;
        private const float GapReportShare = 0.02f;
        private const float DoorZoneVolumeFactor = 4f;

        /// <summary>
        /// Voice Levels (README #voice-levels): a zone in no level; a level no zone is used in; places the Whole Location
        /// zones cover that a finer level leaves without a zone (sampled every 2 m, doors closed as at start); a big
        /// location with one set for all levels; a door's open zone far larger than its room.
        /// </summary>
        private static void CheckVoiceLevels(List<SdkFinding> findings)
        {
            var zones = FindAll<VoiceZone>();
            if (zones.Count == 0) return;

            foreach (var zone in zones.Where(z => (z.voiceLevels & AllVoiceLevels) == 0))
            {
                var target = zone;
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Error,
                    Area = "Location",
                    Code = "voice-zone-no-level",
                    Message = "Voice Zone in no Voice Level: it is never used, in no workspace setting.",
                    Target = zone,
                    FixLabel = "Use in all levels",
                    Fix = () =>
                    {
                        if (target == null) return;
                        Undo.RecordObject(target, "Voice Levels");
                        target.voiceLevels = AllVoiceLevels;
                        EditorUtility.SetDirty(target);
                    }
                });
            }

            _checkDoorZones(findings);

            var split = zones.Any(z => (z.voiceLevels & AllVoiceLevels) != AllVoiceLevels && (z.voiceLevels & AllVoiceLevels) != 0);
            if (!split)
            {
                if (!IsLocationScene()) return;
                var bounds = _zoneBounds(zones);
                if (bounds.size.x > BigLocationSize || bounds.size.z > BigLocationSize)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Info,
                        Area = "Location",
                        Code = "voice-levels-suggested",
                        Message = FormattableString.Invariant($"Big location ({bounds.size.x:0} × {bounds.size.z:0} m) with the same Voice Zones in every voice level: when the workspace runs Sectors (many people, features off) everyone still shares one channel. Add a Floors Or Areas and a Sectors set (README Voice Levels)."),
                        Target = null
                    });
                }
                return;
            }

            foreach (var (level, name) in VoiceLevelNames)
            {
                if (zones.Any(z => z.IsUsedIn(level))) continue;
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Location",
                    Code = "voice-level-empty",
                    Message = $"No Voice Zone is used in the level {name}: when the workspace runs it, nobody hears anybody.",
                    Target = null
                });
            }

            // Gaps: the places the Whole Location zones cover, sampled, against each finer level
            var whole = VoiceCheckWindow.InUse(zones, VoiceLevels.WholeLocation, false);
            if (whole.Count == 0) return;
            var samples = new List<Vector3>();
            foreach (var zone in whole) _sample(zone, samples);
            if (samples.Count == 0) return;

            foreach (var (level, name) in VoiceLevelNames.Skip(1))
            {
                var inUse = VoiceCheckWindow.InUse(zones, level, false);
                if (inUse.Count == 0) continue;
                var missing = samples.Where(p => !inUse.Any(z => VoiceCheckWindow.Contains(z, p))).ToList();
                var share = missing.Count / (float)samples.Count;
                if (share < GapReportShare) continue;
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Location",
                    Code = "voice-level-gap",
                    Message = FormattableString.Invariant($"Level {name}: {share * 100f:0}% of the space the Whole Location zones cover has no zone (e.g. at {missing[0].x:0.0} / {missing[0].y:0.0} / {missing[0].z:0.0}) — nobody hears anybody there. Check it with RAUM/Voice Check."),
                    Target = null
                });
            }
        }

        // A door's open zone joins the room with the area right at the door: room + about 1 m to the sides and 3–4 m
        // in front. Much larger, the room hears a big part of the location while the door is open.
        private static void _checkDoorZones(List<SdkFinding> findings)
        {
            foreach (var hinge in FindAll<InteractiveHinge>())
            {
                var open = hinge.voiceZoneWhenOpen;
                var closed = hinge.voiceZoneWhenClosed;
                if (open == null || closed == null) continue;
                var openVolume = _volume(open);
                var closedVolume = _volume(closed);
                if (closedVolume <= 0f || openVolume <= closedVolume * DoorZoneVolumeFactor) continue;
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Info,
                    Area = "Location",
                    Code = "door-zone-large",
                    Message = $"The open-door Voice Zone is {openVolume / closedVolume:0}× the room's: while the door is open the room hears far beyond the door. Usual: the room plus about 1 m to the sides and 3–4 m in front of the door (README Voice Levels). Ignore it for a hall that should carry into the corridor.",
                    Target = open
                });
            }
        }

        private static float _volume(VoiceZone zone)
        {
            var scale = zone.transform.lossyScale;
            return Mathf.Abs(zone.size.x * scale.x * zone.size.y * scale.y * zone.size.z * scale.z);
        }

        private static Bounds _zoneBounds(List<VoiceZone> zones)
        {
            var bounds = new Bounds();
            var first = true;
            foreach (var zone in zones)
            {
                var half = zone.size * 0.5f;
                for (var i = 0; i < 8; i++)
                {
                    var corner = zone.transform.TransformPoint(zone.center + new Vector3(
                        (i & 1) == 0 ? -half.x : half.x, (i & 2) == 0 ? -half.y : half.y, (i & 4) == 0 ? -half.z : half.z));
                    if (first) { bounds = new Bounds(corner, Vector3.zero); first = false; }
                    else bounds.Encapsulate(corner);
                }
            }
            return bounds;
        }

        /// <summary>Height of a standing person's head above the floor (m): where the voice gap sampling and the Sound Zone height rule look.</summary>
        internal const float StandingHeadHeight = 1.6f;

        // Where people stand: every 2 m across the zone (at most ~10 000 columns), a ray down from its top finds every
        // floor (solid collider); the sample is the head 1.6 m above it, if still inside the zone. Ceilings, slabs and
        // the ground below the building then never count as gaps.
        private static void _sample(VoiceZone zone, List<Vector3> into)
        {
            var size = Vector3.Scale(new Vector3(Mathf.Abs(zone.size.x), Mathf.Abs(zone.size.y), Mathf.Abs(zone.size.z)), zone.transform.lossyScale);
            var step = Mathf.Max(GapSampleStep, Mathf.Sqrt(size.x * size.z / 10000f));
            var nx = Mathf.Max(1, Mathf.FloorToInt(size.x / step));
            var nz = Mathf.Max(1, Mathf.FloorToInt(size.z / step));
            for (var ix = 0; ix < nx; ix++)
            for (var iz = 0; iz < nz; iz++)
            {
                var top = zone.transform.TransformPoint(zone.center + new Vector3(
                    ((ix + 0.5f) / nx - 0.5f) * zone.size.x, Mathf.Abs(zone.size.y) * 0.5f, ((iz + 0.5f) / nz - 0.5f) * zone.size.z));
                foreach (var hit in Physics.RaycastAll(top, Vector3.down, size.y, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    var head = hit.point + Vector3.up * StandingHeadHeight;
                    if (VoiceCheckWindow.Contains(zone, head)) into.Add(head);
                }
            }
        }
    }
}
