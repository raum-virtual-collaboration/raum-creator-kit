using System.Collections.Generic;
using System.Linq;
using _App.AppAssets.Tools.ToolFactory;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// "RAUM Building Blocks": one place to add RAUM spawners to a location, add RAUM components to objects (with a
    /// link to their README section), see what the open scenes contain and check a scene before building.
    /// Tabs: Location, Interaction, In Scene, Check. Uses only public SDK API.
    /// </summary>
    internal class RaumBuildingBlocksWindow : EditorWindow
    {
        private struct Block
        {
            public string Group;
            public string Prefab;
            public string Description;
            // Product name from the RAUM tools & features list; null = no product name, the prefab name is shown
            public string Title;

            public Block(string group, string prefab, string description, string title = null)
            {
                Group = group;
                Prefab = prefab;
                Description = description;
                Title = title;
            }

            public string Label => Title ?? Prefab.Replace("Spawner_", "").Replace("_", " ");
        }

        // Same texts and names as README §6
        private static readonly Block[] Blocks =
        {
            new Block("Basics", "Spawner_SpawnPoint", "Where people appear when they enter."),
            new Block("Basics", "Spawner_TeleportDestination", "A place to teleport to: stand point, seat (Adjust To Seated) or in-scene teleporter (move Teleport Destination elsewhere)."),
            new Block("Tools", "Spawner_ToolBox", "Four grabbable hand tools (config): Pen (3D drawing), Bebber Block (sticky notes), Laser Pointer, Camera (snapshots/selfies). No individual placeholder per hand tool.", "Tool Box"),
            new Block("Tools", "Spawner_ToolSpawner", "Tool selection panel (wall/floor) — place Display (video, slides, web browser, screen share, AirCursor), Canvas Board (Kanban, SWOT, Business Model, …), Blox, 3D Stage, Smart Desk (Space Grid), Smart Pod, Tables, Shelf, World Map, Persona, Platforms, Stairs.", "Plus"),
            new Block("Furniture", "Spawner_Chair", "Chair (depends on the workspace configuration: chairs)."),
            new Block("Furniture", "Spawner_ChairLounge", "Lounge chair."),
            new Block("Furniture", "Spawner_Bin", "Drop objects in to remove them - keeps a saved workspace tidy.", "Bin"),
            new Block("Furniture", "Spawner_Ladder", "Ladder."),
            new Block("Media", "Spawner_Billboard", "Image/media panel with content set up in RAUM (Id)."),
            new Block("Media", "Spawner_MediaMenu", "Compact media menu (wall/table): browse and place images, photos, 3D models, symbols and workspace Wormholes from the library."),
            new Block("Media", "Spawner_WorkspacePoster", "The workspace's cover, title and description as a sign: people see where they are.", "Workspace Poster"),
            new Block("Media", "Spawner_Archiv", "Cabinet with drawers for own uploads, team assets, 3D models, symbols, photos and Wormholes: open a drawer and place into the room.", "Archive"),
            new Block("Media", "Spawner_CameraPanel", "Camera operator desk (PC VR): save angles, switch, output for recording or streaming.", "Broadcast Panel"),
            new Block("Audio", "Spawner_MusicStation", "Shared music player: everyone hears the same track at their own volume.", "Music Box"),
            new Block("Audio", "Spawner_MusicStationDouble", "Shared music player, double.", "Music Box Double"),
            new Block("Audio", "Spawner_MusicSpeaker", "Speaker for the music."),
            new Block("Extras", "Spawner_BrandingLogo", "The workspace's logo."),
            new Block("Extras", "Spawner_BuildVersion", "App version display (testing)."),
            new Block("Extras", "Spawner_WeatherStation", "Outside weather, local time and sun position, or a chosen atmosphere.", "Weather Station"),
            new Block("Extras", "Spawner_Woolknot", "Yarn ball to toss and pass: an ice breaker for warm-ups and breaks.", "Wool Ball"),
            new Block("Extras", "Spawner_Game_Basketball_Pole", "Shoot hoops: a short movement break between work phases.", "Basket Ball Court"),
            new Block("Grab & place", "Spawner_SnapDropZone", "A place where grabbed objects snap in. Events On Snapped / On Unsnapped."),
        };

        /// <summary>Product names for the In Scene tab, by spawner class (same names as the blocks above).</summary>
        private static readonly Dictionary<string, string> SpawnerTitles = new Dictionary<string, string>
        {
            { "ToolBoxSpawner", "Tool Box" },
            { "ToolSelectorSpawner", "Plus" },
            { "BinSpawner", "Bin" },
            { "WorkspacePosterSpawner", "Workspace Poster" },
            { "ArchiveSpawner", "Archive" },
            { "CameraPanelSpawner", "Broadcast Panel" },
            { "MusicStationSpawner", "Music Box" },
            { "MusicStationDoubleSpawner", "Music Box Double" },
            { "WeatherStationSpawner", "Weather Station" },
            { "WoolKnotSpawner", "Wool Ball" },
            { "GameBasketballSpawner", "Basket Ball Court" },
        };

        private const float TileWidth = 92f;
        private const float TileHeight = 104f;

        private const int TabLocation = 0;
        private const int TabInteraction = 1;
        private const int TabInScene = 2;
        private const int TabCheck = 3;
        private static readonly string[] Tabs = { "Location", "Interaction", "In Scene", "Check" };

        [SerializeField] private int tab;
        [SerializeField] private string search = "";
        [SerializeField] private string componentSearch = "";
        [SerializeField] private string sceneSearch = "";
        [SerializeField] private bool showLocation = true;
        [SerializeField] private bool showContent = true;
        [SerializeField] private bool showErrors = true;
        [SerializeField] private bool showWarnings = true;
        [SerializeField] private bool showInfo = true;

        private Vector2 _scroll;
        private readonly Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>();
        private readonly HashSet<string> _collapsed = new HashSet<string>();
        private List<SdkFinding> _findings;
        private Dictionary<GameObject, int> _findingsPerObject;
        private GameObject _checkFocus;
        private SceneContent _content;
        private string _dragCandidate;
        private Vector2 _mouseDownPosition;

        [MenuItem("RAUM/Building Blocks", priority = 0)]
        private static void Open()
        {
            var window = GetWindow<RaumBuildingBlocksWindow>();
            window.titleContent = new GUIContent("RAUM Building Blocks");
            window.minSize = new Vector2(330f, 300f);
        }

        private void OnEnable()
        {
            _loadPrefabs();
            EditorSceneManager.sceneOpened += _onSceneChanged;
            EditorSceneManager.sceneClosed += _onSceneClosed;
        }

        private void OnDisable()
        {
            EditorSceneManager.sceneOpened -= _onSceneChanged;
            EditorSceneManager.sceneClosed -= _onSceneClosed;
        }

        private void _onSceneChanged(Scene scene, OpenSceneMode mode) => _markStale();
        private void _onSceneClosed(Scene scene) => _markStale();

        // The rules scan the whole scene (SDK-164): a hierarchy change only marks the last result as out of date. It is
        // re-run when the Check tab is open (OnGUI, at most once per second), on "Run checks", and once after the window
        // opens; on the other tabs the last result stays and the Check tab shows a "re-run" badge.
        private void OnHierarchyChange()
        {
            var becameStale = _markStale();
            if (tab == TabCheck || tab == TabInScene || becameStale) Repaint();
        }

        // The Interaction tab's Add buttons depend on the selection
        private void OnSelectionChange()
        {
            if (tab == TabInteraction) Repaint();
        }

        /// <summary>The scene changed: the scene content is collected again when needed, the findings are kept but out of date. True when they just became so.</summary>
        private bool _markStale()
        {
            _content = null;
            if (_findings == null || _stale) return false;

            _stale = true;
            return true;
        }

        private void _loadPrefabs()
        {
            _prefabs.Clear();
            foreach (var guid in AssetDatabase.FindAssets("Spawner_ t:Prefab"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (!_prefabs.ContainsKey(name)) _prefabs[name] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
        }

        private void OnGUI()
        {
            tab = Mathf.Clamp(tab, 0, Tabs.Length - 1);

            // Run the checks once for the tab badge, then only while the Check tab is open after a change (at most once per
            // second); any other tab keeps the last result and shows a "re-run" badge. "Run checks" always runs.
            var wanted = _findings == null || (_stale && tab == TabCheck);
            if (wanted && EditorApplication.timeSinceStartup - _lastRun > 1.0) _runChecks();
            else if (wanted) EditorApplication.delayCall += Repaint;

            var newTab = GUILayout.Toolbar(tab, _tabContents(), GUILayout.Height(24f));
            if (newTab != tab)
            {
                tab = newTab;
                _content = null;
                if (tab != TabCheck) _checkFocus = null;
                else if (_stale) Repaint();   // opening Check brings the out-of-date result up to date
            }

            EditorGUILayout.Space(4f);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            switch (tab)
            {
                case TabLocation: _drawLocation(); break;
                case TabInteraction: _drawInteraction(); break;
                case TabInScene: _drawInScene(); break;
                default: _drawCheck(); break;
            }
            EditorGUILayout.EndScrollView();
        }

        #region Location

        private void _drawLocation()
        {
            EditorGUILayout.HelpBox("Drag a block into the Scene view (it lands on the surface under the mouse) or click it to " +
                                    "place it at the center of the Scene view. RAUM puts the real tool there at runtime.", MessageType.None);
            search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);
            EditorGUILayout.Space(4f);

            var needsRepaint = false;
            foreach (var group in Blocks.Select(b => b.Group).Distinct())
            {
                var blocks = Blocks.Where(b => b.Group == group && _matches(b)).ToList();
                if (blocks.Count == 0) continue;
                if (!_foldout(group, group)) continue;

                var perRow = Mathf.Max(1, Mathf.FloorToInt((position.width - 24f) / (TileWidth + 4f)));
                for (var i = 0; i < blocks.Count; i += perRow)
                {
                    EditorGUILayout.BeginHorizontal();
                    for (var j = i; j < Mathf.Min(i + perRow, blocks.Count); j++) needsRepaint |= _drawTile(blocks[j]);
                    GUILayout.FlexibleSpace();
                    EditorGUILayout.EndHorizontal();
                }

                EditorGUILayout.Space(6f);
            }

            if (needsRepaint) Repaint();

            var placed = _inLoadedScenes<ToolSpawnerBase>().Count;
            if (placed > 0 && GUILayout.Button($"{placed} spawners in the open scenes — see In Scene", EditorStyles.linkLabel))
                tab = TabInScene;
        }

        private bool _matches(Block block) => _matches(search, block.Label, block.Prefab, block.Description, block.Group);

        /// <summary>True when the search term is empty or any of the texts contains it (case-insensitive).</summary>
        private static bool _matches(string searchTerm, params string[] texts)
        {
            if (string.IsNullOrWhiteSpace(searchTerm)) return true;
            var term = searchTerm.Trim();
            return texts.Any(t => t != null && t.IndexOf(term, System.StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>A foldout header whose open state is kept in _collapsed under the key.</summary>
        private bool _foldout(string key, string label)
        {
            var open = !_collapsed.Contains(key);
            var nowOpen = EditorGUILayout.Foldout(open, label, true, EditorStyles.foldoutHeader);
            if (nowOpen != open)
            {
                if (nowOpen) _collapsed.Remove(key);
                else _collapsed.Add(key);
            }

            return nowOpen;
        }

        /// <summary>Returns true while the preview image is still loading.</summary>
        private bool _drawTile(Block block)
        {
            _prefabs.TryGetValue(block.Prefab, out var prefab);
            var label = block.Label;
            var rect = GUILayoutUtility.GetRect(TileWidth, TileHeight, GUILayout.Width(TileWidth), GUILayout.Height(TileHeight));

            GUI.Box(rect, GUIContent.none);
            var loading = false;
            var imageRect = new Rect(rect.x + 10f, rect.y + 6f, rect.width - 20f, rect.height - 34f);
            if (prefab != null)
            {
                var preview = AssetPreview.GetAssetPreview(prefab);
                loading = preview == null && AssetPreview.IsLoadingAssetPreview(prefab.GetInstanceID());
                var image = preview != null ? preview : AssetPreview.GetMiniThumbnail(prefab);
                if (image != null) GUI.DrawTexture(imageRect, image, ScaleMode.ScaleToFit);
            }
            else
            {
                GUI.Label(imageRect, "missing", EditorStyles.centeredGreyMiniLabel);
            }

            var labelRect = new Rect(rect.x + 2f, rect.yMax - 28f, rect.width - 4f, 26f);
            GUI.Label(labelRect, new GUIContent(label, block.Description), new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            });
            GUI.Label(rect, new GUIContent("", block.Prefab + "\n" + block.Description));

            if (prefab != null) _handleTileInput(rect, block.Prefab, prefab);
            return loading;
        }

        private void _handleTileInput(Rect rect, string key, GameObject prefab)
        {
            var e = Event.current;
            switch (e.type)
            {
                case EventType.MouseDown when e.button == 0 && rect.Contains(e.mousePosition):
                    _dragCandidate = key;
                    _mouseDownPosition = e.mousePosition;
                    e.Use();
                    break;

                case EventType.MouseDrag when _dragCandidate == key && (e.mousePosition - _mouseDownPosition).sqrMagnitude > 16f:
                    _dragCandidate = null;
                    DragAndDrop.PrepareStartDrag();
                    DragAndDrop.objectReferences = new Object[] { prefab };
                    DragAndDrop.paths = new[] { AssetDatabase.GetAssetPath(prefab) };
                    DragAndDrop.StartDrag(prefab.name);
                    e.Use();
                    break;

                case EventType.MouseUp when _dragCandidate == key:
                    _dragCandidate = null;
                    if (rect.Contains(e.mousePosition)) _placeAtSceneViewCenter(prefab);
                    e.Use();
                    break;
            }

            if (rect.Contains(e.mousePosition)) EditorGUIUtility.AddCursorRect(rect, MouseCursor.Pan);
        }

        private static void _placeAtSceneViewCenter(GameObject prefab)
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid()) return;

            var position = Vector3.zero;
            var view = SceneView.lastActiveSceneView;
            if (view != null)
            {
                position = view.pivot;
                var camera = view.camera;
                if (camera != null && Physics.Raycast(new Ray(camera.transform.position, camera.transform.forward), out var hit, 1000f))
                    position = hit.point;
                else if (Physics.Raycast(view.pivot + Vector3.up * 2f, Vector3.down, out var down, 20f))
                    position = down.point;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.transform.position = position;
            Undo.RegisterCreatedObjectUndo(instance, "Add " + prefab.name);
            Selection.activeGameObject = instance;
            EditorGUIUtility.PingObject(instance);
        }

        #endregion

        #region Interaction

        private GUIStyle _descriptionStyle;

        private void _drawInteraction()
        {
            EditorGUILayout.HelpBox("Select an object in the Hierarchy and click a component to add it. Hover for what it does.", MessageType.None);
            componentSearch = EditorGUILayout.TextField(componentSearch, EditorStyles.toolbarSearchField);
            EditorGUILayout.Space(4f);

            if (_descriptionStyle == null)
                _descriptionStyle = new GUIStyle(EditorStyles.centeredGreyMiniLabel) { alignment = TextAnchor.UpperLeft, wordWrap = true };

            var any = false;
            // The component list comes from the [SdkComponent] facts (SdkComponentCatalog), in window order
            foreach (var group in SdkComponentCatalog.Groups)
            {
                var blocks = SdkComponentCatalog.Tiles.Where(c => c.Group == group && _matches(componentSearch, c.Title, c.Description, c.Group)).ToList();
                if (blocks.Count == 0) continue;
                any = true;
                if (!_foldout("interaction:" + group, group)) continue;

                foreach (var block in blocks) _drawComponentRow(block);
                EditorGUILayout.Space(6f);
            }

            if (!any) EditorGUILayout.HelpBox("No component matches the search.", MessageType.None);
        }

        private void _drawComponentRow(SdkComponentBlock block)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            EditorGUILayout.BeginVertical();
            GUILayout.Label(new GUIContent(block.Title, block.Description), EditorStyles.boldLabel);
            GUILayout.Label(new GUIContent(block.Description, block.Description), _descriptionStyle);
            EditorGUILayout.EndVertical();

            var blocker = _addBlocker(block.Type);
            using (new EditorGUI.DisabledScope(blocker != null))
            {
                var tooltip = blocker ?? $"Add {block.Title} to {Selection.gameObjects[0].name}";
                if (GUILayout.Button(new GUIContent("Add", tooltip), GUILayout.Width(44f))) _addComponent(block.Type);
            }

            if (GUILayout.Button(new GUIContent("Docs", $"Open the {block.Title} section of the SDK documentation"), GUILayout.Width(48f)))
                _openDocs(block);
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>Why the component cannot be added to the selection right now; null = it can.</summary>
        private static string _addBlocker(System.Type type)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "Leave Play mode first: components added in Play mode are lost.";
            var selected = Selection.gameObjects;
            if (selected.Length == 0) return "Select an object in the Hierarchy first.";
            if (selected.Length > 1) return "Select only one object.";
            // A prefab asset selected in the Project window: adding there edits the asset without Prefab Mode
            if (EditorUtility.IsPersistent(selected[0])) return "Open the prefab first (double-click it), then select the object inside.";
            if (selected[0].GetComponent(type) != null) return $"{selected[0].name} already has a {ObjectNames.NicifyVariableName(type.Name)}.";
            return null;
        }

        private static void _addComponent(System.Type type)
        {
            // Checked again here, not only through the disabled button: the selection can change between drawing and clicking
            var blocker = _addBlocker(type);
            if (blocker != null)
            {
                Debug.LogWarning($"RAUM Building Blocks: {ObjectNames.NicifyVariableName(type.Name)} not added. {blocker}");
                return;
            }

            var target = Selection.gameObjects[0];
            if (Undo.AddComponent(target, type) == null) return;   // Unity logs why (e.g. a component that conflicts)
            EditorGUIUtility.PingObject(target);
        }

        #endregion

        #region Docs

        private static void _openDocs(SdkComponentBlock block) => OpenDocs(block.DocsAnchor);

        /// <summary>
        /// Opens the SDK documentation at a stable README anchor (README.html in the browser at README.html#anchor;
        /// README.md with the default app, without anchor). The anchors are explicit ids in the README (a component's
        /// section: its type name in kebab-case), listed and checked when the SDK is delivered, so
        /// renumbering or renaming a heading does not break the links. An anchor the file lacks opens the top.
        /// </summary>
        private static void OpenDocs(string anchor)
        {
            var docs = _findDocs();
            if (docs == null)
            {
                EditorUtility.DisplayDialog("RAUM Building Blocks", "The SDK documentation (README.html or README.md) was not found in " +
                                                                    "this project. It comes with the RAUM Creator Kit, at the top of the SDK folder.", "OK");
                GUIUtility.ExitGUI();   // called from OnGUI: the modal dialog broke the current layout pass
                return;
            }

            var isHtml = docs.EndsWith(".html", System.StringComparison.OrdinalIgnoreCase);
            if (!isHtml)
            {
                Application.OpenURL(new System.Uri(docs).AbsoluteUri);
                return;
            }

            var url = new System.Uri(docs).AbsoluteUri + (string.IsNullOrEmpty(anchor) ? "" : "#" + anchor);

            // Windows drops the #anchor when it hands a file:// URL to the browser; a small page that redirects keeps it
            Application.OpenURL(string.IsNullOrEmpty(anchor) ? url : _redirectPage(url) ?? url);
        }

        /// <summary>
        /// Full path of the SDK documentation: README.html (preferred) or README.md in a folder above this window's
        /// script (the deploy puts them at the top of the SDK folder, the closest one wins); in the core repo
        /// its README source. Other READMEs in the project (plugins, packages) never count. Null when there is none.
        /// </summary>
        private static string _findDocs()
        {
            var windowScript = AssetDatabase.FindAssets("RaumBuildingBlocksWindow t:MonoScript")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => p.EndsWith("/RaumBuildingBlocksWindow.cs", System.StringComparison.OrdinalIgnoreCase));

            string best = null;
            var bestScore = -1;
            foreach (var guid in AssetDatabase.FindAssets("README"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var name = System.IO.Path.GetFileName(path);
                var isHtml = string.Equals(name, "README.html", System.StringComparison.OrdinalIgnoreCase);
                if (!isHtml && !string.Equals(name, "README.md", System.StringComparison.OrdinalIgnoreCase)) continue;

                var folder = path.Substring(0, path.Length - name.Length).TrimEnd('/');
                // Only a README above the window's own script belongs to the SDK (folder-name heuristics pick plugin
                // READMEs: Bakery, VRTK/SDK/…); the closest folder wins, README.html over README.md next to it
                if (windowScript == null || !windowScript.StartsWith(folder + "/", System.StringComparison.OrdinalIgnoreCase)) continue;
                var score = 2 * folder.Length + (isHtml ? 1 : 0);
                if (score > bestScore)
                {
                    best = path;
                    bestScore = score;
                }
            }

            var projectRoot = System.IO.Path.GetDirectoryName(Application.dataPath) ?? "";
            if (best != null) return System.IO.Path.GetFullPath(System.IO.Path.Combine(projectRoot, best));

            var coreReadme = System.IO.Path.Combine(projectRoot, "dev", "SDK", "Customer", "README.md");
            return System.IO.File.Exists(coreReadme) ? System.IO.Path.GetFullPath(coreReadme) : null;
        }

        /// <summary>Writes a page to the temp folder that forwards to the url (anchor included); null if it cannot be written.</summary>
        private static string _redirectPage(string url)
        {
            try
            {
                var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "RaumSdkDocs.html");
                var js = url.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("<", "\\u003c");
                var attribute = url.Replace("&", "&amp;").Replace("\"", "&quot;").Replace("<", "&lt;");
                System.IO.File.WriteAllText(path,
                    "<!doctype html><meta charset=\"utf-8\"><title>RAUM Creator Kit</title>" +
                    $"<script>location.replace(\"{js}\");</script>" +
                    $"<a href=\"{attribute}\">Open the RAUM Creator Kit documentation</a>",
                    new System.Text.UTF8Encoding(false));
                return new System.Uri(path).AbsoluteUri;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("RAUM Building Blocks: could not write the docs redirect page: " + e.Message);
                return null;
            }
        }

        #endregion

        #region In Scene

        /// <summary>What RAUM content the open scenes contain; rebuilt on hierarchy/scene changes.</summary>
        private class SceneContent
        {
            public bool IsLocation;
            public int SpawnPoints, VoiceZones, TeleportTargets;
            public List<ToolSpawnerBase> Spawners;
            public List<Component> Interactive;
            public List<ResetArea> ResetAreas;
            public List<SyncedSelector> Selectors;
            public List<SnapZoneGroup> SnapZoneGroups;
        }

        private SceneContent _collectContent()
        {
            // The inventory is every RAUM component with facts (SdkComponentCatalog), not a list kept here
            var interactiveTypes = SdkComponentCatalog.InteractiveInventoryTypes;
            var spawners = _inLoadedScenes<ToolSpawnerBase>();
            var voiceZones = _inLoadedScenes<VoiceZone>().Count;
            var synced = _inLoadedScenes<MonoBehaviour>().Where(c => c != null && interactiveTypes.Contains(c.GetType())).ToList();
            return new SceneContent
            {
                IsLocation = voiceZones > 0 || spawners.Any(s => !(s is SnapDropZoneSpawner)),
                SpawnPoints = spawners.Count(s => s is SpawnLocationSpawner),
                VoiceZones = voiceZones,
                TeleportTargets = spawners.Count(s => s is TeleportDestinationSpawner),
                Spawners = spawners,
                Interactive = interactiveTypes.SelectMany(t => synced.Where(c => c.GetType() == t)).Cast<Component>().ToList(),
                ResetAreas = _inLoadedScenes<ResetArea>(),
                Selectors = _inLoadedScenes<SyncedSelector>(),
                SnapZoneGroups = _inLoadedScenes<SnapZoneGroup>()
            };
        }

        private void _drawInScene()
        {
            if (_content == null) _content = _collectContent();
            if (_findings == null) _runChecks();

            // The problem badges on the rows come from the last Check run, which the scene may have left behind
            if (_stale)
            {
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label("The problem badges are from before your last change.", EditorStyles.wordWrappedMiniLabel);
                if (GUILayout.Button("Run checks", GUILayout.Width(84f))) _runChecks();
                EditorGUILayout.EndHorizontal();
            }

            sceneSearch = EditorGUILayout.TextField(sceneSearch, EditorStyles.toolbarSearchField);
            EditorGUILayout.Space(4f);

            if (_content.IsLocation)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField("Location basics", EditorStyles.boldLabel);
                _checklistLine("Spawn point", _content.SpawnPoints, true);
                _checklistLine("Voice Zone", _content.VoiceZones, true);
                _checklistLine("Teleport targets", _content.TeleportTargets, false);
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(4f);
            }

            var total = _content.Spawners.Count + _content.Interactive.Count + _content.ResetAreas.Count +
                        _content.Selectors.Count + _content.SnapZoneGroups.Count;
            if (total == 0)
            {
                EditorGUILayout.HelpBox("No RAUM content in the open scenes yet. Add placeholders from the Location tab or " +
                                        "RAUM components via Add Component → RAUM.", MessageType.Info);
                return;
            }

            if (_section("Placeholders", _content.Spawners.Count))
            {
                foreach (var type in _content.Spawners.GroupBy(s => s.GetType()).OrderBy(g => g.Key.Name))
                {
                    var title = SpawnerTitles.TryGetValue(type.Key.Name, out var productName)
                        ? productName
                        : ObjectNames.NicifyVariableName(type.Key.Name.Replace("Spawner", ""));
                    _typeHeader(title, type.Count());
                    foreach (var spawner in type) _row(spawner.gameObject, null, 2);
                }
            }

            if (_section("Interactive", _content.Interactive.Count))
            {
                foreach (var type in _content.Interactive.GroupBy(c => c.GetType()))
                {
                    _typeHeader(ObjectNames.NicifyVariableName(type.Key.Name), type.Count(), type.Key);
                    foreach (var component in type) _row(component.gameObject, null, 2);
                }
            }

            var structure = _content.ResetAreas.Count + _content.Selectors.Count + _content.SnapZoneGroups.Count;
            if (_section("Structure", structure))
            {
                if (_content.ResetAreas.Count > 0) _typeHeader("Reset Area", _content.ResetAreas.Count, typeof(ResetArea));
                foreach (var area in _content.ResetAreas) _row(area.gameObject, $"{_resettablesBelow(area)} objects below", 2);

                if (_content.Selectors.Count > 0) _typeHeader("Synced Selector", _content.Selectors.Count, typeof(SyncedSelector));
                foreach (var selector in _content.Selectors)
                {
                    var options = selector.options ?? new SelectorOption[0];
                    _row(selector.gameObject, $"{options.Length} options", 2);
                    for (var i = 0; i < options.Length; i++)
                    {
                        var option = options[i];
                        var label = string.IsNullOrEmpty(option.label) ? $"Option {i}" : option.label;
                        var shows = option.activeWhenSelected?.Count(o => o != null) ?? 0;
                        var detail = (option.button != null ? "button " + option.button.name : "no button") + (shows > 0 ? $", shows {shows}" : "");
                        if (option.button != null) _row(option.button.gameObject, label + ": " + detail, 3, label);
                        else _textRow($"{label}: {detail}", 3);
                    }
                }

                if (_content.SnapZoneGroups.Count > 0) _typeHeader("Snap Zone Group", _content.SnapZoneGroups.Count, typeof(SnapZoneGroup));
                foreach (var group in _content.SnapZoneGroups)
                {
                    var zones = group.zones != null && group.zones.Length > 0
                        ? group.zones.Count(z => z != null)
                        : group.GetComponentsInChildren<SnapDropZoneSpawner>(true).Length;
                    _row(group.gameObject, $"{zones} zones", 2);
                }
            }
        }

        /// <summary>How many components below a Reset Area it can put back: every one with a public ResetToStart() (SDK-158),
        /// except a button that is not a Toggle (it keeps no state).</summary>
        private static int _resettablesBelow(ResetArea area)
        {
            var count = 0;
            foreach (var behaviour in area.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null || behaviour is ResetArea || !SdkComponentCatalog.IsResettable(behaviour.GetType())) continue;
                if (behaviour is InteractiveButton button && button.mode != InteractiveButtonMode.Toggle) continue;
                count++;
            }

            return count;
        }

        private static void _checklistLine(string label, int count, bool required)
        {
            EditorGUILayout.BeginHorizontal();
            var missing = required && count == 0;
            var icon = missing ? EditorGUIUtility.IconContent("console.warnicon.sml").image : null;
            GUILayout.Label(new GUIContent(missing ? " " + label : "✓ " + label, icon), GUILayout.Width(160f));
            GUILayout.Label(missing ? "missing" : count.ToString(), EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        private bool _section(string title, int count)
        {
            if (count == 0) return false;
            return _foldout("scene:" + title, $"{title} ({count})");
        }

        /// <summary>A type line in the In Scene tab; RAUM components get a Docs link to their README section.</summary>
        private static void _typeHeader(string label, int count, System.Type type = null)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(12f);
            GUILayout.Label($"{label} ({count})", EditorStyles.miniBoldLabel);
            GUILayout.FlexibleSpace();
            var tile = SdkComponentCatalog.TileOf(type);
            if (tile != null && GUILayout.Button(new GUIContent("Docs", $"Open the {tile.Title} section of the SDK documentation"),
                    EditorStyles.linkLabel, GUILayout.ExpandWidth(false)))
                _openDocs(tile);
            EditorGUILayout.EndHorizontal();
        }

        private void _row(GameObject target, string detail, int indent, string searchText = null)
        {
            if (target == null || !_matchesScene(target.name + " " + (searchText ?? detail))) return;

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(12f * indent);
            var text = detail == null ? target.name : $"{target.name}  —  {detail}";
            if (GUILayout.Button(new GUIContent(text, _pathOf(target.transform)), EditorStyles.linkLabel)) _select(target);
            GUILayout.FlexibleSpace();

            var problems = _problemsOf(target);
            if (problems > 0 && GUILayout.Button(new GUIContent($" {problems}", EditorGUIUtility.IconContent("console.warnicon.sml").image,
                    "Show the problems of this object in Check"), EditorStyles.miniButton, GUILayout.Width(44f)))
            {
                _checkFocus = target;
                tab = TabCheck;
            }

            EditorGUILayout.EndHorizontal();
        }

        private void _textRow(string text, int indent)
        {
            if (!_matchesScene(text)) return;
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(12f * indent);
            GUILayout.Label(text, EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
        }

        private bool _matchesScene(string text)
        {
            return string.IsNullOrWhiteSpace(sceneSearch) ||
                   (text ?? "").IndexOf(sceneSearch.Trim(), System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Errors and warnings of the last check run whose target is this object (infos are left out).</summary>
        private int _problemsOf(GameObject target)
        {
            if (_findings == null) return 0;
            if (_findingsPerObject == null)
            {
                _findingsPerObject = new Dictionary<GameObject, int>();
                foreach (var finding in _findings)
                {
                    if (finding.Severity == SdkFindingSeverity.Info) continue;
                    var go = _gameObjectOf(finding.Target);
                    if (go == null) continue;
                    _findingsPerObject.TryGetValue(go, out var count);
                    _findingsPerObject[go] = count + 1;
                }
            }

            return _findingsPerObject.TryGetValue(target, out var n) ? n : 0;
        }

        private static GameObject _gameObjectOf(Object target)
        {
            switch (target)
            {
                case GameObject go: return go;
                case Component component: return component != null ? component.gameObject : null;
                default: return null;
            }
        }

        private static string _pathOf(Transform t)
        {
            var path = t.name;
            for (var p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
            return path;
        }

        #endregion

        #region Check

        private void _drawCheck()
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Run checks", GUILayout.Height(22f)) || _findings == null) _runChecks();
            EditorGUILayout.EndHorizontal();

            if (_findings == null) return;

            var errors = _findings.Count(f => f.Severity == SdkFindingSeverity.Error);
            var warnings = _findings.Count(f => f.Severity == SdkFindingSeverity.Warning);
            var infos = _findings.Count - errors - warnings;

            // Like the Console: each severity can be switched off; Location/Content filter by area
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            showErrors = GUILayout.Toggle(showErrors, new GUIContent($" {errors}", EditorGUIUtility.IconContent("console.erroricon.sml").image, "Show errors"), EditorStyles.toolbarButton);
            showWarnings = GUILayout.Toggle(showWarnings, new GUIContent($" {warnings}", EditorGUIUtility.IconContent("console.warnicon.sml").image, "Show warnings"), EditorStyles.toolbarButton);
            showInfo = GUILayout.Toggle(showInfo, new GUIContent($" {infos}", EditorGUIUtility.IconContent("console.infoicon.sml").image, "Show infos"), EditorStyles.toolbarButton);
            GUILayout.FlexibleSpace();
            showLocation = GUILayout.Toggle(showLocation, "Location", EditorStyles.toolbarButton);
            showContent = GUILayout.Toggle(showContent, "Content", EditorStyles.toolbarButton);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(4f);

            if (_findings.Count == 0)
            {
                EditorGUILayout.HelpBox("No problems found in the open scenes.", MessageType.Info);
                return;
            }

            if (_checkFocus != null)
            {
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label($"Only problems of {_checkFocus.name}", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Show all", GUILayout.Width(70f))) _checkFocus = null;
                EditorGUILayout.EndHorizontal();
            }

            SdkFinding fixedOne = null;
            var shown = 0;
            foreach (var finding in _findings)
            {
                if (_checkFocus != null && _gameObjectOf(finding.Target) != _checkFocus) continue;
                if (finding.Area == "Location" && !showLocation) continue;
                if (finding.Area != "Location" && !showContent) continue;
                if (finding.Severity == SdkFindingSeverity.Error && !showErrors) continue;
                if (finding.Severity == SdkFindingSeverity.Warning && !showWarnings) continue;
                if (finding.Severity == SdkFindingSeverity.Info && !showInfo) continue;

                shown++;
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(EditorGUIUtility.IconContent(_icon(finding.Severity)), GUILayout.Width(20f));
                // Stable code (README "Check findings") small and grey below the message; the message keeps the full width
                EditorGUILayout.BeginVertical();
                GUILayout.Label(new GUIContent(finding.Message, $"Check code: {finding.Code}"), EditorStyles.wordWrappedLabel);
                GUILayout.Label(new GUIContent(finding.Code, "Stable code of this finding — look it up in the README section 'Check findings'."), _codeStyle);
                EditorGUILayout.EndVertical();
                if (finding.Target != null && GUILayout.Button("Select", GUILayout.Width(52f))) _select(finding.Target);
                if (finding.Fix != null && GUILayout.Button(finding.FixLabel ?? "Fix", GUILayout.Width(90f))) fixedOne = finding;
                EditorGUILayout.EndHorizontal();
            }

            if (shown == 0) EditorGUILayout.HelpBox("All findings are hidden by the filters above.", MessageType.None);

            if (fixedOne != null)
            {
                try
                {
                    fixedOne.Fix();
                }
                catch (System.Exception e)
                {
                    Debug.LogException(e);
                }

                // A fix changed the scene: run again at once, not after the one-second wait
                _markStale();
                _lastRun = -10.0;
                GUIUtility.ExitGUI();
            }
        }

        private static GUIStyle _codeStyleCache;

        /// <summary>Mini grey label for a finding's code.</summary>
        private static GUIStyle _codeStyle
        {
            get
            {
                if (_codeStyleCache != null) return _codeStyleCache;
                _codeStyleCache = new GUIStyle(EditorStyles.miniLabel);
                _codeStyleCache.normal.textColor = Color.gray;
                return _codeStyleCache;
            }
        }

        private int _badgeErrors, _badgeWarnings;
        private double _lastRun = -10.0;

        // The scene changed since the last run (the findings are kept; see OnHierarchyChange)
        private bool _stale;

        /// <summary>
        /// Tab labels; Check shows an error/warning icon with the count (kept from the last run), and "re-run" while the
        /// scene has changed since that run and another tab is open.
        /// </summary>
        private GUIContent[] _tabContents()
        {
            var contents = Tabs.Select(t => new GUIContent(t)).ToArray();
            var problems = _badgeErrors + _badgeWarnings;
            var rerun = _stale && tab != TabCheck;
            if (problems > 0 || rerun)
            {
                var icon = problems > 0
                    ? EditorGUIUtility.IconContent(_badgeErrors > 0 ? "console.erroricon.sml" : "console.warnicon.sml").image
                    : null;
                var counts = $"{_badgeErrors} errors, {_badgeWarnings} warnings in the open scenes";
                contents[TabCheck] = new GUIContent(
                    $" {Tabs[TabCheck]}{(problems > 0 ? $" ({problems})" : "")}{(rerun ? " · re-run" : "")}", icon,
                    rerun ? counts + " as of the last check. The scene has changed since: open this tab or press Run checks." : counts);
            }

            if (_sceneBadgeCount > 0)
            {
                var icon = EditorGUIUtility.IconContent(_sceneBadgeError ? "console.erroricon.sml" : "console.warnicon.sml").image;
                contents[TabInScene] = new GUIContent($" {Tabs[TabInScene]} ({_sceneBadgeCount})", icon,
                    $"{_sceneBadgeCount} objects with problems or missing location basics");
            }

            return contents;
        }

        private void _runChecks()
        {
            _lastRun = EditorApplication.timeSinceStartup;
            _stale = false;
            try
            {
                _findingsPerObject = null;
                _findings = SdkDoctor.Run();
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                _findings = new List<SdkFinding>();
            }

            _badgeErrors = _findings.Count(f => f.Severity == SdkFindingSeverity.Error);
            _badgeWarnings = _findings.Count(f => f.Severity == SdkFindingSeverity.Warning);

            // In Scene: distinct objects listed there that get a problem badge, plus location basics without a target
            if (_content == null) _content = _collectContent();
            var listed = _listedObjects(_content);
            var problems = _findings.Where(f => f.Severity != SdkFindingSeverity.Info).ToList();
            var objects = problems.Where(f => listed.Contains(_gameObjectOf(f.Target))).GroupBy(f => _gameObjectOf(f.Target)).ToList();
            var basics = problems.Where(f => f.Area == "Location" && f.Target == null).ToList();
            _sceneBadgeCount = objects.Count + basics.Count;
            _sceneBadgeError = objects.Any(g => g.Any(f => f.Severity == SdkFindingSeverity.Error)) ||
                               basics.Any(f => f.Severity == SdkFindingSeverity.Error);
        }

        private int _sceneBadgeCount;
        private bool _sceneBadgeError;

        /// <summary>The objects that have a row in the In Scene tab.</summary>
        private static HashSet<GameObject> _listedObjects(SceneContent content)
        {
            var listed = new HashSet<GameObject>();
            foreach (var c in content.Spawners) listed.Add(c.gameObject);
            foreach (var c in content.Interactive) listed.Add(c.gameObject);
            foreach (var c in content.ResetAreas) listed.Add(c.gameObject);
            foreach (var c in content.SnapZoneGroups) listed.Add(c.gameObject);
            foreach (var selector in content.Selectors)
            {
                listed.Add(selector.gameObject);
                foreach (var option in selector.options ?? new SelectorOption[0])
                {
                    if (option?.button != null) listed.Add(option.button.gameObject);
                }
            }

            return listed;
        }

        private static string _icon(SdkFindingSeverity severity)
        {
            switch (severity)
            {
                case SdkFindingSeverity.Error: return "console.erroricon.sml";
                case SdkFindingSeverity.Warning: return "console.warnicon.sml";
                default: return "console.infoicon.sml";
            }
        }

        #endregion

        private static void _select(Object target)
        {
            Selection.activeObject = target;
            EditorGUIUtility.PingObject(target);
        }

        private static List<T> _inLoadedScenes<T>() where T : Component
        {
            var result = new List<T>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects()) result.AddRange(root.GetComponentsInChildren<T>(true));
            }

            return result;
        }
    }
}
