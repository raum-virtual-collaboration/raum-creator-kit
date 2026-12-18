using System;
using System.Collections.Generic;
using System.Linq;
using _App.AppAssets.Tools.ToolFactory;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// Event Gate inspector (SDK-82): each input with its name and optional source in one box — drag the source object,
    /// pick the state from the states of that component, see whether it is shared or this device only. Keeps Sources
    /// aligned with Inputs when inputs are added or removed. Everything else is the default inspector.
    /// </summary>
    [CustomEditor(typeof(EventGate))]
    internal sealed class EventGateEditor : UnityEditor.Editor
    {
        /// <summary>Component types an input can follow; a dragged GameObject resolves to the first one it has.</summary>
        private static readonly Type[] SourceTypes =
        {
            typeof(SnapDropZoneSpawner), typeof(SnapZoneGroup), typeof(InteractiveButton), typeof(SyncedSelector),
            typeof(SyncedValue), typeof(PlayerBadge), typeof(PresenceZone), typeof(RecordStore), typeof(GrabEvents),
            typeof(InteractiveHinge), typeof(SyncedTimer), typeof(StepSequence), typeof(GroupValue), typeof(HitTarget), typeof(GroupRanking), typeof(ValueFormula),
            typeof(HoldAction), typeof(RideArea)
        };

        // Popup order and wording per state
        private static readonly (EventGateSourceState state, string label)[] StateLabels =
        {
            (EventGateSourceState.SnapZoneOccupied, "Occupied (an object is snapped in)"),
            (EventGateSourceState.SnapZoneWrong, "Holds a wrong part (Accept Wrong Parts)"),
            (EventGateSourceState.SnapGroupAllOccupied, "All zones occupied"),
            (EventGateSourceState.SnapGroupRequiredReached, "Required Count reached"),
            (EventGateSourceState.ButtonOn, "On (Toggle / Hold)"),
            (EventGateSourceState.SelectorAtOption, "Option is selected"),
            (EventGateSourceState.ValueAtLeast, "Value at least"),
            (EventGateSourceState.ValueAtMost, "Value at most"),
            (EventGateSourceState.BadgeHeldByAnyone, "Anyone holds it"),
            (EventGateSourceState.BadgeHeldByMe, "This person holds it (this device only)"),
            (EventGateSourceState.ZoneCountAtLeast, "At least N people inside"),
            (EventGateSourceState.ZoneLocalInside, "This person is inside (this device only)"),
            (EventGateSourceState.AttemptRunning, "An attempt is running"),
            (EventGateSourceState.MyAttemptRunning, "This person's attempt is running (this device only)"),
            (EventGateSourceState.GrabHeldByAnyone, "Anyone holds it"),
            (EventGateSourceState.GrabHeldByMe, "This person holds it (this device only)"),
            (EventGateSourceState.HingeOpen, "Open"),
            (EventGateSourceState.TimerCompleted, "Completed (countdown at its end)"),
            (EventGateSourceState.TimerRunning, "Running"),
            (EventGateSourceState.SequenceAtStep, "At step N or later (N steps done)"),
            (EventGateSourceState.SequenceCompleted, "Completed"),
            (EventGateSourceState.GroupAverageAtLeast, "Average at least (someone counts)"),
            (EventGateSourceState.GroupSumAtLeast, "Sum at least"),
            (EventGateSourceState.GroupCountAtLeast, "At least N people counted"),
            (EventGateSourceState.GroupCountAtThresholdAtLeast, "At least N people at the threshold"),
            (EventGateSourceState.GroupAllAtThreshold, "Everyone counted at the threshold"),
            (EventGateSourceState.GroupMineAtLeast, "This person's value at least (this device only)"),
            (EventGateSourceState.GroupMineCounted, "This person's value is counted (this device only)"),
            (EventGateSourceState.HitCountAtLeast, "Hit at least N times"),
            (EventGateSourceState.FormulaAtLeast, "Formula value is at least"),
            (EventGateSourceState.FormulaAtMost, "Formula value is at most"),
            (EventGateSourceState.RankingLeaderIs, "Leader is team N (0 = no leader)"),
            (EventGateSourceState.RankingTopAtLeast, "Top value at least"),
            (EventGateSourceState.HoldDone, "Done (the required time was reached)"),
            (EventGateSourceState.HoldRunning, "Running (someone holds it)"),
            (EventGateSourceState.RideAtStop, "Stands at stop N (not moving)"),
            (EventGateSourceState.RideMoving, "Moving (from the request on, a playing clip)"),
            (EventGateSourceState.DelayWaiting, "Waiting (started, the time is not up yet)"),
            (EventGateSourceState.VoteClosed, "Closed (the counts are final)"),
            (EventGateSourceState.VoteOptionLeads, "Option N leads alone"),
            (EventGateSourceState.VoteMineCast, "This person has voted (this device only)"),
        };

        // Input index → name of an object that was dropped but has nothing to follow
        private readonly Dictionary<int, string> _rejected = new Dictionary<int, string>();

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

            var localInputs = _drawInputs();
            DrawPropertiesExcluding(serializedObject, "m_Script", "inputs", "sources");
            serializedObject.ApplyModifiedProperties();

            if (localInputs.Count > 0)
            {
                EditorGUILayout.HelpBox(
                    $"Input {string.Join(", ", localInputs)} follows a state of this device only: the gate decides on every device " +
                    "from its own inputs, so its result can differ between people. Fine for something only this person sees; " +
                    "for anything shared, use a shared state.", MessageType.Warning);
            }
        }

        /// <returns>Indices of inputs whose source is local.</returns>
        private List<int> _drawInputs()
        {
            var inputs = serializedObject.FindProperty("inputs");
            var sources = serializedObject.FindProperty("sources");
            var local = new List<int>();

            EditorGUILayout.LabelField(new GUIContent("Inputs", "Each input is on or off. Give it a Source and the gate " +
                "follows that state by itself, or leave the source empty and wire Set Input On / Off (index = number of " +
                "the input, first = 0)."), EditorStyles.boldLabel);

            var remove = -1;
            for (var i = 0; i < inputs.arraySize; i++)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.PropertyField(inputs.GetArrayElementAtIndex(i),
                            new GUIContent($"Input {i}", "Name for your own overview. Set Input On / Off take the number."));
                        using (new EditorGUI.DisabledScope(inputs.arraySize <= 1))
                        {
                            if (GUILayout.Button(new GUIContent("-", "Remove this input"), GUILayout.Width(22))) remove = i;
                        }
                    }

                    if (_drawSource(i, inputs, sources)) local.Add(i);
                }
            }

            if (remove >= 0)
            {
                inputs.DeleteArrayElementAtIndex(remove);
                if (remove < sources.arraySize) sources.DeleteArrayElementAtIndex(remove);
                _rejected.Clear();
            }

            if (GUILayout.Button("Add input"))
            {
                var count = inputs.arraySize;
                inputs.arraySize = count + 1;
                inputs.GetArrayElementAtIndex(count).stringValue = ((char)('A' + count % 26)).ToString();
                // Keep Sources aligned once it is in use
                if (sources.arraySize > 0) _ensureSourceCount(sources, count + 1);
            }

            EditorGUILayout.Space();
            return local;
        }

        /// <returns>Whether the input follows a local state.</returns>
        private bool _drawSource(int index, SerializedProperty inputs, SerializedProperty sources)
        {
            var element = index < sources.arraySize ? sources.GetArrayElementAtIndex(index) : null;
            var component = element?.FindPropertyRelative("component").objectReferenceValue as Component;
            var state = element != null ? (EventGateSourceState)element.FindPropertyRelative("state").intValue : EventGateSourceState.None;

            EditorGUI.BeginChangeCheck();
            var picked = EditorGUILayout.ObjectField(new GUIContent("Source", "Optional: drag the object whose state this " +
                "input follows (Snap Drop Zone, Snap Zone Group, Interactive Button, Synced Selector, Synced Value, Player " +
                "Badge, Presence Zone, Record Store, Grab Events, Interactive Hinge, Synced Timer, Step Sequence, Group Value, Hit Target, Group Ranking, Value Formula, Hold Action, Ride Area, Synced Delay). Empty = Set Input On / Off."),
                component, typeof(Object), true);
            if (EditorGUI.EndChangeCheck())
            {
                if (picked == null)
                {
                    _rejected.Remove(index);
                    if (element != null) _clearSource(element);
                    return false;
                }

                var resolved = _resolve(picked);
                if (resolved == null)
                {
                    _rejected[index] = picked.name;
                }
                else
                {
                    _rejected.Remove(index);
                    _ensureSourceCount(sources, inputs.arraySize);
                    element = sources.GetArrayElementAtIndex(index);
                    element.FindPropertyRelative("component").objectReferenceValue = resolved;
                    var states = _statesFor(resolved.GetType());
                    if (!states.Contains(state)) element.FindPropertyRelative("state").intValue = (int)states[0];
                    component = resolved;
                    state = (EventGateSourceState)element.FindPropertyRelative("state").intValue;
                }
            }

            if (_rejected.TryGetValue(index, out var rejectedName))
            {
                EditorGUILayout.HelpBox($"'{rejectedName}' has nothing an input can follow. Drag a Snap Drop Zone, Snap Zone " +
                                        "Group, Interactive Button, Synced Selector, Synced Value, Player Badge, Presence Zone, " +
                                        "Record Store, Grab Events, Interactive Hinge, Synced Timer, Step Sequence, Group Value, Hit Target, Group Ranking, Value Formula, Hold Action, Ride Area or Synced Delay from this scene.", MessageType.Warning);
            }

            if (element == null || (state == EventGateSourceState.None && component == null))
            {
                EditorGUILayout.LabelField("No source: set by Set Input On / Off.", EditorStyles.miniLabel);
                return false;
            }

            if (component == null)
            {
                EditorGUILayout.HelpBox("The source is missing (deleted?) — this input stays off. Drag the object again, or clear it.", MessageType.Error);
                if (GUILayout.Button("Clear source")) _clearSource(element);
                return false;
            }

            var available = _statesFor(component.GetType());
            var selected = Array.IndexOf(available, state);
            var chosen = EditorGUILayout.Popup(new GUIContent("State", "Which state turns the input on."), selected,
                available.Select(s => new GUIContent(_labelOf(s))).ToArray());
            if (chosen >= 0 && chosen != selected)
            {
                element.FindPropertyRelative("state").intValue = (int)available[chosen];
                state = available[chosen];
            }

            if (state == EventGateSourceState.None)
            {
                EditorGUILayout.HelpBox("Pick a State — until then the input is set by Set Input On / Off.", MessageType.Info);
                return false;
            }

            _drawNumber(element, state, component);
            EditorGUILayout.PropertyField(element.FindPropertyRelative("invert"),
                new GUIContent("Invert", "The input is on while the state is NOT true — e.g. the zone is empty, nobody holds the badge."));

            var probe = new EventGateSource { component = component, state = state };
            var problem = _problemOf(component, state, element.FindPropertyRelative("number").floatValue);
            if (problem != null) EditorGUILayout.HelpBox(problem, MessageType.Warning);
            EditorGUILayout.LabelField(probe.IsLocal
                ? "This device only — the gate's result can differ between people."
                : "Shared — the same on every device, also for people joining later.", EditorStyles.miniLabel);
            return probe.IsLocal;
        }

        private static void _drawNumber(SerializedProperty element, EventGateSourceState state, Component component)
        {
            if (!EventGateSource.UsesNumber(state)) return;

            var number = element.FindPropertyRelative("number");
            EditorGUI.BeginChangeCheck();
            float value;
            switch (state)
            {
                case EventGateSourceState.SelectorAtOption:
                    var options = component is SyncedSelector selector && selector.options != null ? selector.options.Length : 0;
                    var labels = new List<GUIContent> { new GUIContent("-1: nothing selected") };
                    for (var i = 0; i < options; i++)
                    {
                        var label = ((SyncedSelector)component).options[i]?.label;
                        labels.Add(new GUIContent(string.IsNullOrEmpty(label) ? $"{i}" : $"{i}: {label}"));
                    }
                    var current = Mathf.RoundToInt(number.floatValue);
                    var picked = EditorGUILayout.Popup(new GUIContent("Option", "The option that turns the input on."),
                        Mathf.Clamp(current + 1, 0, labels.Count - 1), labels.ToArray());
                    value = picked - 1;
                    if (current >= options) EditorGUILayout.HelpBox($"Option {current} does not exist — pick one.", MessageType.Warning);
                    break;
                case EventGateSourceState.ZoneCountAtLeast:
                    value = Mathf.Max(1, EditorGUILayout.IntField(new GUIContent("People", "How many people must be inside."),
                        Mathf.Max(1, Mathf.RoundToInt(number.floatValue))));
                    break;
                case EventGateSourceState.GroupCountAtLeast:
                case EventGateSourceState.GroupCountAtThresholdAtLeast:
                    value = Mathf.Max(1, EditorGUILayout.IntField(new GUIContent("People", "How many people."),
                        Mathf.Max(1, Mathf.RoundToInt(number.floatValue))));
                    break;
                case EventGateSourceState.GroupAverageAtLeast:
                case EventGateSourceState.GroupSumAtLeast:
                case EventGateSourceState.GroupMineAtLeast:
                    value = EditorGUILayout.FloatField(new GUIContent("Limit", "The input is on while the value is this or more."),
                        number.floatValue);
                    break;
                case EventGateSourceState.SequenceAtStep:
                    var stepCount = component is StepSequence stepSequence ? stepSequence.StepCount : int.MaxValue;
                    var stored = Mathf.Max(0, Mathf.RoundToInt(number.floatValue));
                    value = EditorGUILayout.IntField(new GUIContent("Step", "The input is on from this step on: that many " +
                        "steps done; the step count = completed."), stored);
                    value = Mathf.Clamp(value, 0, stepCount);
                    if (stored > stepCount)
                        EditorGUILayout.HelpBox($"Step {stored} does not exist — this sequence has {stepCount} steps.", MessageType.Warning);
                    break;
                case EventGateSourceState.HitCountAtLeast:
                    value = Mathf.Max(1, EditorGUILayout.IntField(new GUIContent("Hits", "The input is on from this many hits on (all shooters, since the last reset)."), Mathf.Max(1, Mathf.RoundToInt(number.floatValue))));
                    break;
                case EventGateSourceState.RankingLeaderIs:
                    value = Mathf.Max(0, EditorGUILayout.IntField(new GUIContent("Team", "Team number 1, 2 …; 0 = no leader " +
                        "(a tie or nothing ranked). Persons: 1 = one person leads alone."), Mathf.Max(0, Mathf.RoundToInt(number.floatValue))));
                    break;
                case EventGateSourceState.RankingTopAtLeast:
                    value = EditorGUILayout.FloatField(new GUIContent("Limit", "The input is on while something is ranked and the value at place 1 is this or more."),
                        number.floatValue);
                    break;
                case EventGateSourceState.RideAtStop:
                    value = Mathf.Max(0, EditorGUILayout.IntField(new GUIContent("Stop", "The stop that turns the input on (0 = first). " +
                        "On while the ride stands there; off while it travels or waits to leave."), Mathf.Max(0, Mathf.RoundToInt(number.floatValue))));
                    break;
                case EventGateSourceState.FormulaAtLeast:
                case EventGateSourceState.FormulaAtMost:
                    value = EditorGUILayout.FloatField(new GUIContent("Limit", state == EventGateSourceState.FormulaAtLeast ?
                        "The input is on while the formula's value is this or more (off while it has an error)." :
                        "The input is on while the formula's value is this or less (off while it has an error)."), number.floatValue);
                    break;
                default:
                    value = EditorGUILayout.FloatField(new GUIContent("Limit",
                        state == EventGateSourceState.ValueAtLeast ? "The input is on while the value is this or more." : "The input is on while the value is this or less."),
                        number.floatValue);
                    break;
            }

            if (EditorGUI.EndChangeCheck()) number.floatValue = value;
        }

        /// <summary>Configuration that makes a source useless; null when fine.</summary>
        private static string _problemOf(Component component, EventGateSourceState state, float number = 0f)
        {
            switch (state)
            {
                case EventGateSourceState.ButtonOn when component is InteractiveButton button && button.mode == InteractiveButtonMode.Button:
                    return "This button is in Button mode: it has no on/off state, the input stays off. Set its Mode to Toggle or Hold.";
                case EventGateSourceState.TimerCompleted when component is SyncedTimer timer && timer.mode != SyncedTimerMode.Countdown:
                    return "Only a Countdown completes — this timer's input never turns on.";
                case EventGateSourceState.GroupAverageAtLeast when component is GroupValue ga && number > ga.max + 0.00001f:
                    return $"The limit {number} is above the Group Value's Max ({ga.max}) — this input never turns on.";
                case EventGateSourceState.GroupMineAtLeast when component is GroupValue gm && number > gm.max + 0.00001f:
                    return $"The limit {number} is above the Group Value's Max ({gm.max}) — this input never turns on.";
                case EventGateSourceState.SequenceAtStep when component is StepSequence sequence && Mathf.RoundToInt(number) > sequence.StepCount:
                    return $"Step {Mathf.RoundToInt(number)} does not exist — this sequence has {sequence.StepCount} steps.";
                case EventGateSourceState.RankingLeaderIs when Mathf.RoundToInt(number) < 0:
                    return $"Team {Mathf.RoundToInt(number)} does not exist — this input never turns on.";
                case EventGateSourceState.RankingLeaderIs when component is GroupRanking gt && gt.rows == GroupRankingRows.Teams && Mathf.RoundToInt(number) > gt.TeamCount:
                    return $"Team {Mathf.RoundToInt(number)} does not exist — this input never turns on.";
                case EventGateSourceState.RankingLeaderIs when component is GroupRanking gp && gp.rows == GroupRankingRows.Persons && Mathf.RoundToInt(number) >= 2:
                    return "Persons: use 1 (one person leads) or 0 (no leader) — this input never turns on.";
                case EventGateSourceState.RideAtStop when component is RideArea clipRide && clipRide.motion == RideMotion.Clip:
                    return "This Ride Area plays a clip and has no stops — this input never turns on. Use 'Moving' for a clip.";
                case EventGateSourceState.RideAtStop when component is RideArea stopRide:
                    var rideStops = stopRide.stops != null ? stopRide.stops.Length : 0;
                    return Mathf.RoundToInt(number) < 0 || Mathf.RoundToInt(number) >= rideStops
                        ? $"Stop {Mathf.RoundToInt(number)} does not exist — this Ride Area has {rideStops} stops, this input never turns on."
                        : null;
                default:
                    return null;
            }
        }

        private static EventGateSourceState[] _statesFor(Type type)
        {
            return StateLabels.Select(e => e.state).Where(s => EventGateSource.ComponentTypeOf(s) is Type t && t.IsAssignableFrom(type)).ToArray();
        }

        private static string _labelOf(EventGateSourceState state)
        {
            foreach (var (s, label) in StateLabels)
            {
                if (s == state) return label;
            }
            return ObjectNames.NicifyVariableName(state.ToString());
        }

        private Component _resolve(Object picked) => ResolveSource(picked, target);

        internal static Component ResolveSource(Object picked, Object owner)
        {
            if (picked == null) return null;

            // An asset's component cannot be referenced from a scene object
            if (EditorUtility.IsPersistent(picked) && !EditorUtility.IsPersistent(owner)) return null;

            if (picked is Component component)
            {
                if (SourceTypes.Any(t => t.IsInstanceOfType(component))) return component;
                picked = component.gameObject;
            }

            if (!(picked is GameObject gameObject)) return null;

            foreach (var type in SourceTypes)
            {
                var found = gameObject.GetComponent(type);
                if (found != null) return found;
            }

            return null;
        }

        private static void _ensureSourceCount(SerializedProperty sources, int count)
        {
            var old = sources.arraySize;
            if (old >= count) return;

            sources.arraySize = count;
            // New array elements copy the last one: start them empty
            for (var i = old; i < count; i++) _clearSource(sources.GetArrayElementAtIndex(i));
        }

        private static void _clearSource(SerializedProperty element)
        {
            element.FindPropertyRelative("component").objectReferenceValue = null;
            element.FindPropertyRelative("state").intValue = (int)EventGateSourceState.None;
            element.FindPropertyRelative("number").floatValue = 0f;
            element.FindPropertyRelative("invert").boolValue = false;
        }

        // Shared with StepSequenceEditor — the same source row
        internal static Type[] SourceComponentTypes => SourceTypes;
        internal static EventGateSourceState[] StatesFor(Type type) => _statesFor(type);
        internal static string LabelOf(EventGateSourceState state) => _labelOf(state);
        internal static void DrawNumber(SerializedProperty element, EventGateSourceState state, Component component) => _drawNumber(element, state, component);
        internal static string ProblemOf(Component component, EventGateSourceState state, float number) => _problemOf(component, state, number);
        internal static void ClearSource(SerializedProperty element) => _clearSource(element);
    }
}
