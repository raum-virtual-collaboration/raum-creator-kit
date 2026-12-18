using UnityEngine;

namespace RaumSdkTest.Demo
{
    /// <summary>
    /// The SDK Demo catalog: one file per chunk (PLAN.md §2), Catalog/DemoCatalog.&lt;O|L|D&gt;.&lt;Name&gt;.cs, each with its
    /// [DemoGroup] method(s) returning DemoSpecs. Every group / theme file exists from the start (C0, empty or with a
    /// sample), so the hub, headers and teleporters stand before any station; a chunk overwrites only its own file.
    /// This file holds what all chunks share — read only for them.
    /// </summary>
    public static partial class DemoCatalog
    {
        // Lamp and part colours shared by every station (equal colours share one material, §4.6)
        public static readonly Color Green = new Color(0.35f, 1f, 0.45f);
        public static readonly Color Red = new Color(1f, 0.35f, 0.3f);
        public static readonly Color Amber = new Color(1f, 0.75f, 0.25f);
        public static readonly Color Blue = new Color(0.35f, 0.6f, 1f);
        public static readonly Color White = new Color(0.95f, 0.95f, 0.9f);
        /// <summary>Drivers (§4.2): neutral grey buttons, white captions.</summary>
        public static readonly Color DriverGrey = new Color(0.55f, 0.57f, 0.62f);
        /// <summary>A subject part on an O station (the area's orange, a little warmer).</summary>
        public static readonly Color ObjectAccent = new Color(0.95f, 0.55f, 0.25f);
        /// <summary>A subject part on an L station (the area's blue, a little lighter).</summary>
        public static readonly Color LocationAccent = new Color(0.4f, 0.65f, 1f);
        /// <summary>Floor marks of zones and pads.</summary>
        public static readonly Color ZoneGreen = new Color(0.3f, 0.75f, 0.45f);

        /// <summary>"Also works in" of a feature that works everywhere (README 3.3).</summary>
        public const string Everywhere = "location, add-on, placed model, display scene";
    }
}
