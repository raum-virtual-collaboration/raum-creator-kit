using System.Collections.Generic;
using System.Reflection;
using Raum.Sdk;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        /// <summary>
        /// Player Badge: Give Balanced To Me on a badge without a Group. The balance reads the badges of the Group, so
        /// without one it is the same as Give To Me. One finding per badge, however many events call it.
        /// </summary>
        private static void CheckPlayerBadge(List<SdkFinding> findings)
        {
            var reported = new HashSet<PlayerBadge>();
            foreach (var mb in FindAll<MonoBehaviour>())
            {
                if (mb == null) continue;

                foreach (var field in mb.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (!typeof(UnityEventBase).IsAssignableFrom(field.FieldType)) continue;
                    if (!(field.GetValue(mb) is UnityEventBase evt)) continue;

                    for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                    {
                        if (!(evt.GetPersistentTarget(i) is PlayerBadge badge)) continue;
                        if (evt.GetPersistentMethodName(i) != nameof(PlayerBadge.GiveBalancedToMe)) continue;
                        if (!string.IsNullOrEmpty(badge.group) || !reported.Add(badge)) continue;

                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Info,
                            Area = "Content",
                            Code = "badge-balanced-no-group",
                            Message = $"Player Badge '{badge.name}' has no Group, so Give Balanced To Me is the same as Give To Me. Put the team badges into one Group (e.g. \"team\") so the call can balance between them.",
                            Target = badge
                        });
                    }
                }
            }
        }
    }
}
