using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// Group Ranking inspector: a short explanation, the fields of the chosen row kind (Teams or Persons), one foldout
    /// per team for its events, the Check's findings for this ranking (SdkFindingsGui), and in play mode the live ranking.
    /// </summary>
    [CustomEditor(typeof(GroupRanking))]
    internal sealed class GroupRankingEditor : UnityEditor.Editor
    {
        private static readonly MethodInfo DebugLinesMethod =
            typeof(GroupRanking).GetMethod("DebugLines", BindingFlags.Instance | BindingFlags.NonPublic);

        // Fields that only mean something for one row kind
        private static readonly string[] TeamsOnly = { "teams", "teamValue", "order", "hideEmpty" };
        private static readonly string[] PersonsOnly = { "person", "youText", "emptyCell" };

        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            if (targets.Length > 1)
            {
                DrawDefaultInspector();
                return;
            }

            var ranking = (GroupRanking)target;
            EditorGUILayout.HelpBox("Compares the people of a Group Value — by team (Player Badges) or person by person. " +
                                    "Nothing is stored: everyone sees the same ranking.", MessageType.Info);

            serializedObject.Update();
            var teams = ranking.rows == GroupRankingRows.Teams;
            var property = serializedObject.GetIterator();
            for (var enter = true; property.NextVisible(enter); enter = false)
            {
                var name = property.name;
                if (name == "m_Script")
                {
                    using (new EditorGUI.DisabledScope(true)) EditorGUILayout.PropertyField(property);
                    continue;
                }

                if (!teams && Array.IndexOf(TeamsOnly, name) >= 0) continue;
                if (teams && Array.IndexOf(PersonsOnly, name) >= 0) continue;

                if (name == "teams") _drawTeams(property);
                else EditorGUILayout.PropertyField(property, true);
            }
            serializedObject.ApplyModifiedProperties();

            _drawHints(ranking);

            if (Application.isPlaying) _drawNow(ranking);
        }

        // One foldout per team: badge and label, then the four events
        private static void _drawTeams(SerializedProperty teams)
        {
            teams.isExpanded = EditorGUILayout.Foldout(teams.isExpanded, new GUIContent(teams.displayName, teams.tooltip), true);
            if (!teams.isExpanded) return;

            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(teams.FindPropertyRelative("Array.size"));
            for (var i = 0; i < teams.arraySize; i++)
            {
                var team = teams.GetArrayElementAtIndex(i);
                var badge = team.FindPropertyRelative("badge");
                var label = team.FindPropertyRelative("label");
                var title = label.stringValue;
                if (string.IsNullOrEmpty(title)) title = badge.objectReferenceValue != null ? badge.objectReferenceValue.name : "no badge";
                team.isExpanded = EditorGUILayout.Foldout(team.isExpanded, $"Team {i + 1}: {title}", true);
                if (!team.isExpanded) continue;

                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(badge);
                EditorGUILayout.PropertyField(label);
                EditorGUILayout.PropertyField(team.FindPropertyRelative("OnValueChanged"));
                EditorGUILayout.PropertyField(team.FindPropertyRelative("OnMembersChanged"));
                EditorGUILayout.PropertyField(team.FindPropertyRelative("OnLeading"));
                EditorGUILayout.PropertyField(team.FindPropertyRelative("OnNotLeading"));
                EditorGUI.indentLevel--;
            }
            EditorGUI.indentLevel--;
        }

        private static void _drawHints(GroupRanking ranking)
        {
            // The Check's findings for this ranking: no Group Value, team badges, filter conflicts, departed people, ...
            SdkFindingsGui.Draw(ranking);

            // Not a check: a hint about the Persons list
            if (ranking.rows == GroupRankingRows.Persons && !ranking.hideZero)
                EditorGUILayout.HelpBox("Top N without zeros: turn Hide Zero on.", MessageType.Info);
        }

        private static void _drawNow(GroupRanking ranking)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Now", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Leader", ranking.LeaderNumber == 0 ? "none" : ranking.LeaderNumber.ToString());
                EditorGUILayout.LabelField("Tie", ranking.IsTie ? "yes" : "no");
                EditorGUILayout.LabelField("Top Value", ranking.TopValue.ToString("0.###"));
                EditorGUILayout.LabelField("Ranked", ranking.RankedCount.ToString());
                EditorGUILayout.LabelField("My Place", ranking.MyPlace == 0 ? "not ranked" : ranking.MyPlace.ToString());
                EditorGUILayout.LabelField("My Team", ranking.MyTeamNumber == 0 ? "none" : ranking.MyTeamNumber.ToString());

                if (DebugLinesMethod == null) return;
                object lines;
                try { lines = DebugLinesMethod.Invoke(ranking, null); }
                catch (TargetInvocationException) { return; }
                if (lines is string single) EditorGUILayout.LabelField(single, EditorStyles.miniLabel);
                else if (lines is IEnumerable rows)
                    foreach (var row in rows) EditorGUILayout.LabelField(row?.ToString() ?? "", EditorStyles.miniLabel);
            }
        }
    }
}
