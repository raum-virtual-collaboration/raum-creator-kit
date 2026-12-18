using System;
using System.Collections.Generic;

namespace Raum.Sdk.Formulas
{
    /// <summary>
    /// Compiles a formula text into a program. Engine of Value Formula and Record Store computed values. Advanced —
    /// used by the SDK itself; not needed for content and may change between SDK versions.
    /// </summary>
    public static class FormulaCompiler
    {
        internal const int MaxLength = 2000;
        internal const int MaxNesting = 64;
        internal const int MaxArguments = 255;

        /// <summary>
        /// Compiles source; false with the first error in error. Allocates (once per edit, never per frame). symbols null =
        /// FormulaSymbols.Collecting() (every name a free variable, no host functions).
        /// </summary>
        public static bool TryCompile(string source, IFormulaSymbols symbols, FormulaCompileOptions options,
            out FormulaProgram program, out FormulaDiagnostic error)
        {
            program = null;
            error = default;
            source = source ?? "";
            try
            {
                // No symbol table: every name is a free variable, no host functions
                if (symbols == null) symbols = FormulaSymbols.Collecting();
                if (source.Length > MaxLength)
                    throw FormulaLexer.Error(source, FormulaError.Syntax, -1, 0, null,
                        "formula too long (" + source.Length + " characters, at most " + MaxLength + ")");
                var parser = new Parser(source, symbols, options);
                program = parser.Compile();
                return true;
            }
            catch (FormulaCompileException e)
            {
                error = e.Diagnostic;
                return false;
            }
        }

        private sealed class Parser
        {
            private readonly string _source;
            private readonly IFormulaSymbols _symbols;
            private readonly FormulaCompileOptions _options;
            private List<FormulaToken> _tokens;
            private int _index;
            private int _nesting;
            private int _depth;
            private int _maxDepth;

            private readonly List<FormulaInstruction> _code = new List<FormulaInstruction>();
            private readonly List<double> _constants = new List<double>();
            private readonly List<FormulaVariableUse> _variables = new List<FormulaVariableUse>();
            private readonly List<FormulaHostUse> _hostCalls = new List<FormulaHostUse>();
            private readonly List<FormulaPickUse> _picks = new List<FormulaPickUse>();
            private readonly List<FormulaDiagnostic> _warnings = new List<FormulaDiagnostic>();

            public Parser(string source, IFormulaSymbols symbols, FormulaCompileOptions options)
            {
                _source = source;
                _symbols = symbols;
                _options = options;
            }

            public FormulaProgram Compile()
            {
                _tokens = FormulaLexer.Tokenize(_source);
                if (_tokens.Count == 1) throw FormulaLexer.Error(_source, FormulaError.Syntax, -1, 0, null, "empty formula");

                _parseExpression();
                if (_current.Kind != FormulaTokenKind.End) throw _unexpected(_current);

                _addDecimalCommaWarnings();
                var slotCount = 0;
                foreach (var use in _variables) slotCount = Math.Max(slotCount, use.Slot + 1);
                return new FormulaProgram(_source, slotCount, _code.ToArray(), _constants.ToArray(), Math.Max(1, _maxDepth),
                    _variables.ToArray(), _hostCalls.ToArray(), _picks.ToArray(), _warnings.ToArray());
            }

            // --- tokens ---

            private FormulaToken _current => _tokens[_index];

            private FormulaToken _peek => _tokens[Math.Min(_index + 1, _tokens.Count - 1)];

            private void _next() => _index = Math.Min(_index + 1, _tokens.Count - 1);

            private bool _isKeyword(FormulaToken token, string keyword) =>
                token.Kind == FormulaTokenKind.Name && string.Equals(token.Text, keyword, StringComparison.OrdinalIgnoreCase);

            private FormulaCompileException _unexpected(FormulaToken token)
            {
                switch (token.Kind)
                {
                    case FormulaTokenKind.End:
                        return FormulaLexer.Error(_source, FormulaError.Syntax, token.Pos, 0, null, "formula ends too early");
                    case FormulaTokenKind.Comma:
                        if (_isDigitComma(token.Pos))
                        {
                            var number = _numberAround(token.Pos);
                            return FormulaLexer.Error(_source, FormulaError.Syntax, token.Pos, 1, null,
                                "decimal comma? write " + number.Replace(',', '.'));
                        }

                        return FormulaLexer.Error(_source, FormulaError.Syntax, token.Pos, 1, null, "unexpected ','");
                    case FormulaTokenKind.RParen:
                        return FormulaLexer.Error(_source, FormulaError.Syntax, token.Pos, 1, null, "')' without '('");
                    default:
                        return FormulaLexer.Error(_source, FormulaError.Syntax, token.Pos, token.Length, token.Text,
                            "unexpected '" + _source.Substring(token.Pos, token.Length) + "'");
                }
            }

            private bool _isDigitComma(int pos) =>
                pos > 0 && pos + 1 < _source.Length && FormulaLexer.IsDigit(_source[pos - 1]) && FormulaLexer.IsDigit(_source[pos + 1]);

            private string _numberAround(int pos)
            {
                var start = pos;
                while (start > 0 && (FormulaLexer.IsDigit(_source[start - 1]) || _source[start - 1] == '.')) start--;
                var end = pos + 1;
                while (end < _source.Length && FormulaLexer.IsDigit(_source[end])) end++;
                return _source.Substring(start, end - start);
            }

            // --- emission ---

            private int _emit(FormulaOp op, int a, int b, int pos)
            {
                _code.Add(new FormulaInstruction { Op = op, A = a, B = b, Pos = pos });
                return _code.Count - 1;
            }

            private void _patch(int at, int target)
            {
                var instruction = _code[at];
                instruction.A = target;
                _code[at] = instruction;
            }

            private void _push(int count = 1)
            {
                _depth += count;
                if (_depth > _maxDepth) _maxDepth = _depth;
            }

            private void _enter(int pos)
            {
                if (++_nesting > MaxNesting)
                    throw FormulaLexer.Error(_source, FormulaError.Syntax, pos, 1, null, "too deeply nested (at most " + MaxNesting + ")");
            }

            // --- grammar ---

            private void _parseExpression()
            {
                _enter(_current.Pos);
                _parseOr();
                _nesting--;
            }

            private void _parseOr()
            {
                _parseAnd();
                while (_isKeyword(_current, "or"))
                {
                    var pos = _current.Pos;
                    _next();
                    var jump = _emit(FormulaOp.JumpIfTrueKeep, 0, 0, pos);
                    _depth--;
                    _parseAnd();
                    _emit(FormulaOp.ToBool, 0, 0, pos);
                    _patch(jump, _code.Count);
                }
            }

            private void _parseAnd()
            {
                _parseNot();
                while (_isKeyword(_current, "and"))
                {
                    var pos = _current.Pos;
                    _next();
                    var jump = _emit(FormulaOp.JumpIfFalseKeep, 0, 0, pos);
                    _depth--;
                    _parseNot();
                    _emit(FormulaOp.ToBool, 0, 0, pos);
                    _patch(jump, _code.Count);
                }
            }

            private void _parseNot()
            {
                if (_isKeyword(_current, "not"))
                {
                    var pos = _current.Pos;
                    _enter(pos);
                    _next();
                    _parseNot();
                    _emit(FormulaOp.Not, 0, 0, pos);
                    _nesting--;
                    return;
                }

                _parseComparison();
            }

            private static bool _comparisonOp(FormulaTokenKind kind, out FormulaOp op)
            {
                switch (kind)
                {
                    case FormulaTokenKind.Eq: op = FormulaOp.Eq; return true;
                    case FormulaTokenKind.Ne: op = FormulaOp.Ne; return true;
                    case FormulaTokenKind.Lt: op = FormulaOp.Lt; return true;
                    case FormulaTokenKind.Le: op = FormulaOp.Le; return true;
                    case FormulaTokenKind.Gt: op = FormulaOp.Gt; return true;
                    case FormulaTokenKind.Ge: op = FormulaOp.Ge; return true;
                    default: op = FormulaOp.Const; return false;
                }
            }

            private void _parseComparison()
            {
                _parseAdditive();
                if (!_comparisonOp(_current.Kind, out var op)) return;
                var pos = _current.Pos;
                _next();
                _parseAdditive();
                _emit(op, 0, 0, pos);
                _depth--;
                if (_comparisonOp(_current.Kind, out _))
                    throw FormulaLexer.Error(_source, FormulaError.Syntax, _current.Pos, _current.Length, null,
                        "two comparisons in a row — combine them with and (a < b and b < c)");
            }

            private void _parseAdditive()
            {
                _parseTerm();
                while (_current.Kind == FormulaTokenKind.Plus || _current.Kind == FormulaTokenKind.Minus)
                {
                    var op = _current.Kind == FormulaTokenKind.Plus ? FormulaOp.Add : FormulaOp.Sub;
                    var pos = _current.Pos;
                    _next();
                    _parseTerm();
                    _emit(op, 0, 0, pos);
                    _depth--;
                }
            }

            private void _parseTerm()
            {
                _parseUnary();
                while (_current.Kind == FormulaTokenKind.Star || _current.Kind == FormulaTokenKind.Slash ||
                       _current.Kind == FormulaTokenKind.Percent)
                {
                    var kind = _current.Kind;
                    var op = kind == FormulaTokenKind.Star ? FormulaOp.Mul : kind == FormulaTokenKind.Slash ? FormulaOp.Div : FormulaOp.Mod;
                    var pos = _current.Pos;
                    _next();
                    var rightStart = _code.Count;
                    _parseUnary();
                    if (op != FormulaOp.Mul && _code.Count == rightStart + 1 && _code[rightStart].Op == FormulaOp.Const &&
                        _constants[_code[rightStart].A] == 0d)
                        _warnings.Add(new FormulaDiagnostic(FormulaError.DivisionByZero, pos, 1, null,
                            "division by zero at " + pos + ": " + FormulaLexer.Excerpt(_source, pos)));
                    _emit(op, 0, 0, pos);
                    _depth--;
                }
            }

            private void _parseUnary()
            {
                if (_current.Kind == FormulaTokenKind.Minus || _current.Kind == FormulaTokenKind.Plus)
                {
                    var negate = _current.Kind == FormulaTokenKind.Minus;
                    var pos = _current.Pos;
                    _enter(pos);
                    _next();
                    _parseUnary();
                    if (negate) _emit(FormulaOp.Neg, 0, 0, pos);
                    _nesting--;
                    return;
                }

                _parsePower();
            }

            private void _parsePower()
            {
                _parsePrimary();
                if (_current.Kind != FormulaTokenKind.Caret) return;
                var pos = _current.Pos;
                _enter(pos);   // a ^ chain recurses: it counts toward MaxNesting like - and not
                _next();
                _parseUnary();   // right-associative: 2^3^2 = 2^9; 2^-1 is legal
                _emit(FormulaOp.Pow, 0, 0, pos);
                _depth--;
                _nesting--;
            }

            private void _parsePrimary()
            {
                var token = _current;
                switch (token.Kind)
                {
                    case FormulaTokenKind.Number:
                        _next();
                        _constants.Add(token.Number);
                        _emit(FormulaOp.Const, _constants.Count - 1, 0, token.Pos);
                        _push();
                        return;

                    case FormulaTokenKind.LParen:
                        _next();
                        _parseExpression();
                        if (_current.Kind != FormulaTokenKind.RParen)
                        {
                            if (_current.Kind == FormulaTokenKind.End)
                                throw FormulaLexer.Error(_source, FormulaError.Syntax, token.Pos, 1, null, "'(' without ')'");
                            throw _unexpected(_current);
                        }

                        _next();
                        return;

                    case FormulaTokenKind.Text:
                        throw _textError(token);

                    case FormulaTokenKind.Name:
                        if (_isKeyword(token, "and") || _isKeyword(token, "or")) throw _unexpected(token);
                        if (_peek.Kind == FormulaTokenKind.LParen)
                        {
                            _parseCall(token);
                            return;
                        }

                        _next();
                        _load(token);
                        return;

                    default:
                        throw _unexpected(token);
                }
            }

            private FormulaCompileException _textError(FormulaToken token)
            {
                if (!_options.AllowHostFunctions)
                    return FormulaLexer.Error(_source, FormulaError.Syntax, token.Pos, token.Length, null,
                        "text in quotes is only allowed in Record Store formulas");
                return FormulaLexer.Error(_source, FormulaError.TextArgument, token.Pos, token.Length, null,
                    "text in quotes only as the first argument of a function like mark(\"name\")");
            }

            private void _load(FormulaToken token)
            {
                var slot = _symbols.ResolveVariable(token.Text);
                if (slot < 0)
                    throw FormulaLexer.Error(_source, FormulaError.UnknownVariable, token.Pos, token.Length, token.Text,
                        "unknown name '" + token.Text + "'");
                var known = false;
                foreach (var use in _variables)
                    if (string.Equals(use.Name, token.Text, StringComparison.Ordinal)) known = true;
                if (!known) _variables.Add(new FormulaVariableUse(token.Text, slot, token.Pos));
                _emit(FormulaOp.Load, slot, 0, token.Pos);
                _push();
            }

            /// <summary>One argument of a built-in or a host call's number: an expression, never a text.</summary>
            private void _parseArgument()
            {
                if (_current.Kind == FormulaTokenKind.Text) throw _textError(_current);
                _parseExpression();
            }

            private void _parseCall(FormulaToken name)
            {
                _enter(name.Pos);
                _next();   // name
                _next();   // (
                var id = FormulaBuiltins.Find(name.Text);
                if (id == FormulaBuiltins.If) _parseIf(name);
                else if (id == FormulaBuiltins.Pick) _parsePick(name);
                else if (id >= 0) _parseBuiltin(name, id);
                else _parseHostCall(name);
                _nesting--;
            }

            private FormulaCompileException _arity(FormulaToken name, int id)
            {
                return FormulaLexer.Error(_source, FormulaError.ArgumentCount, name.Pos, name.Length, name.Text,
                    "wrong number of values — " + FormulaBuiltins.UsageOf(id));
            }

            /// <summary>Expects ',' (more) or ')' (last); anything else is a syntax error.</summary>
            private bool _argumentSeparator(FormulaToken name, int id, bool wantMore)
            {
                if (_current.Kind == FormulaTokenKind.Comma)
                {
                    if (!wantMore && id >= 0) throw _arity(name, id);
                    _next();
                    return true;
                }

                if (_current.Kind == FormulaTokenKind.RParen)
                {
                    if (wantMore && id >= 0) throw _arity(name, id);
                    _next();
                    return false;
                }

                if (_current.Kind == FormulaTokenKind.End)
                    throw FormulaLexer.Error(_source, FormulaError.Syntax, name.Pos, name.Length, null,
                        "'" + name.Text + "(' without ')'");
                throw _unexpected(_current);
            }

            private void _parseIf(FormulaToken name)
            {
                if (_current.Kind == FormulaTokenKind.RParen) throw _arity(name, FormulaBuiltins.If);
                _parseArgument();
                _argumentSeparator(name, FormulaBuiltins.If, true);
                var toElse = _emit(FormulaOp.JumpIfFalse, 0, 0, name.Pos);
                _depth--;
                _parseArgument();
                _argumentSeparator(name, FormulaBuiltins.If, true);
                var toEnd = _emit(FormulaOp.Jump, 0, 0, name.Pos);
                _depth--;
                _patch(toElse, _code.Count);
                _parseArgument();
                _argumentSeparator(name, FormulaBuiltins.If, false);
                _patch(toEnd, _code.Count);
            }

            private void _parsePick(FormulaToken name)
            {
                if (_current.Kind == FormulaTokenKind.RParen) throw _arity(name, FormulaBuiltins.Pick);
                var indexStart = _code.Count;
                _parseArgument();
                var indexSlot = _code.Count == indexStart + 1 && _code[indexStart].Op == FormulaOp.Load ? _code[indexStart].A : -1;
                if (!_argumentSeparator(name, FormulaBuiltins.Pick, true)) throw _arity(name, FormulaBuiltins.Pick);

                var pick = _emit(FormulaOp.Pick, 0, 0, name.Pos);
                _depth--;
                var caseStarts = new List<int>();
                var endJumps = new List<int>();
                var more = true;
                while (more)
                {
                    if (caseStarts.Count + 1 >= MaxArguments)
                        throw FormulaLexer.Error(_source, FormulaError.Syntax, name.Pos, name.Length, null,
                            "too many values (at most " + MaxArguments + ")");
                    caseStarts.Add(_code.Count);
                    _parseArgument();
                    endJumps.Add(_emit(FormulaOp.Jump, 0, 0, name.Pos));
                    _depth--;
                    more = _argumentSeparator(name, -1, true);
                }

                _push();
                var table = _code.Count;
                foreach (var start in caseStarts) _emit(FormulaOp.Jump, start, 0, name.Pos);
                var end = _code.Count;
                foreach (var jump in endJumps) _patch(jump, end);
                var instruction = _code[pick];
                instruction.A = table;
                instruction.B = caseStarts.Count;
                _code[pick] = instruction;
                _picks.Add(new FormulaPickUse(indexSlot, caseStarts.Count, name.Pos));
            }

            private void _parseBuiltin(FormulaToken name, int id)
            {
                var argc = 0;
                if (_current.Kind == FormulaTokenKind.RParen)
                {
                    _next();
                }
                else
                {
                    var more = true;
                    while (more)
                    {
                        if (++argc > MaxArguments)
                            throw FormulaLexer.Error(_source, FormulaError.Syntax, name.Pos, name.Length, null,
                                "too many values (at most " + MaxArguments + ")");
                        _parseArgument();
                        more = _argumentSeparator(name, -1, true);
                    }
                }

                if (!FormulaBuiltins.ArityOk(id, argc)) throw _arity(name, id);
                _emit(FormulaOp.Call, id, argc, name.Pos);
                _depth -= argc;
                _push();
            }

            private void _parseHostCall(FormulaToken name)
            {
                if (_current.Kind != FormulaTokenKind.Text)
                {
                    // A host function used without its name in quotes: say so instead of "unknown function"
                    string hostNames = null;
                    if (_options.AllowHostFunctions &&
                        _symbols.ResolveHostFunction(name.Text, "", 0, out _, out hostNames) != -1)
                        throw FormulaLexer.Error(_source, FormulaError.ArgumentCount, name.Pos, name.Length, name.Text,
                            name.Text + " takes a name in quotes first: " + name.Text + "(\"name\")");
                    throw _unknownFunction(name, hostNames);
                }

                if (!_options.AllowHostFunctions) throw _textError(_current);

                var text = _current.Text;
                _next();
                var numbers = 0;
                while (_current.Kind == FormulaTokenKind.Comma)
                {
                    _next();
                    if (++numbers > 1)
                        throw FormulaLexer.Error(_source, FormulaError.ArgumentCount, name.Pos, name.Length, name.Text,
                            name.Text + " takes a name and at most one number");
                    _parseArgument();
                }

                _argumentSeparator(name, -1, false);

                var function = _symbols.ResolveHostFunction(name.Text, text, numbers, out var textId, out var rejection);
                if (function == -1) throw _unknownFunction(name, rejection);
                if (function < 0)
                    throw FormulaLexer.Error(_source, numbers > 0 ? FormulaError.ArgumentCount : FormulaError.TextArgument,
                        name.Pos, name.Length, name.Text, string.IsNullOrEmpty(rejection) ? name.Text + ": not accepted" : rejection);

                _hostCalls.Add(new FormulaHostUse(name.Text, text, function, textId, numbers, name.Pos));
                _emit(FormulaOp.CallHost, _hostCalls.Count - 1, numbers, name.Pos);
                _depth -= numbers;
                _push();
            }

            private FormulaCompileException _unknownFunction(FormulaToken name, string hostNames)
            {
                string best = null;
                var bestDistance = 3;
                foreach (var candidate in FormulaBuiltins.Names) _consider(name.Text, candidate, ref best, ref bestDistance);
                if (!string.IsNullOrEmpty(hostNames))
                    foreach (var candidate in hostNames.Split(','))
                        _consider(name.Text, candidate.Trim(), ref best, ref bestDistance);

                var message = "unknown function '" + name.Text + "'" + (best != null ? " — did you mean " + best + "?" : "");
                return FormulaLexer.Error(_source, FormulaError.UnknownFunction, name.Pos, name.Length, name.Text, message);
            }

            private static void _consider(string name, string candidate, ref string best, ref int bestDistance)
            {
                if (string.IsNullOrEmpty(candidate)) return;
                var distance = FormulaBuiltins.EditDistance(name, candidate);
                if (distance < bestDistance)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }

            /// <summary>
            /// 1,5 inside an argument list is two values; it is flagged only when the formula has no '.' and every comma
            /// sits between two digits (round(1,5), max(1,5)) — pick(i,0,1,2) or clamp(x,0,1.5) stay quiet.
            /// </summary>
            private void _addDecimalCommaWarnings()
            {
                if (_source.IndexOf('.') >= 0) return;
                var commas = 0;
                foreach (var token in _tokens)
                {
                    if (token.Kind != FormulaTokenKind.Comma) continue;
                    if (!_isDigitComma(token.Pos)) return;
                    commas++;
                }

                if (commas == 0) return;
                foreach (var token in _tokens)
                    if (token.Kind == FormulaTokenKind.Comma)
                        _warnings.Add(new FormulaDiagnostic(FormulaError.DecimalComma, token.Pos, 1, null,
                            "decimal comma? " + _numberAround(token.Pos) + " are two values here; write " +
                            _numberAround(token.Pos).Replace(',', '.') + " for a decimal at " + token.Pos + ": " +
                            FormulaLexer.Excerpt(_source, token.Pos)));
            }
        }
    }
}
