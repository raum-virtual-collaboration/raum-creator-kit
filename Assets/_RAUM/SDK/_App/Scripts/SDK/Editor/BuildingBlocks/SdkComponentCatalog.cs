using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using _App.AppAssets.Tools.ToolFactory;
using UnityEditor;

namespace Raum.Sdk.Editor
{
    /// <summary>A RAUM component as the Interaction tab and the In Scene tab show it, built from its [SdkComponent] facts.</summary>
    internal sealed class SdkComponentBlock
    {
        public readonly string Group;
        public readonly Type Type;
        public readonly string Description;

        public SdkComponentBlock(string group, Type type, string description)
        {
            Group = group;
            Type = type;
            Description = description ?? "";
        }

        public string Title => ObjectNames.NicifyVariableName(Type.Name);

        // The stable README anchor of the component's section: its type name in kebab-case (HitTarget -> hit-target),
        // checked for every component when the SDK is delivered
        public string DocsAnchor => SdkKebab.Of(Type.Name);
    }

    /// <summary>
    /// The component index of the RAUM Building Blocks window, derived from the [SdkComponent] attributes (SDK-158):
    /// the Interaction tab's tiles, the In Scene inventory and the "resettable" count of a Reset Area. Empty while no
    /// component carries facts: the window then shows no tiles instead of throwing. Uses public API only (this file
    /// ships with the window).
    /// </summary>
    internal static class SdkComponentCatalog
    {
        /// <summary>The order of the groups in the window (README §3); a group not listed here follows, by name.</summary>
        private static readonly string[] GroupOrder = { "Interact", "Logic & Values", "People & Zones", "Stations", "Platforms", "Bot", "Audio" };

        /// <summary>Components the In Scene tab shows in their own "Structure" section instead of under Interactive.</summary>
        private static readonly Type[] StructureTypes = { typeof(ResetArea), typeof(SyncedSelector), typeof(SnapZoneGroup) };

        private static SdkComponentBlock[] _tiles;
        private static Type[] _inventory;
        private static Type[] _interactive;
        private static readonly Dictionary<Type, bool> _resettable = new Dictionary<Type, bool>();

        /// <summary>One tile per component that has a Group, in window order (group order, Order, name). Placeholders have none.</summary>
        public static SdkComponentBlock[] Tiles
        {
            get
            {
                if (_tiles != null) return _tiles;
                var list = new List<SdkComponentBlock>();
                foreach (var type in Ordered(SdkFacts.ComponentTypes()))
                {
                    var facts = SdkFacts.Of(type);
                    if (facts == null || facts.Group == null || facts.Role == SdkRole.Placeholder) continue;
                    list.Add(new SdkComponentBlock(facts.Group, type, facts.Description));
                }

                return _tiles = list.ToArray();
            }
        }

        /// <summary>The groups of the tiles, in window order.</summary>
        public static IEnumerable<string> Groups => Tiles.Select(t => t.Group).Distinct();

        /// <summary>The tile of a component type, null when it has none (helper, placeholder, not a RAUM component).</summary>
        public static SdkComponentBlock TileOf(Type type)
        {
            if (type == null) return null;
            foreach (var tile in Tiles)
                if (tile.Type == type) return tile;
            return null;
        }

        /// <summary>Every RAUM component that is not a placeholder (placeholders stay in the Spawners section), in window order.</summary>
        public static Type[] InventoryTypes
        {
            get
            {
                if (_inventory != null) return _inventory;
                return _inventory = Ordered(SdkFacts.ComponentTypes())
                    .Where(t => SdkFacts.Of(t).Role != SdkRole.Placeholder && !typeof(ToolSpawnerBase).IsAssignableFrom(t))
                    .ToArray();
            }
        }

        /// <summary>The inventory types of the In Scene tab's Interactive section: no helpers (Keep On Reset, Ignore Grab
        /// Collider) and none of the Structure section's (Reset Area, Synced Selector, Snap Zone Group).</summary>
        public static Type[] InteractiveInventoryTypes
        {
            get
            {
                if (_interactive != null) return _interactive;
                return _interactive = InventoryTypes
                    .Where(t => SdkFacts.Of(t).Role != SdkRole.Helper && Array.IndexOf(StructureTypes, t) < 0)
                    .ToArray();
            }
        }

        /// <summary>Whether a Reset Area can put the component back: it declares a public parameterless ResetToStart().
        /// By method, not by interface: the interface is internal to the runtime assembly.</summary>
        public static bool IsResettable(Type type)
        {
            if (type == null) return false;
            lock (_resettable)
            {
                if (_resettable.TryGetValue(type, out var cached)) return cached;
                var method = type.GetMethod("ResetToStart", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
                return _resettable[type] = method != null && method.ReturnType == typeof(void);
            }
        }

        private static IEnumerable<Type> Ordered(Type[] types)
        {
            return types
                .OrderBy(t => GroupRank(SdkFacts.Of(t)?.Group))
                .ThenBy(t => SdkFacts.Of(t)?.Group ?? "", StringComparer.Ordinal)
                .ThenBy(t => SdkFacts.Of(t)?.Order ?? 0)
                .ThenBy(t => t.Name, StringComparer.Ordinal);
        }

        private static int GroupRank(string group)
        {
            if (group == null) return int.MaxValue;
            var index = Array.IndexOf(GroupOrder, group);
            return index >= 0 ? index : GroupOrder.Length;
        }
    }
}
