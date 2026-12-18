using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// Hit Target inspector: what can be hit, only the fields that matter for the chosen kind, hints for the settings
    /// that do nothing, and in play mode the hit count and the last hit. The collider count is recomputed when the
    /// inspector opens and after a change, never per repaint.
    /// </summary>
    [CustomEditor(typeof(HitTarget))]
    [CanEditMultipleObjects]
    internal sealed class HitTargetEditor : UnityEditor.Editor
    {
        private static readonly MethodInfo DebugLinesMethod =
            typeof(HitTarget).GetMethod("DebugLines", BindingFlags.Instance | BindingFlags.NonPublic);

        private int _colliderCount;

        private void OnEnable() => Recompute();

        private void Recompute()
        {
            _colliderCount = 0;
            if (targets.Length != 1 || !(target is HitTarget hit)) return;
            _colliderCount = hit.GetComponentsInChildren<Collider>(true).Length;
        }

        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            if (targets.Length > 1)
            {
                DrawDefaultInspector();
                return;
            }

            var hit = (HitTarget)target;
            serializedObject.Update();
            EditorGUI.BeginChangeCheck();

            bool people = hit.targets == HitTargetKind.People;
            EditorGUILayout.HelpBox(
                people
                    ? "Every other person can be hit (head, torso, hands) — one per location is enough."
                    : $"The colliders below can be hit: {_colliderCount} found.",
                MessageType.Info);
            SdkFindingsGui.Draw(hit, "hit-target-no-collider");

            EditorGUILayout.PropertyField(serializedObject.FindProperty("targets"));
            if (people)
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("badge"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("bodyParts"));
            }
            else
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("directionCheck"));
            }
            EditorGUILayout.PropertyField(serializedObject.FindProperty("ignoreShooterBadges"), true);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("effectPoint"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("saveWithSession"));

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("OnHit"));
            if (people || hit.OnLocalHit.GetPersistentEventCount() > 0)
            {
                SdkFindingsGui.Draw(hit, "hit-local-hit-on-object");
                EditorGUILayout.PropertyField(serializedObject.FindProperty("OnLocalHit"));
            }
            EditorGUILayout.PropertyField(serializedObject.FindProperty("OnHitEffect"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("OnHitCountChanged"));

            serializedObject.ApplyModifiedProperties();
            if (EditorGUI.EndChangeCheck()) Recompute();

            if (Application.isPlaying) _drawNow(hit);
        }

        private static void _drawNow(HitTarget hit)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Now", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Hits", hit.HitCount.ToString());
                EditorGUILayout.LabelField("Last hit",
                    $"{hit.LastHitPart} at {hit.LastHitPoint} (decided here: {(hit.WasLastHitMine ? "yes" : "no")})");

                if (DebugLinesMethod == null) return;
                object lines;
                try { lines = DebugLinesMethod.Invoke(hit, null); }
                catch (TargetInvocationException) { return; }
                if (lines is string single) EditorGUILayout.LabelField(single, EditorStyles.miniLabel);
                else if (lines is IEnumerable rows)
                    foreach (var row in rows) EditorGUILayout.LabelField(row?.ToString() ?? "", EditorStyles.miniLabel);
            }
        }
    }
}
