using System;
using System.Collections.Generic;
using System.Linq;
using _App.AppAssets.Tools.ToolFactory;
using _App.Networking;
using _BLX.Lib.Tools;
using Raum.Sdk;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ToolEnum = _App.AppAssets.Tools.ToolFactory.ToolSelectorSpawner.ToolEnum;

namespace RaumSdkTest.Demo
{
    // UDR0001 (domain reload analyzer): the static build state is editor-only and set at the start of every build
#pragma warning disable UDR0001
    /// <summary>
    /// Builds the SDK Demo: the hub at the spawn (overview board, wayfinding posts,
    /// a teleporter wall to every group and theme), area O (orange, +X) and area L (blue, −X) in two columns of rows per
    /// area, area D (green) as theme courts along an avenue, the placeholder street and the two Plus bays behind the
    /// spawn. Every station of DemoCatalog on its plinth with a sign and a Reset button, one prefab per station
    /// (Generated/SdkDemo/Stations/&lt;area&gt;/&lt;group&gt;/&lt;id&gt;.prefab). Asserts: the area rectangles do not overlap, every
    /// station stays inside its rectangle and off the others, sign texts within the STE limits, the per-station Quest
    /// budget; writes Budget.md and ManualChecks.md. Per-device dressing: a Trigger Event over each area shows its static
    /// parts and hides the other areas' (§4.6). Menu: RAUM/SDK Demo/Build Demo Scene — safe to re-run.
    /// </summary>
    public static class DemoSceneBuilder
    {
        /// <summary>The scene root of every station: SdkDemo/&lt;area title&gt;/&lt;group title&gt;/&lt;station title&gt; (the runner walks it).</summary>
        public const string StationsRootName = "SdkDemo";

        private const float ColumnWidth = 14f;      // max row width per column (m)
        private const float CourtRowWidth = 19f;    // max row width in a theme court (m)
        private const float AisleDepth = 3.2f;      // space in front of a row (visitors, teleport)
        private const float SlotGap = 0.9f;
        private const float GroupGap = 0.8f;
        private const float FirstRowOffset = 3.0f;  // first row behind the area's front edge: header + teleport in front of it
        private const float TriggerHeight = 4f;     // dressing triggers: from the floor to above any head

        public static readonly Color ObjectColor = new Color(0.9f, 0.6f, 0.3f);
        public static readonly Color LocationColor = new Color(0.35f, 0.55f, 0.9f);
        public static readonly Color DemosColor = new Color(0.4f, 0.75f, 0.45f);
        private static readonly Color NeutralFloor = new Color(0.28f, 0.28f, 0.3f);
        private static readonly Color PostColor = new Color(0.42f, 0.43f, 0.46f);

        public static string AreaTitle(DemoArea area) => area == DemoArea.Object ? "Interactive Object Features" : area == DemoArea.Location ? "Location Features" : "Demos";

        public static Color AreaColor(DemoArea area) => area == DemoArea.Object ? ObjectColor : area == DemoArea.Location ? LocationColor : DemosColor;

        /// <summary>D court tints and taglines by theme title (DESIGN §4.2, §7).</summary>
        private static readonly Dictionary<string, (Color tint, string tagline)> Themes = new Dictionary<string, (Color, string)>
        {
            { "Music & Instruments", (new Color(0.25f, 0.75f, 0.7f), "Play music with your hands, faders and doors.") },
            { "Puzzles & Escape", (new Color(0.6f, 0.4f, 0.85f), "Riddles, codes and parts in the right order.") },
            { "Training & Assembly", (new Color(0.95f, 0.7f, 0.25f), "Train a task, measure it, see the results.") },
            { "Games & Sports", (new Color(0.9f, 0.35f, 0.3f), "Shoot, throw, race and win.") },
            { "Meetings & Presenting", (new Color(0.45f, 0.75f, 0.95f), "Rooms, stages and guides.") },
            { "Shop & Product", (new Color(0.9f, 0.78f, 0.3f), "Configure and show a product.") },
            { "Rides & Platforms", (new Color(0.5f, 0.58f, 0.7f), "Lifts and flights that carry you.") },
            { "Quiz & Learning", (new Color(0.65f, 0.85f, 0.3f), "Questions and answers.") },
        };

        /// <summary>The sign / floor colour of a station's group: the area colour, a D theme's own tint.</summary>
        public static Color GroupColor(DemoArea area, string group) =>
            area == DemoArea.Demos && group != null && Themes.TryGetValue(group, out var theme) ? theme.tint : AreaColor(area);

        #region Area rectangles

        /// <summary>A floor rectangle (x, z in m) of the plan (DESIGN §4.1). Touching edges do not overlap.</summary>
        public readonly struct AreaRect
        {
            public readonly string Name;
            public readonly float XMin, XMax, ZMin, ZMax;

            public AreaRect(string name, float xMin, float xMax, float zMin, float zMax)
            {
                Name = name;
                XMin = xMin;
                XMax = xMax;
                ZMin = zMin;
                ZMax = zMax;
            }

            public bool Overlaps(AreaRect o) => XMin < o.XMax - 0.001f && o.XMin < XMax - 0.001f && ZMin < o.ZMax - 0.001f && o.ZMin < ZMax - 0.001f;
            public bool Contains(AreaRect o) => o.XMin >= XMin - 0.001f && o.XMax <= XMax + 0.001f && o.ZMin >= ZMin - 0.001f && o.ZMax <= ZMax + 0.001f;
            public Vector3 Center => new Vector3((XMin + XMax) * 0.5f, 0f, (ZMin + ZMax) * 0.5f);
            public Vector3 Size => new Vector3(XMax - XMin, 0f, ZMax - ZMin);
            public override string ToString() => FormattableString.Invariant($"{Name} (x {XMin:0.##}…{XMax:0.##}, z {ZMin:0.##}…{ZMax:0.##})");
        }

        public static readonly AreaRect Hub = new AreaRect("Hub", -8f, 8f, -4f, 2f);
        public static readonly AreaRect Street = new AreaRect("Street", -10f, 10f, -14f, -6f);
        public static readonly AreaRect BayWall = new AreaRect("BayWall", -25f, -16f, -15f, -6f);
        public static readonly AreaRect BayFloor = new AreaRect("BayFloor", 16f, 25f, -15f, -6f);
        public static readonly AreaRect Pole = new AreaRect("Pole", -36f, -28f, -13f, -7f);
        public static readonly AreaRect AreaL = new AreaRect("L", -40f, -10f, 2f, 46f);
        public static readonly AreaRect AreaO = new AreaRect("O", 10f, 40f, 2f, 46f);
        public static readonly AreaRect Avenue = new AreaRect("Avenue", -3f, 3f, 46f, 122f);

        /// <summary>Court of the theme with this order (1 … 8): odd orders right of the avenue, even left, rows of two from z 52.</summary>
        public static AreaRect Court(int order)
        {
            var side = order % 2 == 1 ? 1f : -1f;
            var row = (order - 1) / 2;
            var zMin = 52f + 18f * row;
            return side > 0 ? new AreaRect("Court " + order, 3f, 23f, zMin, zMin + 16f) : new AreaRect("Court " + order, -23f, -3f, zMin, zMin + 16f);
        }

        /// <summary>Every rectangle of the plan: hub, street, bays, pole, L, O, avenue and the courts of the themes 1 … 8.</summary>
        public static List<AreaRect> Rects()
        {
            var rects = new List<AreaRect> { Hub, Street, BayWall, BayFloor, Pole, AreaL, AreaO, Avenue };
            for (var order = 1; order <= 8; order++) rects.Add(Court(order));
            return rects;
        }

        /// <summary>Throws when two rectangles of the list overlap (touching is fine).</summary>
        public static void AssertNoOverlap(List<AreaRect> rects)
        {
            for (var i = 0; i < rects.Count; i++)
            for (var j = i + 1; j < rects.Count; j++)
                if (rects[i].Overlaps(rects[j]))
                    throw new InvalidOperationException($"[Demo] floor plan: {rects[i]} overlaps {rects[j]}");
        }

        #endregion

        #region Slots

        /// <summary>A placeholder of the street: its prefab(s) with width (m), anchor height (m), front is its back.</summary>
        private static readonly (string slot, (string prefab, float width)[] prefabs, float height, bool frontIsBack)[] StreetSlots =
        {
            ("Spawner_ToolBox", new[] { ("Spawner_ToolBox", 0.6f) }, 1.0f, false),
            ("Spawner_Archiv", new[] { ("Spawner_Archiv", 3.2f) }, 0.4121f, false),
            ("Spawner_WorkspacePoster", new[] { ("Spawner_WorkspacePoster", 1.6f) }, 1.1028f, true),
            ("Spawner_BrandingLogo", new[] { ("Spawner_BrandingLogo", 0.7f) }, 1.8f, false),
            ("Spawner_Billboard", new[] { ("Spawner_Billboard", 0.9f) }, 1.4f, true),
            ("Spawner_MediaMenu", new[] { ("Spawner_MediaMenu", 0.4f) }, 1.2f, true),
            ("Spawner_CameraPanel", new[] { ("Spawner_CameraPanel", 0.9f) }, 1.3f, true),
            ("Spawner_MusicStation", new[] { ("Spawner_MusicStation", 0.7f), ("Spawner_MusicStationDouble", 1.3f) }, 0f, false),
            ("Spawner_MusicSpeaker", new[] { ("Spawner_MusicSpeaker", 0.5f) }, 1.2f, false),
            ("Spawner_Chair", new[] { ("Spawner_Chair", 0.8f), ("Spawner_ChairLounge", 0.9f) }, 0f, false),
            ("Spawner_Bin", new[] { ("Spawner_Bin", 0.5f) }, 0f, false),
            ("Spawner_WeatherStation", new[] { ("Spawner_WeatherStation", 0.8f) }, 0f, false),
            ("Spawner_Woolknot", new[] { ("Spawner_Woolknot", 0.5f) }, 0f, false),
            ("Spawner_Ladder", new[] { ("Spawner_Ladder", 0.8f) }, 0f, false),
            ("Spawner_BuildVersion", new[] { ("Spawner_BuildVersion", 0.9f) }, 1.7f, true),
        };

        /// <summary>A fixed station place: world position, yaw (the visitor stands at the root's -Z) and its rectangle.</summary>
        public readonly struct Slot
        {
            public readonly Vector3 Position;
            public readonly float Yaw;
            public readonly AreaRect Rect;

            public Slot(Vector3 position, float yaw, AreaRect rect)
            {
                Position = position;
                Yaw = yaw;
                Rect = rect;
            }
        }

        /// <summary>
        /// The slot names a DemoSpec.Slot may use: "Spawn", "BayWall", "BayFloor", "Pole" and one per street placeholder
        /// (<see cref="StreetSlots"/>: "Spawner_ToolBox", "Spawner_Archiv", "Spawner_WorkspacePoster", "Spawner_BrandingLogo",
        /// "Spawner_Billboard", "Spawner_MediaMenu", "Spawner_CameraPanel", "Spawner_MusicStation" (Music Box + Double),
        /// "Spawner_MusicSpeaker", "Spawner_Chair" (Chair + Lounge), "Spawner_Bin", "Spawner_WeatherStation",
        /// "Spawner_Woolknot", "Spawner_Ladder", "Spawner_BuildVersion"). The street places its prefabs itself; a slotted
        /// station adds the sign (and anything its Build makes) beside them.
        /// </summary>
        public static IEnumerable<string> SlotNames() => new[] { "Spawn", "BayWall", "BayFloor", "Pole" }.Concat(StreetSlots.Select(s => s.slot));

        private static readonly Vector3 WallPlusPosition = new Vector3(-20.5f, 1.055f, -14.9f);
        private static readonly Vector3 FloorPlusPosition = new Vector3(20.5f, 0.005f, -10.5f);
        private static readonly Vector3 PolePosition = new Vector3(-30f, 0f, -10f);
        private static readonly float[] StreetRowZ = { -7.4f, -11.8f };

        private static float YawFacing(Vector3 position, Vector3 visitor) => Quaternion.LookRotation(new Vector3(position.x - visitor.x, 0f, position.z - visitor.z), Vector3.up).eulerAngles.y;

        /// <summary>Street slot positions: two rows facing the hub (+Z), each placeholder with its sign to its right (+X).</summary>
        private static Dictionary<string, (Slot sign, float[] prefabX, float rowZ)> _streetLayout()
        {
            const float signWidth = DemoSignKit.PostSignWidth;
            const float gap = 0.15f;
            float SlotWidth(int i) => StreetSlots[i].prefabs.Sum(p => p.width) + 0.2f * (StreetSlots[i].prefabs.Length - 1) + gap + signWidth;
            var total = Enumerable.Range(0, StreetSlots.Length).Sum(SlotWidth) + gap * (StreetSlots.Length - 1);

            var result = new Dictionary<string, (Slot, float[], float)>();
            var row = 0;
            var rowStart = 0;
            var used = 0f;
            for (var i = 0; i <= StreetSlots.Length; i++)
            {
                // Two rows of about equal length
                if (i == StreetSlots.Length || (row == 0 && used + SlotWidth(i) * 0.5f > total * 0.5f))
                {
                    var width = Enumerable.Range(rowStart, i - rowStart).Sum(SlotWidth) + gap * (i - rowStart - 1);
                    var x = -width * 0.5f;
                    for (var k = rowStart; k < i; k++)
                    {
                        var xs = new List<float>();
                        foreach (var (_, w) in StreetSlots[k].prefabs)
                        {
                            xs.Add(x + w * 0.5f);
                            x += w + 0.2f;
                        }

                        x += gap - 0.2f;
                        var sign = new Slot(new Vector3(x + signWidth * 0.5f, 0f, StreetRowZ[row] + 0.1f), 180f, Street);
                        result[StreetSlots[k].slot] = (sign, xs.ToArray(), StreetRowZ[row]);
                        x += signWidth + gap;
                    }

                    if (i == StreetSlots.Length) break;
                    row = 1;
                    rowStart = i;
                }

                used += SlotWidth(i);
            }

            return result;
        }

        /// <summary>Every slot: the spawn sign, the bays, the pole, the street.</summary>
        public static Dictionary<string, Slot> Slots()
        {
            var slots = new Dictionary<string, Slot>
            {
                { "Spawn", new Slot(new Vector3(1.6f, 0f, 0.9f), YawFacing(new Vector3(1.6f, 0f, 0.9f), Vector3.zero), Hub) },
                // Left of the wall Plus, read by people facing its wall (-Z)
                { "BayWall", new Slot(new Vector3(-23.6f, 0f, -14.2f), 180f, BayWall) },
                { "BayFloor", new Slot(new Vector3(23.6f, 0f, -13.6f), YawFacing(new Vector3(23.6f, 0f, -13.6f), Vector3.zero), BayFloor) },
                // Beside the pole, read by people coming from the street (+X)
                { "Pole", new Slot(new Vector3(-29.2f, 0f, -12.3f), 270f, Pole) },
            };
            foreach (var entry in _streetLayout()) slots[entry.Key] = entry.Value.sign;
            return slots;
        }

        #endregion

        #region Build

        [MenuItem("RAUM/SDK Demo/Build Demo Scene")]
        public static void Build() => _build(DemoCatalog.Groups(), DemoKit.ScenePath);

        /// <summary>A placed station: where it stands and which dressing area it belongs to.</summary>
        private sealed class Placed
        {
            public DemoSpec Spec;
            public Transform Root;
            public AreaRect Footprint;
            public AreaRect Rect;
            public string DressingArea;
        }

        /// <summary>A teleporter wall entry: the label and where its pad takes people.</summary>
        private sealed class Destination
        {
            public string Label;
            public Color Color;
            public Vector3 Target;
            public float Yaw;
        }

        // Build state (one build at a time)
        private static List<Placed> _placed;
        private static List<Destination> _destinations;
        private static Dictionary<string, List<GameObject>> _dressing;
        private static Dictionary<string, List<AreaRect>> _dressingRects;

        private static void _build(List<DemoGroupInfo> groups, string scenePath)
        {
            var specs = groups.SelectMany(g => g.Specs).ToList();
            _checkSpecs(specs);
            AssertNoOverlap(Rects());
            DemoKit.EnsureFolders();

            // Additive + closed at the end: never replaces (or discards changes of) the scenes the user has open; the
            // Demo scene itself may be open: it is regenerated anyway, so it is replaced (only scene) or closed
            var replaceOpen = false;
            for (var s = SceneManager.sceneCount - 1; s >= 0; s--)
            {
                var open = SceneManager.GetSceneAt(s);
                if (open.path != scenePath) continue;
                if (SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(open, true);
                else replaceOpen = true;
            }

            // Batch mode (-executeMethod) starts with an empty untitled scene: nothing to keep, and Unity refuses an additive
            // new scene next to it
            if (SceneManager.sceneCount == 1 && string.IsNullOrEmpty(SceneManager.GetActiveScene().path) && !SceneManager.GetActiveScene().isDirty) replaceOpen = true;

            var previousActive = replaceOpen ? default : SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, replaceOpen ? NewSceneMode.Single : NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            _placed = new List<Placed>();
            _destinations = new List<Destination>();
            _dressing = new Dictionary<string, List<GameObject>>();
            _dressingRects = new Dictionary<string, List<AreaRect>>();
            var errors = new List<string>();
            var warnings = new List<string>();

            var stationsRoot = new GameObject(StationsRootName).transform;
            var slots = Slots();
            _hubFrame();
            _street();
            _bays();
            foreach (var area in new[] { DemoArea.Object, DemoArea.Location })
                _layOutColumns(stationsRoot, area, groups.Where(g => g.Area == area).ToList(), slots);
            _layOutCourts(stationsRoot, groups.Where(g => g.Area == DemoArea.Demos).ToList(), slots);
            _assertFootprints(errors);
            _hub();
            _environment();
            _dressingSwitches();
            _appTestHarness();

            var counts = new List<DemoBudget.Count>();
            foreach (var placed in _placed)
            {
                var count = DemoBudget.Measure(placed.Spec, placed.Root);
                DemoBudget.Check(count, errors, warnings);
                counts.Add(count);
            }

            foreach (var spec in specs) DemoSignKit.Validate(spec, new List<string>(), warnings);
            DemoBudget.Report(counts, scene.GetRootGameObjects(), errors, warnings);
            _manualChecks(specs);

            EditorSceneManager.SaveScene(scene, scenePath);
            if (previousActive.IsValid() && previousActive.isLoaded)
            {
                SceneManager.SetActiveScene(previousActive);
                EditorSceneManager.CloseScene(scene, true);
            }

            _bundleDefinition();
            _deleteStalePrefabs(specs);
            AssetDatabase.SaveAssets();

            foreach (var warning in warnings) Debug.LogWarning("[Demo] " + warning);
            Debug.Log($"[Demo] {specs.Count} stations in {groups.Count} groups built: {scenePath} — {errors.Count} budget / layout errors, {warnings.Count} warnings (Generated/SdkDemo/Budget.md)");
            if (errors.Count > 0)
                throw new InvalidOperationException("[Demo] build failed (scene saved for inspection):\n" + string.Join("\n", errors));
        }

        /// <summary>Ids, titles, slots and the STE limits of every sign — before anything is built (fails fast with the full list).</summary>
        private static void _checkSpecs(List<DemoSpec> specs)
        {
            var errors = new List<string>();
            foreach (var group in specs.GroupBy(s => s.Id).Where(g => g.Count() > 1)) errors.Add($"id '{group.Key}' is used {group.Count()} times");
            foreach (var group in specs.GroupBy(s => s.Title).Where(g => g.Count() > 1)) errors.Add($"title '{group.Key}' is used {group.Count()} times (the runner finds stations by title)");
            var slotNames = new HashSet<string>(SlotNames());
            foreach (var spec in specs)
            {
                if (string.IsNullOrEmpty(spec.Id)) errors.Add($"a station of '{spec.Group}' has no id");
                var prefix = spec.Area == DemoArea.Object ? "o-" : spec.Area == DemoArea.Location ? "l-" : "demo-";
                if (spec.Id != null && !spec.Id.StartsWith(prefix)) errors.Add($"id '{spec.Id}' must start with '{prefix}' ({AreaTitle(spec.Area)})");
                if (spec.Slot != null && !slotNames.Contains(spec.Slot)) errors.Add($"'{spec.Id}': unknown slot '{spec.Slot}' (DemoSceneBuilder.SlotNames)");
                DemoSignKit.Validate(spec, errors, new List<string>());
            }

            foreach (var group in specs.Where(s => s.Slot != null).GroupBy(s => s.Slot).Where(g => g.Count() > 1))
                errors.Add($"slot '{group.Key}' is used by {string.Join(", ", group.Select(s => s.Id))}");
            if (errors.Count > 0) throw new InvalidOperationException("[Demo] catalog errors:\n" + string.Join("\n", errors));
        }

        /// <summary>Every station inside its rectangle, no two stations on the same floor (layout errors fail the build).</summary>
        private static void _assertFootprints(List<string> errors)
        {
            foreach (var placed in _placed)
                if (!placed.Rect.Contains(placed.Footprint))
                    errors.Add($"'{placed.Spec.Id}' leaves its area: {placed.Footprint} not inside {placed.Rect}");
            for (var i = 0; i < _placed.Count; i++)
            for (var j = i + 1; j < _placed.Count; j++)
                if (_placed[i].Footprint.Overlaps(_placed[j].Footprint))
                    errors.Add($"'{_placed[i].Spec.Id}' overlaps '{_placed[j].Spec.Id}'");
        }

        private static void _addDressing(string area, GameObject go)
        {
            if (!_dressing.TryGetValue(area, out var list)) _dressing[area] = list = new List<GameObject>();
            list.Add(go);
        }

        private static void _dressingRect(string area, AreaRect rect)
        {
            if (!_dressingRects.TryGetValue(area, out var list)) _dressingRects[area] = list = new List<AreaRect>();
            list.Add(rect);
        }

        #endregion

        #region Layout

        public static (float width, float depth) Size(DemoSpec spec)
        {
            switch (spec.Footprint)
            {
                case Footprint.Small: return (0.6f, 0.5f);
                case Footprint.Large: return (2.0f, 0.8f);
                case Footprint.Wide: return (3.2f, 1.0f);
                case Footprint.Floor: return (spec.FloorWidth, spec.FloorDepth);
                case Footprint.Post: return (DemoSignKit.PostSignWidth, 0.3f);
                default: return (1.2f, 0.6f);
            }
        }

        private static float _slotWidth(DemoSpec spec) => Mathf.Max(Size(spec).width, spec.Footprint == Footprint.Post ? DemoSignKit.PostSignWidth : DemoSignKit.SignMinWidth) + SlotGap;

        /// <summary>
        /// Area O (+X) or L (−X): each group goes, in menu order, to the shorter of the inner column (|x| 11 … 25; ties: inner) and the outer
        /// column (|x| 26 … 40); in a column the groups follow each other from the front (z 2) back. Rows fill up to 14 m
        /// away from the lane. Slotted stations go to their slot.
        /// </summary>
        private static void _layOutColumns(Transform stationsRoot, DemoArea area, List<DemoGroupInfo> groups, Dictionary<string, Slot> slots)
        {
            var side = area == DemoArea.Object ? 1f : -1f;
            var rect = area == DemoArea.Object ? AreaO : AreaL;
            var dressingArea = AreaTitle(area);
            _dressingRect(dressingArea, rect);
            var areaRoot = new GameObject(AreaTitle(area)).transform;
            areaRoot.SetParent(stationsRoot, false);
            var columnEdge = new[] { 11f, 26f };
            var columnZ = new[] { rect.ZMin + FirstRowOffset, rect.ZMin + FirstRowOffset };

            // The area's own pad on the teleporter wall: the lane edge in front of its header
            var areaStand = new Vector3(side * 8.8f, 0f, 2.2f);
            _destinations.Add(new Destination { Label = AreaTitle(area), Color = AreaColor(area), Target = areaStand, Yaw = side > 0 ? 60f : -60f });
            var areaHeader = new Vector3(side * 9.6f, 0f, 3.2f);
            DemoSignKit.Header(areaRoot, "Area header", areaHeader, Quaternion.Euler(0f, YawFacing(areaHeader, Vector3.zero), 0f), AreaTitle(area),
                (area == DemoArea.Object ? "Interactive Object Features" : "Location Features") + " — one feature per station, in the order of the SDK menu.",
                AreaColor(area), 1.6f, 1.9f);

            for (var gi = 0; gi < groups.Count; gi++)
            {
                var group = groups[gi];
                var column = columnZ[1] < columnZ[0] ? 1 : 0;
                var groupRoot = new GameObject(group.Title).transform;
                groupRoot.SetParent(areaRoot, false);
                var startZ = columnZ[column];
                var endZ = _rows(group, groupRoot, side, columnEdge[column], ColumnWidth, startZ, rect, dressingArea, AreaColor(area), slots);
                _groupHeader(group, groupRoot, side, columnEdge[column], ColumnWidth, startZ, endZ, AreaColor(area), dressingArea, group.Title);
                columnZ[column] = endZ + AisleDepth + GroupGap;
            }
        }

        /// <summary>
        /// Area D: one court (20 × 16 m) per theme, odd orders right of the avenue, even left, two per court row from z 52.
        /// Rows run from the avenue outward; the shelf pads, written last in a theme, end up at the back.
        /// </summary>
        private static void _layOutCourts(Transform stationsRoot, List<DemoGroupInfo> groups, Dictionary<string, Slot> slots)
        {
            var areaRoot = new GameObject(AreaTitle(DemoArea.Demos)).transform;
            areaRoot.SetParent(stationsRoot, false);
            var areaStand = new Vector3(0f, 0f, 44.8f);
            _destinations.Add(new Destination { Label = "Demos", Color = DemosColor, Target = areaStand, Yaw = 0f });
            DemoSignKit.Header(areaRoot, "Area header", new Vector3(0f, 0f, 46.6f), Quaternion.identity, "Demos",
                "Demos — complete examples by theme. Each sign names the features it uses.", DemosColor, 1.8f, 1.9f);

            // The avenue: a green strip from the lane to the last court
            var avenue = DemoKit.Cube("Avenue floor", areaRoot, Avenue.Center + new Vector3(0f, 0.003f, 0f), new Vector3(Avenue.Size.x, 0.004f, Avenue.Size.z), DemosColor * 0.45f);
            DemoKit.MarkStatic(avenue);

            foreach (var group in groups)
            {
                if (group.Order < 1 || group.Order > 8) throw new InvalidOperationException($"[Demo] theme '{group.Title}' has order {group.Order}: courts exist for 1 … 8");
                var court = Court(group.Order);
                var side = court.XMin > 0f ? 1f : -1f;
                var dressingArea = "Court " + group.Order + " " + group.Title;
                _dressingRect(dressingArea, court);
                var color = GroupColor(DemoArea.Demos, group.Title);
                var groupRoot = new GameObject(group.Title).transform;
                groupRoot.SetParent(areaRoot, false);

                var tint = DemoKit.Cube("Court floor", groupRoot, court.Center + new Vector3(0f, 0.004f, 0f), new Vector3(court.Size.x, 0.004f, court.Size.z), color * 0.45f);
                DemoKit.MarkStatic(tint);
                _addDressing(dressingArea, tint);

                var startZ = court.ZMin + FirstRowOffset + 0.6f;
                var endZ = _rows(group, groupRoot, side, 3.6f, CourtRowWidth, startZ, court, dressingArea, color, slots);
                var tagline = Themes.TryGetValue(group.Title, out var theme) ? theme.tagline : "";
                _groupHeader(group, groupRoot, side, 3.6f, 0f, startZ, endZ, color, null, tagline);
            }
        }

        /// <summary>The group's stations in rows from <paramref name="startZ"/>; slotted ones at their slot. Returns the z of the last row's back.</summary>
        private static float _rows(DemoGroupInfo group, Transform groupRoot, float side, float edgeX, float rowWidth, float startZ, AreaRect rect,
            string dressingArea, Color color, Dictionary<string, Slot> slots)
        {
            var rows = new List<List<DemoSpec>> { new List<DemoSpec>() };
            var width = 0f;
            foreach (var spec in group.Specs.Where(s => s.Slot == null))
            {
                var slot = _slotWidth(spec);
                if (width + slot > rowWidth && rows[rows.Count - 1].Count > 0)
                {
                    rows.Add(new List<DemoSpec>());
                    width = 0f;
                }

                rows[rows.Count - 1].Add(spec);
                width += slot;
            }

            var z = startZ;
            if (rows[0].Count == 0) return z + 1.2f; // an empty group keeps room for its header
            foreach (var row in rows)
            {
                // Floor stations reach in front of their root (control post, lanes): the row moves back
                var front = row.Max(s => s.Footprint == Footprint.Floor ? s.FloorFront : 0f);
                var depth = row.Max(s => Size(s).depth);
                var edge = edgeX;
                foreach (var spec in row)
                {
                    var slot = _slotWidth(spec);
                    var centreX = side * (edge + slot * 0.5f);
                    edge += slot;
                    _station(spec, groupRoot, new Vector3(centreX, 0f, z + front), 0f, rect, dressingArea, color);
                }

                z += front + depth + AisleDepth;
            }

            foreach (var spec in group.Specs.Where(s => s.Slot != null))
            {
                var slot = slots[spec.Slot];
                var area = slot.Rect.Name == "Hub" ? null : "Placeholders";
                _station(spec, groupRoot, slot.Position, slot.Yaw, slot.Rect, area, GroupColor(spec.Area, spec.Group));
            }

            return z - AisleDepth;
        }

        /// <summary>
        /// A group header at the aisle in front of the first row (title + the station names), a teleport destination and a
        /// Hub pad beside it, the group's floor tint (in the area dressing; <paramref name="tintWidth"/> 0 = none) and its
        /// pad on the teleporter wall.
        /// </summary>
        private static void _groupHeader(DemoGroupInfo group, Transform groupRoot, float side, float edgeX, float tintWidth, float startZ, float endZ,
            Color color, string dressingArea, string line)
        {
            if (tintWidth > 0f)
            {
                var width = tintWidth + 0.6f;
                var tint = DemoKit.Cube("Group floor", groupRoot, new Vector3(side * (edgeX + width * 0.5f - 0.3f), 0.003f, (startZ - 2.2f + endZ + 1.6f) * 0.5f),
                    new Vector3(width, 0.004f, endZ - startZ + 3.8f), color * 0.45f);
                DemoKit.MarkStatic(tint);
                if (dressingArea != null) _addDressing(dressingArea, tint);
            }

            var names = string.Join(" · ", group.Specs.Select(s => s.Title));
            var text = string.IsNullOrEmpty(line) || line == group.Title ? (names.Length > 0 ? names : "(stations follow)") : line;
            // Its leg at the row's inner end (between the columns), not in front of the first station
            var headerPosition = new Vector3(side * (edgeX - 0.3f), 0f, startZ - 0.45f);
            // Above the signs (top 2.0 m): in front of the first row it would hide the first station's sign
            DemoSignKit.Header(groupRoot, "Group header", headerPosition, Quaternion.identity, group.Title, text, color, 1.4f, 2.5f);

            var stand = new Vector3(side * (edgeX + 2.3f), 0f, startZ - 1.8f);
            DemoKit.Teleporter(groupRoot, "Teleport " + group.Title, stand);
            DemoKit.Teleporter(groupRoot, "Hub pad " + group.Title, new Vector3(side * (edgeX + 3.5f), 0f, startZ - 1.8f), HubArrival, 180f);
            _hubPadLabel(groupRoot, new Vector3(side * (edgeX + 3.5f), 0f, startZ - 1.8f));
            _destinations.Add(new Destination { Label = group.Title, Color = color, Target = stand, Yaw = 0f });
        }

        /// <summary>Where the Hub pads take people: in front of the teleporter wall, facing it.</summary>
        private static readonly Vector3 HubArrival = new Vector3(0f, 0f, -1.1f);

        private static void _hubPadLabel(Transform parent, Vector3 pad)
        {
            var label = DemoKit.Text(parent, "Hub pad label", pad + new Vector3(0f, 0.35f, 0.45f), 0.006f);
            label.text = "<b>Hub</b>";
            label.color = new Color(0.85f, 0.88f, 0.95f);
            DemoKit.MarkStatic(label.gameObject);
        }

        #endregion

        #region Station

        private static void _station(DemoSpec spec, Transform parent, Vector3 position, float yaw, AreaRect rect, string dressingArea, Color color)
        {
            var (width, depth) = Size(spec);
            var root = new GameObject(spec.Title).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var dressing = new GameObject("Dressing").transform;
            dressing.SetParent(root, false);

            var ctx = new DemoStationBuilder(spec, root, width, depth) { Dressing = dressing };
            if (spec.Footprint == Footprint.Floor) ctx.Post = _post(ctx, width);
            else if (spec.Footprint != Footprint.Post)
                ctx.Decor("Plinth", PrimitiveType.Cube, new Vector3(0f, (DemoStationBuilder.TopHeight - 0.01f) * 0.5f, depth * 0.5f),
                    new Vector3(width, DemoStationBuilder.TopHeight - 0.01f, depth), PostColor, solid: true); // solid: things put down stay on it

            DemoSignKit.Build(ctx, color);

            try
            {
                spec.Build?.Invoke(ctx);
            }
            catch (Exception e)
            {
                Debug.LogException(new Exception($"[Demo] station '{spec.Id}' failed to build", e));
                ctx.Text("Build error", ctx.OnTop(0f, depth * 0.5f, 0.3f), "BUILD ERROR\n" + e.Message, 0.004f);
            }

            if (spec.HasReset && spec.Footprint != Footprint.Post) _reset(ctx);
            _toggleLamps(ctx);
            _captionLights(ctx);

            var prefabFolder = $"{DemoKit.PrefabDir}/{spec.Area}/{DemoKit.Slug(spec.Group)}";
            System.IO.Directory.CreateDirectory(prefabFolder);
            PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject, $"{prefabFolder}/{spec.Id}.prefab", InteractionMode.AutomatedAction);

            if (dressingArea != null) _addDressing(dressingArea, dressing.gameObject);
            _placed.Add(new Placed { Spec = spec, Root = root, Footprint = _footprint(spec, root, width, depth), Rect = rect, DressingArea = dressingArea });
        }

        /// <summary>The floor a station takes (world, axis-aligned): its plinth or floor size and its sign, the content in front.</summary>
        private static AreaRect _footprint(DemoSpec spec, Transform root, float width, float depth)
        {
            float halfX, zMin, zMax;
            if (spec.Footprint == Footprint.Post)
            {
                halfX = DemoSignKit.PostSignWidth * 0.5f;
                zMin = -0.15f;
                zMax = 0.15f;
            }
            else
            {
                halfX = Mathf.Max(width, Mathf.Clamp(width, DemoSignKit.SignMinWidth, DemoSignKit.SignMaxWidth)) * 0.5f;
                zMin = spec.Footprint == Footprint.Floor ? -spec.FloorFront : 0f;
                zMax = depth + 0.2f;
            }

            var corners = new[] { new Vector3(-halfX, 0f, zMin), new Vector3(halfX, 0f, zMin), new Vector3(-halfX, 0f, zMax), new Vector3(halfX, 0f, zMax) }
                .Select(root.TransformPoint).ToList();
            return new AreaRect(spec.Id, corners.Min(c => c.x), corners.Max(c => c.x), corners.Min(c => c.z), corners.Max(c => c.z));
        }

        /// <summary>Control post of a Floor station: front left, 0.9 m wide; its transform sits on the top surface (in the dressing).</summary>
        private static Transform _post(DemoStationBuilder ctx, float width)
        {
            var anchor = new GameObject("Control post").transform;
            anchor.SetParent(ctx.Dressing, false);
            anchor.localPosition = new Vector3(-width * 0.5f + 0.55f, DemoStationBuilder.TopHeight, -0.3f);
            var bodyPosition = anchor.localPosition + new Vector3(0f, -(DemoStationBuilder.TopHeight - 0.01f) * 0.5f, 0f);
            var bodyScale = new Vector3(0.9f, DemoStationBuilder.TopHeight - 0.01f, 0.3f);
            var body = DemoKit.Cube("Post", anchor, new Vector3(0f, -(DemoStationBuilder.TopHeight - 0.01f) * 0.5f, 0f), bodyScale, PostColor);
            body.GetComponent<Renderer>().sharedMaterial = DemoKit.Material("Paint_Post", PostColor);
            DemoKit.MarkStatic(anchor.gameObject);
            ctx.SolidCollider("Post", PrimitiveType.Cube, bodyPosition, bodyScale);
            return anchor;
        }

        /// <summary>Reset Area on the station root + a Reset button (plinth front right, or on the control post).</summary>
        private static void _reset(DemoStationBuilder ctx)
        {
            ctx.Add<ResetArea>(ctx.Root.gameObject);
            var position = ctx.Post != null ? ctx.OnPost(0.33f) : ctx.OnTop(ctx.Width * 0.5f - 0.07f, 0.08f);
            var button = ctx.Button("Reset", position, InteractiveButtonMode.Button, new Color(0.55f, 0.55f, 0.6f), "Reset");
            Wire.Call(button.OnClicked, ctx.Root.GetComponent<ResetArea>().ResetAll);
        }

        /// <summary>
        /// Every networked Toggle button gets a small pilot lamp right behind it (Active When On): a pressed toggle looks
        /// like an unpressed one. A local toggle (Networked off) gets none — its state differs per device and the lamp
        /// would tell others the wrong thing. A lamp of its own right next to it already shows the state.
        /// </summary>
        private static void _toggleLamps(DemoStationBuilder ctx)
        {
            foreach (var button in ctx.Root.GetComponentsInChildren<InteractiveButton>(true))
            {
                if (button.mode != InteractiveButtonMode.Toggle || !button.networked) continue;
                var t = button.transform;
                if (button.activeWhenOn != null && button.activeWhenOn.Any(x => x != null && (x.transform.position - t.position).sqrMagnitude < 0.25f * 0.25f)) continue;
                var parent = t.parent;
                // The button's +Z faces the visitor: the lamp sits behind it, its middle at the button's top, so it shows over it
                var world = t.position - t.forward * 0.08f + t.up * 0.02f;
                var lamp = ctx.Light(t.name + " state", parent.InverseTransformPoint(world), new Color(0.35f, 1f, 0.45f), size: 0.05f, parent: parent);
                var socket = parent.Find(t.name + " state socket");
                foreach (var part in new[] { lamp.transform, socket })
                {
                    if (part == null) continue;
                    var s = parent.lossyScale;
                    part.localScale = new Vector3(part.localScale.x / s.x, part.localScale.y / s.y, part.localScale.z / s.z);
                }

                button.activeWhenOn = (button.activeWhenOn ?? new GameObject[0]).Append(lamp).ToArray();
            }
        }

        /// <summary>Every indicator light ("… light" / "… lamp" with a socket) without a caption gets its name as one ("Top light" → "Top").</summary>
        private static void _captionLights(DemoStationBuilder ctx)
        {
            var texts = ctx.Root.GetComponentsInChildren<TextMesh>(true);
            foreach (var t in ctx.Root.GetComponentsInChildren<Transform>(true))
            {
                var suffix = t.name.EndsWith(" light", StringComparison.OrdinalIgnoreCase) ? " light" : t.name.EndsWith(" lamp", StringComparison.OrdinalIgnoreCase) ? " lamp" : null;
                if (suffix == null || t.parent == null) continue;
                if (t.parent.Find(t.name + " socket") == null) continue;
                // Captioned already: a caption by its name, or any text right above it
                if (texts.Any(x => x.name == t.name + " caption" ||
                                   (x.transform.position - (t.position + Vector3.up * 0.075f)).sqrMagnitude < 0.06f * 0.06f)) continue;

                var label = t.name.Substring(0, t.name.Length - suffix.Length).Trim();
                if (label.Length == 0) continue;
                ctx.Caption(t, label);
            }
        }

        #endregion

        #region Hub, street, bays

        /// <summary>The hub's static frame: nothing yet (the wall needs every destination; built by <see cref="_hub"/>).</summary>
        private static void _hubFrame() => _dressingRect("Hub", Hub);

        /// <summary>
        /// The hub (always shown): the overview board left of the lane turned to the spawn, three wayfinding posts, and
        /// behind the spawn the teleporter wall — one pad per area, group and theme (in-scene teleporters: only their
        /// destination child moves to the group's stand point), labelled on a board behind them.
        /// </summary>
        private static void _hub()
        {
            var hub = new GameObject("Hub").transform;

            var overviewPosition = new Vector3(-1.5f, 0f, 1.3f);
            var overview = new GameObject("Overview").transform;
            overview.SetParent(hub, false);
            overview.SetPositionAndRotation(overviewPosition, Quaternion.Euler(0f, YawFacing(overviewPosition, Vector3.zero), 0f));
            var text = DemoKit.Text(overview, "Text", new Vector3(-0.66f, 2.08f, -0.015f), 0.0042f, TextAnchor.UpperLeft);
            var chars = Mathf.FloorToInt(1.3f / (0.0042f * 3.05f));
            string Wrap(string s) => DemoKit.Wrap(s, chars);
            // Wrapped with the label as plain text (line widths stay right), then the label gets its colour
            string Labelled(string label, Color color, string rest) =>
                $"<color=#{ColorUtility.ToHtmlStringRGB(Color.Lerp(color, Color.white, 0.2f))}><b>{label}</b></color>" + Wrap(label + " " + rest).Substring(label.Length);
            text.text = string.Join("\n", new[]
            {
                "<size=120><b>RAUM SDK Demo</b></size>",
                Wrap("Every station shows one thing you can build with the SDK. The sign says what it does, what to do and what you see. The back of the sign says how it is built."),
                Wrap("Start orange: what you put on an object. Then blue: what you put into the room. Then green: finished examples."),
                Labelled("Interactive Object Features", ObjectColor, "(orange) →: buttons, doors, drawers, grabbing, hitting, values, timers, logic."),
                Labelled("← Location Features", LocationColor, "(blue): zones, people, stations, rides, characters, sound, places for RAUM tools."),
                Labelled("↑ Demos", DemosColor, "(green): complete examples by theme — Music, Puzzles, Training, Games, Meetings, Shop, Rides, Quiz."),
                Wrap("Words on the signs: everyone = all people in this room now. People who come in later = people who enter after it happened. Only you = only on your own device."),
                Wrap("Things you let go stay where they are. Each station has a Reset button. Behind you: a wall of teleporters to every group, and the standard RAUM placeholders."),
            });
            var lines = text.text.Split('\n').Length + 1;
            var boardHeight = lines * 0.0042f * 8f + 0.1f;
            DemoKit.Cube("Board", overview, new Vector3(0f, 2.13f - boardHeight * 0.5f, 0f), new Vector3(1.45f, boardHeight, 0.02f), DemoSignKit.BoardColor);
            DemoKit.Cube("Leg", overview, new Vector3(0f, (2.13f - boardHeight) * 0.5f, 0.02f), new Vector3(0.05f, 2.13f - boardHeight, 0.05f), PostColor);
            DemoKit.MarkStatic(overview.gameObject);

            DemoSignKit.Header(hub, "Post Location", new Vector3(-5f, 0f, 1.5f), Quaternion.Euler(0f, YawFacing(new Vector3(-5f, 0f, 1.5f), Vector3.zero), 0f),
                "← Location Features", "What you put into the room (blue).", LocationColor, 1.3f);
            DemoSignKit.Header(hub, "Post Object", new Vector3(5f, 0f, 1.5f), Quaternion.Euler(0f, YawFacing(new Vector3(5f, 0f, 1.5f), Vector3.zero), 0f),
                "Interactive Object Features →", "What you put on an object (orange).", ObjectColor, 1.3f);
            DemoSignKit.Header(hub, "Post Demos", new Vector3(0f, 0f, 3f), Quaternion.identity,
                "Demos ↑", "Finished examples (green). Teleporter wall behind you.", DemosColor, 1.3f);

            // Teleporter wall: two staggered rows of pads (≥ 1 m apart), the labels on a board behind them, facing the spawn
            var wall = new GameObject("Teleporter wall").transform;
            wall.SetParent(hub, false);
            var perRow = Mathf.CeilToInt(_destinations.Count / 2f);
            const float spacing = 1.2f;
            var rowWidth = (perRow - 1) * spacing + spacing * 0.5f;
            var boardWidth = Mathf.Max(rowWidth + 1.2f, 4f);
            DemoKit.MarkStatic(DemoKit.Cube("Wall board", wall, new Vector3(0f, 1.45f, -3.95f), new Vector3(boardWidth, 1.7f, 0.06f), DemoSignKit.BoardColor, collider: true));
            var title = DemoKit.Text(wall, "Wall title", new Vector3(0f, 2.15f, -3.9f), 0.0075f);
            title.text = "<b>Teleporters</b>  —  point at a pad on the floor to go to a group";
            title.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            DemoKit.MarkStatic(title.gameObject);
            for (var i = 0; i < _destinations.Count; i++)
            {
                var d = _destinations[i];
                var row = i < perRow ? 0 : 1;
                var index = row == 0 ? i : i - perRow;
                // Mirrored: seen from the spawn (looking -Z) the first pad is on the visitor's left, at +X
                var x = rowWidth * 0.5f - index * spacing - row * spacing * 0.5f;
                var pad = new Vector3(x, 0f, row == 0 ? -2.5f : -3.5f);
                DemoKit.Teleporter(wall, "Pad " + d.Label, pad, d.Target, d.Yaw);
                var label = DemoKit.Text(wall, "Label " + d.Label, new Vector3(x, row == 0 ? 1.7f : 1.05f, -3.9f), 0.0065f);
                label.text = "<b>" + DemoKit.Wrap(d.Label, 15) + "</b>";
                label.color = Color.Lerp(d.Color, Color.white, 0.35f);
                label.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                DemoKit.MarkStatic(label.gameObject);
            }
        }

        /// <summary>
        /// The placeholder street behind the teleporter wall: the standard RAUM placeholders at their anchor heights in two
        /// rows facing the hub, each with room for its post sign to its right (DESIGN §4.1, §6.7).
        /// </summary>
        private static void _street()
        {
            _dressingRect("Placeholders", Street);
            var root = new GameObject("Placeholder street").transform;
            var floor = DemoKit.Cube("Street floor", root, Street.Center + new Vector3(0f, 0.003f, 0f), new Vector3(Street.Size.x, 0.004f, Street.Size.z), LocationColor * 0.3f);
            DemoKit.MarkStatic(floor);
            _addDressing("Placeholders", floor);

            var layout = _streetLayout();
            GameObject musicBox = null;
            var speakers = new List<GameObject>();
            foreach (var (slot, prefabs, height, frontIsBack) in StreetSlots)
            {
                var (_, xs, rowZ) = layout[slot];
                for (var p = 0; p < prefabs.Length; p++)
                {
                    var position = new Vector3(xs[p], height, rowZ);
                    var instance = DemoKit.Spawner(prefabs[p].prefab, root);
                    if (instance == null) continue;
                    // Placeholders face along their +Z; the hub (+Z of the street) is where people come from
                    instance.transform.SetPositionAndRotation(position, Quaternion.LookRotation(frontIsBack ? Vector3.back : Vector3.forward, Vector3.up));
                    var tag = DemoKit.Text(root, prefabs[p].prefab + " tag", new Vector3(position.x, 0.25f, rowZ + 0.45f), 0.0035f);
                    tag.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // read from the hub side
                    tag.text = prefabs[p].prefab.Replace("Spawner_", "");
                    DemoKit.MarkStatic(tag.gameObject);
                    _addDressing("Placeholders", tag.gameObject);
                    if (prefabs[p].prefab == "Spawner_MusicStation") musicBox = instance;
                    if (prefabs[p].prefab == "Spawner_MusicSpeaker") speakers.Add(instance);
                }
            }

            // PR-8: the street speaker plays the street's own Music Box and is heard 6 m around it
            foreach (var speaker in speakers)
            {
                var component = speaker.GetComponent<MusicSpeakerSpawner>();
                if (component == null) continue;
                var so = new SerializedObject(component);
                so.FindProperty("range").floatValue = 6f;
                if (musicBox != null) so.FindProperty("station").objectReferenceValue = musicBox.GetComponent<ToolSpawnerBase>();
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            }
        }

        /// <summary>
        /// The two Plus bays (9 × 9 m each, room for a Display L 6.4 m or a Stage 8.3 m) and the basketball pole: a wall
        /// Plus 1 cm before its own wall at 1.055 m, a floor Plus at 0.005 m lying flat (RotX -90) with its use side to the
        /// spawn, each offering the default Wall / Floor tools (skill R-3.3 / R-3.4 / R-3.8); the pole facing -X with
        /// 6 m free in front of it.
        /// </summary>
        private static void _bays()
        {
            foreach (var rect in new[] { BayWall, BayFloor, Pole }) _dressingRect("Placeholders", rect);
            var root = new GameObject("Placeholder bays").transform;
            var plus = DemoKit.SpawnerPrefab("Spawner_ToolSpawner");
            if (plus != null)
            {
                // Its own wall, solid; the Plus 1 cm in front of it
                var backing = DemoKit.Cube("Wall for the wall Plus", root, new Vector3(WallPlusPosition.x, 1.3f, WallPlusPosition.z - 0.06f), new Vector3(3f, 2.6f, 0.1f), PostColor, collider: true);
                DemoKit.MarkStatic(backing);
                _toolPlus(root, plus, "Tool Plus (wall)", WallPlusPosition, Quaternion.identity, wall: true);

                var yaw = Quaternion.LookRotation(new Vector3(-FloorPlusPosition.x, 0f, -FloorPlusPosition.z), Vector3.up).eulerAngles.y;
                _toolPlus(root, plus, "Tool Plus (floor)", FloorPlusPosition, Quaternion.Euler(-90f, yaw, 0f), wall: false);

                foreach (var (rect, name) in new[] { (BayWall, "Bay floor (wall Plus)"), (BayFloor, "Bay floor (floor Plus)") })
                {
                    var tint = DemoKit.Cube(name, root, rect.Center + new Vector3(0f, 0.003f, 0f), new Vector3(rect.Size.x, 0.004f, rect.Size.z), LocationColor * 0.3f);
                    DemoKit.MarkStatic(tint);
                    _addDressing("Placeholders", tint);
                }
            }
            else Debug.LogWarning("[Demo] Spawner_ToolSpawner not found — deploy the SDK first.");

            var pole = DemoKit.Spawner("Spawner_Game_Basketball_Pole", root);
            if (pole != null) pole.transform.SetPositionAndRotation(PolePosition, Quaternion.LookRotation(Vector3.left, Vector3.up));
        }

        private static void _toolPlus(Transform root, GameObject prefab, string name, Vector3 position, Quaternion rotation, bool wall)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            instance.name = name;
            instance.transform.SetPositionAndRotation(position, rotation);
            var selector = instance.GetComponent<ToolSelectorSpawner>();
            if (selector == null) return;

            // Tool selection panels are configured in RAUM by their Id (Check: tool-selector-no-id), one per Plus
            selector.id = wall ? "sdkdemo-tools-wall" : "sdkdemo-tools-floor";
            selector.overrideToolConfig = true;
            var wallTools = new[] { ToolEnum.Canvas, ToolEnum.Blox, ToolEnum.Display, ToolEnum.Worldmap, ToolEnum.Shelf, ToolEnum.Persona };
            var floorTools = new[] { ToolEnum.Tablesmall, ToolEnum.Tablemedium, ToolEnum.Tablelarge, ToolEnum.Taskdesk, ToolEnum.Stage3d, ToolEnum.LearnPod };
            for (var i = 0; i < selector.toolList.Length; i++)
                selector.toolList[i].isActive = Array.IndexOf(wall ? wallTools : floorTools, selector.toolList[i].toolType) >= 0;
            PrefabUtility.RecordPrefabInstancePropertyModifications(selector);
        }

        #endregion

        #region Environment, dressing

        private static void _environment()
        {
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.None;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // One floor over the whole plan with 2 m margin
            var rects = Rects();
            var min = new Vector3(rects.Min(r => r.XMin) - 2f, 0f, rects.Min(r => r.ZMin) - 2f);
            var max = new Vector3(rects.Max(r => r.XMax) + 2f, 0f, rects.Max(r => r.ZMax) + 2f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.position = new Vector3((min.x + max.x) * 0.5f, -0.05f, (min.z + max.z) * 0.5f);
            floor.transform.localScale = new Vector3(max.x - min.x, 0.1f, max.z - min.z);
            floor.GetComponent<Renderer>().sharedMaterial = DemoKit.Material("Paint_Floor", NeutralFloor);
            DemoKit.MarkStatic(floor);

            // Voices everywhere (README R6, skill R-4.14: the location-wide zone, Low; without it nobody hears anybody).
            // Rooms with Medium zones stay inside their walls (§4.5)
            var voice = new GameObject("Voice Zone - whole location");
            var voiceZone = DemoKit.Add<VoiceZone>(voice);
            voiceZone.size = new Vector3(max.x - min.x, 30f, max.z - min.z);
            voiceZone.center = new Vector3((min.x + max.x) * 0.5f, 10f, (min.z + max.z) * 0.5f);
            voiceZone.voiceGroup = "sdkdemo-location";
            voiceZone.priority = VoicePriority.Low;

            var spawn = DemoKit.Spawner("Spawner_SpawnPoint", null);
            if (spawn != null) spawn.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        /// <summary>
        /// Per-device area dressing (§4.6 mechanism 3): an Asset Toggle State per area listing its static parts, and a
        /// Trigger Event box over the area (Trigger Name Head, not once, no delay) whose Job List shows this area and hides
        /// the others. Nothing synced: Asset Toggle State without a PhotonView acts on this device only. The hub box hides
        /// every area; the hub and all headers stay on. Everything is visible as built (editor, runner).
        /// </summary>
        private static void _dressingSwitches()
        {
            var root = new GameObject("Area dressing (per device)").transform;
            var toggles = new Dictionary<string, AssetToggleState>();
            foreach (var entry in _dressing)
            {
                var go = new GameObject("Dressing " + entry.Key);
                go.transform.SetParent(root, false);
                var toggle = DemoKit.Add<AssetToggleState>(go);
                var so = new SerializedObject(toggle);
                var list = so.FindProperty("toggleObjects");
                list.arraySize = entry.Value.Count;
                for (var i = 0; i < entry.Value.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = entry.Value[i];
                so.FindProperty("animations").arraySize = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
                toggles[entry.Key] = toggle;
            }

            foreach (var entry in _dressingRects)
            {
                var go = new GameObject("Dressing switch " + entry.Key);
                go.transform.SetParent(root, false);
                // Ignore Raycast: on Default the court-sized trigger boxes stopped the teleport pointer (2026-11-04).
                // Trigger Event moves a pure trigger object there itself since that app; the sample shows the rule.
                go.layer = 2;
                foreach (var rect in entry.Value)
                {
                    var box = go.AddComponent<BoxCollider>();
                    box.isTrigger = true;
                    box.center = rect.Center + new Vector3(0f, TriggerHeight * 0.5f, 0f);
                    box.size = rect.Size + new Vector3(0f, TriggerHeight, 0f);
                }

                var trigger = DemoKit.Add<TriggerEvent>(go);
                trigger.triggerName = "Head";
                trigger.triggerTagName = "";
                trigger.triggerOnce = false;
                trigger.delay = 0f;
                foreach (var toggle in toggles)
                {
                    if (toggle.Key == entry.Key) Wire.Call(trigger.jobList, toggle.Value.Show);
                    else Wire.Call(trigger.jobList, toggle.Value.Hide);
                }
            }
        }

        /// <summary>Generated/SdkDemo/ManualChecks.md: every "Check by hand" (gate G9).</summary>
        private static void _manualChecks(List<DemoSpec> specs)
        {
            var sb = new System.Text.StringBuilder("# SdkDemo — checks by hand (generated by Build Demo Scene — do not edit)\n\n");
            sb.Append("| Station | Title | Check by hand |\n|---|---|---|\n");
            foreach (var spec in specs.Where(s => !string.IsNullOrEmpty(s.ManualCheck)))
                sb.Append($"| {spec.Id} | {spec.Title} | {spec.ManualCheck.Replace("|", "/")} |\n");
            System.IO.Directory.CreateDirectory(DemoKit.GeneratedDir);
            System.IO.File.WriteAllText(DemoKit.GeneratedDir + "/ManualChecks.md", sb.ToString());
        }

        /// <summary>Core project only: joins a Photon test room in play mode, a camera, the ToolFactory (not in bundles).</summary>
        private static void _appTestHarness()
        {
            var testConnect = DemoKit.FindType("PhotonTestConnect");
            if (testConnect == null) return;

            var harness = new GameObject("App Test Harness (not in bundles)") { tag = "EditorOnly" };
            harness.AddComponent(testConnect);
            var camera = new GameObject("Test Camera");
            camera.transform.SetParent(harness.transform, false);
            camera.transform.SetPositionAndRotation(new Vector3(0f, 1.7f, -1.2f), Quaternion.Euler(15f, 0f, 0f));
            camera.tag = "MainCamera";
            camera.AddComponent<Camera>();
            camera.AddComponent<AudioListener>();

            foreach (var guid in AssetDatabase.FindAssets("ToolFactory t:Prefab"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith("/ToolFactory.prefab")) continue;
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), harness.transform);
                break;
            }
        }

        #endregion

        #region Bundle, cleanup

        /// <summary>Station prefabs of an earlier build whose station no longer exists (moved, renamed, removed): deleted.</summary>
        private static void _deleteStalePrefabs(List<DemoSpec> specs)
        {
            var wanted = new HashSet<string>(specs.Select(s => $"{DemoKit.PrefabDir}/{s.Area}/{DemoKit.Slug(s.Group)}/{s.Id}.prefab"));
            if (!AssetDatabase.IsValidFolder(DemoKit.PrefabDir)) return;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { DemoKit.PrefabDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (wanted.Contains(path)) continue;
                AssetDatabase.DeleteAsset(path);
                Debug.Log($"[Demo] removed the prefab of a former station: {path}");
            }
        }

        /// <summary>The Demo's bundle definition (bundle "sdkdemo"): build it like any location to try it in RAUM.</summary>
        private static void _bundleDefinition()
        {
            var definition = AssetDatabase.LoadAssetAtPath<ScriptableObject>(DemoKit.DefinitionPath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance("AssetBundleDefinition");
                if (definition == null)
                {
                    Debug.LogWarning("[Demo] AssetBundleDefinition type not found — create the bundle definition manually.");
                    return;
                }

                AssetDatabase.CreateAsset(definition, DemoKit.DefinitionPath);
            }

            var so = new SerializedObject(definition);
            so.FindProperty("bundleName").stringValue = DemoKit.BundleName;
            so.FindProperty("sceneAsset").stringValue = AssetDatabase.AssetPathToGUID(DemoKit.ScenePath);
            so.FindProperty("assetPath").stringValue = DemoKit.ScenePath;
            so.FindProperty("includeInBuild").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
        }

        /// <summary>
        /// Builds the Demo's bundle "sdkdemo" for Windows and Android with the project's own bundle pipeline, using a
        /// separate build settings asset next to the Demo (the project's own build settings stay untouched). Output:
        /// &lt;project&gt;/AssetBundles/SdkDemo. Builds the Demo first when it is missing. Switches the active platform
        /// temporarily. Build bundles in the SDK project, never in the core (memory: the core writes the wrong bundle).
        /// </summary>
        [MenuItem("RAUM/SDK Demo/Build Demo Bundles (Windows + Android)")]
        public static void BuildBundles()
        {
            if (AssetDatabase.LoadAssetAtPath<ScriptableObject>(DemoKit.DefinitionPath) == null) Build();

            var definition = AssetDatabase.LoadAssetAtPath<ScriptableObject>(DemoKit.DefinitionPath);
            if (definition == null)
            {
                Debug.LogError("[Demo] Bundle definition missing: run Build Demo Scene first.");
                return;
            }

            var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(DemoKit.BuildSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance("AssetBundleBuildSettings");
                if (settings == null)
                {
                    Debug.LogError("[Demo] AssetBundleBuildSettings type not found.");
                    return;
                }

                AssetDatabase.CreateAsset(settings, DemoKit.BuildSettingsPath);
            }

            var so = new SerializedObject(settings);
            var bundles = so.FindProperty("assetBundles");
            bundles.arraySize = 1;
            bundles.GetArrayElementAtIndex(0).objectReferenceValue = definition;
            so.FindProperty("sharedBundles").arraySize = 0;
            so.FindProperty("buildWindows").boolValue = true;
            so.FindProperty("buildAndroid").boolValue = true;
            so.FindProperty("buildOSX").boolValue = false;
            so.FindProperty("buildIOS").boolValue = false;
            so.FindProperty("buildVisionOS").boolValue = false;
            so.FindProperty("overrideTargetDirectory").stringValue = "AssetBundles/SdkDemo";
            so.FindProperty("addPlatformToFilename").boolValue = true;
            so.FindProperty("useAssetBundleExtension").boolValue = true;
            // Clears only each platform's output folder (AssetBundles/SdkDemo/sdkdemo/AssetBundles/<Platform>): files next
            // to it - e.g. sdkdemo/raum-upload.json, the target of an upload tool - are kept
            so.FindProperty("clearDestinationFolder").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();

            var build = settings.GetType().GetMethod("BuildBundles");
            if (build == null)
            {
                Debug.LogError("[Demo] AssetBundleBuildSettings.BuildBundles() not found.");
                return;
            }

            build.Invoke(settings, null);
            Debug.Log($"[Demo] Bundles written to {System.IO.Path.GetFullPath("AssetBundles/SdkDemo")}");
        }

        public static void BuildFromCommandLine()
        {
            try
            {
                Build();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Batch mode: builds the Demo, then its bundles (Windows + Android), and quits (exit 1 on an exception).</summary>
        public static void BuildBundlesFromCommandLine()
        {
            try
            {
                Build();
                BuildBundles();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        #endregion

        #region Self test

        /// <summary>
        /// Fast checks without building (eval): the plan's rectangles do not overlap, a deliberate overlap throws, the STE
        /// counters count and refuse, every slot lies in its rectangle, the catalog loads. One line per check.
        /// </summary>
        public static string SelfTest()
        {
            var lines = new List<string>();
            void Line(bool ok, string what) => lines.Add((ok ? "ok   " : "FAIL ") + what);

            try
            {
                AssertNoOverlap(Rects());
                Line(true, $"floor plan: {Rects().Count} rectangles, no overlap");
            }
            catch (Exception e)
            {
                Line(false, e.Message);
            }

            try
            {
                AssertNoOverlap(new List<AreaRect> { AreaO, new AreaRect("Test overlap", 30f, 45f, 30f, 40f) });
                Line(false, "a deliberate overlap did not throw");
            }
            catch (InvalidOperationException e)
            {
                Line(true, "a deliberate overlap throws: " + e.Message);
            }

            Line(DemoSignKit.Words("1. Press Switch two times. 2. Hold the Hold button.") == 8, "Words: step numbers do not count (8)");
            Line(DemoSignKit.Sentences("1. Press Plus three times. 2. Press Minus.").Count == 2, "Sentences: one per DO step (2)");
            var tooLong = new DemoSpec
            {
                Id = "o-self-test", Feature = "Self test", Title = "Self test",
                WhatItDoes = "One two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen seventeen eighteen nineteen twenty twentyone.",
            };
            var errors = new List<string>();
            DemoSignKit.Validate(tooLong, errors, new List<string>());
            Line(errors.Count == 1 && errors[0].Contains("21 words"), "a 21-word sentence is refused: " + (errors.Count > 0 ? errors[0] : "no error"));
            tooLong.WhatItDoes = string.Join(". ", Enumerable.Repeat("Ten words in this sentence make the front too long now", 10)) + ".";
            errors.Clear();
            DemoSignKit.Validate(tooLong, errors, new List<string>());
            Line(errors.Any(e => e.Contains("front has")), "a front above 90 words is refused");

            foreach (var slot in Slots())
            {
                var p = slot.Value.Position;
                Line(slot.Value.Rect.Contains(new AreaRect(slot.Key, p.x - 0.5f, p.x + 0.5f, p.z - 0.5f, p.z + 0.5f)), FormattableString.Invariant($"slot {slot.Key} at ({p.x:0.0}, {p.z:0.0}) inside {slot.Value.Rect.Name}"));
            }

            var groups = DemoCatalog.Groups();
            Line(groups.Count > 0, $"catalog: {groups.Count} groups, {groups.Sum(g => g.Specs.Count)} stations — " +
                                   string.Join(", ", groups.Select(g => $"{g.Area}/{g.Order} {g.Title} ({g.Specs.Count})")));
            return string.Join("\n", lines);
        }

        #endregion
    }
}
