using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// Attach To Player inspector: the default inspector plus the Check's findings for what sits below the template
    /// (SdkFindingsGui: colliders that are switched off, interactive or synced parts that cannot be copied).
    /// </summary>
    [CustomEditor(typeof(AttachToPlayer))]
    [CanEditMultipleObjects]
    internal sealed class AttachToPlayerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            if (targets.Length != 1 || !(target is AttachToPlayer attach)) return;

            EditorGUILayout.HelpBox("The object itself is the template: it is hidden at runtime and each person gets a copy.", MessageType.Info);

            SdkFindingsGui.Draw(attach);

            if (attach.badge != null)
                EditorGUILayout.HelpBox($"Only holders of '{attach.badge.badgeName}' wear it.", MessageType.Info);

            if (Application.isPlaying)
                EditorGUILayout.LabelField($"Shown on {attach.AttachedCount} people on this device. You wear it: {(attach.IsOnMe ? "yes" : "no")}");
        }
    }
}
