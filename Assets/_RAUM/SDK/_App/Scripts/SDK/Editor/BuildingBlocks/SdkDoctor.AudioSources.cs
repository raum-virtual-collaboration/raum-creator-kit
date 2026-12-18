using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        /// <summary>
        /// Every 3D Audio Source in RAUM content must be spatialized (SDK-96): the app runs the Oculus Spatializer, and a
        /// 3D source without Spatialize is only panned, it does not sit at its place in the room. The SDK project ships
        /// no spatializer plugin, so the Inspector greys the checkbox out there — the serialized flag is kept all the same
        /// and read by the app, hence the fix sets it by code. A 2D source (Spatial Blend 0) is heard everywhere alike;
        /// that is allowed only when it is wanted (an announcement, an ambient bed), so it is reported as Info, no fix.
        /// </summary>
        private static void CheckAudioSources(List<SdkFinding> findings)
        {
            foreach (var source in FindAll<AudioSource>())
            {
                if (source.spatialBlend <= 0f)
                {
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Info,
                        Area = "Content",
                        Code = "audio-heard-everywhere",
                        Message = "A 2D Audio Source (Spatial Blend 0) is heard everywhere alike, not from a place in the room — Spatialize has no effect at Spatial Blend 0.",
                        Target = source
                    });
                    continue;
                }

                if (source.spatialize) continue;

                var target = source;
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Warning,
                    Area = "Content",
                    Code = "audio-not-spatialized",
                    Message = "A 3D Audio Source has Spatialize off: in RAUM its sound would not come from its place in the room.",
                    Target = source,
                    FixLabel = "Spatialize",
                    Fix = () =>
                    {
                        if (target == null) return;
                        var so = new SerializedObject(target);
                        var prop = so.FindProperty("Spatialize");
                        if (prop == null) return;
                        prop.boolValue = true;
                        so.ApplyModifiedProperties(); // records Undo and marks the scene / prefab instance dirty
                    }
                });
            }
        }
    }
}
