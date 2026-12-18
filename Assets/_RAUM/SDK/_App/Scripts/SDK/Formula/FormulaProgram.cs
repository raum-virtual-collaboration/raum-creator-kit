using System;
using System.Collections.Generic;
using System.Globalization;

namespace Raum.Sdk.Formulas
{
    internal enum FormulaOp : byte
    {
        Const,              // push Constants[A]
        Load,               // push variable slot A
        Neg,
        Not,                // 1 when 0, else 0
        Add,
        Sub,
        Mul,
        Div,
        Mod,                // floored
        Pow,
        Eq,
        Ne,
        Lt,
        Le,
        Gt,
        Ge,
        Jump,               // to A
        JumpIfFalse,        // pop; to A when 0
        JumpIfFalseKeep,    // and: top 0 → keep 0, to A; else pop
        JumpIfTrueKeep,     // or: top ≠ 0 → 1, to A; else pop
        Pick,               // pop index; jump table at A with B entries
        Call,               // built-in A with B arguments
        CallHost,           // HostCalls[A] with B (0/1) numbers
        ToBool
    }

    internal struct FormulaInstruction
    {
        public FormulaOp Op;
        public int A;
        public int B;
        public int Pos;
    }

    /// <summary>
    /// A compiled formula. Engine of Value Formula and Record Store computed values. Advanced — used by the SDK
    /// itself; not needed for content and may change between SDK versions.
    /// </summary>
    public sealed class FormulaProgram
    {
        private readonly FormulaInstruction[] _code;
        private readonly double[] _constants;
        private readonly double[] _stack;
        private readonly FormulaVariableUse[] _variables;
        private readonly FormulaHostUse[] _hostCalls;
        private readonly FormulaPickUse[] _picks;
        private readonly FormulaDiagnostic[] _warnings;

        internal FormulaProgram(string source, int slotCount, FormulaInstruction[] code, double[] constants, int maxDepth,
            FormulaVariableUse[] variables, FormulaHostUse[] hostCalls, FormulaPickUse[] picks, FormulaDiagnostic[] warnings)
        {
            Source = source;
            SlotCount = slotCount;
            _code = code;
            _constants = constants;
            _stack = new double[maxDepth];
            _variables = variables;
            _hostCalls = hostCalls;
            _picks = picks;
            _warnings = warnings;
        }

        /// <summary>The formula text it was compiled from.</summary>
        public string Source { get; }

        /// <summary>How many variable slots the context must serve (0 … SlotCount-1).</summary>
        public int SlotCount { get; }

        /// <summary>The variables the program reads, first use first.</summary>
        public IReadOnlyList<FormulaVariableUse> Variables => _variables;

        /// <summary>The host calls name("text" [, number]), in source order.</summary>
        public IReadOnlyList<FormulaHostUse> HostCalls => _hostCalls;

        /// <summary>The pick(i, …) calls, in source order.</summary>
        public IReadOnlyList<FormulaPickUse> Picks => _picks;

        /// <summary>DecimalComma / DivisionByZero (literal 0) warnings; the program still runs.</summary>
        public IReadOnlyList<FormulaDiagnostic> Warnings => _warnings;

        /// <summary>
        /// Runs the program. Zero GC; not re-entrant (main thread only). PickOutOfRange: Index = the rounded index.
        /// </summary>
        public FormulaResult Evaluate<TContext>(ref TContext context, double compareTolerance)
            where TContext : struct, IFormulaContext
        {
            var code = _code;
            var stack = _stack;
            var t = compareTolerance >= 0d ? compareTolerance : 0d;
            var sp = 0;
            var ip = 0;
            while (ip < code.Length)
            {
                var ins = code[ip];
                ip++;
                switch (ins.Op)
                {
                    case FormulaOp.Const:
                        stack[sp++] = _constants[ins.A];
                        break;
                    case FormulaOp.Load:
                    {
                        var value = context.GetVariable(ins.A, out var ok);
                        if (!ok) return new FormulaResult(0d, FormulaError.VariableMissing, ins.Pos, ins.A);
                        if (!double.IsFinite(value)) return _fail(FormulaError.NotANumber, ins.Pos);
                        stack[sp++] = value;
                        break;
                    }
                    case FormulaOp.Neg:
                        stack[sp - 1] = -stack[sp - 1];
                        break;
                    case FormulaOp.Not:
                        stack[sp - 1] = stack[sp - 1] == 0d ? 1d : 0d;
                        break;
                    case FormulaOp.ToBool:
                        stack[sp - 1] = stack[sp - 1] != 0d ? 1d : 0d;
                        break;
                    case FormulaOp.Add:
                    case FormulaOp.Sub:
                    case FormulaOp.Mul:
                    case FormulaOp.Div:
                    case FormulaOp.Mod:
                    case FormulaOp.Pow:
                    {
                        var b = stack[--sp];
                        var a = stack[sp - 1];
                        double r;
                        switch (ins.Op)
                        {
                            case FormulaOp.Add: r = a + b; break;
                            case FormulaOp.Sub: r = a - b; break;
                            case FormulaOp.Mul: r = a * b; break;
                            case FormulaOp.Div:
                                if (b == 0d) return _fail(FormulaError.DivisionByZero, ins.Pos);
                                r = a / b;
                                break;
                            case FormulaOp.Mod:
                                if (b == 0d) return _fail(FormulaError.DivisionByZero, ins.Pos);
                                r = a - b * Math.Floor(a / b);
                                break;
                            default: r = Math.Pow(a, b); break;
                        }

                        if (!double.IsFinite(r)) return _fail(FormulaError.NotANumber, ins.Pos);
                        stack[sp - 1] = r;
                        break;
                    }
                    case FormulaOp.Eq:
                    case FormulaOp.Ne:
                    case FormulaOp.Lt:
                    case FormulaOp.Le:
                    case FormulaOp.Gt:
                    case FormulaOp.Ge:
                    {
                        var b = stack[--sp];
                        // One difference for all six: exactly one of <, =, > holds
                        var d = stack[sp - 1] - b;
                        bool r;
                        switch (ins.Op)
                        {
                            case FormulaOp.Eq: r = Math.Abs(d) <= t; break;
                            case FormulaOp.Ne: r = !(Math.Abs(d) <= t); break;
                            case FormulaOp.Lt: r = d < -t; break;
                            case FormulaOp.Le: r = d <= t; break;
                            case FormulaOp.Gt: r = d > t; break;
                            default: r = d >= -t; break;
                        }

                        stack[sp - 1] = r ? 1d : 0d;
                        break;
                    }
                    case FormulaOp.Jump:
                        ip = ins.A;
                        break;
                    case FormulaOp.JumpIfFalse:
                        if (stack[--sp] == 0d) ip = ins.A;
                        break;
                    case FormulaOp.JumpIfFalseKeep:
                        if (stack[sp - 1] == 0d) ip = ins.A;
                        else sp--;
                        break;
                    case FormulaOp.JumpIfTrueKeep:
                        if (stack[sp - 1] != 0d)
                        {
                            stack[sp - 1] = 1d;
                            ip = ins.A;
                        }
                        else sp--;
                        break;
                    case FormulaOp.Pick:
                    {
                        var k = FormulaMath.RoundHalfAway(stack[--sp], 0);
                        if (!(k >= 0d && k < ins.B))
                        {
                            var index = double.IsNaN(k) ? -1 : k > int.MaxValue ? int.MaxValue : k < int.MinValue ? int.MinValue : (int)k;
                            return new FormulaResult(0d, FormulaError.PickOutOfRange, ins.Pos, index);
                        }

                        ip = code[ins.A + (int)k].A;
                        break;
                    }
                    case FormulaOp.Call:
                    {
                        var first = sp - ins.B;
                        var error = FormulaBuiltins.Apply(ins.A, stack, first, ins.B, out var r);
                        if (error != FormulaError.None) return _fail(error, ins.Pos);
                        sp = first;
                        stack[sp++] = r;
                        break;
                    }
                    case FormulaOp.CallHost:
                    {
                        var use = _hostCalls[ins.A];
                        var arg0 = ins.B > 0 ? stack[--sp] : 0d;
                        var r = context.CallHost(use.Function, use.TextId, ins.B, arg0, out var ok);
                        if (!ok) return new FormulaResult(0d, FormulaError.HostValueMissing, ins.Pos, ins.A);
                        if (!double.IsFinite(r)) return _fail(FormulaError.NotANumber, ins.Pos);
                        stack[sp++] = r;
                        break;
                    }
                }
            }

            return new FormulaResult(stack[0], FormulaError.None, -1, -1);
        }

        private static FormulaResult _fail(FormulaError error, int position) => new FormulaResult(0d, error, position, -1);

        /// <summary>The message for a result ("" for no error). Allocates.</summary>
        public string Describe(in FormulaResult result)
        {
            var at = result.Position >= 0 ? " at " + result.Position + ": " + FormulaLexer.Excerpt(Source, result.Position) : "";
            switch (result.Error)
            {
                case FormulaError.None: return "";
                case FormulaError.VariableMissing:
                    foreach (var use in _variables)
                        if (use.Slot == result.Index)
                            return "no value for '" + use.Name + "'";
                    return "no value for a name" + at;
                case FormulaError.HostValueMissing:
                    if (result.Index >= 0 && result.Index < _hostCalls.Length)
                        return "no value for " + _hostCalls[result.Index].Name + "(\"" + _hostCalls[result.Index].Text + "\")";
                    return "no value" + at;
                case FormulaError.DivisionByZero: return "division by zero" + at;
                case FormulaError.NotANumber: return "not a number" + at;
                case FormulaError.ArgumentRange: return "round: digits must be 0-10" + at;
                case FormulaError.PickOutOfRange:
                {
                    var count = 0;
                    foreach (var pick in _picks)
                        if (pick.Position == result.Position)
                            count = pick.ValueCount;
                    return "pick: index " + result.Index.ToString(CultureInfo.InvariantCulture) + " but only " + count +
                           " values (0-" + (count - 1) + ")";
                }
                case FormulaError.Cycle: return "cycle";
                case FormulaError.SourceMissing: return "source missing";
                case FormulaError.SourceError: return "source has an error";
                default: return result.Error + at;
            }
        }
    }
}
