using System;
using System.Collections.Generic;
using System.Linq;
using Raum.Sdk;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        /// <summary>
        /// Record Table (SDK-81): a table without a store or output shows nothing; mark/value columns and the sort key
        /// must name something the store records. Keys are compared the way the store keeps them (trimmed, 32 chars).
        /// Keys are looked up in the wired events only: Mark / Mark Once calls with a static name, Record At Complete and
        /// Record Value. Skipped when such a call takes its name from the event (Dynamic string). Calls from scripts
        /// (Mark, SetValue / AddValue — the latter can never be wired: two arguments) are invisible here, so an unknown
        /// key is an Info that says so, not a claim that nothing writes it.
        /// </summary>
        private static void CheckRecordTable(List<SdkFinding> findings)
        {
            var tables = FindAll<RecordTable>();
            if (tables.Count == 0) return;

            Dictionary<RecordStore, RecordTableWrites> writes = null;

            foreach (var table in tables)
            {
                void Add(string code, SdkFindingSeverity severity, string message) =>
                    findings.Add(new SdkFinding { Severity = severity, Code = code, Area = "Content", Message = $"Record Table '{table.name}': {message}", Target = table });

                if (table.recordStore == null)
                {
                    Add("record-table-no-store", SdkFindingSeverity.Error, "no Record Store — the table stays empty. Drag the station's Record Store into Record Store.");
                    continue;
                }

                var columns = (table.columns ?? new RecordTableColumn[0]).Where(c => c != null).ToList();
                if (columns.Count == 0)
                    Add("record-table-no-columns", SdkFindingSeverity.Warning, "no columns — every row is empty. Add columns (e.g. Attempt and Duration).");

                var rowEvents = table.OnRowTextChanged ?? new UnityEngine.Events.UnityEvent<string>[0];
                var wired = (table.OnTextChanged != null && table.OnTextChanged.GetPersistentEventCount() > 0) ||
                            rowEvents.Any(e => e != null && e.GetPersistentEventCount() > 0);
                if (!wired)
                    Add("record-table-not-wired", SdkFindingSeverity.Warning, "On Text Changed (and every row event) is empty — the table is built but shown nowhere. Wire On Text Changed to a TextMeshPro → text (Dynamic string).");

                foreach (var column in columns)
                {
                    var needsKey = column.show == RecordTableColumnKind.MarkTime || column.show == RecordTableColumnKind.Value ||
                                   column.show == RecordTableColumnKind.Text;
                    if (needsKey && RecordTableKey(column.key).Length == 0)
                        Add("record-table-column-no-key", SdkFindingSeverity.Warning, $"a {ObjectNames.NicifyVariableName(column.show.ToString())} column has no Key — it stays empty. Type the mark name or value key.");
                }

                var sortsByValue = table.sort == RecordTableSort.HighestValueFirst || table.sort == RecordTableSort.LowestValueFirst;
                if (sortsByValue && RecordTableKey(table.sortKey).Length == 0)
                    Add("record-table-sort-no-key", SdkFindingSeverity.Warning, $"Sort {ObjectNames.NicifyVariableName(table.sort.ToString())} without a Sort Key — the rows keep their order. Type the value key to sort by.");

                if (table.person == RecordTablePerson.Names && columns.Any(c => c.show == RecordTableColumnKind.Person) &&
                    table.GetComponentInParent<RoleVisibility>(true) == null && table.GetComponentInParent<BadgeVisibility>(true) == null)
                    Add("record-table-shows-names", SdkFindingSeverity.Info, "the Person column shows names to everyone in the location. Names are personal data — use You Only, or put the sign below a Role Visibility / Badge Visibility.");

                // Keys no wired event writes (scripts are invisible here — the messages say so)
                if (writes == null) writes = RecordTableCollectWrites();
                writes.TryGetValue(table.recordStore, out var known);

                foreach (var column in columns)
                {
                    var key = RecordTableKey(column.key);
                    if (key.Length == 0) continue;

                    if ((column.show == RecordTableColumnKind.MarkTime || column.show == RecordTableColumnKind.MarkCount) &&
                        (known == null || !known.DynamicMarks) && (known == null || !known.Marks.Contains(key)))
                        Add("record-table-unknown-key", SdkFindingSeverity.Info, $"mark \"{key}\" not found in the wired events of Record Store '{table.recordStore.name}' (Mark / Mark Once in the open scenes) — fine if a script sets it; otherwise the {ObjectNames.NicifyVariableName(column.show.ToString())} column stays empty. Check the spelling (names are case-sensitive).");
                    else if (column.show == RecordTableColumnKind.Value && (known == null || !known.DynamicValues) && (known == null || !known.Values.Contains(key)))
                        Add("record-table-unknown-key", SdkFindingSeverity.Info, $"value \"{key}\" not found in the wired events of Record Store '{table.recordStore.name}' (Record At Complete, Record Value) — fine if a script writes it (SetValue / AddValue); otherwise the Value column stays empty. Check the spelling (the key is the Synced Value's object name).");
                }

                var sortKey = RecordTableKey(table.sortKey);
                if (sortsByValue && sortKey.Length > 0 && (known == null || !known.DynamicValues) && (known == null || !known.Values.Contains(sortKey)))
                    Add("record-table-unknown-key", SdkFindingSeverity.Info, $"Sort Key \"{sortKey}\" not found in the wired events of Record Store '{table.recordStore.name}' (Record At Complete, Record Value) — fine if a script writes it; otherwise the rows keep their order. Check the spelling.");
            }
        }

        internal class RecordTableWrites
        {
            public readonly HashSet<string> Marks = new HashSet<string>();
            public readonly HashSet<string> Values = new HashSet<string>();
            public bool DynamicMarks;
            public bool DynamicValues;
        }

        private static string RecordTableKey(string raw)
        {
            var key = (raw ?? "").Trim();
            return key.Length > 32 ? key.Substring(0, 32) : key;
        }

        /// <summary>
        /// Per Record Store: mark names of every persistent Mark / Mark Once call (static string argument), whether any
        /// such call takes its name from the event, and the value keys Record At Complete and Record Value write.
        /// </summary>
        internal static Dictionary<RecordStore, RecordTableWrites> RecordTableCollectWrites()
        {
            var result = new Dictionary<RecordStore, RecordTableWrites>();

            RecordTableWrites For(RecordStore store)
            {
                if (!result.TryGetValue(store, out var entry)) result[store] = entry = new RecordTableWrites();
                return entry;
            }

            foreach (var store in FindAll<RecordStore>())
            {
                if (store.recordAtComplete == null) continue;
                foreach (var synced in store.recordAtComplete)
                    if (synced != null) For(store).Values.Add(RecordTableKey(synced.name));
            }

            // Persistent calls carry their argument only in the serialized data (UnityEventBase has no reader for it)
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
                            RecordTableReadCalls(property.FindPropertyRelative("m_Calls"), For);
                            enter = false;
                            continue;
                        }

                        enter = property.propertyType == SerializedPropertyType.Generic;
                    }
                }
            }

            return result;
        }

        private static void RecordTableReadCalls(SerializedProperty calls, Func<RecordStore, RecordTableWrites> writesOf)
        {
            if (calls == null || !calls.isArray) return;

            for (var i = 0; i < calls.arraySize; i++)
            {
                var call = calls.GetArrayElementAtIndex(i);
                if (!(call.FindPropertyRelative("m_Target")?.objectReferenceValue is RecordStore store)) continue;

                var method = call.FindPropertyRelative("m_MethodName")?.stringValue;
                // PersistentListenerMode: 0 EventDefined (the event's own value), 2 Object, 5 String
                var mode = call.FindPropertyRelative("m_Mode")?.intValue ?? -1;
                var arguments = call.FindPropertyRelative("m_Arguments");

                if (method == nameof(RecordStore.Mark) || method == nameof(RecordStore.MarkOnce))
                {
                    if (mode == 5) writesOf(store).Marks.Add(RecordTableKey(arguments?.FindPropertyRelative("m_StringArgument")?.stringValue));
                    else writesOf(store).DynamicMarks = true;
                }
                else if (method == nameof(RecordStore.RecordValue))
                {
                    if (mode == 2 && arguments?.FindPropertyRelative("m_ObjectArgument")?.objectReferenceValue is SyncedValue synced)
                        writesOf(store).Values.Add(RecordTableKey(synced.name));
                    else if (mode == 2 && arguments?.FindPropertyRelative("m_ObjectArgument")?.objectReferenceValue is SyncedSelector selector)
                        writesOf(store).Values.Add(RecordTableKey(selector.name));
                    else if (mode == 2 && arguments?.FindPropertyRelative("m_ObjectArgument")?.objectReferenceValue is GroupValue group)
                        writesOf(store).Values.Add(RecordTableKey(group.name));
                    else if (mode == 0) writesOf(store).DynamicValues = true;
                }
            }
        }
    }
}
