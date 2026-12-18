using System;

namespace Raum.Sdk.Formulas
{
    /// <summary>The built-in functions: names (case-insensitive), arity and the eager ones' math.</summary>
    internal static class FormulaBuiltins
    {
        internal const int Abs = 0, Floor = 1, Ceil = 2, Sqrt = 3, Round = 4, Min = 5, Max = 6, Clamp = 7, Lerp = 8,
            Sin = 9, Cos = 10, Tan = 11, Pow = 12, If = 13, Pick = 14;

        internal static readonly string[] Names =
            { "abs", "floor", "ceil", "sqrt", "round", "min", "max", "clamp", "lerp", "sin", "cos", "tan", "pow", "if", "pick" };

        private static readonly int[] MinArgs = { 1, 1, 1, 1, 1, 1, 1, 3, 3, 1, 1, 1, 2, 3, 2 };
        private static readonly int[] MaxArgs = { 1, 1, 1, 1, 2, 255, 255, 3, 3, 1, 1, 1, 2, 3, 255 };

        private static readonly string[] Usage =
        {
            "abs(x)", "floor(x)", "ceil(x)", "sqrt(x)", "round(x) or round(x, digits)", "min(a, b, …)", "max(a, b, …)",
            "clamp(x, low, high)", "lerp(a, b, t)", "sin(degrees)", "cos(degrees)", "tan(degrees)", "pow(x, power)",
            "if(condition, then, else)", "pick(index, value0, value1, …)"
        };

        private const double DegToRad = Math.PI / 180d;

        /// <summary>The id of a built-in (case-insensitive), -1 none.</summary>
        internal static int Find(string name)
        {
            for (var i = 0; i < Names.Length; i++)
                if (string.Equals(Names[i], name, StringComparison.OrdinalIgnoreCase))
                    return i;
            return -1;
        }

        internal static bool ArityOk(int id, int argc) => argc >= MinArgs[id] && argc <= MaxArgs[id];

        internal static string UsageOf(int id) => Usage[id];

        /// <summary>
        /// Applies an eager built-in to args[first … first + argc - 1]. Returns the error (None on success); the value in
        /// result. No allocation.
        /// </summary>
        internal static FormulaError Apply(int id, double[] args, int first, int argc, out double result)
        {
            var a = args[first];
            switch (id)
            {
                case Abs: result = Math.Abs(a); break;
                case Floor: result = Math.Floor(a); break;
                case Ceil: result = Math.Ceiling(a); break;
                case Sqrt: result = Math.Sqrt(a); break;
                case Round:
                {
                    var digits = 0d;
                    if (argc == 2)
                    {
                        digits = FormulaMath.RoundHalfAway(args[first + 1], 0);
                        if (!(digits >= 0d && digits <= 10d))
                        {
                            result = 0d;
                            return FormulaError.ArgumentRange;
                        }
                    }

                    result = FormulaMath.RoundHalfAway(a, (int)digits);
                    break;
                }
                case Min:
                    result = a;
                    for (var i = 1; i < argc; i++) result = Math.Min(result, args[first + i]);
                    break;
                case Max:
                    result = a;
                    for (var i = 1; i < argc; i++) result = Math.Max(result, args[first + i]);
                    break;
                case Clamp: result = Math.Min(Math.Max(a, args[first + 1]), args[first + 2]); break;
                case Lerp:
                {
                    var t = Math.Min(1d, Math.Max(0d, args[first + 2]));
                    result = a + (args[first + 1] - a) * t;
                    break;
                }
                case Sin: result = Math.Sin(a * DegToRad); break;
                case Cos: result = Math.Cos(a * DegToRad); break;
                case Tan: result = Math.Tan(a * DegToRad); break;
                case Pow: result = Math.Pow(a, args[first + 1]); break;
                default:
                    result = 0d;
                    return FormulaError.UnknownFunction;
            }

            return double.IsFinite(result) ? FormulaError.None : FormulaError.NotANumber;
        }

        /// <summary>Levenshtein distance, for "did you mean" (compile time only).</summary>
        internal static int EditDistance(string a, string b)
        {
            a = a.ToLowerInvariant();
            b = b.ToLowerInvariant();
            var previous = new int[b.Length + 1];
            var current = new int[b.Length + 1];
            for (var j = 0; j <= b.Length; j++) previous[j] = j;
            for (var i = 1; i <= a.Length; i++)
            {
                current[0] = i;
                for (var j = 1; j <= b.Length; j++)
                {
                    var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
                }

                var swap = previous;
                previous = current;
                current = swap;
            }

            return previous[b.Length];
        }
    }
}
