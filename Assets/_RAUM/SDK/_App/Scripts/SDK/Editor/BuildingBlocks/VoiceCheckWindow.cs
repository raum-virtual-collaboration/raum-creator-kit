using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// RAUM/Voice Check: tests the Voice Zones of the open scenes offline, without the app. Pick the workspace's voice
    /// level and the door state, move a Speaker and a Listener point in the Scene view, and read whether the listener
    /// hears the speaker and through which zone. The rules are the app's:
    /// - A zone is in use when it is active (Start Active, or the door state for zones a hinge switches) and used in the
    ///   chosen level (Voice Levels).
    /// - Two people hear each other when they share at least one zone (or one Voice Group). Sharing is not passed on:
    ///   A hears B and B hears C does not mean A hears C.
    /// - Inside a Private Room a person is only in the private zones there; every other zone drops them.
    /// Not modelled: Priority (while someone in a higher zone speaks, lower ones go quiet), walls (they do not dampen
    /// voices), and the ~50 m after which a voice has faded. Only the headset test proves what people really hear.
    /// </summary>
    internal sealed class VoiceCheckWindow : EditorWindow
    {
        private const float FadeDistance = 50f;

        private enum DoorState { ClosedAsAtStart, Open }

        [SerializeField] private VoiceLevels _level = VoiceLevels.FloorsOrAreas;
        [SerializeField] private DoorState _doors = DoorState.ClosedAsAtStart;
        [SerializeField] private bool _showZones = true;
        [SerializeField] private bool _placed;
        [SerializeField] private Vector3 _speaker;
        [SerializeField] private Vector3 _listener;
        private Vector2 _scroll;

        [MenuItem("RAUM/Voice Check", priority = 2)]
        private static void Open() => GetWindow<VoiceCheckWindow>("Voice Check");

        private void OnEnable() => SceneView.duringSceneGui += _onSceneGui;

        private void OnDisable()
        {
            SceneView.duringSceneGui -= _onSceneGui;
            SceneView.RepaintAll();
        }

        private void OnHierarchyChange() => Repaint();

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Offline check of who hears whom: the app's zone rules, no app needed. Priority, " +
                                    "walls and the fading after ~50 m are not part of it — test those with headsets.",
                MessageType.None);

            EditorGUI.BeginChangeCheck();
            var levelIndex = EditorGUILayout.Popup(new GUIContent("Workspace voice level",
                    "The workspace runs one level: Global, Levels (the app's default) or Sectors (also when its features are switched off)."),
                _levelIndex(_level), new[] { "Whole Location (Global)", "Floors Or Areas (Levels)", "Sectors" });
            _level = (VoiceLevels)(1 << levelIndex);
            _doors = (DoorState)EditorGUILayout.Popup(new GUIContent("Doors", "The state of every Interactive Hinge with Voice Zones."),
                (int)_doors, new[] { "Closed (as at start)", "Open" });
            _showZones = EditorGUILayout.Toggle(new GUIContent("Show zones in use", "Draws only the zones in use at this level and door state."), _showZones);
            if (EditorGUI.EndChangeCheck()) SceneView.RepaintAll();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Place both at the Scene view")) _placeAtView();
                if (GUILayout.Button("Swap")) (_speaker, _listener) = (_listener, _speaker);
            }

            if (!_placed)
            {
                EditorGUILayout.HelpBox("Place the Speaker and Listener points, then move them in the Scene view.", MessageType.Info);
                return;
            }

            var zones = Object.FindObjectsByType<VoiceZone>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var inUse = InUse(zones, _level, _doors == DoorState.Open);
            var atSpeaker = ZonesAt(inUse, _speaker);
            var atListener = ZonesAt(inUse, _listener);
            var shared = atSpeaker.Select(RoomKey).Intersect(atListener.Select(RoomKey)).ToList();

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.LabelField($"{inUse.Count} of {zones.Length} zones in use", EditorStyles.miniLabel);
            _zoneList("Speaker is in", atSpeaker);
            _zoneList("Listener is in", atListener);

            var distance = Vector3.Distance(_speaker, _listener);
            if (atSpeaker.Count == 0 || atListener.Count == 0)
                EditorGUILayout.HelpBox((atSpeaker.Count == 0 ? "The speaker" : "The listener") + " is in no zone: nobody hears them there.", MessageType.Warning);
            else if (shared.Count == 0)
                EditorGUILayout.HelpBox("Does NOT hear: the two share no zone.", MessageType.Warning);
            else
                EditorGUILayout.HelpBox($"Hears — they share {string.Join(", ", shared.Select(_roomLabel))}." +
                                        (distance > FadeDistance ? $" But {distance:0} m apart: the voice has faded (~{FadeDistance:0} m)." : ""),
                    distance > FadeDistance ? MessageType.Warning : MessageType.Info);
            EditorGUILayout.EndScrollView();
        }

        private static int _levelIndex(VoiceLevels level) =>
            level == VoiceLevels.WholeLocation ? 0 : level == VoiceLevels.Sectors ? 2 : 1;

        private static void _zoneList(string title, List<VoiceZone> zones)
        {
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            if (zones.Count == 0) EditorGUILayout.LabelField("  no zone");
            foreach (var zone in zones)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("  " + _roomLabel(RoomKey(zone)) + (zone.privateRoom ? " (private)" : ""));
                    if (GUILayout.Button("Select", GUILayout.Width(60))) EditorGUIUtility.PingObject(Selection.activeObject = zone);
                }
            }
        }

        private void _placeAtView()
        {
            var view = SceneView.lastActiveSceneView;
            var pivot = view != null ? view.pivot : Vector3.zero;
            var right = view != null ? view.rotation * Vector3.right : Vector3.right;
            right.y = 0f;
            right = right.sqrMagnitude > 0.001f ? right.normalized : Vector3.right;
            _speaker = pivot - right;
            _listener = pivot + right;
            _placed = true;
            SceneView.RepaintAll();
        }

        private void _onSceneGui(SceneView view)
        {
            if (!_placed && !_showZones) return;

            var zones = Object.FindObjectsByType<VoiceZone>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var inUse = InUse(zones, _level, _doors == DoorState.Open);
            var atSpeaker = _placed ? ZonesAt(inUse, _speaker) : new List<VoiceZone>();
            var atListener = _placed ? ZonesAt(inUse, _listener) : new List<VoiceZone>();

            if (_showZones)
            {
                foreach (var zone in inUse)
                {
                    var color = _color(RoomKey(zone));
                    var holds = atSpeaker.Contains(zone) || atListener.Contains(zone);
                    using (new Handles.DrawingScope(color, zone.transform.localToWorldMatrix))
                    {
                        Handles.DrawWireCube(zone.center, zone.size);
                        if (holds)
                        {
                            Handles.color = new Color(color.r, color.g, color.b, 0.6f);
                            Handles.DrawWireCube(zone.center, zone.size * 0.995f);
                        }
                    }
                }
            }

            if (!_placed) return;

            EditorGUI.BeginChangeCheck();
            var speaker = Handles.PositionHandle(_speaker, Quaternion.identity);
            var listener = Handles.PositionHandle(_listener, Quaternion.identity);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(this, "Move Voice Check point");
                _speaker = speaker;
                _listener = listener;
                Repaint();
            }

            var hears = atSpeaker.Select(RoomKey).Intersect(atListener.Select(RoomKey)).Any();
            Handles.color = hears ? Color.green : Color.red;
            Handles.DrawDottedLine(_speaker, _listener, 4f);
            Handles.SphereHandleCap(0, _speaker, Quaternion.identity, 0.3f, EventType.Repaint);
            Handles.SphereHandleCap(0, _listener, Quaternion.identity, 0.3f, EventType.Repaint);
            Handles.Label(_speaker + Vector3.up * 0.4f, "Speaker");
            Handles.Label(_listener + Vector3.up * 0.4f, "Listener — " + (hears ? "hears" : "does not hear"));
        }

        /// <summary>The zones in use: active (Start Active, or the door state for zones a hinge switches) and used in the level.</summary>
        internal static List<VoiceZone> InUse(IEnumerable<VoiceZone> zones, VoiceLevels level, bool doorsOpen)
        {
            var switched = new Dictionary<VoiceZone, bool>();
            foreach (var hinge in Object.FindObjectsByType<InteractiveHinge>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (hinge.voiceZoneWhenOpen != null) switched[hinge.voiceZoneWhenOpen] = doorsOpen;
                if (hinge.voiceZoneWhenClosed != null) switched[hinge.voiceZoneWhenClosed] = !doorsOpen;
            }

            return zones.Where(z => z != null && z.isActiveAndEnabled && z.IsUsedIn(level)
                                    && (switched.TryGetValue(z, out var on) ? on : z.startActive)).ToList();
        }

        /// <summary>The zones a person at this point is in. Inside a Private Room only the private zones count.</summary>
        internal static List<VoiceZone> ZonesAt(List<VoiceZone> inUse, Vector3 point)
        {
            var at = inUse.Where(z => Contains(z, point)).ToList();
            return at.Any(z => z.privateRoom) ? at.Where(z => z.privateRoom).ToList() : at;
        }

        internal static bool Contains(VoiceZone zone, Vector3 point)
        {
            var local = zone.transform.InverseTransformPoint(point) - zone.center;
            var half = new Vector3(Mathf.Abs(zone.size.x), Mathf.Abs(zone.size.y), Mathf.Abs(zone.size.z)) * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        /// <summary>Zones with one Voice Group are one room; a zone without one is a room of its own.</summary>
        internal static string RoomKey(VoiceZone zone) =>
            string.IsNullOrEmpty(zone.voiceGroup) ? "zone '" + zone.name + "' #" + zone.GetInstanceID() : "group '" + zone.voiceGroup + "'";

        private static string _roomLabel(string key)
        {
            var hash = key.IndexOf(" #");
            return hash < 0 ? key : key.Substring(0, hash);
        }

        private static Color _color(string key)
        {
            var hue = (key.GetHashCode() & 0x7fffffff) % 360 / 360f;
            return Color.HSVToRGB(hue, 0.7f, 1f);
        }
    }
}
