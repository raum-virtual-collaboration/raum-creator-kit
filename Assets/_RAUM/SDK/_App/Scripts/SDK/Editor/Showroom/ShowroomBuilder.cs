using System;
using System.Collections.Generic;
using System.Linq;
using Raum.Sdk;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ToolEnum = _App.AppAssets.Tools.ToolFactory.ToolSelectorSpawner.ToolEnum;

namespace RaumSdkTest.Showroom
{
    /// <summary>
    /// Builds the SDK Showroom: every exhibit of ShowroomCatalog on its plinth with a sign and a Reset button, one prefab
    /// per exhibit (Generated/Showroom/Exhibits/&lt;zone&gt;/&lt;id&gt;.prefab), the scene from their instances, zones in two
    /// columns from the spawn (Basics first), a teleport destination and a header per zone, an overview board at the
    /// spawn, the standard RAUM placeholders behind the spawn.
    /// Menu: RAUM/SDK Showroom/Build Showroom — safe to re-run, everything is regenerated.
    /// </summary>
    public static class ShowroomBuilder
    {
        private const float ColumnInner = 1.2f;     // x of the first exhibit's slot edge next to the centre aisle
        private const float ColumnWidth = 14f;      // max row width per column (m)
        private const float FirstRowZ = 3.5f;
        private const float AisleDepth = 3.2f;      // space in front of a row (visitors, teleport)
        private const float SlotGap = 0.9f;
        private const float SignMinWidth = 1.3f;
        private const float SignMaxWidth = 2.6f;
        private const float HowSize = 0.0036f;
        private const float BackSize = 0.0042f;
        private const float TitleSize = 0.0085f;
        private const float BodySize = 0.0055f;
        private const float SignLabelColumn = 0.16f; // width of the DO / SEE label column (m)
        private const float PostSignWidth = 1.1f;    // the control post's own sign (Floor exhibits)
        private const float PostSignHeight = 0.95f;  // its top edge above the post's top
        private const float PostSignMinDistance = 2.5f; // only when the big sign stands farther than this from the post (m)
        // TextMesh line height per unit of characterSize at fontSize 64 (measured in a render)
        private const float LineFactor = 8f;

        private static readonly string[] ZoneTitles =
        {
            "A  Basics", "B  Doors, drawers, moving parts", "C  Objects and places", "D  Logic and values",
            "E  People and roles", "F  Training and results", "G  Movement", "H  Characters", "Lab (internal edge cases)",
        };

        private static readonly Color[] ZoneColors =
        {
            new Color(0.35f, 0.55f, 0.9f), new Color(0.9f, 0.6f, 0.3f), new Color(0.4f, 0.75f, 0.45f), new Color(0.75f, 0.45f, 0.85f),
            new Color(0.9f, 0.45f, 0.45f), new Color(0.35f, 0.8f, 0.8f), new Color(0.85f, 0.8f, 0.35f), new Color(0.6f, 0.6f, 0.65f), new Color(0.95f, 0.3f, 0.6f),
        };

        public static string ZoneTitle(ShowroomZone zone) => ZoneTitles[(int)zone];

        [MenuItem("RAUM/SDK Showroom/Build Showroom")]
        public static void Build() => _build(ShowroomCatalog.All(), ShowroomKit.ScenePath, lab: false);

        /// <summary>
        /// The Lab: internal edge-case benches (core project only), its own scene, not in a bundle. Its menu item lives
        /// in the core project's Lab folder (Assets/_Dev/RAUM_SdkTest/Editor/Lab, not deployed), so customers never see it.
        /// </summary>
        public static void BuildLab() => _build(ShowroomCatalog.Lab(), ShowroomKit.LabScenePath, lab: true);

        private static void _build(List<ExhibitSpec> specs, string scenePath, bool lab)
        {
            ShowroomKit.EnsureFolders();

            // Additive + closed at the end: never replaces (or discards changes of) the scenes the user has open; the
            // Showroom scene itself may be open: it is regenerated anyway, so it is replaced (only scene) or closed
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

            _checkIds(specs);

            var extent = _layOut(specs);
            _environment(extent, lab);
            if (!lab) _placeholders();
            _appTestHarness();

            EditorSceneManager.SaveScene(scene, scenePath);
            if (previousActive.IsValid() && previousActive.isLoaded)
            {
                SceneManager.SetActiveScene(previousActive);
                EditorSceneManager.CloseScene(scene, true);
            }

            if (!lab) _bundleDefinition();
            _deleteStalePrefabs(specs);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Showroom] {specs.Count} exhibits built: {scenePath}");
        }

        /// <summary>
        /// Builds the Showroom's bundle "sdkshowroom" for Windows and Android with the project's own bundle pipeline,
        /// using a separate build settings asset next to the Showroom (the project's own build settings stay
        /// untouched). Output: &lt;project&gt;/AssetBundles/SdkShowroom. Builds the Showroom first when it is missing.
        /// Switches the active platform temporarily.
        /// </summary>
        [MenuItem("RAUM/SDK Showroom/Build Showroom Bundles (Windows + Android)")]
        public static void BuildBundles()
        {
            if (AssetDatabase.LoadAssetAtPath<ScriptableObject>(ShowroomKit.DefinitionPath) == null) Build();

            var definition = AssetDatabase.LoadAssetAtPath<ScriptableObject>(ShowroomKit.DefinitionPath);
            if (definition == null)
            {
                Debug.LogError("[Showroom] Bundle definition missing: run Build Showroom first.");
                return;
            }

            var settingsPath = ShowroomKit.Root + "/SdkShowroom_BuildSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(settingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance("AssetBundleBuildSettings");
                if (settings == null)
                {
                    Debug.LogError("[Showroom] AssetBundleBuildSettings type not found.");
                    return;
                }

                AssetDatabase.CreateAsset(settings, settingsPath);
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
            so.FindProperty("overrideTargetDirectory").stringValue = "AssetBundles/SdkShowroom";
            so.FindProperty("addPlatformToFilename").boolValue = true;
            so.FindProperty("useAssetBundleExtension").boolValue = true;
            // Clears only each platform's output folder (AssetBundles/SdkShowroom/sdkshowroom/AssetBundles/<Platform>,
            // AssetBundleBuildSettings._deleteDirectory(outputPath)): files next to it - e.g. sdkshowroom/raum-upload.json,
            // the target of an upload tool - are kept. Never put such files inside the platform folders.
            so.FindProperty("clearDestinationFolder").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();

            var build = settings.GetType().GetMethod("BuildBundles");
            if (build == null)
            {
                Debug.LogError("[Showroom] AssetBundleBuildSettings.BuildBundles() not found.");
                return;
            }

            build.Invoke(settings, null);
            Debug.Log($"[Showroom] Bundles written to {System.IO.Path.GetFullPath("AssetBundles/SdkShowroom")}");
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

        /// <summary>Batch mode: builds the Showroom, then its bundles (Windows + Android), and quits (exit 1 on an exception).</summary>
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

        public static (float width, float depth) Size(ExhibitSpec spec)
        {
            switch (spec.Footprint)
            {
                case ExhibitFootprint.Small: return (0.6f, 0.5f);
                case ExhibitFootprint.Large: return (2.0f, 0.8f);
                case ExhibitFootprint.Wide: return (3.2f, 1.0f);
                case ExhibitFootprint.Floor: return (spec.FloorWidth, spec.FloorDepth);
                default: return (1.2f, 0.6f);
            }
        }

        /// <summary>
        /// Exhibit prefabs of an earlier build whose exhibit no longer exists (merged or removed): deleted, in the zone
        /// folders of the exhibits just built only (a Showroom build never touches the Lab's folder and vice versa).
        /// </summary>
        private static void _deleteStalePrefabs(List<ExhibitSpec> specs)
        {
            var ids = new HashSet<string>(specs.Select(s => s.Id));
            foreach (var zone in specs.Select(s => s.Zone).Distinct())
            {
                var folder = $"{ShowroomKit.PrefabDir}/{zone}";
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (System.IO.Path.GetDirectoryName(path).Replace('\\', '/') != folder) continue;
                    if (ids.Contains(System.IO.Path.GetFileNameWithoutExtension(path))) continue;
                    AssetDatabase.DeleteAsset(path);
                    Debug.Log($"[Showroom] removed the prefab of a former exhibit: {path}");
                }
            }
        }

        private static void _checkIds(List<ExhibitSpec> specs)
        {
            foreach (var group in specs.GroupBy(s => s.Id).Where(g => g.Count() > 1))
                throw new InvalidOperationException($"[Showroom] exhibit id '{group.Key}' is used {group.Count()} times");
        }

        #region Layout

        /// <summary>Places the zones in two columns (even zones left, odd right) and builds every exhibit. Returns the extent.</summary>
        private static Bounds _layOut(List<ExhibitSpec> specs)
        {
            var bounds = new Bounds(Vector3.zero, new Vector3(6f, 0f, 6f));
            var columnZ = new[] { FirstRowZ, FirstRowZ };
            var zonesRoot = new GameObject("Showroom").transform;

            foreach (var zoneGroup in specs.GroupBy(s => s.Zone))
            {
                var zone = zoneGroup.Key;
                var column = (int)zone % 2;
                var side = column == 0 ? -1f : 1f;
                var zoneRoot = new GameObject(ZoneTitle(zone)).transform;
                zoneRoot.SetParent(zonesRoot, false);

                // Rows: fill up to ColumnWidth, walking away from the centre aisle
                var rows = new List<List<ExhibitSpec>> { new List<ExhibitSpec>() };
                var rowWidth = 0f;
                foreach (var spec in zoneGroup)
                {
                    var slot = _slotWidth(spec);
                    if (rowWidth + slot > ColumnWidth && rows[rows.Count - 1].Count > 0)
                    {
                        rows.Add(new List<ExhibitSpec>());
                        rowWidth = 0f;
                    }

                    rows[rows.Count - 1].Add(spec);
                    rowWidth += slot;
                }

                var zoneStartZ = columnZ[column];
                var z = zoneStartZ;
                foreach (var row in rows)
                {
                    // Floor exhibits reach in front of their root (control post, shooting lanes): the row moves back
                    var front = row.Max(s => s.Footprint == ExhibitFootprint.Floor ? s.FloorFront : 0f);
                    var depth = row.Max(s => Size(s).depth);
                    var edge = ColumnInner;
                    foreach (var spec in row)
                    {
                        var slot = _slotWidth(spec);
                        var centreX = side * (edge + slot * 0.5f);
                        edge += slot;
                        var root = _exhibit(spec, zoneRoot, new Vector3(centreX, 0f, z + front));
                        bounds.Encapsulate(root.position + new Vector3(slot * 0.5f * side, 0f, depth + 1f));
                    }

                    z += front + depth + AisleDepth;
                }

                _zoneHeader(zone, zoneRoot, side, zoneStartZ, z - AisleDepth);
                columnZ[column] = z + 0.8f;
            }

            return bounds;
        }

        private static float _slotWidth(ExhibitSpec spec) => Mathf.Max(Size(spec).width, SignMinWidth) + SlotGap;

        /// <summary>Zone floor tint, a header sign at the aisle and a teleport destination in front of the first row.</summary>
        private static void _zoneHeader(ShowroomZone zone, Transform zoneRoot, float side, float startZ, float endZ)
        {
            var color = ZoneColors[(int)zone];
            var width = ColumnWidth + 0.6f;
            var centreX = side * (ColumnInner + width * 0.5f - 0.3f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Zone floor";
            UnityEngine.Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.transform.SetParent(zoneRoot, false);
            floor.transform.localPosition = new Vector3(centreX, 0.003f, (startZ - 2.2f + endZ + 1.6f) * 0.5f);
            floor.transform.localScale = new Vector3(width, 0.004f, endZ - startZ + 3.8f);
            floor.GetComponent<Renderer>().sharedMaterial = ShowroomKit.Material(ShowroomKit.ColorName("Zone", color * 0.45f), color * 0.45f);

            // Header on a post in front of the first row, readable from the spawn; on the plinth line, not in the centre
            // aisle (it left 0.44 m between the two headers; skill Abmasse: 0.80 m body path)
            var header = new GameObject("Zone header").transform;
            header.SetParent(zoneRoot, false);
            header.localPosition = new Vector3(side * 1.6f, 0f, startZ - 0.35f);
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Post";
            UnityEngine.Object.DestroyImmediate(post.GetComponent<Collider>());
            post.transform.SetParent(header, false);
            post.transform.localPosition = new Vector3(0f, 1.1f, 0.05f);
            post.transform.localScale = new Vector3(0.8f, 0.3f, 0.04f);
            post.GetComponent<Renderer>().sharedMaterial = ShowroomKit.Material(ShowroomKit.ColorName("Zone", color), color);
            var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leg.name = "Leg";
            leg.transform.SetParent(header, false);
            leg.transform.localPosition = new Vector3(0f, 0.475f, 0.05f);
            leg.transform.localScale = new Vector3(0.05f, 0.95f, 0.05f);
            leg.GetComponent<Renderer>().sharedMaterial = post.GetComponent<Renderer>().sharedMaterial;
            var title = ShowroomKit.Text(header, "Title", new Vector3(0f, 1.1f, 0f), 0.0055f);
            title.text = ZoneTitle(zone);

            var teleportPrefab = ShowroomKit.SpawnerPrefab("Spawner_TeleportDestination");
            if (teleportPrefab != null)
            {
                var teleport = (GameObject)PrefabUtility.InstantiatePrefab(teleportPrefab, zoneRoot);
                teleport.name = "Teleport " + ZoneTitle(zone);
                teleport.transform.SetPositionAndRotation(new Vector3(side * 3.5f, 0f, startZ - 1.8f), Quaternion.identity);
            }
        }

        #endregion

        #region Exhibit

        private static Transform _exhibit(ExhibitSpec spec, Transform parent, Vector3 position)
        {
            var (width, depth) = Size(spec);
            var root = new GameObject(spec.Title).transform;
            root.SetParent(parent, false);
            root.position = position;

            var ctx = new ExhibitBuilder(spec, root, width, depth);
            if (spec.Footprint == ExhibitFootprint.Floor)
            {
                ctx.Post = _post(root, width);
            }
            else
            {
                var plinth = ctx.Shape("Plinth", PrimitiveType.Cube, new Vector3(0f, (ExhibitBuilder.TopHeight - 0.01f) * 0.5f, depth * 0.5f),
                    new Vector3(width, ExhibitBuilder.TopHeight - 0.01f, depth), new Color(0.42f, 0.43f, 0.46f));
                plinth.AddComponent<BoxCollider>(); // solid: things put down stay on it
            }

            _sign(ctx);

            try
            {
                spec.Build?.Invoke(ctx);
            }
            catch (Exception e)
            {
                Debug.LogException(new Exception($"[Showroom] exhibit '{spec.Id}' failed to build", e));
                ctx.Text("Build error", ctx.OnTop(0f, depth * 0.5f, 0.3f), "BUILD ERROR\n" + e.Message, 0.004f);
            }

            if (spec.HasReset) _reset(ctx);
            _toggleLamps(ctx);
            _captionLights(ctx);

            var prefabFolder = $"{ShowroomKit.PrefabDir}/{spec.Zone}";
            System.IO.Directory.CreateDirectory(prefabFolder);
            PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject, $"{prefabFolder}/{spec.Id}.prefab", InteractionMode.AutomatedAction);
            return root;
        }

        /// <summary>Control post of a Floor exhibit: front left, 0.9 m wide; its transform sits on the top surface.</summary>
        private static Transform _post(Transform root, float width)
        {
            var anchor = new GameObject("Control post").transform;
            anchor.SetParent(root, false);
            anchor.localPosition = new Vector3(-width * 0.5f + 0.55f, ExhibitBuilder.TopHeight, -0.3f);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Post";
            body.transform.SetParent(anchor, false);
            body.transform.localPosition = new Vector3(0f, -(ExhibitBuilder.TopHeight - 0.01f) * 0.5f, 0f);
            body.transform.localScale = new Vector3(0.9f, ExhibitBuilder.TopHeight - 0.01f, 0.3f);
            body.GetComponent<Renderer>().sharedMaterial = ShowroomKit.Material("Paint_Post", new Color(0.42f, 0.43f, 0.46f));
            return anchor;
        }

        /// <summary>
        /// The sign behind the plinth, read at a glance: the title (the goal), DO = the Try sentences as numbered steps,
        /// SEE = what happens (Expect), each behind a coloured label. How it is built (Built with, Check by hand)
        /// is on the back of the board, for the creator; the front only points to it.
        /// </summary>
        private static void _sign(ExhibitBuilder ctx)
        {
            // Capped: on a very wide sign (rooms, rides) the lines get too long to read
            var width = Mathf.Clamp(ctx.Width, SignMinWidth, SignMaxWidth);
            var signPosition = new Vector3(0f, ctx.Spec.SignTop, ctx.Depth + 0.12f);
            _sign(ctx, "Sign", ctx.Root, signPosition, width, ctx.Spec.SignTop, true);
            // A large Floor exhibit's sign stands at its far end, metres from the control post: the post gets its own,
            // without the back, right behind its buttons (not where the big sign is close — it would only hide it)
            if (ctx.Post != null && Vector2.Distance(new Vector2(signPosition.x, signPosition.z),
                    new Vector2(ctx.Post.localPosition.x, ctx.Post.localPosition.z)) > PostSignMinDistance)
                _sign(ctx, "Post sign", ctx.Post, new Vector3(0f, PostSignHeight, 0.19f), PostSignWidth, PostSignHeight, false);
        }

        /// <summary>One sign board: origin = its top edge, <paramref name="legHeight"/> down to what it stands on.</summary>
        private static void _sign(ExhibitBuilder ctx, string name, Transform parent, Vector3 localPosition, float width, float legHeight, bool withBack)
        {
            var spec = ctx.Spec;
            var signTop = legHeight;
            // The sign's origin is the board's top edge; the board grows downward with the text
            var sign = new GameObject(name).transform;
            sign.SetParent(parent, false);
            sign.localPosition = localPosition;

            var left = -width * 0.5f + 0.06f;
            int Chars(float columnWidth, float size) => Mathf.FloorToInt(columnWidth / (size * 3.05f));
            float Height(TextMesh mesh) => mesh.text.Split('\n').Length * mesh.characterSize * LineFactor;

            var y = -0.05f;
            var title = ShowroomKit.Text(sign, "Title", new Vector3(left, y, 0f), TitleSize, TextAnchor.UpperLeft);
            title.text = ShowroomKit.Wrap(spec.Title, Mathf.FloorToInt((width - 0.12f) / (TitleSize * 3.3f)));
            title.fontStyle = FontStyle.Bold;
            y -= Height(title) + 0.03f;

            // DO / SEE rows: a coloured label in its own column, the text beside it
            var textLeft = left + SignLabelColumn;
            var textChars = Chars(width - 0.12f - SignLabelColumn, BodySize);
            void Row(string name, string label, Color labelColor, string body, Color bodyColor)
            {
                if (string.IsNullOrEmpty(body)) return;
                var tag = ShowroomKit.Text(sign, name + " label", new Vector3(left, y, 0f), BodySize, TextAnchor.UpperLeft);
                tag.text = label;
                tag.fontStyle = FontStyle.Bold;
                tag.color = labelColor;
                var text = ShowroomKit.Text(sign, name, new Vector3(textLeft, y, 0f), BodySize, TextAnchor.UpperLeft);
                text.text = body;
                text.color = bodyColor;
                y -= Height(text) + 0.025f;
            }

            Row("Do", "DO", new Color(1f, 0.8f, 0.3f), _steps(spec.Try, textChars), Color.white);
            Row("See", "SEE", new Color(0.45f, 0.9f, 0.55f), ShowroomKit.Wrap(spec.Expect, textChars), new Color(0.8f, 0.88f, 0.84f));

            var height = -y + 0.02f;
            if (withBack)
            {
                var hint = ShowroomKit.Text(sign, "Back hint", new Vector3(left, y, 0f), HowSize, TextAnchor.UpperLeft);
                hint.text = "How it is built: on the back of this sign";
                hint.color = new Color(0.55f, 0.6f, 0.68f);
                height = -y + Height(hint) + 0.04f;
                height = Mathf.Max(height, _back(sign, spec, width, left, Chars));
            }

            _board(sign, "Board", width, 0f, height);
            // Keep the board above the plinth (long texts on a low sign)
            if (withBack && signTop - height < ExhibitBuilder.TopHeight + 0.05f && spec.Footprint != ExhibitFootprint.Floor)
                Debug.LogWarning($"[Showroom] exhibit '{spec.Id}': the sign reaches down to the plinth — shorten its texts.");
            _signFrame(sign, spec, width, signTop);
        }

        /// <summary>How it is built, on the back of the board; returns the height it needs.</summary>
        private static float _back(Transform sign, ExhibitSpec spec, float width, float left, Func<float, float, int> chars)
        {
            // Read from behind: its own frame turned 180 degrees, so its -X is the reader's left
            var back = new GameObject("Back").transform;
            back.SetParent(sign, false);
            back.localPosition = new Vector3(0f, 0f, 0.06f);
            back.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var how = ShowroomKit.Text(back, "How it is built", new Vector3(left, -0.05f, 0f), BackSize, TextAnchor.UpperLeft);
            var howText = new System.Text.StringBuilder("How it is built: " + spec.Title + "\n");
            foreach (var (label, text) in new[] { ("Built with:", spec.BuiltWith), ("Check by hand:", spec.ManualCheck) })
                if (!string.IsNullOrEmpty(text)) howText.Append(ShowroomKit.Wrap(label + "  " + text, chars(width - 0.12f, BackSize))).Append('\n');
            how.text = howText.ToString().TrimEnd('\n');
            how.color = new Color(0.78f, 0.82f, 0.88f);
            return 0.05f + how.text.Split('\n').Length * BackSize * LineFactor + 0.05f;
        }

        /// <summary>The zone stripe on top and two legs <paramref name="signTop"/> down.</summary>
        private static void _signFrame(Transform sign, ExhibitSpec spec, float width, float signTop)
        {
            var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stripe.name = "Zone stripe";
            UnityEngine.Object.DestroyImmediate(stripe.GetComponent<Collider>());
            stripe.transform.SetParent(sign, false);
            stripe.transform.localPosition = new Vector3(0f, -0.012f, 0.005f);
            stripe.transform.localScale = new Vector3(width, 0.024f, 0.01f);
            var zoneColor = ZoneColors[(int)spec.Zone];
            stripe.GetComponent<Renderer>().sharedMaterial = ShowroomKit.Material(ShowroomKit.ColorName("Zone", zoneColor), zoneColor);

            // Legs down to the floor behind the plinth
            foreach (var x in new[] { -width * 0.5f + 0.03f, width * 0.5f - 0.03f })
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leg.name = "Leg";
                UnityEngine.Object.DestroyImmediate(leg.GetComponent<Collider>());
                leg.transform.SetParent(sign, false);
                leg.transform.localPosition = new Vector3(x, -signTop * 0.5f, 0.04f);
                leg.transform.localScale = new Vector3(0.03f, signTop, 0.03f);
                leg.GetComponent<Renderer>().sharedMaterial = ShowroomKit.Material("Paint_Post", new Color(0.42f, 0.43f, 0.46f));
            }
        }

        /// <summary>
        /// Every networked Toggle button gets a small pilot lamp right behind it (Active When On): a pressed toggle looks
        /// like an unpressed one, so without it nobody sees whether Lock, Close or the switch is on. A local toggle
        /// (Networked off) gets none — its state differs per device and the lamp would tell others the wrong thing.
        /// </summary>
        private static void _toggleLamps(ExhibitBuilder ctx)
        {
            foreach (var button in ctx.Root.GetComponentsInChildren<InteractiveButton>(true))
            {
                if (button.mode != InteractiveButtonMode.Toggle || !button.networked) continue;
                var t = button.transform;
                // A lamp of its own right next to it already shows the state (combine-conditions "Cover open")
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

        /// <summary>
        /// Every indicator light ("… light" with a socket) that has no caption gets its name as one ("Top light" → "Top"):
        /// a light nobody can read means nothing to a first-time visitor.
        /// </summary>
        private static void _captionLights(ExhibitBuilder ctx)
        {
            var texts = ctx.Root.GetComponentsInChildren<TextMesh>(true);
            foreach (var t in ctx.Root.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.EndsWith(" light", StringComparison.OrdinalIgnoreCase) || t.parent == null) continue;
                if (t.parent.Find(t.name + " socket") == null) continue;
                // Captioned already: a caption by its name, or any text right above it
                if (texts.Any(x => x.name == t.name + " caption" ||
                                   (x.transform.position - (t.position + Vector3.up * 0.075f)).sqrMagnitude < 0.06f * 0.06f)) continue;

                var label = t.name.Substring(0, t.name.Length - " light".Length).Trim();
                if (label.Length == 0) continue;
                ctx.Caption(t, label);
            }
        }

        /// <summary>
        /// The Try text as steps: one sentence per step, numbered when there are several, wrapped with a hanging indent.
        /// </summary>
        private static string _steps(string text, int chars)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var sentences = System.Text.RegularExpressions.Regex.Split(text.Trim(), @"(?<=[.!?])\s+(?=[A-Z0-9'""])");
            if (sentences.Length == 1) return ShowroomKit.Wrap(text.Trim(), chars);

            var result = new System.Text.StringBuilder();
            for (var i = 0; i < sentences.Length; i++)
            {
                var number = (i + 1) + ".  ";
                var lines = ShowroomKit.Wrap(sentences[i], chars - number.Length).Split('\n');
                for (var l = 0; l < lines.Length; l++) result.Append(l == 0 ? number : "     ").Append(lines[l]).Append('\n');
            }

            return result.ToString().TrimEnd('\n');
        }

        /// <summary>A dark sign board below the sign's top edge: <paramref name="top"/> down from it, <paramref name="height"/> high.</summary>
        private static void _board(Transform sign, string name, float width, float top, float height)
        {
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = name;
            UnityEngine.Object.DestroyImmediate(board.GetComponent<Collider>());
            board.transform.SetParent(sign, false);
            board.transform.localPosition = new Vector3(0f, -top - height * 0.5f, 0.02f);
            board.transform.localScale = new Vector3(width, height, 0.02f);
            board.GetComponent<Renderer>().sharedMaterial = ShowroomKit.Material("Paint_Sign", new Color(0.13f, 0.16f, 0.22f));
        }

        /// <summary>Reset Area on the exhibit root + a Reset button (plinth front right, or on the control post).</summary>
        private static void _reset(ExhibitBuilder ctx)
        {
            ctx.Add<ResetArea>(ctx.Root.gameObject);
            var position = ctx.Post != null ? ctx.OnPost(0.33f) : ctx.OnTop(ctx.Width * 0.5f - 0.07f, 0.08f);
            var button = ctx.Button("Reset", position, InteractiveButtonMode.Button, new Color(0.55f, 0.55f, 0.6f), "Reset");
            Wire.Call(button.OnClicked, ctx.Root.GetComponent<ResetArea>().ResetAll);
        }

        #endregion

        #region Environment

        private static void _environment(Bounds extent, bool lab)
        {
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Floor over the whole showroom incl. the placeholders behind the spawn
            var min = extent.min - new Vector3(2f, 0f, 9f);
            var max = extent.max + new Vector3(2f, 0f, 2f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.position = new Vector3((min.x + max.x) * 0.5f, -0.05f, (min.z + max.z) * 0.5f);
            floor.transform.localScale = new Vector3(max.x - min.x, 0.1f, max.z - min.z);
            floor.GetComponent<Renderer>().sharedMaterial = ShowroomKit.Material("Paint_Floor", new Color(0.28f, 0.28f, 0.3f));

            // Voices everywhere (README R6, skill R-4.14: the location-wide zone, Low; without it nobody hears anybody).
            // Over the whole floor, -5 m to +25 m like the scene frame; the voice exhibits' own "whole location" boxes
            // share its Voice Group, so they are the same room
            var voice = new GameObject("Voice Zone - whole Showroom");
            var voiceZone = ShowroomKit.Add<VoiceZone>(voice);
            voiceZone.size = new Vector3(max.x - min.x, 30f, max.z - min.z);
            voiceZone.center = new Vector3((min.x + max.x) * 0.5f, 10f, (min.z + max.z) * 0.5f);
            voiceZone.voiceGroup = "showroom-location";
            voiceZone.priority = VoicePriority.Low;

            var spawnPrefab = ShowroomKit.SpawnerPrefab("Spawner_SpawnPoint");
            if (spawnPrefab != null)
            {
                var spawn = (GameObject)PrefabUtility.InstantiatePrefab(spawnPrefab);
                spawn.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            else Debug.LogWarning("[Showroom] Spawner_SpawnPoint not found — deploy the SDK first.");

            if (lab) return;

            // Overview at the spawn: what the Showroom is, the zones left and right of the centre aisle
            // Left of the centre aisle, turned to the spawn: straight ahead stays free to see the zone headers
            var overview = new GameObject("Overview").transform;
            overview.position = new Vector3(-1.5f, 0f, 1.3f);
            overview.rotation = Quaternion.LookRotation(new Vector3(overview.position.x, 0f, overview.position.z), Vector3.up);
            var title = ShowroomKit.Text(overview, "Title", new Vector3(-0.62f, 2.05f, 0f), 0.0085f, TextAnchor.UpperLeft);
            title.text = "RAUM SDK Showroom";
            title.fontStyle = FontStyle.Bold;
            var intro = ShowroomKit.Text(overview, "Intro", new Vector3(-0.62f, 1.97f, 0f), 0.0045f, TextAnchor.UpperLeft);
            intro.text = ShowroomKit.Wrap("Every exhibit is one thing you can build. Its sign says what to try and what should happen; the small board below it says how it is built. Its prefab is yours to copy. A glowing frame marks a place for a part. Things you let go stay where they are, as everywhere in RAUM: Reset puts them back.", 62);
            var leftColumn = ShowroomKit.Text(overview, "Left", new Vector3(-0.62f, 1.73f, 0f), 0.0055f, TextAnchor.UpperLeft);
            var rightColumn = ShowroomKit.Text(overview, "Right", new Vector3(0.05f, 1.73f, 0f), 0.0055f, TextAnchor.UpperLeft);
            leftColumn.text = string.Join("\n", ZoneTitles.Take(8).Where((_, i) => i % 2 == 0).Select(t => "← " + t));
            rightColumn.text = string.Join("\n", ZoneTitles.Take(8).Where((_, i) => i % 2 == 1).Select(t => t + " →"));
            var behind = ShowroomKit.Text(overview, "Behind", new Vector3(-0.62f, 1.48f, 0f), 0.0045f, TextAnchor.UpperLeft);
            behind.text = "Behind you: the standard RAUM placeholders (tools, seats, media).";
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Board";
            UnityEngine.Object.DestroyImmediate(board.GetComponent<Collider>());
            board.transform.SetParent(overview, false);
            board.transform.localPosition = new Vector3(0f, 1.765f, 0.02f);
            board.transform.localScale = new Vector3(1.4f, 0.67f, 0.02f);
            board.GetComponent<Renderer>().sharedMaterial = ShowroomKit.Material("Paint_Sign", new Color(0.13f, 0.16f, 0.22f));
        }

        /// <summary>
        /// Standard ToolFactory spawners behind the spawn, each facing it (some only appear when the workspace enables them).
        /// Anchor heights as in a RAUM location (skill R-3.4): Toolbox 1.00 m, Archive 0.41 m, Workspace Poster 1.10 m.
        /// The tool Plus and the basketball pole need room for what they spawn: their own bays (<see cref="_bays"/>).
        /// </summary>
        private static void _placeholders()
        {
            (string prefab, float width, float height, bool frontIsBack)[] spawners =
            {
                ("Spawner_ToolBox", 0.6f, 1.0f, false), ("Spawner_MediaMenu", 0.4f, 1.2f, true),
                ("Spawner_MusicStation", 0.7f, 0f, false), ("Spawner_MusicStationDouble", 1.3f, 0f, false), ("Spawner_MusicSpeaker", 0.5f, 1.2f, false),
                ("Spawner_WeatherStation", 0.8f, 0f, false), ("Spawner_Chair", 0.8f, 0f, false), ("Spawner_ChairLounge", 0.9f, 0f, false),
                ("Spawner_Bin", 0.5f, 0f, false), ("Spawner_Woolknot", 0.5f, 0f, false), ("Spawner_Ladder", 0.8f, 0f, false),
                ("Spawner_CameraPanel", 0.9f, 1.3f, true), ("Spawner_BrandingLogo", 0.7f, 1.8f, false), ("Spawner_WorkspacePoster", 1.6f, 1.1028f, true),
                ("Spawner_Billboard", 0.9f, 1.4f, true), ("Spawner_BuildVersion", 0.9f, 1.7f, true), ("Spawner_TeleportDestination", 1.1f, 0f, false),
                ("Spawner_SnapDropZone", 0.6f, 1.0f, false), ("Spawner_Archiv", 3.2f, 0.4121f, false),
            };

            var root = new GameObject("RAUM placeholders (behind the spawn)").transform;
            var rows = new List<List<(string prefab, float width, float height, bool frontIsBack)>> { new List<(string, float, float, bool)>() };
            var rowWidth = 0f;
            foreach (var entry in spawners)
            {
                if (rowWidth + entry.width > 9f && rows[rows.Count - 1].Count > 0)
                {
                    rows.Add(new List<(string, float, float, bool)>());
                    rowWidth = 0f;
                }

                rows[rows.Count - 1].Add(entry);
                rowWidth += entry.width;
            }

            for (var r = 0; r < rows.Count; r++)
            {
                var z = -2.5f - r * 2.5f;
                var x = -rows[r].Sum(e => e.width) * 0.5f;
                foreach (var e in rows[r])
                {
                    var position = new Vector3(x + e.width * 0.5f, e.height, z);
                    x += e.width;
                    var prefab = ShowroomKit.SpawnerPrefab(e.prefab);
                    if (prefab == null) continue;

                    var toSpawn = new Vector3(-position.x, 0f, -position.z).normalized;
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                    instance.transform.SetPositionAndRotation(position, Quaternion.LookRotation(e.frontIsBack ? -toSpawn : toSpawn, Vector3.up));
                    _placeholderTag(root, e.prefab, position, toSpawn);
                }
            }

            _bays(root);
        }

        private static void _placeholderTag(Transform root, string prefab, Vector3 position, Vector3 toSpawn, string text = null)
        {
            var tag = ShowroomKit.Text(root, prefab + " tag", new Vector3(position.x, 0.25f, position.z) + toSpawn * 0.45f, 0.0035f);
            tag.text = text ?? prefab.Replace("Spawner_", "");
            tag.transform.rotation = Quaternion.LookRotation(-toSpawn, Vector3.up);
        }

        /// <summary>
        /// Placeholders with room for what they spawn, away from the rows (skill R-3.8: keep the space free, nothing may
        /// cut through). A wall Plus 1 cm in front of a wall at 1.055 m and a floor Plus at 0.005 m lying flat (RotX -90,
        /// R-3.4 / R-3.6), each offering the default Wall / Floor tools of a Custom Location (R-3.3) — a Display L is
        /// 6.4 m wide, a Stage 8.3 m. The basketball pole needs free space in front of it.
        /// </summary>
        private static void _bays(Transform root)
        {
            var plus = ShowroomKit.SpawnerPrefab("Spawner_ToolSpawner");
            if (plus != null)
            {
                // Wall Plus: left, at the back, facing the room (+Z), on its own wall
                var wallPosition = new Vector3(-10f, 1.055f, -11.4f);
                var backing = GameObject.CreatePrimitive(PrimitiveType.Cube);
                backing.name = "Wall for the wall Plus";
                backing.transform.SetParent(root, false);
                backing.transform.position = new Vector3(wallPosition.x, 1.3f, wallPosition.z - 0.06f);
                backing.transform.localScale = new Vector3(3f, 2.6f, 0.1f);
                backing.GetComponent<Renderer>().sharedMaterial = ShowroomKit.Material("Paint_Post", new Color(0.42f, 0.43f, 0.46f));
                _toolPlus(root, plus, "Tool Plus (wall)", wallPosition, Quaternion.identity, wall: true);
                _placeholderTag(root, "Spawner_ToolSpawner wall", wallPosition, Vector3.forward, "ToolSpawner (wall)");

                // Floor Plus: right, flat on the floor, its use side towards the spawn
                var floorPosition = new Vector3(10f, 0.005f, -6f);
                var toSpawn = new Vector3(-floorPosition.x, 0f, -floorPosition.z).normalized;
                var yaw = Quaternion.LookRotation(toSpawn, Vector3.up).eulerAngles.y;
                _toolPlus(root, plus, "Tool Plus (floor)", floorPosition, Quaternion.Euler(-90f, yaw, 0f), wall: false);
                _placeholderTag(root, "Spawner_ToolSpawner floor", floorPosition, toSpawn, "ToolSpawner (floor)");
            }

            // Basketball pole: left, facing away from the spawn, 6 m free in front of it
            var pole = ShowroomKit.SpawnerPrefab("Spawner_Game_Basketball_Pole");
            if (pole != null)
            {
                var position = new Vector3(-10f, 0f, -3f);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(pole, root);
                instance.transform.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.back, Vector3.up));
                _placeholderTag(root, "Spawner_Game_Basketball_Pole", position, Vector3.back);
            }
        }

        private static void _toolPlus(Transform root, GameObject prefab, string name, Vector3 position, Quaternion rotation, bool wall)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            instance.name = name;
            instance.transform.SetPositionAndRotation(position, rotation);
            var selector = instance.GetComponent<_App.AppAssets.Tools.ToolFactory.ToolSelectorSpawner>();
            if (selector == null) return;

            // Tool selection panels are configured in RAUM by their Id (Check: tool-selector-no-id), one per Plus
            selector.id = wall ? "showroom-tools-wall" : "showroom-tools-floor";
            selector.overrideToolConfig = true;
            var wallTools = new[] { ToolEnum.Canvas, ToolEnum.Blox, ToolEnum.Display, ToolEnum.Worldmap, ToolEnum.Shelf, ToolEnum.Persona };
            var floorTools = new[] { ToolEnum.Tablesmall, ToolEnum.Tablemedium, ToolEnum.Tablelarge, ToolEnum.Taskdesk, ToolEnum.Stage3d, ToolEnum.LearnPod };
            for (var i = 0; i < selector.toolList.Length; i++)
                selector.toolList[i].isActive = Array.IndexOf(wall ? wallTools : floorTools, selector.toolList[i].toolType) >= 0;
            PrefabUtility.RecordPrefabInstancePropertyModifications(selector);
        }

        /// <summary>Core project only: joins a Photon test room in play mode, a camera, the ToolFactory (not in bundles).</summary>
        private static void _appTestHarness()
        {
            var testConnect = ShowroomKit.FindType("PhotonTestConnect");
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

        /// <summary>The Showroom's bundle definition (bundle "sdkshowroom"): build it like any location to try it in RAUM.</summary>
        private static void _bundleDefinition()
        {
            var definitionPath = ShowroomKit.DefinitionPath;
            var definition = AssetDatabase.LoadAssetAtPath<ScriptableObject>(definitionPath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance("AssetBundleDefinition");
                if (definition == null)
                {
                    Debug.LogWarning("[Showroom] AssetBundleDefinition type not found — create the bundle definition manually.");
                    return;
                }

                AssetDatabase.CreateAsset(definition, definitionPath);
            }

            var so = new SerializedObject(definition);
            so.FindProperty("bundleName").stringValue = ShowroomKit.BundleName;
            so.FindProperty("sceneAsset").stringValue = AssetDatabase.AssetPathToGUID(ShowroomKit.ScenePath);
            so.FindProperty("assetPath").stringValue = ShowroomKit.ScenePath;
            so.FindProperty("includeInBuild").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
        }

        #endregion
    }
}
