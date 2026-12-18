using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    /// <summary>Sync Status inspector: what it is for, the events, and in play mode the live facts of this device.</summary>
    [CustomEditor(typeof(SyncStatus))]
    internal sealed class SyncStatusEditor : UnityEditor.Editor
    {
        private static readonly MethodInfo DebugLinesMethod =
            typeof(SyncStatus).GetMethod("DebugLines", BindingFlags.Instance | BindingFlags.NonPublic);

        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("Shows on this device whether per-person state (Group Value, Vote, Record Store, Hit Target counts) is shared " +
                                    "and saved in this session. Put a lamp or a text on its events below a Debug Visibility. In the editor and in a " +
                                    "test session without the RAUM app it reports 'not shared' / 'not saved' — that is the point.", MessageType.Info);

            DrawDefaultInspector();

            if (!Application.isPlaying || targets.Length > 1) return;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Now", EditorStyles.boldLabel);
                if (DebugLinesMethod == null) return;
                object lines;
                try { lines = DebugLinesMethod.Invoke(target, null); }
                catch (TargetInvocationException) { return; }
                if (lines is IEnumerable rows)
                    foreach (var row in rows) EditorGUILayout.LabelField(row?.ToString() ?? "", EditorStyles.miniLabel);
            }
        }
    }
}
