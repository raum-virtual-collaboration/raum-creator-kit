using System;
using System.Collections.Generic;

namespace Raum.Sdk.Formulas
{
    /// <summary>
    /// The record a Record Store formula (Computed At Complete) reads: its values, marks. Engine of Record Store
    /// computed values. Advanced — used by the SDK itself; not needed for content and may change between SDK versions.
    /// </summary>
    public interface IRecordFormulaRecord
    {
        /// <summary>The value with this key; false when the record has none.</summary>
        bool TryGetValue(string key, out double value);

        /// <summary>How many marks with this name ("" = all marks).</summary>
        int MarkCount(string name);

        /// <summary>Seconds after Begin of the first mark with this name; false when there is none.</summary>
        bool TryGetFirstMark(string name, out double seconds);
    }

    /// <summary>
    /// Names of a Record Store formula (SDK-121): <c>duration</c>, <c>attempt</c>, <c>round</c> (fixed slots 0-2), every
    /// other name = the value key of that name; host functions <c>value("key" [, fallback])</c>, <c>has("key")</c>,
    /// <c>mark("name" [, fallback])</c>, <c>marks("name")</c> (<c>marks("")</c> = all marks). Keys are cleaned as the
    /// store keeps them (trimmed, at most 32 characters). One instance per compiled program. Engine of Record Store
    /// computed values. Advanced — used by the SDK itself; not needed for content and may change between SDK versions.
    /// </summary>
    public sealed class RecordFormulaSymbols : IFormulaSymbols
    {
        /// <summary>The Record Store's key length limit.</summary>
        public const int MaxKeyLength = 32;

        public const int SlotDuration = 0;
        public const int SlotAttempt = 1;
        public const int SlotRound = 2;

        public const int FunctionValue = 0;
        public const int FunctionHas = 1;
        public const int FunctionMark = 2;
        public const int FunctionMarks = 3;

        /// <summary>The host function names, offered as "did you mean" for an unknown function.</summary>
        public const string HostFunctionNames = "value,has,mark,marks";

        // Slot → value key; null for the three fixed names
        private readonly List<string> _slotKeys = new List<string> { null, null, null };
        // textId → the cleaned key / mark name of a host call
        private readonly List<string> _texts = new List<string>();
        private string[] _slotKeyArray;
        private string[] _textArray;

        /// <summary>The value key per slot (null for duration, attempt, round).</summary>
        public IReadOnlyList<string> SlotKeys => _slotKeys;

        /// <summary>The keys / mark names of the host calls, by text id.</summary>
        public IReadOnlyList<string> Texts => _texts;

        public int ResolveVariable(string name)
        {
            if (string.IsNullOrEmpty(name)) return -1;
            switch (name)
            {
                case "duration": return SlotDuration;
                case "attempt": return SlotAttempt;
                case "round": return SlotRound;
            }

            var key = CleanKey(name);
            for (var slot = SlotRound + 1; slot < _slotKeys.Count; slot++)
                if (string.Equals(_slotKeys[slot], key, StringComparison.Ordinal)) return slot;

            _slotKeys.Add(key);
            _slotKeyArray = null;
            return _slotKeys.Count - 1;
        }

        public int ResolveHostFunction(string name, string text, int numberArgCount, out int textId, out string rejection)
        {
            textId = 0;
            rejection = null;

            int function;
            bool fallback;
            switch (name)
            {
                case "value":
                    function = FunctionValue;
                    fallback = true;
                    break;
                case "has":
                    function = FunctionHas;
                    fallback = false;
                    break;
                case "mark":
                    function = FunctionMark;
                    fallback = true;
                    break;
                case "marks":
                    function = FunctionMarks;
                    fallback = false;
                    break;
                default:
                    rejection = HostFunctionNames;
                    return -1;
            }

            if (numberArgCount > (fallback ? 1 : 0))
            {
                rejection = fallback ? name + " takes a name and one fallback" : name + " takes only a name";
                return -2;
            }

            var key = CleanKey(text);
            // marks("") counts every mark; the others need a key / mark name
            if (key.Length == 0 && function != FunctionMarks)
            {
                rejection = name + " needs a name";
                return -2;
            }

            textId = _texts.IndexOf(key);
            if (textId < 0)
            {
                _texts.Add(key);
                _textArray = null;
                textId = _texts.Count - 1;
            }
            return function;
        }

        /// <summary>A context over one record. The arrays are built once per program; no allocation per call after that.</summary>
        public RecordFormulaContext CreateContext(IRecordFormulaRecord record, double duration, double attempt, double round)
        {
            if (_slotKeyArray == null) _slotKeyArray = _slotKeys.ToArray();
            if (_textArray == null) _textArray = _texts.ToArray();
            return new RecordFormulaContext(record, duration, attempt, round, _slotKeyArray, _textArray);
        }

        /// <summary>A key as the Record Store keeps it: trimmed, at most MaxKeyLength characters ("" for null).</summary>
        public static string CleanKey(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var key = raw.Trim();
            return key.Length > MaxKeyLength ? key.Substring(0, MaxKeyLength) : key;
        }

        /// <summary>Compiles a Computed At Complete expression with host functions and a fresh symbol table.</summary>
        public static bool TryCompile(string expression, out FormulaProgram program, out RecordFormulaSymbols symbols,
            out FormulaDiagnostic error)
        {
            symbols = new RecordFormulaSymbols();
            return FormulaCompiler.TryCompile(expression ?? "", symbols, new FormulaCompileOptions(true), out program, out error);
        }
    }

    /// <summary>
    /// Evaluation context of a Record Store formula over one record (see RecordFormulaSymbols). A missing value or mark
    /// without a fallback is no value (VariableMissing / HostValueMissing); has() and marks() always answer. Engine of
    /// Record Store computed values. Advanced — used by the SDK itself; not needed for content and may change between
    /// SDK versions.
    /// </summary>
    public struct RecordFormulaContext : IFormulaContext
    {
        private readonly IRecordFormulaRecord _record;
        private readonly double _duration;
        private readonly double _attempt;
        private readonly double _round;
        private readonly string[] _slotKeys;
        private readonly string[] _texts;

        public RecordFormulaContext(IRecordFormulaRecord record, double duration, double attempt, double round,
            string[] slotKeys, string[] texts)
        {
            _record = record;
            _duration = duration;
            _attempt = attempt;
            _round = round;
            _slotKeys = slotKeys;
            _texts = texts;
        }

        public double GetVariable(int slot, out bool ok)
        {
            ok = true;
            switch (slot)
            {
                case RecordFormulaSymbols.SlotDuration: return _duration;
                case RecordFormulaSymbols.SlotAttempt: return _attempt;
                case RecordFormulaSymbols.SlotRound: return _round;
            }

            var key = _slotKeys != null && slot >= 0 && slot < _slotKeys.Length ? _slotKeys[slot] : null;
            if (key != null && _record != null && _record.TryGetValue(key, out var value)) return value;
            ok = false;
            return 0d;
        }

        public double CallHost(int function, int textId, int argCount, double arg0, out bool ok)
        {
            var text = _texts != null && textId >= 0 && textId < _texts.Length ? _texts[textId] : "";
            ok = true;
            switch (function)
            {
                case RecordFormulaSymbols.FunctionValue:
                    if (_record != null && _record.TryGetValue(text, out var value)) return value;
                    break;
                case RecordFormulaSymbols.FunctionHas:
                    return _record != null && _record.TryGetValue(text, out _) ? 1d : 0d;
                case RecordFormulaSymbols.FunctionMark:
                    if (_record != null && _record.TryGetFirstMark(text, out var seconds)) return seconds;
                    break;
                case RecordFormulaSymbols.FunctionMarks:
                    return _record != null ? _record.MarkCount(text) : 0d;
            }

            // Missing: the call's fallback, else no value
            if (argCount > 0) return arg0;
            ok = false;
            return 0d;
        }
    }
}
