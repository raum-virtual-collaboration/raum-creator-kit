using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// Hit Source inspector: only the fields that matter for the chosen mode, warnings and errors for setups that
    /// cannot work (the Check's findings for this source, SdkFindingsGui), and in play mode whether the source is cooling down.
    /// </summary>
    [CustomEditor(typeof(HitSource))]
    [CanEditMultipleObjects]
    internal sealed class HitSourceEditor : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            if (targets.Length > 1)
            {
                DrawDefaultInspector();
                return;
            }

            var source = (HitSource)target;
            serializedObject.Update();

            EditorGUILayout.HelpBox(
                "Hits are found on the device of the person holding or moving this object — the shooter decides.",
                MessageType.Info);
            SdkFindingsGui.Draw(source);

            EditorGUILayout.PropertyField(serializedObject.FindProperty("mode"));
            switch (source.mode)
            {
                case HitSourceMode.Ray:
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("shootOnUse"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("automatic"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("muzzle"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("range"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("radius"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("spread"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("cooldown"));
                    break;
                case HitSourceMode.Particles:
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("particles"));
                    break;
                case HitSourceMode.Contact:
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("minSpeed"));
                    break;
            }
            EditorGUILayout.PropertyField(serializedObject.FindProperty("hitInterval"));

            EditorGUILayout.Space();
            if (source.mode == HitSourceMode.Ray)
                EditorGUILayout.PropertyField(serializedObject.FindProperty("OnShot"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("OnScored"));
            if (source.mode == HitSourceMode.Ray)
                EditorGUILayout.PropertyField(serializedObject.FindProperty("OnMissed"));

            serializedObject.ApplyModifiedProperties();

            if (Application.isPlaying)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField("Now", EditorStyles.boldLabel);
                    EditorGUILayout.LabelField("Cooling down", source.IsCoolingDown ? "yes" : "no");
                }
            }
        }
    }
}
