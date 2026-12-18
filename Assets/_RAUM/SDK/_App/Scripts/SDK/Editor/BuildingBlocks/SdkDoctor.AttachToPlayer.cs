using System.Collections.Generic;
using _App.AppAssets.Tools.ToolFactory;
using Raum.Sdk;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        /// <summary>
        /// Attach To Player: the object is copied for every person, so nothing interactive or synced may sit below it, and
        /// it must not sit below another Attach To Player.
        /// </summary>
        private static void CheckAttachToPlayer(List<SdkFinding> findings)
        {
            var attaches = FindAll<AttachToPlayer>();
            if (attaches.Count == 0) return;

            var interactive = new List<Component>();
            var synced = new List<Component>();
            foreach (var attach in attaches)
            {
                if (attach == null) continue;

                void Add(SdkFindingSeverity severity, string code, string message)
                {
                    findings.Add(new SdkFinding { Severity = severity, Area = "Content", Code = code, Message = message, Target = attach });
                }

                AttachContents(attach, interactive, synced, out var colliders);

                if (interactive.Count > 0)
                    Add(SdkFindingSeverity.Error, "attach-has-interaction",
                        $"Attach To Player '{attach.name}' has interactive parts below it ({AttachNames(interactive)}): every person gets a copy and the copies cannot be pressed or grabbed. Move them out of the object.");

                if (synced.Count > 0)
                    Add(SdkFindingSeverity.Error, "attach-has-synced",
                        $"Attach To Player '{attach.name}' has synced components below it ({AttachNames(synced)}): the copies would share one sync id. Move them out of the object.");

                var parent = attach.transform.parent;
                var outer = parent != null ? parent.GetComponentInParent<AttachToPlayer>(true) : null;
                if (outer != null)
                    Add(SdkFindingSeverity.Error, "attach-nested",
                        $"Attach To Player '{attach.name}' sits below another Attach To Player ('{outer.name}'): the inner one is removed from the copies and never shows. Move it out, or merge the two.");

                if (colliders > 0)
                    Add(SdkFindingSeverity.Info, "attach-colliders-off",
                        $"Attach To Player '{attach.name}' has {colliders} collider(s) below it: they are switched off on the copies, so nothing on a person can press, grab or block. Fine for a hat or a torch.");
            }
        }

        /// <summary>
        /// What sits below an Attach To Player (its own object included): interactive parts, other synced components, and
        /// the number of colliders. Used by the Check rules and the Inspector.
        /// </summary>
        internal static void AttachContents(AttachToPlayer attach, List<Component> interactive, List<Component> synced, out int colliders)
        {
            interactive.Clear();
            synced.Clear();
            colliders = 0;
            if (attach == null) return;

            foreach (var behaviour in attach.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null) continue;

                // Interactive = an input or a placeholder by its facts (SDK-158); any other synced component is "synced".
                // A placeholder is also caught by its base class: a spawner without facts is still replaced by RAUM.
                var role = SdkFacts.Of(behaviour.GetType())?.Role;
                if (role == SdkRole.Input || role == SdkRole.Placeholder || behaviour is ToolSpawnerBase)
                    interactive.Add(behaviour);
                else if (behaviour is SyncedBehaviour)
                    synced.Add(behaviour);
            }

            colliders = attach.GetComponentsInChildren<Collider>(true).Length;
        }

        /// <summary>"Name (Type), Name (Type)" for up to five components, then "and N more".</summary>
        internal static string AttachNames(List<Component> components)
        {
            const int max = 5;
            var parts = new List<string>();
            for (var i = 0; i < components.Count && i < max; i++)
                parts.Add($"{components[i].name} ({components[i].GetType().Name})");

            var text = string.Join(", ", parts);
            return components.Count > max ? $"{text} and {components.Count - max} more" : text;
        }
    }
}
