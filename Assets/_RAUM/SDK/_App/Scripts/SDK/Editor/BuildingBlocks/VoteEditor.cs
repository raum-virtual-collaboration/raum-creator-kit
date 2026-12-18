using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// Vote inspector: a short explanation, the default fields, the Check's findings for its settings, and in play mode
    /// the live counts, total, leader, closed state and this person's vote.
    /// </summary>
    [CustomEditor(typeof(Vote))]
    internal sealed class VoteEditor : UnityEditor.Editor
    {
        private static readonly MethodInfo DebugLinesMethod =
            typeof(Vote).GetMethod("DebugLines", BindingFlags.Instance | BindingFlags.NonPublic);

        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            if (targets.Length > 1)
            {
                DrawDefaultInspector();
                return;
            }

            var vote = (Vote)target;
            EditorGUILayout.HelpBox("One vote per person; the counts, the total, the leader and the closed state are the same for everyone. " +
                                    "VoteFor(n) from a networked button acts for the person who pressed.", MessageType.Info);

            DrawDefaultInspector();

            SdkFindingsGui.Draw(vote, "vote-options", "vote-correct-option", "vote-save-without-keep");

            if (Application.isPlaying) _drawNow(vote);
        }

        private static void _drawNow(Vote vote)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Now", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("State", vote.IsClosed ? "closed" : "open");
                EditorGUILayout.LabelField("My vote", vote.MyVote < 0 ? "none" : vote.MyVote.ToString());
                EditorGUILayout.LabelField("Total votes", vote.TotalVotes.ToString());
                EditorGUILayout.LabelField("Leader", vote.Leader < 0 ? "none / tie" : vote.Leader.ToString());
                for (var i = 0; i < vote.OptionCount; i++)
                {
                    var option = vote.options[i];
                    EditorGUILayout.LabelField($"  {i}: {(option != null ? option.name : "")}", vote.CountOf(i).ToString());
                }
                if (vote.correctOption >= 0) EditorGUILayout.LabelField("Correct", vote.CorrectCount.ToString());

                if (DebugLinesMethod == null) return;
                object lines;
                try { lines = DebugLinesMethod.Invoke(vote, null); }
                catch (TargetInvocationException) { return; }
                if (lines is string single) EditorGUILayout.LabelField(single, EditorStyles.miniLabel);
                else if (lines is IEnumerable rows)
                    foreach (var row in rows) EditorGUILayout.LabelField(row?.ToString() ?? "", EditorStyles.miniLabel);
            }
        }
    }
}
