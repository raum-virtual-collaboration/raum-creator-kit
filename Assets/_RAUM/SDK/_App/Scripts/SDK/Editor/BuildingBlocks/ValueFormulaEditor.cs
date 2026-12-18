using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Raum.Sdk.Formulas;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// Drawing helpers for formula diagnostics, shared by the Value Formula inspector and the Record Store
    /// inspector. Advanced — used by the SDK itself; may change between SDK versions.
    /// </summary>
    public static class FormulaEditorGui
    {
        private const float Padding = 6f;
        private const float IconWidth = 18f;

        private static Font _mono;
        private static GUIStyle _messageStyle;
        private static GUIStyle _codeStyle;

        /// <summary>A monospace font for formulas (an OS font, falls back to the default).</summary>
        internal static Font MonoFont
        {
            get
            {
                if (_mono == null)
                    _mono = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Menlo", "Courier New", "monospace" }, 12);
                return _mono;
            }
        }

        private static GUIStyle MessageStyle
        {
            get
            {
                if (_messageStyle == null)
                    _messageStyle = new GUIStyle(EditorStyles.label) { wordWrap = true, richText = false };
                return _messageStyle;
            }
        }

        private static GUIStyle CodeStyle
        {
            get
            {
                if (_codeStyle == null)
                    _codeStyle = new GUIStyle(EditorStyles.label) { font = MonoFont, fontSize = 12, wordWrap = false };
                return _codeStyle;
            }
        }

        /// <summary>
        /// Warnings the compiler reports for a formula that still works (decimal comma, division by a literal
        /// zero); every other code is an error.
        /// </summary>
        public static bool IsWarning(FormulaDiagnostic d) =>
            d.Code == FormulaError.DecimalComma || d.Code == FormulaError.DivisionByZero;

        /// <summary>The height <see cref="DrawDiagnostic"/> needs.</summary>
        public static float DiagnosticHeight(FormulaDiagnostic d)
        {
            var width = Mathf.Max(120f, EditorGUIUtility.currentViewWidth - 40f - IconWidth - 2f * Padding);
            var text = d.Message ?? "";
            var height = MessageStyle.CalcHeight(new GUIContent(text), width) + 2f * Padding;
            if (d.Position >= 0) height += 2f * EditorGUIUtility.singleLineHeight;
            return height;
        }

        /// <summary>
        /// Draws the message of a diagnostic in a red (error) or yellow (warning) box; with a position, the source
        /// around it and a caret line under the failing text.
        /// </summary>
        public static void DrawDiagnostic(Rect rect, string source, FormulaDiagnostic d)
        {
            var warning = IsWarning(d);
            var tint = warning ? new Color(0.95f, 0.75f, 0.15f, 0.22f) : new Color(0.9f, 0.15f, 0.15f, 0.22f);
            GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);
            EditorGUI.DrawRect(rect, tint);

            var icon = EditorGUIUtility.IconContent(warning ? "console.warnicon.sml" : "console.erroricon.sml");
            GUI.Label(new Rect(rect.x + Padding, rect.y + Padding, IconWidth, IconWidth), icon);

            var textRect = new Rect(rect.x + Padding + IconWidth, rect.y + Padding,
                rect.width - 2f * Padding - IconWidth, rect.height - 2f * Padding);
            var text = d.Message ?? "";
            var messageHeight = MessageStyle.CalcHeight(new GUIContent(text), textRect.width);
            GUI.Label(new Rect(textRect.x, textRect.y, textRect.width, messageHeight), text, MessageStyle);

            if (d.Position < 0 || string.IsNullOrEmpty(source)) return;

            var line = EditorGUIUtility.singleLineHeight;
            var from = Mathf.Max(0, d.Position - 20);
            var to = Mathf.Min(source.Length, Mathf.Max(d.Position, 0) + 30);
            var snippet = source.Substring(from, to - from).Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ');
            var lead = from > 0 ? "…" : "";
            var tail = to < source.Length ? "…" : "";
            var caretAt = lead.Length + Mathf.Min(d.Position - from, snippet.Length);
            var marks = Mathf.Max(1, Mathf.Min(d.Length, snippet.Length - (d.Position - from)));
            var caret = new string(' ', Mathf.Max(0, caretAt)) + new string('^', marks);

            var y = textRect.y + messageHeight;
            GUI.Label(new Rect(textRect.x, y, textRect.width, line), lead + snippet + tail, CodeStyle);
            var oldColor = GUI.contentColor;
            GUI.contentColor = warning ? new Color(0.85f, 0.6f, 0.05f) : new Color(1f, 0.35f, 0.3f);
            GUI.Label(new Rect(textRect.x, y + line, textRect.width, line), caret, CodeStyle);
            GUI.contentColor = oldColor;
        }

        /// <summary>Reserves the space and draws the diagnostic.</summary>
        internal static void Draw(string source, FormulaDiagnostic d)
        {
            var rect = GUILayoutUtility.GetRect(0f, DiagnosticHeight(d), GUILayout.ExpandWidth(true));
            DrawDiagnostic(rect, source, d);
        }
    }

    /// <summary>
    /// Value Formula inspector: the formula, one row per name in it (what it reads), the result, the settings of
    /// the chosen mode and the events. Rows are derived from the expression; nothing here writes to a source.
    /// </summary>
    [CustomEditor(typeof(ValueFormula))]
    internal sealed class ValueFormulaEditor : UnityEditor.Editor
    {
        private const string ExpressionControl = "ValueFormulaExpression";
        private const float NameWidth = 96f;
        private const float MemberWidth = 170f;

        private const string HelpText =
            "Numbers: 12, 0.5 (decimal point)      Operators: + - * / % ^  (^ power, % remainder)\n" +
            "Compare: = != < <= > >=  give 1 (true) or 0 (false)      Logic: and  or  not\n" +
            "if(cond, a, b)            a when cond is not 0, else b\n" +
            "pick(i, v0, v1, ...)      the i-th value, counting from 0 (i is rounded)\n" +
            "min(a, b, ...)  max(a, b, ...)  clamp(x, lo, hi)  lerp(a, b, t)\n" +
            "abs  floor  ceil  sqrt  pow(a, b)  round(x)  round(x, digits)\n" +
            "sin  cos  tan             in degrees\n" +
            "\n" +
            "-2^2 is -4 (write (-2)^2 for 4).  % is floored: -1 % 3 is 2.\n" +
            "round(2.5) is 3 and round(-2.5) is -3.  Names are case-sensitive; functions are not.";

        private struct Candidate
        {
            public Component Component;
            public FormulaSourceMember Member;
        }

        private static readonly Regex DecimalCommaRegex = new Regex(@"(?<=\d),(?=\d)", RegexOptions.Compiled);

        private GUIStyle _nameStyle;
        private GUIStyle _previewStyle;
        private GUIStyle _resultStyle;
        private GUIStyle _expressionStyle;
        private GUIStyle _helpStyle;
        private bool _helpOpen;
        private bool _advancedOpen;

        // The compiled expression (re-compiled only when the text changes)
        private string _compiledSource;
        private FormulaProgram _program;
        private FormulaDiagnostic _error;
        private bool _compiled;

        // Auto-bind candidates by variable name; cleared when the hierarchy changes
        private readonly Dictionary<string, List<Candidate>> _candidates = new Dictionary<string, List<Candidate>>();

        private int _pendingRemove = -1;

        public override bool RequiresConstantRepaint() => Application.isPlaying;

        private void OnEnable()
        {
            EditorApplication.hierarchyChanged += _clearCandidates;
        }

        private void OnDisable()
        {
            EditorApplication.hierarchyChanged -= _clearCandidates;
        }

        private void _clearCandidates() => _candidates.Clear();

        public override void OnInspectorGUI()
        {
            if (targets.Length > 1)
            {
                DrawDefaultInspector();
                return;
            }

            var formula = (ValueFormula)target;
            _ensureStyles();

            EditorGUILayout.HelpBox("Calculates a number from other values. Type the formula; bind each name below.",
                MessageType.Info);

            serializedObject.Update();
            _drawExpression(formula);
            _drawHelp();

            var rows = serializedObject.FindProperty("variables");
            _drawRows(formula, rows);
            _drawResult(formula);

            _drawSettings(formula);
            _drawEvents();

            if (_pendingRemove >= 0)
            {
                if (_pendingRemove < rows.arraySize) rows.DeleteArrayElementAtIndex(_pendingRemove);
                _pendingRemove = -1;
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void _ensureStyles()
        {
            if (_nameStyle != null) return;
            _nameStyle = new GUIStyle(EditorStyles.boldLabel) { font = FormulaEditorGui.MonoFont, fontSize = 12, clipping = TextClipping.Clip };
            _previewStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleRight, clipping = TextClipping.Clip };
            _resultStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 14 };
            _expressionStyle = new GUIStyle(EditorStyles.textArea) { font = FormulaEditorGui.MonoFont, fontSize = 13, wordWrap = true };
            _helpStyle = new GUIStyle(EditorStyles.helpBox) { font = FormulaEditorGui.MonoFont, fontSize = 11, wordWrap = false, richText = false };
        }

        // ---- Expression -------------------------------------------------------------------------------------

        private void _drawExpression(ValueFormula formula)
        {
            var property = serializedObject.FindProperty("expression");
            EditorGUILayout.LabelField(new GUIContent("Formula", property.tooltip), EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            GUI.SetNextControlName(ExpressionControl);
            var text = EditorGUILayout.TextArea(property.stringValue, _expressionStyle, GUILayout.MinHeight(54f));
            var changed = EditorGUI.EndChangeCheck();
            if (changed) _applyExpression(formula, property, text);

            _compile(formula.expression);
            if (!_compiled)
            {
                FormulaEditorGui.Draw(formula.expression, _error);
                return;
            }

            var comma = false;
            var warnings = _program.Warnings;
            for (var i = 0; i < warnings.Count; i++)
            {
                FormulaEditorGui.Draw(formula.expression, warnings[i]);
                if (warnings[i].Code == FormulaError.DecimalComma) comma = true;
            }

            if (comma && GUILayout.Button("Use decimal points", EditorStyles.miniButton))
                _applyExpression(formula, serializedObject.FindProperty("expression"),
                    DecimalCommaRegex.Replace(formula.expression, "."));
        }

        // Writes the text and edits the rows through the serialized property in the same apply, so Undo and prefab
        // overrides record them (the OnValidate SyncRows then finds nothing to add). Rows a half-typed name left
        // behind (Unbound, no source, not in the program) are dropped; nothing the user set is ever removed.
        private void _applyExpression(ValueFormula formula, SerializedProperty property, string text)
        {
            property.stringValue = text;

            _compile(text);
            if (_compiled)
            {
                var rows = serializedObject.FindProperty("variables");
                for (var i = rows.arraySize - 1; i >= 0; i--)
                {
                    var row = rows.GetArrayElementAtIndex(i);
                    if (row.FindPropertyRelative("member").intValue != (int)FormulaSourceMember.Unbound) continue;
                    if (row.FindPropertyRelative("source").objectReferenceValue != null) continue;
                    if (_programIndexOf(row.FindPropertyRelative("name").stringValue) >= 0) continue;
                    rows.DeleteArrayElementAtIndex(i);
                }

                var uses = _program.Variables;
                for (var i = 0; i < uses.Count; i++)
                {
                    if (_rowIndexOf(rows, uses[i].Name) >= 0) continue;
                    var at = rows.arraySize;
                    rows.arraySize = at + 1; // the new element starts as a copy of the last one: reset every field
                    var added = rows.GetArrayElementAtIndex(at);
                    added.FindPropertyRelative("name").stringValue = uses[i].Name;
                    added.FindPropertyRelative("source").objectReferenceValue = null;
                    added.FindPropertyRelative("member").intValue = (int)FormulaSourceMember.Unbound;
                    added.FindPropertyRelative("constant").doubleValue = 0d;
                    added.FindPropertyRelative("number").intValue = 1;
                    RecordQueryDrawer.ResetToDefaults(added.FindPropertyRelative("record"));
                }
            }

            serializedObject.ApplyModifiedProperties();
            serializedObject.Update();
        }

        private void _compile(string expression)
        {
            expression = expression ?? "";
            if (_compiledSource == expression) return;

            _compiledSource = expression;
            _compiled = FormulaCompiler.TryCompile(expression, FormulaSymbols.Collecting(), new FormulaCompileOptions(false),
                out _program, out _error);
        }

        private int _programIndexOf(string name)
        {
            if (!_compiled) return -1;
            var uses = _program.Variables;
            for (var i = 0; i < uses.Count; i++)
                if (string.Equals(uses[i].Name, name, StringComparison.Ordinal)) return i;
            return -1;
        }

        // ---- Help -------------------------------------------------------------------------------------------

        private void _drawHelp()
        {
            _helpOpen = EditorGUILayout.Foldout(_helpOpen, "Help: functions and conventions", true);
            if (!_helpOpen) return;

            EditorGUILayout.LabelField(HelpText, _helpStyle, GUILayout.Height(_helpStyle.CalcHeight(new GUIContent(HelpText), 600f) + 4f));

            var formula = (ValueFormula)target;
            var empty = string.IsNullOrWhiteSpace(formula.expression);
            using (new EditorGUI.DisabledScope(!empty))
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Start from:", GUILayout.Width(70f));
                if (GUILayout.Button(new GUIContent("Sum", "a + b"), EditorStyles.miniButtonLeft)) _setExpression(formula, "a + b");
                if (GUILayout.Button(new GUIContent("Percent", "a / b * 100"), EditorStyles.miniButtonMid)) _setExpression(formula, "a / b * 100");
                if (GUILayout.Button(new GUIContent("Condition", "if(a > b, 1, 0)"), EditorStyles.miniButtonRight)) _setExpression(formula, "if(a > b, 1, 0)");
                EditorGUILayout.EndHorizontal();
            }

            if (!empty) EditorGUILayout.LabelField("The start buttons work on an empty formula.", EditorStyles.miniLabel);
        }

        private void _setExpression(ValueFormula formula, string text)
        {
            if (!string.IsNullOrWhiteSpace(formula.expression)) return; // only an empty formula (never overwrites)
            _applyExpression(formula, serializedObject.FindProperty("expression"), text);
            GUI.FocusControl(null);
        }

        // ---- Rows -------------------------------------------------------------------------------------------

        private void _drawRows(ValueFormula formula, SerializedProperty rows)
        {
            EditorGUILayout.Space(2f);
            EditorGUILayout.LabelField("Values", EditorStyles.boldLabel);

            if (!_compiled)
            {
                EditorGUILayout.LabelField("Fix the formula to see its names.", EditorStyles.miniLabel);
                _drawUnusedRows(rows);
                return;
            }

            var uses = _program.Variables;
            if (uses.Count == 0)
                EditorGUILayout.LabelField("The formula has no names — nothing to bind.", EditorStyles.miniLabel);

            var reach = _reachOf(formula);
            for (var i = 0; i < uses.Count; i++)
            {
                var index = _rowIndexOf(rows, uses[i].Name);
                if (index < 0)
                {
                    // OnValidate adds the row on the next serialization pass
                    EditorGUILayout.LabelField(uses[i].Name, "(adding the row ...)", EditorStyles.miniLabel);
                    continue;
                }

                _drawRow(formula, rows, index, uses[i].Name, reach);
            }

            _drawUnusedRows(rows);

            if (reach == (Reach.Shared | Reach.Local))
                EditorGUILayout.HelpBox("Some values are the same for everyone, others are known only to this device (yellow). " +
                                        "The result can differ between devices — do not write it into a shared value.", MessageType.Warning);
        }

        [Flags]
        private enum Reach
        {
            None = 0,
            Shared = 1,
            Local = 2
        }

        // Whether the formula's bound rows mix shared and this-device-only values
        private Reach _reachOf(ValueFormula formula)
        {
            var result = Reach.None;
            if (!_compiled || formula.variables == null) return result;
            var uses = _program.Variables;
            for (var i = 0; i < uses.Count; i++)
            {
                var row = ValueFormulaRows.Find(formula.variables, uses[i].Name);
                if (row == null || !_isBound(row)) continue;
                result |= FormulaSourceMembers.IsLocal(row) ? Reach.Local : Reach.Shared;
            }

            return result;
        }

        private static bool _isBound(FormulaVariable row) =>
            row.member != FormulaSourceMember.Unbound && row.member != FormulaSourceMember.Constant && row.source != null &&
            FormulaSourceMembers.ComponentTypeOf(row.member) != null &&
            FormulaSourceMembers.ComponentTypeOf(row.member).IsInstanceOfType(row.source);

        private static int _rowIndexOf(SerializedProperty rows, string name)
        {
            for (var i = 0; i < rows.arraySize; i++)
                if (string.Equals(rows.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue, name, StringComparison.Ordinal))
                    return i;
            return -1;
        }

        private void _drawRow(ValueFormula formula, SerializedProperty rows, int index, string name, Reach reach)
        {
            var row = rows.GetArrayElementAtIndex(index);
            var sourceProperty = row.FindPropertyRelative("source");
            var memberProperty = row.FindPropertyRelative("member");
            var member = (FormulaSourceMember)memberProperty.intValue;
            var source = sourceProperty.objectReferenceValue as Component;

            // Line 1: name · source · member
            var line = EditorGUILayout.GetControlRect();
            var nameRect = new Rect(line.x, line.y, NameWidth, line.height);
            var memberRect = new Rect(line.xMax - MemberWidth, line.y, MemberWidth, line.height);
            var sourceRect = new Rect(nameRect.xMax + 2f, line.y, Mathf.Max(40f, memberRect.x - nameRect.xMax - 6f), line.height);

            GUI.Label(nameRect, new GUIContent(name, name), _nameStyle);

            EditorGUI.BeginChangeCheck();
            var picked = EditorGUI.ObjectField(sourceRect, GUIContent.none, source, typeof(UnityEngine.Object), true);
            if (EditorGUI.EndChangeCheck())
                _onSourcePicked(row, name, source, picked);

            if (GUI.Button(memberRect, new GUIContent(_memberLabel(member, source), "Which value of the source this name reads."), EditorStyles.popup))
                _openMemberMenu(index, member, source);

            // Line 2: constant / extra field · reach · preview
            var rowProperty = FormulaSourceMembers.RowProperty(member);
            var line2 = EditorGUILayout.GetControlRect();
            line2.xMin += NameWidth + 2f;
            var leftWidth = line2.width * 0.42f;
            var left = new Rect(line2.x, line2.y, leftWidth, line2.height);
            var right = new Rect(left.xMax + 6f, line2.y, line2.xMax - left.xMax - 6f, line2.height);

            var oldLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 52f;
            if (member == FormulaSourceMember.Constant)
            {
                var constant = row.FindPropertyRelative("constant");
                EditorGUI.BeginChangeCheck();
                var number = EditorGUI.DoubleField(left, new GUIContent("Number", "The constant this name stands for."), constant.doubleValue);
                if (EditorGUI.EndChangeCheck()) constant.doubleValue = number;
            }
            else if (rowProperty == "number")
            {
                var numberProperty = row.FindPropertyRelative("number");
                // Group Ranking: the team, 1-based; Vote: the option, 0-based
                var isOption = member == FormulaSourceMember.VoteOptionCount;
                EditorGUI.BeginChangeCheck();
                var team = EditorGUI.IntField(left, new GUIContent(isOption ? "Option" : "Team", isOption ? "The option number, 0 = the first." : numberProperty.tooltip), numberProperty.intValue);
                if (EditorGUI.EndChangeCheck()) numberProperty.intValue = Mathf.Max(isOption ? 0 : 1, team);
            }

            EditorGUIUtility.labelWidth = oldLabelWidth;

            _drawReachAndPreview(formula, row, right, member, source, reach);

            if (rowProperty == "record")
            {
                var recordProperty = row.FindPropertyRelative("record");
                if (recordProperty != null)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(recordProperty, new GUIContent("Query"), true);
                    EditorGUI.indentLevel--;
                }
            }

            if (member == FormulaSourceMember.Unbound && source == null)
                _drawBindButton(formula, row, name);
            else if (member != FormulaSourceMember.Constant && source != null && !_typeMatches(member, source))
                EditorGUILayout.HelpBox("'" + name + "': pick a value of " + source.GetType().Name + " in the list on the right.", MessageType.Warning);
            else if (member != FormulaSourceMember.Unbound && member != FormulaSourceMember.Constant && source == null)
                EditorGUILayout.HelpBox("'" + name + "': drag the object it reads into the field.", MessageType.Warning);
            else if (member != FormulaSourceMember.Unbound && member != FormulaSourceMember.Constant &&
                     FormulaSourceMembers.ComponentTypeOf(member) == null)
                EditorGUILayout.HelpBox("'" + name + "': this value is not available in this version.", MessageType.Warning);

            EditorGUILayout.Space(2f);
        }

        private static bool _typeMatches(FormulaSourceMember member, Component source)
        {
            var type = FormulaSourceMembers.ComponentTypeOf(member);
            return type != null && source != null && type.IsInstanceOfType(source);
        }

        private static string _memberLabel(FormulaSourceMember member, Component source)
        {
            if (member == FormulaSourceMember.Unbound || member == FormulaSourceMember.Constant)
                return FormulaSourceMembers.Label(member);
            var label = FormulaSourceMembers.Label(member);
            if (FormulaSourceMembers.ComponentTypeOf(member) == null) return label + " (not available)";
            if (source != null && !_typeMatches(member, source)) return label + " (wrong source)";
            return label;
        }

        private void _drawReachAndPreview(ValueFormula formula, SerializedProperty row, Rect rect, FormulaSourceMember member,
            Component source, Reach reach)
        {
            var rowData = ValueFormulaRows.Find(formula.variables, row.FindPropertyRelative("name").stringValue);
            var tag = "";
            var local = false;
            if (rowData != null && member == FormulaSourceMember.Constant) tag = "constant";
            else if (rowData != null && _isBound(rowData))
            {
                local = FormulaSourceMembers.IsLocal(rowData);
                tag = local ? "this device only" : "shared";
            }

            var preview = _rowText(formula, rowData, member);
            var tagWidth = Mathf.Min(rect.width * 0.5f, 100f);
            var tagRect = new Rect(rect.x, rect.y, tagWidth, rect.height);
            if (tag.Length > 0)
            {
                if (local && reach == (Reach.Shared | Reach.Local))
                    EditorGUI.DrawRect(tagRect, new Color(0.95f, 0.75f, 0.15f, 0.45f));
                GUI.Label(tagRect, tag, EditorStyles.miniLabel);
            }

            GUI.Label(new Rect(tagRect.xMax, rect.y, rect.width - tagWidth, rect.height), preview, _previewStyle);
        }

        // The row's value: play mode = what the source reports now, edit mode = the value it starts with
        private string _rowText(ValueFormula formula, FormulaVariable row, FormulaSourceMember member)
        {
            if (row == null) return "";
            if (member == FormulaSourceMember.Constant) return _number(row.constant);
            if (!_isBound(row)) return "";

            if (Application.isPlaying)
            {
                var live = ValueFormulaLive.Read(row);
                return double.IsNaN(live) ? "—" : _number(live);
            }

            var value = FormulaSourceMembers.PreviewValue(row.source, row);
            return double.IsNaN(value) ? "—" : "start " + _number(value);
        }

        private static string _number(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);

        private void _drawUnusedRows(SerializedProperty rows)
        {
            var any = false;
            for (var i = 0; i < rows.arraySize; i++)
            {
                var row = rows.GetArrayElementAtIndex(i);
                var name = row.FindPropertyRelative("name").stringValue;
                if (_programIndexOf(name) >= 0) continue;

                if (!any)
                {
                    EditorGUILayout.LabelField("Not used by the formula", EditorStyles.miniBoldLabel);
                    any = true;
                }

                var member = (FormulaSourceMember)row.FindPropertyRelative("member").intValue;
                var source = row.FindPropertyRelative("source").objectReferenceValue;
                var line = EditorGUILayout.GetControlRect();
                var buttonRect = new Rect(line.xMax - 64f, line.y, 64f, line.height);
                var textRect = new Rect(line.x, line.y, line.width - 68f, line.height);
                using (new EditorGUI.DisabledScope(true))
                    GUI.Label(textRect, name + "   " + FormulaSourceMembers.Label(member) + (source != null ? "  " + source.name : ""), EditorStyles.label);
                if (GUI.Button(buttonRect, "Remove", EditorStyles.miniButton)) _pendingRemove = i;
            }
        }

        // ---- Binding ----------------------------------------------------------------------------------------

        private void _onSourcePicked(SerializedProperty row, string name, Component previous, UnityEngine.Object picked)
        {
            if (picked == null)
            {
                row.FindPropertyRelative("source").objectReferenceValue = null;
                return;
            }

            if (_isAssetOutsideScene(picked))
            {
                _notice("A prefab or asset is never active — drag the object from the scene.");
                return;
            }

            if (picked is Component component)
            {
                if (FormulaSourceMembers.MembersFor(component.GetType()).Length == 0)
                {
                    _notice("'" + component.GetType().Name + "' has no value a formula can read.");
                    return;
                }

                _applySource(row, name, component);
                return;
            }

            if (picked is GameObject gameObject)
            {
                var found = new List<Component>();
                foreach (var candidate in gameObject.GetComponents<Component>())
                    if (candidate != null && FormulaSourceMembers.MembersFor(candidate.GetType()).Length > 0)
                        found.Add(candidate);

                if (found.Count == 0)
                {
                    _notice("'" + gameObject.name + "' has no component with a value a formula can read.");
                    return;
                }

                if (found.Count == 1)
                {
                    _applySource(row, name, found[0]);
                    return;
                }

                var index = _rowIndexOf(serializedObject.FindProperty("variables"), name);
                var menu = new GenericMenu();
                foreach (var candidate in found)
                {
                    var chosen = candidate;
                    menu.AddItem(new GUIContent(chosen.GetType().Name + " on " + chosen.name), false,
                        () => _applySourceDeferred(index, chosen));
                }

                menu.ShowAsContext();
            }
        }

        // Sets the source; keeps the member when the new source offers it, else takes its first member
        private static void _applySource(SerializedProperty row, string name, Component component)
        {
            row.FindPropertyRelative("source").objectReferenceValue = component;
            var memberProperty = row.FindPropertyRelative("member");
            var member = (FormulaSourceMember)memberProperty.intValue;
            if (_typeMatches(member, component) && member != FormulaSourceMember.Constant) return;
            memberProperty.intValue = (int)_preferredMember(component, name);
        }

        // The member of a component the name suggests (DefaultName), else the first one
        private static FormulaSourceMember _preferredMember(Component component, string name)
        {
            var members = FormulaSourceMembers.MembersFor(component.GetType());
            for (var i = 0; i < members.Length; i++)
            {
                var suggestion = FormulaSourceMembers.DefaultName(members[i]);
                if (suggestion.Length > 0 && string.Equals(suggestion, name, StringComparison.OrdinalIgnoreCase)) return members[i];
            }

            return members.Length > 0 ? members[0] : FormulaSourceMember.Unbound;
        }

        private void _applySourceDeferred(int index, Component component)
        {
            if (target == null) return;
            serializedObject.Update();
            var rows = serializedObject.FindProperty("variables");
            if (index < 0 || index >= rows.arraySize) return;
            var row = rows.GetArrayElementAtIndex(index);
            _applySource(row, row.FindPropertyRelative("name").stringValue, component);
            serializedObject.ApplyModifiedProperties();
        }

        private void _openMemberMenu(int index, FormulaSourceMember current, Component source)
        {
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent(FormulaSourceMembers.Label(FormulaSourceMember.Unbound)), current == FormulaSourceMember.Unbound,
                () => _setMemberDeferred(index, FormulaSourceMember.Unbound));
            menu.AddItem(new GUIContent(FormulaSourceMembers.Label(FormulaSourceMember.Constant)), current == FormulaSourceMember.Constant,
                () => _setMemberDeferred(index, FormulaSourceMember.Constant));
            menu.AddSeparator("");

            var offered = false;
            if (source != null)
            {
                var members = FormulaSourceMembers.MembersFor(source.GetType());
                for (var i = 0; i < members.Length; i++)
                {
                    var member = members[i];
                    menu.AddItem(new GUIContent(FormulaSourceMembers.Label(member)), member == current, () => _setMemberDeferred(index, member));
                    offered = true;
                }
            }

            if (!offered) menu.AddDisabledItem(new GUIContent(source == null ? "(drag an object into the field first)" : "(nothing to read here)"));
            if (current != FormulaSourceMember.Unbound && current != FormulaSourceMember.Constant &&
                (FormulaSourceMembers.ComponentTypeOf(current) == null))
                menu.AddDisabledItem(new GUIContent(FormulaSourceMembers.Label(current) + " (not available)"));
            menu.ShowAsContext();
        }

        private void _setMemberDeferred(int index, FormulaSourceMember member)
        {
            if (target == null) return;
            serializedObject.Update();
            var rows = serializedObject.FindProperty("variables");
            if (index < 0 || index >= rows.arraySize) return;
            rows.GetArrayElementAtIndex(index).FindPropertyRelative("member").intValue = (int)member;
            serializedObject.ApplyModifiedProperties();
        }

        // "Bind 'Motor' → Motor (Synced Selector · Selected index)": an object near the formula named like the variable
        private void _drawBindButton(ValueFormula formula, SerializedProperty row, string name)
        {
            var candidates = _candidatesFor(formula, name);
            if (candidates.Count == 0) return;

            var first = candidates[0];
            var text = candidates.Count == 1
                ? "Bind '" + name + "' → " + _candidateText(first)
                : "Bind '" + name + "' → " + candidates.Count + " matches ...";
            if (!GUILayout.Button(text, EditorStyles.miniButton)) return;

            if (candidates.Count == 1)
            {
                _bind(row, first);
                return;
            }

            var index = _rowIndexOf(serializedObject.FindProperty("variables"), name);
            var menu = new GenericMenu();
            foreach (var candidate in candidates)
            {
                var chosen = candidate;
                menu.AddItem(new GUIContent(_candidateText(chosen)), false, () => _bindDeferred(index, chosen));
            }

            menu.ShowAsContext();
        }

        private static string _candidateText(Candidate candidate) =>
            candidate.Component.name + " (" + ObjectNames.NicifyVariableName(candidate.Component.GetType().Name) + " · " +
            FormulaSourceMembers.Label(candidate.Member) + ")";

        private static void _bind(SerializedProperty row, Candidate candidate)
        {
            row.FindPropertyRelative("source").objectReferenceValue = candidate.Component;
            row.FindPropertyRelative("member").intValue = (int)candidate.Member;
        }

        private void _bindDeferred(int index, Candidate candidate)
        {
            if (target == null || candidate.Component == null) return;
            serializedObject.Update();
            var rows = serializedObject.FindProperty("variables");
            if (index < 0 || index >= rows.arraySize) return;
            _bind(rows.GetArrayElementAtIndex(index), candidate);
            serializedObject.ApplyModifiedProperties();
        }

        private List<Candidate> _candidatesFor(ValueFormula formula, string name)
        {
            if (_candidates.TryGetValue(name, out var cached)) return cached;

            var found = new List<Candidate>();
            var wanted = _normalize(name);
            var level = formula.transform;
            for (var depth = 0; depth < 3 && level != null && found.Count == 0; depth++, level = level.parent)
            {
                foreach (var child in level.GetComponentsInChildren<Transform>(true))
                {
                    if (_normalize(child.name) != wanted) continue;
                    foreach (var component in child.GetComponents<Component>())
                    {
                        if (component == null || component == formula) continue;
                        var members = FormulaSourceMembers.MembersFor(component.GetType());
                        if (members.Length == 0) continue;
                        found.Add(new Candidate { Component = component, Member = _preferredMember(component, name) });
                    }
                }
            }

            _candidates[name] = found;
            return found;
        }

        // Case, spaces and underscores do not count: "Motor_Speed" = "motor speed" = "MotorSpeed"
        private static string _normalize(string text)
        {
            var builder = new System.Text.StringBuilder(text.Length);
            foreach (var c in text)
                if (c != ' ' && c != '_') builder.Append(char.ToLowerInvariant(c));
            return builder.ToString();
        }

        // A scene object must not bind a prefab asset (never active, so it would never have a value)
        private bool _isAssetOutsideScene(UnityEngine.Object picked) =>
            picked != null && EditorUtility.IsPersistent(picked) && !EditorUtility.IsPersistent(target);

        private static void _notice(string message)
        {
            var window = EditorWindow.focusedWindow;
            if (window != null) window.ShowNotification(new GUIContent(message));
            else Debug.Log(message);
        }

        // ---- Result -----------------------------------------------------------------------------------------

        private void _drawResult(ValueFormula formula)
        {
            EditorGUILayout.Space(2f);
            EditorGUILayout.LabelField("Result", EditorStyles.boldLabel);
            if (Application.isPlaying)
            {
                if (formula.HasError)
                {
                    EditorGUILayout.LabelField("Error", _resultStyle);
                    EditorGUILayout.HelpBox(formula.ErrorMessage, MessageType.Error);
                }
                else
                {
                    EditorGUILayout.LabelField("= " + _formatted(formula, formula.Value), _resultStyle);
                }

                EditorGUILayout.LabelField("Value " + formula.Value.ToString("R", CultureInfo.InvariantCulture) +
                                           (formula.IsLocal ? "  (this device only)" : "  (shared)"), EditorStyles.miniLabel);
                return;
            }

            if (!_compiled)
            {
                EditorGUILayout.LabelField("—", _resultStyle);
                return;
            }

            // Edit mode: every row at the value its source starts with (counts 0, booleans 0)
            var uses = _program.Variables;
            var slots = new double[_program.SlotCount];
            for (var i = 0; i < slots.Length; i++) slots[i] = double.NaN;
            var approximate = false;
            for (var i = 0; i < uses.Count; i++)
            {
                var row = ValueFormulaRows.Find(formula.variables, uses[i].Name);
                if (row == null) continue;
                var value = FormulaSourceMembers.PreviewValue(row.source, row);
                if (double.IsNaN(value) && (int)row.member >= 40 && _isBound(row))
                {
                    value = 0d; // Group Ranking / Record Store queries have no edit-mode value
                    approximate = true;
                }

                slots[uses[i].Slot] = value;
            }

            var context = new SlotArrayContext(slots);
            var result = _program.Evaluate(ref context, formula.compareTolerance);
            if (result.Error != FormulaError.None)
            {
                EditorGUILayout.LabelField("—", _resultStyle);
                EditorGUILayout.LabelField(_program.Describe(result), EditorStyles.miniLabel);
                return;
            }

            var shown = formula.roundDigits < 0 ? result.Value : _roundHalfAway(result.Value, formula.roundDigits);
            if (formula.clamp) shown = Math.Min(Math.Max(shown, formula.clampMin), formula.clampMax);
            EditorGUILayout.LabelField("= " + _formatted(formula, shown), _resultStyle);
            EditorGUILayout.LabelField("exact " + result.Value.ToString("R", CultureInfo.InvariantCulture) +
                                       "   (every value at its start value" + (approximate ? "; Group Ranking and Record Store values count as 0" : "") + ")",
                EditorStyles.miniLabel);
        }

        private static string _formatted(ValueFormula formula, double value)
        {
            string body;
            try
            {
                body = value.ToString(string.IsNullOrEmpty(formula.format) ? "0.##" : formula.format, CultureInfo.InvariantCulture);
            }
            catch (FormatException)
            {
                body = value.ToString("0.##", CultureInfo.InvariantCulture);
            }

            return formula.prefix + body + formula.suffix;
        }

        // The runtime's rounding (half away from zero, relative nudge), for the edit-mode preview
        private static double _roundHalfAway(double value, int digits)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return value;
            var scale = 1d;
            for (var i = 0; i < digits; i++) scale *= 10d;
            var scaled = value * scale;
            scaled += scaled * 1e-12;
            return Math.Round(scaled, MidpointRounding.AwayFromZero) / scale;
        }

        // ---- Settings and events ------------------------------------------------------------------------------

        private void _drawSettings(ValueFormula formula)
        {
            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("mode"));

            if (formula.mode == ValueFormulaMode.OnCall)
            {
                _drawTarget(formula);
                EditorGUILayout.HelpBox("On Call: nothing happens until Evaluate() is called, e.g. from a button's On Clicked.", MessageType.None);
            }
            else if (formula.target != null)
            {
                // Continuous with a Target: the Check says the Target is never written
                SdkFindingsGui.Draw(formula, "formula-target-ignored");
            }

            EditorGUILayout.PropertyField(serializedObject.FindProperty("roundDigits"));

            var clamp = serializedObject.FindProperty("clamp");
            EditorGUILayout.PropertyField(clamp);
            if (clamp.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(serializedObject.FindProperty("clampMin"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("clampMax"));
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.PropertyField(serializedObject.FindProperty("format"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("prefix"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("suffix"));

            _advancedOpen = EditorGUILayout.Foldout(_advancedOpen, "Advanced", true);
            if (_advancedOpen)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(serializedObject.FindProperty("compareTolerance"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("onErrorValue"));
                EditorGUI.indentLevel--;
            }
        }

        private void _drawTarget(ValueFormula formula)
        {
            var property = serializedObject.FindProperty("target");
            EditorGUI.BeginChangeCheck();
            var picked = EditorGUILayout.ObjectField(new GUIContent("Target", property.tooltip), property.objectReferenceValue,
                typeof(UnityEngine.Object), true);
            if (EditorGUI.EndChangeCheck())
            {
                if (_isAssetOutsideScene(picked)) _notice("A prefab or asset is never active — drag the object from the scene.");
                else if (picked == null) property.objectReferenceValue = null;
                else if (picked is Component component && _isTargetType(component)) property.objectReferenceValue = component;
                else if (picked is GameObject gameObject) _pickTarget(property, gameObject);
                else _notice("A target must be a Synced Value, Synced Selector or Group Value.");
            }

            // On Call with a Target that is none of the three types: the Check says it is ignored
            if (formula.target != null && !_isTargetType(formula.target))
                SdkFindingsGui.Draw(formula, "formula-target-ignored");
        }

        private static bool _isTargetType(Component component) =>
            component is SyncedValue || component is SyncedSelector || component is GroupValue;

        private void _pickTarget(SerializedProperty property, GameObject gameObject)
        {
            var found = new List<Component>();
            foreach (var candidate in gameObject.GetComponents<Component>())
                if (candidate != null && _isTargetType(candidate)) found.Add(candidate);

            if (found.Count == 0)
            {
                _notice("'" + gameObject.name + "' has no Synced Value, Synced Selector or Group Value.");
                return;
            }

            if (found.Count == 1)
            {
                property.objectReferenceValue = found[0];
                return;
            }

            var menu = new GenericMenu();
            foreach (var candidate in found)
            {
                var chosen = candidate;
                menu.AddItem(new GUIContent(chosen.GetType().Name + " on " + chosen.name), false, () =>
                {
                    if (target == null) return;
                    serializedObject.Update();
                    serializedObject.FindProperty("target").objectReferenceValue = chosen;
                    serializedObject.ApplyModifiedProperties();
                });
            }

            menu.ShowAsContext();
        }

        private void _drawEvents()
        {
            EditorGUILayout.Space(4f);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("OnValueChanged"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("OnIntegerChanged"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("OnTextChanged"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("OnError"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("OnErrorCleared"));
        }
    }

    // The row lookup of ValueFormula is internal; the shipped editor has its own
    internal static class ValueFormulaRows
    {
        internal static FormulaVariable Find(FormulaVariable[] rows, string name)
        {
            if (rows == null) return null;
            for (var i = 0; i < rows.Length; i++)
                if (rows[i] != null && string.Equals(rows[i].name, name, StringComparison.Ordinal))
                    return rows[i];
            return null;
        }
    }

    // What a source reports right now (play mode), through its public readables only
    internal static class ValueFormulaLive
    {
        // NaN = no value to show ("—")
        internal static double Read(FormulaVariable row)
        {
            var source = row.source;
            if (source == null) return double.NaN;
            switch (row.member)
            {
                case FormulaSourceMember.Constant: return row.constant;
                case FormulaSourceMember.SyncedValueValue: return source is SyncedValue value ? value.Value : double.NaN;
                case FormulaSourceMember.SyncedValueNormalized:
                    return source is SyncedValue normalized && normalized.max > normalized.min
                        ? Math.Min(1d, Math.Max(0d, (normalized.Value - normalized.min) / (double)(normalized.max - normalized.min)))
                        : double.NaN;
                case FormulaSourceMember.SelectorIndex: return source is SyncedSelector selector ? selector.SelectedIndex : double.NaN;
                case FormulaSourceMember.SlidePosition: return source is InteractiveSlide slide ? slide.CurrentPosition : double.NaN;
                case FormulaSourceMember.SlideNormalized: return source is InteractiveSlide slideNormalized ? slideNormalized.NormalizedPosition : double.NaN;
                case FormulaSourceMember.HingeAngle: return source is InteractiveHinge hinge ? hinge.CurrentAngle : double.NaN;
                case FormulaSourceMember.HingeOpen: return source is InteractiveHinge hingeOpen ? (hingeOpen.IsOpen ? 1d : 0d) : double.NaN;
                case FormulaSourceMember.TimerElapsed: return source is SyncedTimer timer ? timer.ElapsedSeconds : double.NaN;
                case FormulaSourceMember.TimerRemaining: return source is SyncedTimer remaining ? remaining.RemainingSeconds : double.NaN;
                case FormulaSourceMember.TimerRunning:
                    return source is SyncedTimer running ? (running.State == SyncedTimerState.Running ? 1d : 0d) : double.NaN;
                case FormulaSourceMember.ZoneCount: return source is PresenceZone zone ? zone.Count : double.NaN;
                case FormulaSourceMember.ZoneLocalInside: return source is PresenceZone inside ? (inside.IsLocalInside ? 1d : 0d) : double.NaN;
                case FormulaSourceMember.SnapGroupOccupiedCount: return source is SnapZoneGroup group ? group.OccupiedCount : double.NaN;
                case FormulaSourceMember.SnapZoneOccupied:
                    return source is _App.AppAssets.Tools.ToolFactory.SnapDropZoneSpawner spawner ? (spawner.IsSnapped ? 1d : 0d) : double.NaN;
                case FormulaSourceMember.BadgeHolderCount: return source is PlayerBadge badge ? badge.HolderCount : double.NaN;
                case FormulaSourceMember.RecordCount: return source is RecordStore store ? store.RecordCount : double.NaN;
                case FormulaSourceMember.RecordLastDuration: return source is RecordStore last ? last.LastDurationSeconds : double.NaN;
                case FormulaSourceMember.GroupMine: return source is GroupValue mine ? mine.Mine : double.NaN;
                case FormulaSourceMember.GroupMineNormalized: return source is GroupValue mineNormalized ? mineNormalized.MineNormalized : double.NaN;
                case FormulaSourceMember.GroupSum: return source is GroupValue sum ? sum.Sum : double.NaN;
                case FormulaSourceMember.GroupAverage: return source is GroupValue average ? average.Average : double.NaN;
                case FormulaSourceMember.GroupMin: return source is GroupValue min ? min.Min : double.NaN;
                case FormulaSourceMember.GroupMax: return source is GroupValue max ? max.Max : double.NaN;
                case FormulaSourceMember.GroupCount: return source is GroupValue count ? count.Count : double.NaN;
                case FormulaSourceMember.GroupCountAtThreshold: return source is GroupValue atThreshold ? atThreshold.CountAtThreshold : double.NaN;
                case FormulaSourceMember.SequenceStep: return source is StepSequence step ? step.CurrentStep : double.NaN;
                case FormulaSourceMember.SequenceErrors: return source is StepSequence errors ? errors.ErrorCount : double.NaN;
                case FormulaSourceMember.SequenceCompleted: return source is StepSequence done ? (done.IsCompleted ? 1d : 0d) : double.NaN;
                case FormulaSourceMember.HitCount: return source is HitTarget hits ? hits.HitCount : double.NaN;
                case FormulaSourceMember.HitLastPart: return source is HitTarget part ? (double)(int)part.LastHitPart : double.NaN;
                case FormulaSourceMember.FormulaValue:
                    return source is ValueFormula other ? (other.HasError ? double.NaN : other.Value) : double.NaN;
                case FormulaSourceMember.GateSatisfied: return source is EventGate gate ? (gate.IsSatisfied ? 1d : 0d) : double.NaN;
                case FormulaSourceMember.ButtonOn: return source is InteractiveButton button ? (button.IsOn ? 1d : 0d) : double.NaN;
                default: return double.NaN; // Group Ranking / Record Store queries, "this person holds it": shown as "—"
            }
        }
    }
}
