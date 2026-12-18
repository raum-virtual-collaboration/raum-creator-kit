using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Raum.Sdk.Formulas
{
    /// <summary>
    /// Test hook for the Lab cases and the offline runner: compiles and evaluates one formula from text settings.
    /// Trace("a + b", "a=2;b=3") → "value=5". Settings (';' separated): name=number | name=missing; tol=number;
    /// host=fn:text=number | host=fn:text=missing (a fake host function; mark("x", 0) falls back to the number);
    /// allow=1 (host functions without any host= entry); strict=1 (names without a setting are unknown, not missing);
    /// msg=1 (append the error / Describe text). Result: "value=…", "error=Code@pos index=i", "syntax=Code@pos", each
    /// followed by " warn=Code@pos" per program warning.
    /// </summary>
    internal static class FormulaTrace
    {
        internal static string Trace(string expression, string variables)
        {
            var values = new Dictionary<string, double>(StringComparer.Ordinal);
            var host = new TraceHost();
            var tolerance = FormulaDefaults.CompareTolerance;
            var allow = false;
            var strict = false;
            var message = false;
            foreach (var raw in (variables ?? "").Split(';'))
            {
                var entry = raw.Trim();
                if (entry.Length == 0) continue;
                var eq = entry.IndexOf('=');
                if (eq < 0) return "bad setting '" + entry + "'";
                var key = entry.Substring(0, eq).Trim();
                var value = entry.Substring(eq + 1).Trim();
                switch (key)
                {
                    case "tol": tolerance = _number(value); break;
                    case "allow": allow = value == "1"; break;
                    case "strict": strict = value == "1"; break;
                    case "msg": message = value == "1"; break;
                    case "host":
                    {
                        var colon = value.IndexOf(':');
                        var eq2 = value.LastIndexOf('=');
                        if (colon < 0 || eq2 < colon) return "bad host setting '" + value + "'";
                        host.Add(value.Substring(0, colon), value.Substring(colon + 1, eq2 - colon - 1),
                            value.Substring(eq2 + 1) == "missing" ? double.NaN : _number(value.Substring(eq2 + 1)));
                        allow = true;
                        break;
                    }
                    default: values[key] = value == "missing" ? double.NaN : _number(value); break;
                }
            }

            host.Strict = strict;
            host.Values = values;
            if (!FormulaCompiler.TryCompile(expression, host, new FormulaCompileOptions(allow), out var program, out var error))
                return "syntax=" + error.Code + "@" + error.Position + (message ? " msg=" + error.Message : "");

            var slots = new double[program.SlotCount];
            for (var i = 0; i < slots.Length; i++) slots[i] = double.NaN;
            foreach (var use in program.Variables)
                if (values.TryGetValue(use.Name, out var v))
                    slots[use.Slot] = v;

            var context = new TraceContext { Slots = slots, HostValues = host.TextValues.ToArray() };
            var result = program.Evaluate(ref context, tolerance);
            var text = new StringBuilder();
            if (result.Error == FormulaError.None)
                text.Append("value=").Append(result.Value == 0d ? "0" : result.Value.ToString("R", CultureInfo.InvariantCulture));
            else
                text.Append("error=").Append(result.Error).Append('@').Append(result.Position).Append(" index=").Append(result.Index);
            foreach (var warning in program.Warnings) text.Append(" warn=").Append(warning.Code).Append('@').Append(warning.Position);
            if (message && result.Error != FormulaError.None) text.Append(" msg=").Append(program.Describe(result));
            return text.ToString();
        }

        private static double _number(string text) =>
            double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);

        private sealed class TraceHost : IFormulaSymbols
        {
            public bool Strict;
            public Dictionary<string, double> Values;
            private readonly List<string> _functions = new List<string>();
            private readonly List<string> _keys = new List<string>();
            public readonly List<double> TextValues = new List<double>();
            private int _nextSlot;
            private readonly Dictionary<string, int> _slots = new Dictionary<string, int>(StringComparer.Ordinal);

            public void Add(string function, string text, double value)
            {
                if (!_functions.Contains(function)) _functions.Add(function);
                _keys.Add(function + "\n" + text);
                TextValues.Add(value);
            }

            public int ResolveVariable(string name)
            {
                if (_slots.TryGetValue(name, out var slot)) return slot;
                if (Strict && !Values.ContainsKey(name)) return -1;
                slot = _nextSlot++;
                _slots.Add(name, slot);
                return slot;
            }

            public int ResolveHostFunction(string name, string text, int numberArgCount, out int textId, out string rejection)
            {
                textId = -1;
                rejection = null;
                var function = _functions.IndexOf(name);
                if (function < 0)
                {
                    rejection = string.Join(",", _functions);
                    return -1;
                }

                if (name.StartsWith("only", StringComparison.Ordinal) && numberArgCount > 0)
                {
                    rejection = name + " takes only a name";
                    return -2;
                }

                textId = _keys.IndexOf(name + "\n" + text);
                return function;
            }
        }

        private struct TraceContext : IFormulaContext
        {
            public double[] Slots;
            public double[] HostValues;

            public double GetVariable(int slot, out bool ok)
            {
                ok = slot >= 0 && slot < Slots.Length && !double.IsNaN(Slots[slot]);
                return ok ? Slots[slot] : 0d;
            }

            public double CallHost(int function, int textId, int argCount, double arg0, out bool ok)
            {
                if (textId >= 0 && !double.IsNaN(HostValues[textId]))
                {
                    ok = true;
                    return HostValues[textId];
                }

                ok = argCount == 1;
                return argCount == 1 ? arg0 : 0d;
            }
        }
    }
}
