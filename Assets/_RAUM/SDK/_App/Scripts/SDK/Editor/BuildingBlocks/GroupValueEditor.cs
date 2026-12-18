using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// Group Value inspector: a short explanation, the default fields, the Check's findings for the settings that do
    /// nothing or cost something (SdkFindingsGui), and in play mode the live Mine / Count / Sum / Average / Min / Max readout.
    /// </summary>
    [CustomEditor(typeof(GroupValue))]
    internal sealed class GroupValueEditor : UnityEditor.Editor
    {
        private static readonly MethodInfo DebugLinesMethod =
            typeof(GroupValue).GetMethod("DebugLines", BindingFlags.Instance | BindingFlags.NonPublic);

        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            if (targets.Length > 1)
            {
                DrawDefaultInspector();
                return;
            }

            var value = (GroupValue)target;
            EditorGUILayout.HelpBox("Each person has their own value; Sum, Average, Min, Max and Count are the same for everyone.",
                MessageType.Info);
            EditorGUILayout.HelpBox("Count 0 (nobody counts): Sum is 0, and Average, Min and Max show the Start Value — show Count next to them.",
                MessageType.Info);

            DrawDefaultInspector();

            // Save With Session without Keep When Left, Keep When Left with a Badge, the room budget of Keep When Left
            SdkFindingsGui.Draw(value, "group-save-without-keep", "group-keep-with-badge", "group-keep-budget");

            if (Application.isPlaying) _drawNow(value);
        }

        private static void _drawNow(GroupValue value)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Now", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Mine", $"{value.Mine:0.###}  ({(value.IsMineCounted ? "counted" : "not counted")})");
                EditorGUILayout.LabelField("Count", value.Count.ToString());
                EditorGUILayout.LabelField("Sum", value.Sum.ToString("0.###"));
                EditorGUILayout.LabelField("Average", value.Average.ToString("0.###"));
                EditorGUILayout.LabelField("Min", value.Min.ToString("0.###"));
                EditorGUILayout.LabelField("Max", value.Max.ToString("0.###"));
                EditorGUILayout.LabelField("Count At Threshold", value.CountAtThreshold.ToString());
                EditorGUILayout.LabelField("All At Threshold", value.AllAtThreshold ? "yes" : "no");

                if (DebugLinesMethod == null) return;
                object lines;
                try { lines = DebugLinesMethod.Invoke(value, null); }
                catch (TargetInvocationException) { return; }
                if (lines is string single) EditorGUILayout.LabelField(single, EditorStyles.miniLabel);
                else if (lines is IEnumerable rows)
                    foreach (var row in rows) EditorGUILayout.LabelField(row?.ToString() ?? "", EditorStyles.miniLabel);
            }
        }
    }
}
