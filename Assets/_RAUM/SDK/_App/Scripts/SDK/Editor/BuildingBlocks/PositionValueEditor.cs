using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// Position Value inspector (SDK-138): the volume, what is measured and the reach, the values with their hints, the
    /// events, errors, a live readout in play mode, and in the Scene view the value labels and a preview handle.
    /// </summary>
    [CustomEditor(typeof(PositionValue))]
    [CanEditMultipleObjects]
    internal sealed class PositionValueEditor : UnityEditor.Editor
    {
        private Vector3 _preview;
        private bool _previewReady;

        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            if (targets.Length != 1)
            {
                DrawDefaultInspector();
                return;
            }

            var pv = (PositionValue)target;
            serializedObject.Update();
            var isBox = pv.shape == PositionShape.Box;
            var isLocal = pv.IsLocal;

            EditorGUILayout.LabelField("Volume", EditorStyles.boldLabel);
            Field("shape");
            if (isBox)
            {
                Field("center");
                Field("size");
            }
            else
            {
                Field("distanceTo");
                if (pv.distanceTo == PositionDistanceTo.Line) Field("lineLength");
                Field("minDistance");
                Field("maxDistance");
            }

            EditorGUILayout.HelpBox("The volume is pure maths: no collider — it never blocks, triggers or is touched.", MessageType.Info);

            EditorGUILayout.LabelField("What is measured", EditorStyles.boldLabel);
            Field("source");
            if (pv.source == PositionSource.Person)
            {
                Field("anchor");
                Field("who");
            }
            else
            {
                Field("target");
                if (pv.target != null && TrackPoint.Resolve(pv.target) != pv.target)
                    EditorGUILayout.LabelField("Measures '" + TrackPoint.ChildName + "' below it.", EditorStyles.miniLabel);
            }

            Field("offset");

            EditorGUILayout.LabelField(isLocal
                ? "This device only — each person their own."
                : "Shared — the same on every device, also for people joining later.", EditorStyles.miniLabel);
            if (pv.source == PositionSource.Person && pv.who == PositionWho.WhoeverIsInside)
                EditorGUILayout.HelpBox("With several people inside, the one who has been in the session longest plays — the same on every device, after about a fifth of a second. For everyone to play their own, use Only Me.", MessageType.Info);
            if (pv.source == PositionSource.Object && isLocal)
                EditorGUILayout.HelpBox("Local physics: the object can move differently on each device, so the values can differ.", MessageType.Info);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Values", EditorStyles.boldLabel);
            var hold = false;
            if (isBox)
            {
                hold |= AxisField("x", pv.x);
                hold |= AxisField("y", pv.y);
                hold |= AxisField("z", pv.z);
            }
            else
            {
                hold |= AxisField("distance", pv.distance);
            }

            if (hold && !isLocal)
                EditorGUILayout.HelpBox("Hold keeps the last value on each device; someone joining later starts at Rest Value until the next entry. For a shared level use Go To Rest, or let the next entry set it.", MessageType.Info);

            Field("smoothSeconds");
            Field("roundDigits");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("State — once at start, on every change, and for people joining later", EditorStyles.boldLabel);
            if (isBox)
            {
                Field("OnXChanged");
                Field("OnYChanged");
                Field("OnZChanged");
            }
            else
            {
                Field("OnDistanceChanged");
            }

            Field("OnEntered");
            Field("OnExited");

            // The Check's findings for this Position Value: no Target, a box without size, Max below Min, Exponential with a 0, ...
            SdkFindingsGui.Draw(pv);

            serializedObject.ApplyModifiedProperties();

            if (Application.isPlaying) DrawLive(pv, isBox);
        }

        private void Field(string name)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty(name), true);
        }

        /// <summary>One axis; returns whether its exit mode is Hold. (An invalid Exponential is a Check finding, shown below the fields.)</summary>
        private bool AxisField(string name, PositionAxis axis)
        {
            Field(name);
            return axis.onExit == PositionExit.Hold;
        }

        private static void DrawLive(PositionValue pv, bool isBox)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Inside: " + (pv.IsInside ? "yes" : "no"));
            string playing;
            if (pv.source == PositionSource.Object) playing = pv.IsInside ? "the object" : "nobody";
            else playing = pv.ControllerActor == 0 && !pv.IsMine ? "nobody" : pv.IsMine ? "me" : "person " + pv.ControllerActor;
            EditorGUILayout.LabelField("Playing: " + playing);
            EditorGUILayout.LabelField(isBox
                ? "X " + F(pv.X) + "  Y " + F(pv.Y) + "  Z " + F(pv.Z)
                : "Distance " + F(pv.Distance));
        }

        private static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        private void OnSceneGUI()
        {
            if (targets.Length != 1) return;

            var pv = (PositionValue)target;
            if (pv == null) return;

            var t = pv.transform;
            if (pv.shape == PositionShape.Box)
            {
                var half = pv.size * 0.5f;
                Label(t.TransformPoint(pv.center + new Vector3(-half.x, 0, 0)), "X start " + F(pv.x.valueAtStart));
                Label(t.TransformPoint(pv.center + new Vector3(half.x, 0, 0)), "X end " + F(pv.x.valueAtEnd));
                Label(t.TransformPoint(pv.center + new Vector3(0, -half.y, 0)), "Y start " + F(pv.y.valueAtStart));
                Label(t.TransformPoint(pv.center + new Vector3(0, half.y, 0)), "Y end " + F(pv.y.valueAtEnd));
                Label(t.TransformPoint(pv.center + new Vector3(0, 0, -half.z)), "Z start " + F(pv.z.valueAtStart));
                Label(t.TransformPoint(pv.center + new Vector3(0, 0, half.z)), "Z end " + F(pv.z.valueAtEnd));
            }
            else
            {
                var origin = t.position;
                if (pv.distanceTo == PositionDistanceTo.Line) origin += t.up * (pv.lineLength * 0.5f);
                Label(origin + t.right * pv.minDistance, "near " + F(pv.distance.valueAtStart));
                Label(origin + t.right * pv.maxDistance, "far " + F(pv.distance.valueAtEnd));
            }

            if (Application.isPlaying) return;

            if (!_previewReady)
            {
                _preview = pv.shape == PositionShape.Box ? t.TransformPoint(pv.center) : t.position + t.right * pv.minDistance;
                _previewReady = true;
            }

            _preview = Handles.PositionHandle(_preview, Quaternion.identity);
            Label(_preview + Vector3.up * 0.05f, PreviewText(pv, _preview));
        }

        private static string PreviewText(PositionValue pv, Vector3 point)
        {
            if (pv.shape == PositionShape.Box)
            {
                var n = PositionValueMath.BoxNormalized(pv.transform.worldToLocalMatrix, pv.center, pv.size, point);
                if (!PositionValueMath.BoxInside(n, Vector3.zero)) return "outside";
                return "inside  X " + F(PositionValueMath.Map(pv.x, n.x)) + "  Y " + F(PositionValueMath.Map(pv.y, n.y)) + "  Z " + F(PositionValueMath.Map(pv.z, n.z));
            }

            var d = PositionValueMath.DistanceToVolume(pv.transform.position, pv.transform.up, pv.distanceTo, pv.lineLength, point);
            if (float.IsNaN(d) || d > pv.maxDistance) return "outside";
            return "inside  " + F(PositionValueMath.Map(pv.distance, PositionValueMath.NormalizeDistance(d, pv.minDistance, pv.maxDistance)));
        }

        private static void Label(Vector3 position, string text)
        {
            Handles.Label(position, text);
        }
    }
}
