using System.Collections.Generic;
using System.Linq;
using Raum.Sdk;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        /// <summary>
        /// Play mode only (SDK-101 u): what this device is NOT doing right now — not in a session, no person id, no saved
        /// state — and which per-person components that silently affects. The same facts a Sync Status component shows in
        /// the scene; the finding names the components so a test session is not mistaken for the real thing.
        /// </summary>
        private static void CheckRuntimeSharing(List<SdkFinding> findings)
        {
            if (!Application.isPlaying) return;

            var problems = SyncStatus.ProblemsNow;
            if (string.IsNullOrEmpty(problems)) return;

            var perPerson = new List<Component>();
            perPerson.AddRange(FindAll<GroupValue>());
            perPerson.AddRange(FindAll<Vote>());
            perPerson.AddRange(FindAll<RecordStore>());
            perPerson.AddRange(FindAll<HitTarget>());
            perPerson.AddRange(FindAll<PlayerBadge>());
            var names = string.Join(", ", perPerson.Where(c => c != null).Take(6).Select(c => $"{ObjectNames.NicifyVariableName(c.GetType().Name)} '{c.name}'"));
            if (perPerson.Count > 6) names += $" and {perPerson.Count - 6} more";

            foreach (var line in problems.Split('\n'))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var shared = !SyncStatus.SharedNow;
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Info,
                    Area = "Content",
                    Code = shared ? "runtime-not-shared" : "runtime-not-saved",
                    Message = $"Play mode, this device: {line}" + (perPerson.Count > 0 && shared ? $" Affected here: {names}." : "") +
                              " A Sync Status component below a Debug Visibility shows this in the scene.",
                    Target = perPerson.Count > 0 ? perPerson[0] : null
                });
            }
        }
    }
}
