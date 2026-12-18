using System;
using System.Collections.Generic;
using System.Linq;
using Raum.Sdk;
using Raum.Sdk.Formulas;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        /// <summary>One Computed At Complete entry of a Record Store, compiled with the store's own symbols.</summary>
        internal sealed class RecordComputedInfo
        {
            public int Index;
            public string Key = "";           // cleaned like the store keeps it
            public string RawKey = "";        // trimmed, before the 32 character cut
            public string Expression = "";
            public bool Compiled;
            public FormulaProgram Program;
            public RecordFormulaSymbols Symbols;
            public FormulaDiagnostic Error;
        }

        internal enum RecordFormulaUseKind { Value, Has, Mark, Marks }

        /// <summary>A name an expression reads: a value key (bare word, value(), has()) or a mark name (mark(), marks()).</summary>
        internal struct RecordFormulaUse
        {
            public RecordFormulaUseKind Kind;
            public string Key;
            public int Position;
            public bool HasFallback;
        }

        /// <summary>
        /// The entries of Computed At Complete that carry a key or an expression (fully empty list elements are skipped),
        /// each compiled once. Shared by the Check rules and the Record Store inspector.
        /// </summary>
        internal static List<RecordComputedInfo> RecordComputedCompile(RecordStore store)
        {
            var result = new List<RecordComputedInfo>();
            if (store == null || store.computedAtComplete == null) return result;

            for (var i = 0; i < store.computedAtComplete.Length; i++)
            {
                var entry = store.computedAtComplete[i];
                if (entry == null) continue;

                var expression = entry.expression ?? "";
                var rawKey = (entry.key ?? "").Trim();
                if (rawKey.Length == 0 && expression.Trim().Length == 0) continue;

                var info = new RecordComputedInfo
                {
                    Index = i,
                    RawKey = rawKey,
                    Key = RecordFormulaSymbols.CleanKey(rawKey),
                    Expression = expression
                };
                info.Compiled = RecordFormulaSymbols.TryCompile(expression, out info.Program, out info.Symbols, out info.Error);
                result.Add(info);
            }

            return result;
        }

        /// <summary>The names a compiled entry reads: variables first, then host calls, each in source order.</summary>
        internal static List<RecordFormulaUse> RecordFormulaUses(RecordComputedInfo info)
        {
            var uses = new List<RecordFormulaUse>();
            if (info == null || !info.Compiled) return uses;

            var variables = info.Program.Variables;
            for (var i = 0; i < variables.Count; i++)
            {
                var slot = variables[i].Slot;
                if (slot <= RecordFormulaSymbols.SlotRound || slot >= info.Symbols.SlotKeys.Count) continue;
                uses.Add(new RecordFormulaUse { Kind = RecordFormulaUseKind.Value, Key = info.Symbols.SlotKeys[slot], Position = variables[i].FirstPosition });
            }

            var calls = info.Program.HostCalls;
            for (var i = 0; i < calls.Count; i++)
            {
                var call = calls[i];
                var text = call.TextId >= 0 && call.TextId < info.Symbols.Texts.Count ? info.Symbols.Texts[call.TextId] : call.Text;
                RecordFormulaUseKind kind;
                switch (call.Function)
                {
                    case RecordFormulaSymbols.FunctionValue: kind = RecordFormulaUseKind.Value; break;
                    case RecordFormulaSymbols.FunctionHas: kind = RecordFormulaUseKind.Has; break;
                    case RecordFormulaSymbols.FunctionMark: kind = RecordFormulaUseKind.Mark; break;
                    default: kind = RecordFormulaUseKind.Marks; break;
                }
                uses.Add(new RecordFormulaUse { Kind = kind, Key = text ?? "", Position = call.Position, HasFallback = call.NumberCount > 0 });
            }

            return uses;
        }

        /// <summary>
        /// The names the wired events record for a store (value keys, mark names, "takes its name from the event" flags),
        /// or null when nothing is wired. The scan is RecordTableCollectWrites; pass its result to avoid scanning twice.
        /// </summary>
        internal static RecordTableWrites RecordWritesOf(RecordStore store, Dictionary<RecordStore, RecordTableWrites> writes)
        {
            if (store == null || writes == null) return null;
            writes.TryGetValue(store, out var known);
            return known;
        }

        /// <summary>The distinct, non-empty computed keys of a store that have an expression (what Complete will try to store).</summary>
        internal static List<string> RecordComputedKeys(RecordStore store)
        {
            var keys = new List<string>();
            if (store == null || store.computedAtComplete == null) return keys;
            foreach (var entry in store.computedAtComplete)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.expression)) continue;
                var key = RecordFormulaSymbols.CleanKey(entry.key);
                if (key.Length > 0 && !keys.Contains(key)) keys.Add(key);
            }
            return keys;
        }

        private static string RecordFormulaOrdinal(RecordComputedInfo info) =>
            info.Key.Length > 0 ? $"'{info.Key}'" : $"#{info.Index + 1}";

        /// <summary>
        /// Computed At Complete (SDK-121): expressions that do not compile, missing keys, names nothing records, entries
        /// that read a later (or their own) result, shadowed or colliding keys, more than 20 values, results nothing
        /// shows, and Value Formula rows that read the store (Record Store · Query) with an empty or unknown key.
        /// </summary>
        private static void CheckRecordFormula(List<SdkFinding> findings)
        {
            var stores = FindAll<RecordStore>();
            if (stores.Count == 0) return;

            var anyComputed = stores.Any(s => s.computedAtComplete != null && s.computedAtComplete.Length > 0);
            var queries = RecordFormulaQueries(FindAll<ValueFormula>());
            if (!anyComputed && queries.Count == 0) return;

            var writes = RecordTableCollectWrites();
            var reads = RecordFormulaReadKeys(queries);

            foreach (var store in stores)
            {
                if (store.computedAtComplete == null || store.computedAtComplete.Length == 0) continue;
                CheckRecordComputed(findings, store, writes, reads);
            }

            RecordFormulaCheckQueries(findings, queries, writes);
        }

        private static void CheckRecordComputed(List<SdkFinding> findings, RecordStore store,
            Dictionary<RecordStore, RecordTableWrites> writes, Dictionary<RecordStore, HashSet<string>> reads)
        {
            void Add(SdkFindingSeverity severity, string code, string message) =>
                findings.Add(new SdkFinding { Severity = severity, Area = "Content", Code = code, Message = $"Record Store '{store.name}': {message}", Target = store });

            var entries = RecordComputedCompile(store);
            var known = RecordWritesOf(store, writes);
            var recordedValues = known != null ? known.Values : new HashSet<string>();
            var dynamicValues = known != null && known.DynamicValues;
            var marks = known != null ? known.Marks : new HashSet<string>();
            var dynamicMarks = known != null && known.DynamicMarks;

            // Where each computed key is defined (first entry that has an expression), by key
            var definedAt = new Dictionary<string, int>();
            foreach (var info in entries)
                if (info.Key.Length > 0 && info.Expression.Trim().Length > 0 && !definedAt.ContainsKey(info.Key)) definedAt[info.Key] = info.Index;

            var seenKeys = new HashSet<string>();
            var usedByEntries = new HashSet<string>();
            foreach (var info in entries)
            {
                var name = RecordFormulaOrdinal(info);
                var hasExpression = info.Expression.Trim().Length > 0;

                if (hasExpression && info.Key.Length == 0)
                    Add(SdkFindingSeverity.Error, "record-formula-no-key", $"Computed At Complete entry {name} has an expression but no Key — the result has nowhere to go. Type the value key.");
                else if (info.RawKey.Length > RecordFormulaSymbols.MaxKeyLength)
                    Add(SdkFindingSeverity.Warning, "record-formula-no-key", $"Computed At Complete key \"{info.RawKey}\" is longer than {RecordFormulaSymbols.MaxKeyLength} characters — it is cut to \"{info.Key}\".");

                if (info.Key.Length > 0)
                {
                    if (!seenKeys.Add(info.Key))
                        Add(SdkFindingSeverity.Warning, "record-formula-key-collision", $"Computed At Complete key '{info.Key}' is used by more than one entry — only the first runs, the later one is skipped (with a warning in the console). Rename one.");
                    if (recordedValues.Contains(info.Key))
                        Add(SdkFindingSeverity.Warning, "record-formula-key-collision", $"Computed At Complete key '{info.Key}' is also recorded by a wired Record Value / Record At Complete — the computed result overwrites it. Rename the computed key.");
                    if (info.Key == "duration" || info.Key == "attempt" || info.Key == "round")
                        Add(SdkFindingSeverity.Warning, "record-formula-key-collision", $"Computed At Complete key '{info.Key}' is also a fixed name in formulas (duration, attempt, round) — formulas read the fixed name, not this value. Rename the computed key.");
                    if (info.Key.IndexOf('"') >= 0 && info.Key.IndexOf('\'') >= 0)
                        Add(SdkFindingSeverity.Warning, "record-formula-key-collision", $"Computed At Complete key '{info.Key}' holds both quote kinds — a formula cannot read it with value(\"…\"). Rename the key.");
                }

                if (!hasExpression) continue;

                if (!info.Compiled)
                {
                    var at = info.Error.Position >= 0 ? $" (at {info.Error.Position + 1})" : "";
                    Add(SdkFindingSeverity.Error, "record-formula-syntax", $"Computed At Complete {name}: {info.Error.Message}{at}");
                    continue;
                }

                for (var w = 0; w < info.Program.Warnings.Count; w++)
                {
                    var warning = info.Program.Warnings[w];
                    if (warning.Code == FormulaError.DivisionByZero)
                        Add(SdkFindingSeverity.Warning, "formula-div-zero", $"Computed At Complete {name}: {warning.Message} It has an error whenever that part is evaluated.");
                    else if (warning.Code == FormulaError.DecimalComma)
                        Add(SdkFindingSeverity.Info, "formula-decimal-comma", $"Computed At Complete {name}: {warning.Message}");
                }

                var uses = RecordFormulaUses(info);
                var hasKeys = new HashSet<string>(uses.Where(u => u.Kind == RecordFormulaUseKind.Has).Select(u => u.Key));
                var reported = new HashSet<string>();

                foreach (var use in uses)
                {
                    if (use.Kind == RecordFormulaUseKind.Value || use.Kind == RecordFormulaUseKind.Has)
                    {
                        if (use.Key.Length == 0) continue;
                        usedByEntries.Add(use.Key);

                        // Read before it is computed: defined by this or a later entry, and not recorded elsewhere
                        var definedHere = definedAt.TryGetValue(use.Key, out var defIndex);
                        if (use.Kind == RecordFormulaUseKind.Value && definedHere && defIndex >= info.Index && !recordedValues.Contains(use.Key))
                        {
                            if (reported.Add("order:" + use.Key))
                                Add(SdkFindingSeverity.Error, "record-formula-order", $"Computed At Complete {name} reads '{use.Key}', which {(defIndex == info.Index ? "it computes itself" : "is computed further down")}. Entries run top to bottom: move the entry that computes '{use.Key}' above this one.");
                            continue;
                        }

                        if (use.Kind != RecordFormulaUseKind.Value || use.HasFallback || hasKeys.Contains(use.Key)) continue;
                        var earlier = definedHere && defIndex < info.Index;
                        if (earlier || dynamicValues || recordedValues.Contains(use.Key)) continue;
                        if (reported.Add("value:" + use.Key))
                            Add(SdkFindingSeverity.Warning, "record-formula-unknown-value", $"Computed At Complete {name} reads value '{use.Key}', which no wired Record Value / Record At Complete (or earlier entry) records — the key will be missing and so will this result. Check the spelling (case-sensitive), or write value(\"{use.Key}\", 0) for a fallback. Skip this if a script sets it.");
                    }
                    else
                    {
                        var mark = use.Kind == RecordFormulaUseKind.Mark;
                        if (use.Key.Length == 0 || dynamicMarks || marks.Contains(use.Key)) continue;
                        if (mark && use.HasFallback) continue;
                        if (!reported.Add((mark ? "mark:" : "marks:") + use.Key)) continue;

                        if (mark)
                            Add(SdkFindingSeverity.Warning, "record-formula-unknown-mark", $"Computed At Complete {name} reads mark(\"{use.Key}\"), but no wired Mark / Mark Once sets that name — the call fails when the attempt has no such mark. Check the spelling, or give mark a fallback: mark(\"{use.Key}\", 0). Skip this if a script sets the mark.");
                        else
                            Add(SdkFindingSeverity.Info, "record-formula-unknown-mark", $"Computed At Complete {name} counts marks(\"{use.Key}\"), but no wired Mark / Mark Once sets that name — it counts 0. Check the spelling. Skip this if a script sets the mark.");
                    }
                }
            }

            // Distinct recorded + computed keys against the 20 values an attempt holds
            var all = new HashSet<string>(recordedValues);
            foreach (var key in definedAt.Keys) all.Add(key);
            if (all.Count > 20)
                Add(SdkFindingSeverity.Warning, "record-formula-value-limit", $"{all.Count} different value keys (recorded and computed together) — an attempt holds 20, later keys are refused when it completes (\"key: limit\" in On Compute Failed). Remove keys.");

            // Results nothing shows
            reads.TryGetValue(store, out var shown);
            foreach (var key in definedAt.Keys)
            {
                if (usedByEntries.Contains(key)) continue;
                if (shown != null && shown.Contains(key)) continue;
                Add(SdkFindingSeverity.Info, "record-formula-unused", $"Computed value '{key}' is read by no Record Table column or Sort Key and by no Value Formula query — it is stored but shown nowhere. Show it in a Value column, or delete the entry. Skip this if a script reads it.");
            }
        }

        /// <summary>Per store: the value keys its Record Tables show or sort by and its Value Formula queries read.</summary>
        private static Dictionary<RecordStore, HashSet<string>> RecordFormulaReadKeys(List<RecordFormulaQuery> queries)
        {
            var result = new Dictionary<RecordStore, HashSet<string>>();
            HashSet<string> For(RecordStore store)
            {
                if (!result.TryGetValue(store, out var set)) result[store] = set = new HashSet<string>();
                return set;
            }

            foreach (var table in FindAll<RecordTable>())
            {
                if (table.recordStore == null) continue;
                var set = For(table.recordStore);
                if (table.columns != null)
                    foreach (var column in table.columns)
                        if (column != null && (column.show == RecordTableColumnKind.Value || column.show == RecordTableColumnKind.Text))
                            set.Add(RecordFormulaSymbols.CleanKey(column.key));
                if (table.sort == RecordTableSort.HighestValueFirst || table.sort == RecordTableSort.LowestValueFirst)
                    set.Add(RecordFormulaSymbols.CleanKey(table.sortKey));
            }

            foreach (var query in queries)
                if (query.Store != null && query.Field == RecordField.Value) For(query.Store).Add(query.Key);

            return result;
        }

        /// <summary>A Value Formula row that reads a Record Store (member Record Store · Query), read from its serialized data.</summary>
        private sealed class RecordFormulaQuery
        {
            public ValueFormula Formula;
            public string Row;
            public RecordStore Store;
            public RecordAggregate Aggregate;
            public RecordField Field;
            public string Key;
            public RecordTableRounds Rounds;
            public bool UseEmptyValue;
        }

        // The row's 'record' is read through SerializedObject (no compile dependency on the field); a row without a
        // 'record' property (older data) is skipped.
        private static List<RecordFormulaQuery> RecordFormulaQueries(List<ValueFormula> formulas)
        {
            var result = new List<RecordFormulaQuery>();
            foreach (var formula in formulas)
            {
                if (formula == null || formula.variables == null) continue;
                SerializedObject serialized = null;
                try
                {
                    for (var i = 0; i < formula.variables.Length; i++)
                    {
                        var row = formula.variables[i];
                        if (row == null || row.member != FormulaSourceMember.RecordQuery) continue;

                        if (serialized == null) serialized = new SerializedObject(formula);
                        var array = serialized.FindProperty("variables");
                        if (array == null || i >= array.arraySize) continue;
                        var record = array.GetArrayElementAtIndex(i).FindPropertyRelative("record");
                        if (record == null) continue;

                        result.Add(new RecordFormulaQuery
                        {
                            Formula = formula,
                            Row = row.name,
                            Store = row.source as RecordStore,
                            Aggregate = (RecordAggregate)(record.FindPropertyRelative("aggregate")?.intValue ?? 0),
                            Field = (RecordField)(record.FindPropertyRelative("field")?.intValue ?? 0),
                            Key = RecordFormulaSymbols.CleanKey(record.FindPropertyRelative("key")?.stringValue),
                            Rounds = (RecordTableRounds)(record.FindPropertyRelative("rounds")?.intValue ?? 0),
                            UseEmptyValue = record.FindPropertyRelative("useEmptyValue")?.boolValue ?? false
                        });
                    }
                }
                finally
                {
                    serialized?.Dispose();
                }
            }

            return result;
        }

        private static void RecordFormulaCheckQueries(List<SdkFinding> findings, List<RecordFormulaQuery> queries,
            Dictionary<RecordStore, RecordTableWrites> writes)
        {
            foreach (var query in queries)
            {
                var where = $"Value Formula '{query.Formula.name}' row '{query.Row}' (Record Store · Query)";
                void Add(SdkFindingSeverity severity, string code, string message) =>
                    findings.Add(new SdkFinding { Severity = severity, Area = "Content", Code = code, Message = $"{where}: {message}", Target = query.Formula });

                var needsKey = query.Field == RecordField.Value || query.Field == RecordField.MarkTime;
                if (needsKey && query.Key.Length == 0)
                {
                    Add(SdkFindingSeverity.Error, "record-formula-query-no-key", $"{ObjectNames.NicifyVariableName(query.Field.ToString())} needs a Key — without it the source is always empty. Type the value key / mark name.");
                }
                else if (query.Store != null && query.Key.Length > 0 && (needsKey || query.Field == RecordField.MarkCount))
                {
                    var known = RecordWritesOf(query.Store, writes);
                    var isMark = query.Field != RecordField.Value;
                    var dynamic = known != null && (isMark ? known.DynamicMarks : known.DynamicValues);
                    var found = known != null && (isMark ? known.Marks.Contains(query.Key) : known.Values.Contains(query.Key));
                    if (!isMark && !found) found = RecordComputedKeys(query.Store).Contains(query.Key);
                    if (!found && !dynamic)
                        Add(SdkFindingSeverity.Warning, "record-formula-query-unknown-key", $"{(isMark ? "mark" : "value")} \"{query.Key}\" is recorded by nothing wired in Record Store '{query.Store.name}' (Mark / Mark Once, Record Value, Record At Complete, Computed At Complete) — check the spelling (case-sensitive). Skip this if a script sets it.");
                }

                var emptyErrors = query.Aggregate == RecordAggregate.Last || query.Aggregate == RecordAggregate.Average ||
                                  query.Aggregate == RecordAggregate.Min || query.Aggregate == RecordAggregate.Max;
                if (emptyErrors && !query.UseEmptyValue)
                    Add(SdkFindingSeverity.Info, "record-formula-query-empty-error", $"{ObjectNames.NicifyVariableName(query.Aggregate.ToString())} without Use Empty Value: until there is a first record the formula shows its error value (On Error). Tick Use Empty Value if you want a number instead.");
            }
        }

        /// <summary>
        /// Best Per Person tables that do not rank or name anyone, StartNewRound() called from events that run on every
        /// device, and Rounds = Current on a store nothing steps.
        /// </summary>
        private static void CheckRecordRounds(List<SdkFinding> findings)
        {
            foreach (var table in FindAll<RecordTable>())
            {
                if (table.rows != RecordTableRows.BestPerPerson) continue;
                var target = table.recordStore != null ? $" (Record Store '{table.recordStore.name}')" : "";

                if (table.sort == RecordTableSort.NewestFirst || table.sort == RecordTableSort.OldestFirst)
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Info, Area = "Content", Code = "record-rank-no-ranking-sort", Target = table,
                        Message = $"Record Table '{table.name}'{target}: Rows Best Per Person with Sort {ObjectNames.NicifyVariableName(table.sort.ToString())} — each person's row is their newest / oldest attempt, not their best. Use Fastest First or a value sort."
                    });

                if (!(table.columns ?? new RecordTableColumn[0]).Any(c => c != null && c.show == RecordTableColumnKind.Person))
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Info, Area = "Content", Code = "record-rank-no-person", Target = table,
                        Message = $"Record Table '{table.name}'{target}: Rows Best Per Person without a Person column — the rows do not say whose they are (only your own row is highlighted). Add a Person column."
                    });
            }

            foreach (var (source, eventName, evt, kind) in RecordSharedSources())
            {
                if (evt == null) continue;
                for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                {
                    if (!(evt.GetPersistentTarget(i) is RecordStore store) || evt.GetPersistentMethodName(i) != nameof(RecordStore.StartNewRound)) continue;
                    findings.Add(new SdkFinding
                    {
                        Severity = SdkFindingSeverity.Warning, Area = "Content", Code = "record-round-from-state", Target = store,
                        Message = $"Record Store '{store.name}' gets StartNewRound() from {source.name} → {eventName}, which runs on every device (and again for late joiners): the round steps once per device, so several rounds at once. Drive it from a button's On Clicked or another local event."
                    });
                }
            }

            var roundUsers = new List<(RecordStore store, string what, UnityEngine.Object target)>();
            foreach (var table in FindAll<RecordTable>())
                if (table.recordStore != null && table.rounds == RecordTableRounds.Current)
                    roundUsers.Add((table.recordStore, $"Record Table '{table.name}'", table));
            foreach (var query in RecordFormulaQueries(FindAll<ValueFormula>()))
                if (query.Store != null && query.Rounds == RecordTableRounds.Current)
                    roundUsers.Add((query.Store, $"Value Formula '{query.Formula.name}' row '{query.Row}'", query.Formula));
            if (roundUsers.Count == 0) return;

            var stepped = RecordStartNewRoundTargets();
            foreach (var (store, what, target) in roundUsers)
            {
                if (stepped.Contains(store)) continue;
                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Info, Area = "Content", Code = "record-round-filter-unused", Target = target,
                    Message = $"{what} reads only the current round of Record Store '{store.name}', but nothing wired calls StartNewRound() on it: every attempt is round 0, so the filter shows everything. Add a trainer's StartNewRound() button, or set Rounds to All. Skip this if a script starts the round."
                });
            }
        }

        /// <summary>Record Stores that any persistent event call steps with StartNewRound().</summary>
        private static HashSet<RecordStore> RecordStartNewRoundTargets()
        {
            var result = new HashSet<RecordStore>();
            foreach (var mb in FindAll<MonoBehaviour>())
            {
                if (mb == null) continue;
                using (var serialized = new SerializedObject(mb))
                {
                    var property = serialized.GetIterator();
                    var enter = true;
                    while (property.Next(enter))
                    {
                        if (property.propertyType == SerializedPropertyType.Generic && property.name == "m_PersistentCalls")
                        {
                            var calls = property.FindPropertyRelative("m_Calls");
                            for (var i = 0; calls != null && calls.isArray && i < calls.arraySize; i++)
                            {
                                var call = calls.GetArrayElementAtIndex(i);
                                if (call.FindPropertyRelative("m_Target")?.objectReferenceValue is RecordStore store &&
                                    call.FindPropertyRelative("m_MethodName")?.stringValue == nameof(RecordStore.StartNewRound))
                                    result.Add(store);
                            }
                            enter = false;
                            continue;
                        }

                        enter = property.propertyType == SerializedPropertyType.Generic;
                    }
                }
            }
            return result;
        }
    }
}
