using System;
using System.Collections.Generic;
using System.Globalization;

namespace Raum.Sdk.Formulas
{
    internal enum FormulaTokenKind : byte
    {
        End,
        Number,
        Name,
        Text,
        Plus,
        Minus,
        Star,
        Slash,
        Percent,
        Caret,
        LParen,
        RParen,
        Comma,
        Eq,
        Ne,
        Lt,
        Le,
        Gt,
        Ge
    }

    internal struct FormulaToken
    {
        public FormulaTokenKind Kind;
        public int Pos;
        public int Length;
        public double Number;
        public string Text;   // Name: the name; Text: the literal without quotes
    }

    /// <summary>Thrown inside the compiler only (compile time may allocate and throw; Evaluate never does).</summary>
    internal sealed class FormulaCompileException : Exception
    {
        public readonly FormulaDiagnostic Diagnostic;

        public FormulaCompileException(FormulaDiagnostic diagnostic) : base(diagnostic.Message)
        {
            Diagnostic = diagnostic;
        }
    }

    /// <summary>Splits a formula into tokens.</summary>
    internal static class FormulaLexer
    {
        internal static List<FormulaToken> Tokenize(string source)
        {
            var tokens = new List<FormulaToken>();
            var i = 0;
            while (i < source.Length)
            {
                var c = source[i];
                if (char.IsWhiteSpace(c))
                {
                    i++;
                    continue;
                }

                var start = i;
                if (FormulaLexer.IsDigit(c) || (c == '.' && i + 1 < source.Length && FormulaLexer.IsDigit(source[i + 1])))
                {
                    while (i < source.Length && FormulaLexer.IsDigit(source[i])) i++;
                    if (i < source.Length && source[i] == '.')
                    {
                        i++;
                        if (i >= source.Length || !FormulaLexer.IsDigit(source[i]))
                            throw Error(source, FormulaError.Syntax, start, i - start, null, "digit expected after '.'");
                        while (i < source.Length && FormulaLexer.IsDigit(source[i])) i++;
                    }

                    var text = source.Substring(start, i - start);
                    if (!double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) ||
                        double.IsInfinity(number))
                        throw Error(source, FormulaError.Syntax, start, i - start, null, "number too large");
                    tokens.Add(new FormulaToken { Kind = FormulaTokenKind.Number, Pos = start, Length = i - start, Number = number });
                    continue;
                }

                if (char.IsLetter(c) || c == '_')
                {
                    while (i < source.Length && (char.IsLetterOrDigit(source[i]) || source[i] == '_')) i++;
                    tokens.Add(new FormulaToken
                    {
                        Kind = FormulaTokenKind.Name, Pos = start, Length = i - start, Text = source.Substring(start, i - start)
                    });
                    continue;
                }

                if (c == '"' || c == '\'')
                {
                    var end = source.IndexOf(c, i + 1);
                    if (end < 0) throw Error(source, FormulaError.Syntax, start, source.Length - start, null, "text without closing quote");
                    tokens.Add(new FormulaToken
                    {
                        Kind = FormulaTokenKind.Text, Pos = start, Length = end + 1 - start, Text = source.Substring(i + 1, end - i - 1)
                    });
                    i = end + 1;
                    continue;
                }

                var next = i + 1 < source.Length ? source[i + 1] : '\0';
                FormulaTokenKind kind;
                var length = 1;
                switch (c)
                {
                    case '+': kind = FormulaTokenKind.Plus; break;
                    case '-': kind = FormulaTokenKind.Minus; break;
                    case '*': kind = FormulaTokenKind.Star; break;
                    case '/': kind = FormulaTokenKind.Slash; break;
                    case '%': kind = FormulaTokenKind.Percent; break;
                    case '^': kind = FormulaTokenKind.Caret; break;
                    case '(': kind = FormulaTokenKind.LParen; break;
                    case ')': kind = FormulaTokenKind.RParen; break;
                    case ',': kind = FormulaTokenKind.Comma; break;
                    case '=':
                        kind = FormulaTokenKind.Eq;
                        if (next == '=') length = 2;
                        break;
                    case '!':
                        if (next != '=') throw Error(source, FormulaError.Syntax, start, 1, null, "unexpected '!' (write != or not)");
                        kind = FormulaTokenKind.Ne;
                        length = 2;
                        break;
                    case '<':
                        if (next == '=') { kind = FormulaTokenKind.Le; length = 2; }
                        else if (next == '>') { kind = FormulaTokenKind.Ne; length = 2; }
                        else kind = FormulaTokenKind.Lt;
                        break;
                    case '>':
                        if (next == '=') { kind = FormulaTokenKind.Ge; length = 2; }
                        else kind = FormulaTokenKind.Gt;
                        break;
                    default:
                        throw Error(source, FormulaError.Syntax, start, 1, null, "unexpected '" + c + "'");
                }

                tokens.Add(new FormulaToken { Kind = kind, Pos = start, Length = length });
                i += length;
            }

            tokens.Add(new FormulaToken { Kind = FormulaTokenKind.End, Pos = source.Length, Length = 0 });
            return tokens;
        }

        /// <summary>ASCII digits only: other Unicode digits are not numbers in a formula.</summary>
        internal static bool IsDigit(char c) => c >= '0' && c <= '9';

        internal static FormulaCompileException Error(string source, FormulaError code, int position, int length, string name,
            string message)
        {
            return new FormulaCompileException(new FormulaDiagnostic(code, position, length, name,
                position >= 0 ? message + " at " + position + ": " + Excerpt(source, position) : message));
        }

        /// <summary>Up to 12 characters of the source from the position, with … where it is cut.</summary>
        internal static string Excerpt(string source, int position)
        {
            if (source == null) return "";
            if (position < 0) position = 0;
            if (position > source.Length) position = source.Length;
            var length = Math.Min(12, source.Length - position);
            var excerpt = source.Substring(position, length);
            if (position == source.Length) return "(end)";
            return (position > 0 ? "…" : "") + excerpt + (position + length < source.Length ? "…" : "");
        }
    }
}
