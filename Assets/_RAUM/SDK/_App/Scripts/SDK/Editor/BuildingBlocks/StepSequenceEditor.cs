using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// Step Sequence inspector: per step a box with its index and name, move / remove buttons and an optional source
    /// (drag the object, pick the state — the same row as an Event Gate input). A step without a source shows its Id
    /// (Step(id)). Everything else is the default inspector, plus hints and a live status in play mode.
    /// </summary>
    [CustomEditor(typeof(StepSequence))]
    internal sealed class StepSequenceEditor : UnityEditor.Editor
    {
        private static readonly FieldInfo DecidesHereField =
            typeof(StepSequence).GetField("_decidesHere", BindingFlags.Instance | BindingFlags.NonPublic);

        // Step index → message of an object that was dropped but cannot be followed
        private readonly Dictionary<int, string> _rejected = new Dictionary<int, string>();

        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));

            if (targets.Length > 1)
            {
                DrawPropertiesExcluding(serializedObject, "m_Script");
                serializedObject.ApplyModifiedProperties();
                return;
            }

            _drawSteps();
            DrawPropertiesExcluding(serializedObject, "m_Script", "steps");
            serializedObject.ApplyModifiedProperties();

            var sequence = (StepSequence)target;
            _drawHints(sequence);
            if (Application.isPlaying) _drawStatus(sequence);
        }

        private void _drawSteps()
        {
            var steps = serializedObject.FindProperty("steps");

            EditorGUILayout.LabelField(new GUIContent("Steps", "The steps in their order (first = 0). A step with a Source is " +
                "done while that state is on; a step without one is done by Set Step Done (index) or Step (id)."), EditorStyles.boldLabel);

            var remove = -1;
            var moveUp = -1;
            var moveDown = -1;
            for (var i = 0; i < steps.arraySize; i++)
            {
                var element = steps.GetArrayElementAtIndex(i);
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField($"{i} ·", GUILayout.Width(26));
                        EditorGUILayout.PropertyField(element.FindPropertyRelative("name"), GUIContent.none);
                        using (new EditorGUI.DisabledScope(i == 0))
                        {
                            if (GUILayout.Button(new GUIContent("↑", "Move this step up"), GUILayout.Width(24))) moveUp = i;
                        }
                        using (new EditorGUI.DisabledScope(i >= steps.arraySize - 1))
                        {
                            if (GUILayout.Button(new GUIContent("↓", "Move this step down"), GUILayout.Width(24))) moveDown = i;
                        }
                        if (GUILayout.Button(new GUIContent("−", "Remove this step"), GUILayout.Width(24))) remove = i;
                    }

                    _drawSource(i, element);
                }
            }

            // Mutations after the loop, one at a time; the rejected hints are per index and would point at other steps
            if (remove >= 0)
            {
                steps.DeleteArrayElementAtIndex(remove);
                _rejected.Clear();
            }
            else if (moveUp > 0)
            {
                steps.MoveArrayElement(moveUp, moveUp - 1);
                _rejected.Clear();
            }
            else if (moveDown >= 0 && moveDown < steps.arraySize - 1)
            {
                steps.MoveArrayElement(moveDown, moveDown + 1);
                _rejected.Clear();
            }

            if (GUILayout.Button("Add step"))
            {
                var count = steps.arraySize;
                steps.arraySize = count + 1;
                var added = steps.GetArrayElementAtIndex(count);
                added.FindPropertyRelative("name").stringValue = $"Step {count + 1}";
                added.FindPropertyRelative("id").intValue = count;
                // A new array element copies the last one: start without a source
                EventGateEditor.ClearSource(added.FindPropertyRelative("source"));
            }

            EditorGUILayout.Space();
        }

        private void _drawSource(int index, SerializedProperty step)
        {
            var element = step.FindPropertyRelative("source");
            var component = element.FindPropertyRelative("component").objectReferenceValue as Component;
            var state = (EventGateSourceState)element.FindPropertyRelative("state").intValue;

            EditorGUI.BeginChangeCheck();
            var picked = EditorGUILayout.ObjectField(new GUIContent("Source", "Optional: drag the object whose state marks " +
                "this step done (Snap Drop Zone, Snap Zone Group, Interactive Button, Synced Selector, Synced Value, Player " +
                "Badge, Presence Zone, Record Store, Grab Events, Interactive Hinge, Synced Timer, Step Sequence). Empty = " +
                "Set Step Done / Step (id)."), component, typeof(Object), true);
            if (EditorGUI.EndChangeCheck())
            {
                if (picked == null)
                {
                    _rejected.Remove(index);
                    EventGateEditor.ClearSource(element);
                    return;
                }

                var resolved = EventGateEditor.ResolveSource(picked, target);
                if (resolved != null && resolved == target)
                {
                    _rejected[index] = "A sequence cannot follow itself.";
                }
                else if (resolved == null)
                {
                    _rejected[index] = $"'{picked.name}' has nothing a step can follow. Drag a Snap Drop Zone, Snap Zone " +
                                       "Group, Interactive Button, Synced Selector, Synced Value, Player Badge, Presence Zone, " +
                                       "Record Store, Grab Events, Interactive Hinge, Synced Timer or Step Sequence from this scene.";
                }
                else
                {
                    _rejected.Remove(index);
                    element.FindPropertyRelative("component").objectReferenceValue = resolved;
                    var states = EventGateEditor.StatesFor(resolved.GetType());
                    if (!states.Contains(state)) element.FindPropertyRelative("state").intValue = (int)states[0];
                    component = resolved;
                    state = (EventGateSourceState)element.FindPropertyRelative("state").intValue;
                }
            }

            if (_rejected.TryGetValue(index, out var rejected))
                EditorGUILayout.HelpBox(rejected, MessageType.Warning);

            if (state == EventGateSourceState.None && component == null)
            {
                EditorGUILayout.PropertyField(step.FindPropertyRelative("id"));
                EditorGUILayout.LabelField("No source: done by Set Step Done (index) or Step (id).", EditorStyles.miniLabel);
                return;
            }

            if (component == null)
            {
                EditorGUILayout.HelpBox("The source is missing (deleted?) — this step never becomes done. Drag the object again, or clear it.", MessageType.Error);
                if (GUILayout.Button("Clear source")) EventGateEditor.ClearSource(element);
                return;
            }

            var available = EventGateEditor.StatesFor(component.GetType());
            var selected = Array.IndexOf(available, state);
            var chosen = EditorGUILayout.Popup(new GUIContent("State", "Which state marks the step done."), selected,
                available.Select(s => new GUIContent(EventGateEditor.LabelOf(s))).ToArray());
            if (chosen >= 0 && chosen != selected)
            {
                element.FindPropertyRelative("state").intValue = (int)available[chosen];
                state = available[chosen];
            }

            if (state == EventGateSourceState.None)
            {
                EditorGUILayout.HelpBox("Pick a State — until then the step is done by Set Step Done / Step (id).", MessageType.Info);
                return;
            }

            EventGateEditor.DrawNumber(element, state, component);
            EditorGUILayout.PropertyField(element.FindPropertyRelative("invert"),
                new GUIContent("Invert", "The step is done while the state is NOT true — e.g. the zone is empty, nobody holds the badge."));

            if (component == target)
                EditorGUILayout.HelpBox("A sequence cannot follow itself.", MessageType.Error);

            var probe = new EventGateSource { component = component, state = state };
            var problem = EventGateEditor.ProblemOf(component, state, element.FindPropertyRelative("number").floatValue);
            if (problem != null) EditorGUILayout.HelpBox(problem, MessageType.Warning);
            EditorGUILayout.LabelField(probe.IsLocal
                ? "This device only — the sequence can differ between people."
                : "Shared — the same on every device, also for people joining later.", EditorStyles.miniLabel);
        }

        private static void _drawHints(StepSequence sequence)
        {
            if (sequence.steps == null) return;

            var anySourced = false;
            for (var i = 0; i < sequence.steps.Length; i++)
            {
                if (sequence.GetSource(i) == null) continue;
                anySourced = true;
                break;
            }

            if (anySourced && sequence.onWrongStep != WrongStepAction.CountOnly)
            {
                EditorGUILayout.HelpBox("Parts stay where they are: Back One Step / Reset All move the sequence back, but a step " +
                                        "whose part is still in place counts as done again at once. Use Count Only, or wire " +
                                        "On Wrong Step to a Reset Area's ResetAll().", MessageType.Info);
            }

            // A networked sequence with a step that follows a state of this device only: the Check's finding, one per step
            SdkFindingsGui.Draw(sequence, "sequence-local-source");
        }

        private static void _drawStatus(StepSequence sequence)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Status (play mode)", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.IntField("Current step", sequence.CurrentStep);
                EditorGUILayout.IntField("Errors", sequence.ErrorCount);
                EditorGUILayout.Toggle("Completed", sequence.IsCompleted);
                EditorGUILayout.IntField("Last wrong step", sequence.LastWrongStep);
                var decides = DecidesHereField != null && DecidesHereField.GetValue(sequence) is bool b && b;
                EditorGUILayout.LabelField("Decides on this device", decides ? "yes" : "no");
            }
        }
    }
}
