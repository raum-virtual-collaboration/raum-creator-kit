using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// RAUM/Sound Check: tests the Sound Zones of the open scenes offline, without the app. Move a Listener point in
    /// the Scene view and read, per Sound Group, the level the person there gets and which zone sets it. The rules are
    /// the app's (SoundZone.Winner): a zone holds the listener when one of its colliders does (with Shape Tag also the
    /// tagged colliders); per group the zone with the highest Priority wins, at the same Priority the lower level; no
    /// zone = 1. Shown with the group's Start Level and a workspace factor you pick per category.
    /// Not modelled: fades over time, levels set by events (SetLevel, a door switching a zone) — test those in RAUM.
    /// </summary>
    internal sealed class SoundCheckWindow : EditorWindow
    {
        private enum ZoneState { AsAtStart, AllOn }

        [SerializeField] private ZoneState _zones = ZoneState.AsAtStart;
        [SerializeField] private bool _showZones = true;
        [SerializeField] private bool _placed;
        [SerializeField] private Vector3 _listener;
        [SerializeField] private float[] _workspace = { 1f, 1f, 1f };
        private Vector2 _scroll;

        [MenuItem("RAUM/Sound Check", priority = 3)]
        private static void Open() => GetWindow<SoundCheckWindow>("Sound Check");

        private void OnEnable() => SceneView.duringSceneGui += _onSceneGui;

        private void OnDisable()
        {
            SceneView.duringSceneGui -= _onSceneGui;
            SceneView.RepaintAll();
        }

        private void OnHierarchyChange() => Repaint();

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Offline check of how loud each Sound Group is at a place: the app's zone rules, no " +
                                    "app needed. Fades and levels set by events are not part of it — test those in RAUM.",
                MessageType.None);

            EditorGUI.BeginChangeCheck();
            _zones = (ZoneState)EditorGUILayout.Popup(new GUIContent("Zones", "Zones switched off at the start (Start Active off) count only with All on."),
                (int)_zones, new[] { "As at start", "All on" });
            _showZones = EditorGUILayout.Toggle(new GUIContent("Show zones", "Draws the area of every zone in use."), _showZones);
            if (_workspace == null || _workspace.Length != 3) _workspace = new[] { 1f, 1f, 1f };
            EditorGUILayout.LabelField("Workspace factor (1 = as set up)", EditorStyles.miniBoldLabel);
            _workspace[0] = EditorGUILayout.Slider("  Ambience", _workspace[0], 0f, 1f);
            _workspace[1] = EditorGUILayout.Slider("  Music", _workspace[1], 0f, 1f);
            _workspace[2] = EditorGUILayout.Slider("  Effects", _workspace[2], 0f, 1f);
            if (EditorGUI.EndChangeCheck()) SceneView.RepaintAll();

            if (GUILayout.Button("Place the listener at the Scene view")) _placeAtView();
            if (!_placed)
            {
                EditorGUILayout.HelpBox("Place the Listener point, then move it in the Scene view.", MessageType.Info);
                return;
            }

            var zones = InUse(_zones == ZoneState.AllOn);
            var at = ZonesAt(zones, _listener);
            var groups = Object.FindObjectsByType<SoundGroup>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .OrderBy(g => g.name).ToList();

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.LabelField($"Listener in {at.Count} of {zones.Count} zones in use", EditorStyles.miniLabel);
            foreach (var zone in at)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"  {zone.name} (Priority {zone.priority})");
                    if (GUILayout.Button("Select", GUILayout.Width(60))) EditorGUIUtility.PingObject(Selection.activeObject = zone);
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Sound Groups", EditorStyles.boldLabel);
            if (groups.Count == 0) EditorGUILayout.LabelField("  no Sound Group in the open scenes");
            foreach (var group in groups)
            {
                var winner = SoundZone.Winner(group, at, out var zoneLevel);
                var total = group.startLevel * zoneLevel * _workspace[(int)group.category];
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"  {group.name} ({group.category})", GUILayout.MinWidth(120));
                    EditorGUILayout.LabelField($"{total * 100f:0} %", EditorStyles.boldLabel, GUILayout.Width(50));
                    EditorGUILayout.LabelField(winner != null ? $"zone {winner.name}: {zoneLevel * 100f:0} %" : "no zone", GUILayout.MinWidth(120));
                    if (GUILayout.Button("Select", GUILayout.Width(60))) EditorGUIUtility.PingObject(Selection.activeObject = group);
                }
            }

            EditorGUILayout.EndScrollView();
        }

        private void _placeAtView()
        {
            var view = SceneView.lastActiveSceneView;
            _listener = view != null ? view.pivot : Vector3.zero;
            _placed = true;
            SceneView.RepaintAll();
        }

        private void _onSceneGui(SceneView view)
        {
            if (!_placed && !_showZones) return;

            var zones = InUse(_zones == ZoneState.AllOn);
            var at = _placed ? ZonesAt(zones, _listener) : new List<SoundZone>();

            if (_showZones)
            {
                foreach (var zone in zones)
                {
                    var holds = at.Contains(zone);
                    Handles.color = holds ? new Color(1f, 0.65f, 0.2f, 1f) : new Color(1f, 0.65f, 0.2f, 0.45f);
                    foreach (var zoneCollider in ShapeOf(zone))
                    {
                        if (zoneCollider == null) continue;
                        var bounds = zoneCollider.bounds;
                        Handles.DrawWireCube(bounds.center, bounds.size);
                    }
                }
            }

            if (!_placed) return;

            EditorGUI.BeginChangeCheck();
            var listener = Handles.PositionHandle(_listener, Quaternion.identity);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(this, "Move Sound Check listener");
                _listener = listener;
                Repaint();
            }

            Handles.color = at.Count > 0 ? new Color(1f, 0.65f, 0.2f) : Color.white;
            Handles.SphereHandleCap(0, _listener, Quaternion.identity, 0.3f, EventType.Repaint);
            Handles.Label(_listener + Vector3.up * 0.4f, "Listener — " + (at.Count == 0 ? "no zone" : string.Join(", ", at.Select(z => z.name))));
        }

        /// <summary>The zones in use: on an active object, enabled, and Start Active (or every one with allOn).</summary>
        internal static List<SoundZone> InUse(bool allOn)
        {
            return Object.FindObjectsByType<SoundZone>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(z => z != null && z.isActiveAndEnabled && (allOn || z.startActive)).ToList();
        }

        /// <summary>The zones whose area holds <paramref name="point"/>.</summary>
        internal static List<SoundZone> ZonesAt(List<SoundZone> zones, Vector3 point)
        {
            Physics.SyncTransforms();
            return zones.Where(z => SoundZone.AnyHolds(ShapeOf(z), point)).ToList();
        }

        /// <summary>
        /// A zone's area in the editor: its own colliders, and with Shape Tag every collider a Tag Component with that
        /// tag covers in the zone's scene (its object, and its children unless Tag Children is off — stopping at a
        /// child with its own Tag Component), as the app's Tag Component registers them.
        /// </summary>
        internal static List<Collider> ShapeOf(SoundZone zone)
        {
            var shape = new List<Collider>();
            zone.CollectOwnShape(shape);
            if (string.IsNullOrEmpty(zone.shapeTag)) return shape;

            foreach (var root in zone.gameObject.scene.GetRootGameObjects())
            foreach (var tagComponent in root.GetComponentsInChildren<_BLX.Lib.Util.TagComponent>(true))
            {
                var so = new SerializedObject(tagComponent);
                var tags = so.FindProperty("tags");
                var has = false;
                for (var i = 0; tags != null && i < tags.arraySize; i++)
                    if (tags.GetArrayElementAtIndex(i).stringValue == zone.shapeTag) has = true;
                if (!has) continue;

                var children = so.FindProperty("tagChildren");
                _tagged(tagComponent.transform, children == null || children.boolValue, true, shape);
            }

            return shape;
        }

        private static void _tagged(Transform node, bool withChildren, bool isOwner, List<Collider> into)
        {
            if (!isOwner && node.GetComponent<_BLX.Lib.Util.TagComponent>() != null) return;
            foreach (var tagged in node.GetComponents<Collider>())
                if (!into.Contains(tagged)) into.Add(tagged);
            if (!withChildren) return;
            foreach (Transform child in node) _tagged(child, true, false, into);
        }
    }
}
