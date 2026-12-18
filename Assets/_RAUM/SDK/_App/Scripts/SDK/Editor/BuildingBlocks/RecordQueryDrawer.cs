using Raum.Sdk.Formulas;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// Inspector of a Record Query (SDK-121) — the Value Formula row "Record Store · Query": a Pick menu that fills the
    /// fields for the common questions, then the fields; Key only for the fields that use it, Empty Value only with Use
    /// Empty Value. The key is cleaned on edit (trimmed, at most 32 characters) as the store keeps keys, so a read never
    /// has to clean it.
    /// </summary>
    [CustomPropertyDrawer(typeof(RecordQuery))]
    public class RecordQueryDrawer : PropertyDrawer
    {
        private static readonly GUIContent[] Presets =
        {
            new GUIContent("Pick …"),
            new GUIContent("My last completed (time)"),
            new GUIContent("Last completed time (anyone)"),
            new GUIContent("Best by key (Max)"),
            new GUIContent("Lowest by key (Min)"),
            new GUIContent("My best (Max)"),
            new GUIContent("Count of mine"),
            new GUIContent("Average time this round"),
        };

        private static readonly GUIContent PresetLabel =
            new GUIContent("Pick", "Fills the fields below for a common question; adjust them afterwards.");

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            var lines = 1;   // the foldout / label
            if (property.isExpanded) lines += 7 + (_usesKey(property) ? 1 : 0) + (_bool(property, "useEmptyValue") ? 1 : 0);
            return lines * EditorGUIUtility.singleLineHeight + (lines - 1) * EditorGUIUtility.standardVerticalSpacing;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            var line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            property.isExpanded = EditorGUI.Foldout(line, property.isExpanded, label, true);
            if (!property.isExpanded)
            {
                EditorGUI.EndProperty();
                return;
            }

            EditorGUI.indentLevel++;
            line = _next(line);
            var preset = EditorGUI.Popup(line, PresetLabel, 0, Presets);
            if (preset > 0) _applyPreset(property, preset);

            line = _next(line);
            EditorGUI.PropertyField(line, property.FindPropertyRelative("aggregate"));
            line = _next(line);
            EditorGUI.PropertyField(line, property.FindPropertyRelative("field"));

            if (_usesKey(property))
            {
                line = _next(line);
                var key = property.FindPropertyRelative("key");
                EditorGUI.BeginChangeCheck();
                var text = EditorGUI.DelayedTextField(line, new GUIContent("Key", _keyTooltip(property)), key.stringValue);
                if (EditorGUI.EndChangeCheck()) key.stringValue = RecordFormulaSymbols.CleanKey(text);
            }

            line = _next(line);
            EditorGUI.PropertyField(line, property.FindPropertyRelative("who"));
            line = _next(line);
            EditorGUI.PropertyField(line, property.FindPropertyRelative("rounds"));
            line = _next(line);
            EditorGUI.PropertyField(line, property.FindPropertyRelative("completedOnly"));
            line = _next(line);
            EditorGUI.PropertyField(line, property.FindPropertyRelative("useEmptyValue"));
            if (_bool(property, "useEmptyValue"))
            {
                line = _next(line);
                EditorGUI.PropertyField(line, property.FindPropertyRelative("emptyValue"));
            }

            EditorGUI.indentLevel--;
            EditorGUI.EndProperty();
        }

        /// <summary>The defaults of a new RecordQuery — for a row added by copying the previous one (Value Formula rows).</summary>
        public static void ResetToDefaults(SerializedProperty query)
        {
            if (query == null) return;
            _set(query, "aggregate", (int)RecordAggregate.Last);
            _set(query, "field", (int)RecordField.Value);
            var key = query.FindPropertyRelative("key");
            if (key != null) key.stringValue = "";
            _set(query, "who", (int)RecordWho.Everyone);
            _set(query, "rounds", (int)RecordTableRounds.All);
            var completed = query.FindPropertyRelative("completedOnly");
            if (completed != null) completed.boolValue = true;
            var useEmpty = query.FindPropertyRelative("useEmptyValue");
            if (useEmpty != null) useEmpty.boolValue = false;
            var empty = query.FindPropertyRelative("emptyValue");
            if (empty != null) empty.floatValue = 0f;
        }

        private static void _applyPreset(SerializedProperty property, int preset)
        {
            switch (preset)
            {
                case 1: // My last completed: its time (Duration needs no key; switch to Value + Key for a score)
                    _fill(property, RecordAggregate.Last, RecordField.Duration, RecordWho.Mine, RecordTableRounds.All);
                    break;
                case 2:
                    _fill(property, RecordAggregate.Last, RecordField.Duration, RecordWho.Everyone, RecordTableRounds.All);
                    break;
                case 3:
                    _fill(property, RecordAggregate.Max, RecordField.Value, RecordWho.Everyone, RecordTableRounds.All);
                    break;
                case 4:
                    _fill(property, RecordAggregate.Min, RecordField.Value, RecordWho.Everyone, RecordTableRounds.All);
                    break;
                case 5:
                    _fill(property, RecordAggregate.Max, RecordField.Value, RecordWho.Mine, RecordTableRounds.All);
                    break;
                case 6:
                    _fill(property, RecordAggregate.Count, RecordField.Record, RecordWho.Mine, RecordTableRounds.All);
                    break;
                case 7:
                    _fill(property, RecordAggregate.Average, RecordField.Duration, RecordWho.Everyone, RecordTableRounds.Current);
                    break;
            }
        }

        private static void _fill(SerializedProperty property, RecordAggregate aggregate, RecordField? field, RecordWho who,
            RecordTableRounds rounds)
        {
            _set(property, "aggregate", (int)aggregate);
            if (field.HasValue) _set(property, "field", (int)field.Value);
            _set(property, "who", (int)who);
            _set(property, "rounds", (int)rounds);
            var completed = property.FindPropertyRelative("completedOnly");
            if (completed != null) completed.boolValue = true;
        }

        private static void _set(SerializedProperty property, string name, int enumIndexValue)
        {
            var child = property.FindPropertyRelative(name);
            if (child != null) child.intValue = enumIndexValue;
        }

        private static bool _usesKey(SerializedProperty property)
        {
            var field = property.FindPropertyRelative("field");
            if (field == null) return true;
            var value = (RecordField)field.intValue;
            return value == RecordField.Value || value == RecordField.MarkCount || value == RecordField.MarkTime;
        }

        private static string _keyTooltip(SerializedProperty property)
        {
            var field = property.FindPropertyRelative("field");
            return field != null && (RecordField)field.intValue == RecordField.Value
                ? "The value key (Record At Complete: the Synced Value's object name; Computed At Complete: its key)."
                : "The mark name (as in Mark / Mark Once). Mark Count: empty = all marks.";
        }

        private static bool _bool(SerializedProperty property, string name)
        {
            var child = property.FindPropertyRelative(name);
            return child != null && child.boolValue;
        }

        private static Rect _next(Rect line)
        {
            line.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            return line;
        }
    }
}
