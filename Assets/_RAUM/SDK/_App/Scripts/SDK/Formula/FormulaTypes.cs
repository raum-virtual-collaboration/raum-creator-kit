using System;
using System.Collections.Generic;

namespace Raum.Sdk.Formulas
{
    /// <summary>
    /// Error codes of a formula. Engine of Value Formula and Record Store computed values. Advanced — used by the SDK
    /// itself; not needed for content and may change between SDK versions. Stored as the number — never renumber.
    /// </summary>
    public enum FormulaError : byte
    {
        None = 0,
        Syntax = 1,
        UnknownVariable = 2,
        UnknownFunction = 3,
        ArgumentCount = 4,
        TextArgument = 5,
        ArgumentRange = 6,
        DivisionByZero = 7,
        NotANumber = 8,
        PickOutOfRange = 9,
        VariableMissing = 10,
        HostValueMissing = 11,
        Cycle = 12,
        SourceMissing = 13,
        SourceError = 14,

        /// <summary>Warning only (FormulaProgram.Warnings): 1,5 inside an argument list — two values, maybe meant as 1.5.</summary>
        DecimalComma = 15
    }

    /// <summary>
    /// Defaults shared by Value Formula and Record Store. Engine of Value Formula and Record Store computed values.
    /// Advanced — used by the SDK itself; not needed for content and may change between SDK versions.
    /// </summary>
    public static class FormulaDefaults
    {
        /// <summary>= and != count values this close as equal (also the edges of &lt; &lt;= &gt; &gt;=).</summary>
        public const double CompareTolerance = 0.0001;
    }

    /// <summary>
    /// Result of one evaluation. Engine of Value Formula and Record Store computed values. Advanced — used by the SDK
    /// itself; not needed for content and may change between SDK versions.
    /// </summary>
    public readonly struct FormulaResult
    {
        /// <summary>The value (0 on an error).</summary>
        public readonly double Value;

        /// <summary>None, or why there is no value.</summary>
        public readonly FormulaError Error;

        /// <summary>Character index of the failing instruction in the source, -1 none.</summary>
        public readonly int Position;

        /// <summary>VariableMissing: the slot; HostValueMissing: the index into HostCalls; else -1.</summary>
        public readonly int Index;

        internal FormulaResult(double value, FormulaError error, int position, int index)
        {
            Value = value;
            Error = error;
            Position = position;
            Index = index;
        }
    }

    /// <summary>
    /// A compile error or warning. Engine of Value Formula and Record Store computed values. Advanced — used by the
    /// SDK itself; not needed for content and may change between SDK versions.
    /// </summary>
    public readonly struct FormulaDiagnostic
    {
        public readonly FormulaError Code;

        /// <summary>Character index in the source (-1 none) and the length of the marked text.</summary>
        public readonly int Position, Length;

        /// <summary>The name involved (variable or function), may be null.</summary>
        public readonly string Name;

        /// <summary>The text shown to the author, with a short excerpt of the source.</summary>
        public readonly string Message;

        internal FormulaDiagnostic(FormulaError code, int position, int length, string name, string message)
        {
            Code = code;
            Position = position;
            Length = length;
            Name = name;
            Message = message;
        }
    }

    /// <summary>
    /// Compile options. Engine of Value Formula and Record Store computed values. Advanced — used by the SDK itself;
    /// not needed for content and may change between SDK versions.
    /// </summary>
    public readonly struct FormulaCompileOptions
    {
        /// <summary>Host functions name("text" [, number]). False for the live Value Formula: any text in quotes is a syntax error.</summary>
        public readonly bool AllowHostFunctions;

        public FormulaCompileOptions(bool allowHostFunctions)
        {
            AllowHostFunctions = allowHostFunctions;
        }
    }

    /// <summary>A variable the program reads: its name, its slot and where it is first used.</summary>
    public readonly struct FormulaVariableUse
    {
        public readonly string Name;
        public readonly int Slot, FirstPosition;

        internal FormulaVariableUse(string name, int slot, int firstPosition)
        {
            Name = name;
            Slot = slot;
            FirstPosition = firstPosition;
        }
    }

    /// <summary>A host function call name("text" [, number]) of the program, resolved at compile time.</summary>
    public readonly struct FormulaHostUse
    {
        public readonly string Name, Text;
        public readonly int Function, TextId, NumberCount, Position;

        internal FormulaHostUse(string name, string text, int function, int textId, int numberCount, int position)
        {
            Name = name;
            Text = text;
            Function = function;
            TextId = textId;
            NumberCount = numberCount;
            Position = position;
        }
    }

    /// <summary>A pick(i, …) of the program: the index variable's slot (-1: not a plain variable) and the value count.</summary>
    public readonly struct FormulaPickUse
    {
        public readonly int IndexSlot, ValueCount, Position;

        internal FormulaPickUse(int indexSlot, int valueCount, int position)
        {
            IndexSlot = indexSlot;
            ValueCount = valueCount;
            Position = position;
        }
    }

    /// <summary>
    /// Compile-time name resolution, per compile (no global registry). Called once per distinct name / host call; may
    /// allocate. Engine of Value Formula and Record Store computed values. Advanced — used by the SDK itself; not
    /// needed for content and may change between SDK versions.
    /// </summary>
    public interface IFormulaSymbols
    {
        /// <summary>A name used as a value (case-sensitive). &gt;= 0: its slot; -1: unknown (UnknownVariable).</summary>
        int ResolveVariable(string name);

        /// <summary>
        /// name("text" [, number]) for a name that is not a built-in. Returns the host's function id (&gt;= 0) and, in
        /// textId, the host's id for the literal. -1: no such host function (UnknownFunction; the host may put its
        /// function names, comma separated, into rejection — they are offered as "did you mean"); -2: rejected —
        /// rejection is the message (TextArgument / ArgumentCount).
        /// Probe: for name(3) (a call without text, host functions allowed) the compiler asks with text "" and 0 numbers
        /// only to tell "host function without its name in quotes" from "unknown function" — the host must not allocate
        /// a text id or otherwise remember that call (its result never reaches a program).
        /// </summary>
        int ResolveHostFunction(string name, string text, int numberArgCount, out int textId, out string rejection);
    }

    /// <summary>
    /// Evaluation context, implemented by the host as a STRUCT (generic constraint: no boxing, no allocation). Engine
    /// of Value Formula and Record Store computed values. Advanced — used by the SDK itself; not needed for content and
    /// may change between SDK versions.
    /// </summary>
    public interface IFormulaContext
    {
        /// <summary>ok = false → VariableMissing at the first use of the slot.</summary>
        double GetVariable(int slot, out bool ok);

        /// <summary>
        /// argCount = number of number arguments (0 or 1), arg0 their value (evaluated before the call). ok = false →
        /// HostValueMissing at the call (fallbacks live in the host: mark("x", 0) returns 0 with ok = true).
        /// </summary>
        double CallHost(int function, int textId, int argCount, double arg0, out bool ok);
    }

    /// <summary>The live Value Formula's context: one value per slot, NaN = no value; no host functions.</summary>
    public struct SlotArrayContext : IFormulaContext
    {
        public double[] Slots;

        public SlotArrayContext(double[] slots)
        {
            Slots = slots;
        }

        public double GetVariable(int slot, out bool ok)
        {
            if (Slots == null || slot < 0 || slot >= Slots.Length || double.IsNaN(Slots[slot]))
            {
                ok = false;
                return 0d;
            }

            ok = true;
            return Slots[slot];
        }

        public double CallHost(int function, int textId, int argCount, double arg0, out bool ok)
        {
            ok = false;
            return 0d;
        }
    }

    /// <summary>
    /// Ready-made symbol tables. Engine of Value Formula and Record Store computed values. Advanced — used by the SDK
    /// itself; not needed for content and may change between SDK versions.
    /// </summary>
    public static class FormulaSymbols
    {
        /// <summary>Every name gets the next slot (first use first); no host functions.</summary>
        public static IFormulaSymbols Collecting() => new CollectingSymbols();

        private sealed class CollectingSymbols : IFormulaSymbols
        {
            private readonly Dictionary<string, int> _slots = new Dictionary<string, int>(StringComparer.Ordinal);

            public int ResolveVariable(string name)
            {
                if (name == null) return -1;
                if (_slots.TryGetValue(name, out var slot)) return slot;
                slot = _slots.Count;
                _slots.Add(name, slot);
                return slot;
            }

            public int ResolveHostFunction(string name, string text, int numberArgCount, out int textId,
                out string rejection)
            {
                textId = 0;
                rejection = null;
                return -1;
            }
        }
    }

    /// <summary>Number helpers shared by the engine and the Value Formula pipeline.</summary>
    internal static class FormulaMath
    {
        /// <summary>
        /// Rounds half away from zero to 0-10 digits as the author reads the number: round(1.005, 2) = 1.01. Below 1e15
        /// through decimal ((decimal)double keeps 15 significant digits, so 1.005 is exactly 1.005m); beyond that a
        /// double has no fractional digits left to argue about. No allocation.
        /// </summary>
        internal static double RoundHalfAway(double value, int digits)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return value;
            if (digits < 0) digits = 0;
            else if (digits > 10) digits = 10;
            if (Math.Abs(value) < 1e15) return (double)Math.Round((decimal)value, digits, MidpointRounding.AwayFromZero);
            return Math.Round(value, digits, MidpointRounding.AwayFromZero);
        }
    }
}
