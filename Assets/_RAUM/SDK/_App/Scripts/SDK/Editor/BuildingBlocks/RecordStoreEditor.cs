using System.Collections.Generic;
using System.Globalization;
using Raum.Sdk.Formulas;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// Record Store inspector: the default inspector plus, per Computed At Complete entry, its compile status and the
    /// names it reads (with a yellow "not recorded anywhere"), a "Try it" preview over typed numbers (play mode can fill
    /// them from the last finished record), and an estimate of how many attempts fit in the shared 32 KB document. The
    /// scan and the compile run when the inspector opens and after a change, never per repaint.
    /// </summary>
    [CustomEditor(typeof(RecordStore))]
    [CanEditMultipleObjects]
    internal sealed class RecordStoreEditor : UnityEditor.Editor
    {
        private static readonly string[] Examples =
        {
            "marks(\"hit\") * 10 - marks(\"miss\") * 5",
            "max(0, 1000 - duration * 10)",
            "value(\"score\", 0) / max(1, duration)"
        };

        private int _perAttempt;
        private int _fits;
        private int _computedKeys;
        private bool _hasEstimate;

        private List<SdkDoctor.RecordComputedInfo> _entries = new List<SdkDoctor.RecordComputedInfo>();
        private SdkDoctor.RecordTableWrites _writes;
        private readonly List<List<SdkDoctor.RecordFormulaUse>> _uses = new List<List<SdkDoctor.RecordFormulaUse>>();

        private bool _tryOpen;
        private double _duration = 30d;
        private double _attempt = 1d;
        private double _round;
        private readonly Dictionary<string, double> _values = new Dictionary<string, double>();
        private readonly HashSet<string> _valueMissing = new HashSet<string>();
        private readonly Dictionary<string, double> _markTimes = new Dictionary<string, double>();
        private readonly HashSet<string> _markMissing = new HashSet<string>();
        private readonly Dictionary<string, int> _markCounts = new Dictionary<string, int>();
        private string _loadNote = "";

        private void OnEnable() => Recompute();

        private void Recompute()
        {
            _hasEstimate = false;
            _entries = new List<SdkDoctor.RecordComputedInfo>();
            _uses.Clear();
            _writes = null;
            if (targets.Length != 1 || !(target is RecordStore store)) return;

            var writes = SdkDoctor.RecordTableCollectWrites();
            _writes = SdkDoctor.RecordWritesOf(store, writes);
            SdkDoctor.RecordBudgetEstimate(store, out _perAttempt, out _fits, out _, out _);
            _computedKeys = SdkDoctor.RecordComputedKeys(store).Count;
            _hasEstimate = true;

            _entries = SdkDoctor.RecordComputedCompile(store);
            foreach (var info in _entries) _uses.Add(SdkDoctor.RecordFormulaUses(info));
        }

        public override void OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            if (EditorGUI.EndChangeCheck()) Recompute();

            if (targets.Length != 1 || !(target is RecordStore store)) return;

            DrawComputed(store);

            if (_hasEstimate)
            {
                var computed = _computedKeys > 0 ? $", {_computedKeys} computed value{(_computedKeys == 1 ? "" : "s")} included" : "";
                EditorGUILayout.HelpBox(
                    $"About {_fits} attempts fit in 32 KB (estimate {_perAttempt} B per attempt{computed}); Max Records {store.maxRecords}.",
                    store.maxRecords > _fits ? MessageType.Warning : MessageType.Info);
            }

            if (store.concurrentAttempts == RecordStoreConcurrency.OnePerPerson)
            {
                EditorGUILayout.HelpBox(
                    "Each person runs their own attempt. Steer each person's panel with the On Local Attempt events; take per-person inputs from Synced Selectors with Networked off (Record Value). Abort All ends everyone's attempt.",
                    MessageType.Info);
            }
        }

        // ---------------------------------------------------------------- Computed At Complete

        private void DrawComputed(RecordStore store)
        {
            var entries = store.computedAtComplete;
            if (entries == null || entries.Length == 0) return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Computed At Complete status", EditorStyles.boldLabel);

            DrawExamples(store);

            if (_entries.Count == 0)
            {
                EditorGUILayout.HelpBox("No entry has a key or an expression yet.", MessageType.None);
                return;
            }

            for (var i = 0; i < _entries.Count; i++) DrawEntryStatus(_entries[i], _uses[i]);

            DrawTryIt();
        }

        // Three starter formulas, offered only for an entry whose expression is still empty
        private void DrawExamples(RecordStore store)
        {
            var array = store.computedAtComplete;
            for (var i = 0; i < array.Length; i++)
            {
                if (array[i] == null || !string.IsNullOrWhiteSpace(array[i].expression)) continue;

                EditorGUILayout.LabelField($"Entry {i + 1} is empty. Start from an example:", EditorStyles.miniLabel);
                foreach (var example in Examples)
                {
                    if (!GUILayout.Button(example, EditorStyles.miniButton)) continue;
                    serializedObject.Update();
                    serializedObject.FindProperty("computedAtComplete").GetArrayElementAtIndex(i).FindPropertyRelative("expression").stringValue = example;
                    serializedObject.ApplyModifiedProperties();
                    Recompute();
                    GUIUtility.ExitGUI();
                }
                break; // one empty entry at a time keeps the inspector short
            }
        }

        private void DrawEntryStatus(SdkDoctor.RecordComputedInfo info, List<SdkDoctor.RecordFormulaUse> uses)
        {
            var name = info.Key.Length > 0 ? $"'{info.Key}'" : $"#{info.Index + 1}";
            if (info.Expression.Trim().Length == 0)
            {
                EditorGUILayout.HelpBox($"{name}: no expression, nothing is computed.", MessageType.None);
                return;
            }

            if (info.Key.Length == 0)
                EditorGUILayout.HelpBox($"{name}: no Key, the result has nowhere to go.", MessageType.Error);

            if (!info.Compiled)
            {
                FormulaEditorGui.Draw(info.Expression, info.Error);
                return;
            }

            for (var w = 0; w < info.Program.Warnings.Count; w++) FormulaEditorGui.Draw(info.Expression, info.Program.Warnings[w]);
            EditorGUILayout.LabelField($"{name}: compiles", EditorStyles.miniLabel);

            var known = _writes;
            var recordedValues = known?.Values;
            var recordedMarks = known?.Marks;
            var dynamicValues = known != null && known.DynamicValues;
            var dynamicMarks = known != null && known.DynamicMarks;

            foreach (var use in uses)
            {
                if (use.Key.Length == 0 && use.Kind != SdkDoctor.RecordFormulaUseKind.Marks) continue;

                var label = DescribeUse(use);
                bool recorded;
                if (use.Kind == SdkDoctor.RecordFormulaUseKind.Value || use.Kind == SdkDoctor.RecordFormulaUseKind.Has)
                    recorded = dynamicValues || (recordedValues != null && recordedValues.Contains(use.Key)) || ComputedEarlier(use.Key, info.Index);
                else
                    recorded = dynamicMarks || use.Key.Length == 0 || (recordedMarks != null && recordedMarks.Contains(use.Key));

                var style = new GUIStyle(EditorStyles.miniLabel);
                if (!recorded) style.normal.textColor = new Color(0.85f, 0.6f, 0.05f);
                EditorGUILayout.LabelField("      " + label + (recorded ? "  (recorded)" : "  (not recorded anywhere)"), style);
            }
        }

        private bool ComputedEarlier(string key, int index)
        {
            foreach (var other in _entries)
                if (other.Index < index && other.Key == key && other.Expression.Trim().Length > 0) return true;
            return false;
        }

        private static string DescribeUse(SdkDoctor.RecordFormulaUse use)
        {
            switch (use.Kind)
            {
                case SdkDoctor.RecordFormulaUseKind.Value: return $"value '{use.Key}'";
                case SdkDoctor.RecordFormulaUseKind.Has: return $"has '{use.Key}'";
                case SdkDoctor.RecordFormulaUseKind.Mark: return $"mark \"{use.Key}\" (seconds)";
                default: return use.Key.Length == 0 ? "marks (all)" : $"marks \"{use.Key}\" (count)";
            }
        }

        // ---------------------------------------------------------------- Try it

        private void DrawTryIt()
        {
            _tryOpen = EditorGUILayout.Foldout(_tryOpen, "Try it", true);
            if (!_tryOpen) return;

            EditorGUI.indentLevel++;
            _duration = EditorGUILayout.DoubleField("duration", _duration);
            _attempt = EditorGUILayout.DoubleField("attempt", _attempt);
            _round = EditorGUILayout.DoubleField("round", _round);

            var valueKeys = new List<string>();
            var markNames = new List<string>();
            var countNames = new List<string>();
            for (var i = 0; i < _entries.Count; i++)
            {
                foreach (var use in _uses[i])
                {
                    switch (use.Kind)
                    {
                        case SdkDoctor.RecordFormulaUseKind.Value:
                        case SdkDoctor.RecordFormulaUseKind.Has:
                            if (use.Key.Length > 0 && !valueKeys.Contains(use.Key) && !ComputedEarlier(use.Key, _entries[i].Index)) valueKeys.Add(use.Key);
                            break;
                        case SdkDoctor.RecordFormulaUseKind.Mark:
                            if (use.Key.Length > 0 && !markNames.Contains(use.Key)) markNames.Add(use.Key);
                            break;
                        default:
                            if (!countNames.Contains(use.Key)) countNames.Add(use.Key);
                            break;
                    }
                }
            }

            foreach (var key in valueKeys)
            {
                EditorGUILayout.BeginHorizontal();
                var present = EditorGUILayout.ToggleLeft("", !_valueMissing.Contains(key), GUILayout.Width(18));
                EditorGUI.BeginDisabledGroup(!present);
                _values.TryGetValue(key, out var v);
                _values[key] = EditorGUILayout.DoubleField($"value '{key}'", v);
                EditorGUI.EndDisabledGroup();
                EditorGUILayout.EndHorizontal();
                if (present) _valueMissing.Remove(key); else _valueMissing.Add(key);
            }

            foreach (var name in markNames)
            {
                EditorGUILayout.BeginHorizontal();
                var present = EditorGUILayout.ToggleLeft("", !_markMissing.Contains(name), GUILayout.Width(18));
                EditorGUI.BeginDisabledGroup(!present);
                _markTimes.TryGetValue(name, out var v);
                _markTimes[name] = EditorGUILayout.DoubleField($"mark \"{name}\" at (s)", v);
                EditorGUI.EndDisabledGroup();
                EditorGUILayout.EndHorizontal();
                if (present) _markMissing.Remove(name); else _markMissing.Add(name);
            }

            foreach (var name in countNames)
            {
                _markCounts.TryGetValue(name, out var c);
                _markCounts[name] = Mathf.Max(0, EditorGUILayout.IntField(name.Length == 0 ? "marks (all)" : $"marks \"{name}\"", c));
            }

            if (Application.isPlaying && target is RecordStore store)
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Load the last finished record")) LoadLast(store, RecordWho.Everyone, valueKeys, markNames, countNames);
                if (GUILayout.Button("Load my last")) LoadLast(store, RecordWho.Mine, valueKeys, markNames, countNames);
                EditorGUILayout.EndHorizontal();
                if (_loadNote.Length > 0) EditorGUILayout.LabelField(_loadNote, EditorStyles.miniLabel);
            }
            else
            {
                EditorGUILayout.LabelField("In play mode the numbers can be loaded from the last finished record.", EditorStyles.miniLabel);
            }

            EditorGUILayout.LabelField("Results, in order", EditorStyles.boldLabel);
            var record = new TryRecord();
            foreach (var pair in _values) if (!_valueMissing.Contains(pair.Key)) record.Values[pair.Key] = pair.Value;
            foreach (var pair in _markTimes) if (!_markMissing.Contains(pair.Key)) record.FirstMarks[pair.Key] = pair.Value;
            foreach (var pair in _markCounts) record.Counts[pair.Key] = pair.Value;

            foreach (var info in _entries)
            {
                if (info.Expression.Trim().Length == 0 || !info.Compiled) continue;
                var name = info.Key.Length > 0 ? info.Key : $"#{info.Index + 1}";
                var context = info.Symbols.CreateContext(record, _duration, _attempt, _round);
                var result = info.Program.Evaluate(ref context, FormulaDefaults.CompareTolerance);
                if (result.Error == FormulaError.None)
                {
                    EditorGUILayout.LabelField(name, result.Value.ToString("0.####", CultureInfo.InvariantCulture));
                    if (info.Key.Length > 0) record.Values[info.Key] = (float)result.Value; // later entries read it, as at Complete
                }
                else
                {
                    EditorGUILayout.LabelField(name, info.Program.Describe(result));
                }
            }

            EditorGUI.indentLevel--;
        }

        // Fills the fields through the public query API only (Last of each field, finished or not)
        private void LoadLast(RecordStore store, RecordWho who, List<string> valueKeys, List<string> markNames, List<string> countNames)
        {
            var loaded = 0;
            var missing = 0;

            bool Read(RecordField field, string key, out float value)
            {
                var query = new RecordQuery { aggregate = RecordAggregate.Last, field = field, key = key, who = who, completedOnly = false };
                return store.TryGetAggregate(query, out value, out _);
            }

            var any = Read(RecordField.AttemptNumber, "", out var attemptNumber);
            if (!any)
            {
                _loadNote = "Nothing to load: no finished record.";
                return;
            }

            _attempt = attemptNumber;
            if (Read(RecordField.Round, "", out var r)) _round = r;
            if (Read(RecordField.Duration, "", out var d) || Read(RecordField.Elapsed, "", out d)) _duration = d;

            foreach (var key in valueKeys)
            {
                if (Read(RecordField.Value, key, out var v)) { _values[key] = v; _valueMissing.Remove(key); loaded++; }
                else { _valueMissing.Add(key); missing++; }
            }
            foreach (var name in markNames)
            {
                if (Read(RecordField.MarkTime, name, out var v)) { _markTimes[name] = v; _markMissing.Remove(name); loaded++; }
                else { _markMissing.Add(name); missing++; }
            }
            foreach (var name in countNames)
                if (Read(RecordField.MarkCount, name, out var v)) { _markCounts[name] = Mathf.RoundToInt(v); loaded++; }

            _loadNote = $"Loaded {loaded} number{(loaded == 1 ? "" : "s")}; {missing} not in the record (marked missing).";
        }

        /// <summary>The typed numbers of the preview as a record.</summary>
        private sealed class TryRecord : IRecordFormulaRecord
        {
            public readonly Dictionary<string, double> Values = new Dictionary<string, double>();
            public readonly Dictionary<string, double> FirstMarks = new Dictionary<string, double>();
            public readonly Dictionary<string, int> Counts = new Dictionary<string, int>();

            public bool TryGetValue(string key, out double value) => Values.TryGetValue(key, out value);

            public int MarkCount(string name) => Counts.TryGetValue(name ?? "", out var c) ? c : 0;

            public bool TryGetFirstMark(string name, out double seconds) => FirstMarks.TryGetValue(name, out seconds);
        }
    }
}
