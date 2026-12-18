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
        private enum RecordSourceKind { ToggleState, ZoneCount, SnapGroup, Timer, Gate, Sensor, HitShared }

        /// <summary>
        /// The events that run on EVERY device (state-derived, or fed by sensors that objects press on every device) and
        /// so are wrong places for calls that must happen once or for one person. One list for the Record Store rules.
        /// </summary>
        private static List<(Component source, string eventName, UnityEngine.Events.UnityEventBase evt, RecordSourceKind kind)> RecordSharedSources()
        {
            var sources = new List<(Component source, string eventName, UnityEngine.Events.UnityEventBase evt, RecordSourceKind kind)>();
            foreach (var button in FindAll<InteractiveButton>())
            {
                var isSensor = (button.triggerObjectNames != null && button.triggerObjectNames.Any(n => !string.IsNullOrWhiteSpace(n))) ||
                               (button.triggerTags != null && button.triggerTags.Any(t => !string.IsNullOrWhiteSpace(t)));
                if (button.networked)
                    foreach (var (eventName, evt) in _toggleStateEvents(button)) sources.Add((button, eventName + " (Networked on)", evt, RecordSourceKind.ToggleState));
                else if (isSensor)
                    foreach (var (eventName, evt) in _toggleStateEvents(button)) sources.Add((button, eventName + " (sensor: objects press it on every device)", evt, RecordSourceKind.Sensor));

                if (!isSensor) continue;
                sources.Add((button, "On Press Started (sensor: objects press it on every device)", button.OnPressStarted, RecordSourceKind.Sensor));
                sources.Add((button, "On Clicked (sensor: objects press it on every device)", button.OnClicked, RecordSourceKind.Sensor));
                sources.Add((button, "On Press Cancelled (sensor: objects press it on every device)", button.OnPressCancelled, RecordSourceKind.Sensor));
            }
            foreach (var zone in FindAll<PresenceZone>())
            {
                sources.Add((zone, "On First Entered", zone.OnFirstEntered, RecordSourceKind.ZoneCount));
                sources.Add((zone, "On Count Changed", zone.OnCountChanged, RecordSourceKind.ZoneCount));
                sources.Add((zone, "On Count Reached", zone.OnCountReached, RecordSourceKind.ZoneCount));
                sources.Add((zone, "On Count Dropped", zone.OnCountDropped, RecordSourceKind.ZoneCount));
                sources.Add((zone, "On All Left", zone.OnAllLeft, RecordSourceKind.ZoneCount));
            }
            foreach (var group in FindAll<SnapZoneGroup>())
            {
                sources.Add((group, "On All Occupied", group.OnAllOccupied, RecordSourceKind.SnapGroup));
                sources.Add((group, "On Not All Occupied", group.OnNotAllOccupied, RecordSourceKind.SnapGroup));
                sources.Add((group, "On Count Changed", group.OnCountChanged, RecordSourceKind.SnapGroup));
            }
            foreach (var timer in FindAll<SyncedTimer>())
            {
                // A personal timer (Networked off, no Auto Start) runs only on the device that started it: its events are local
                if (!timer.networked && !timer.autoStart) continue;
                sources.Add((timer, "On Started", timer.OnStarted, RecordSourceKind.Timer));
                sources.Add((timer, "On Completed", timer.OnCompleted, RecordSourceKind.Timer));
            }
            foreach (var gate in FindAll<EventGate>())
            {
                sources.Add((gate, "On Satisfied", gate.OnSatisfied, RecordSourceKind.Gate));
                sources.Add((gate, "On Unsatisfied", gate.OnUnsatisfied, RecordSourceKind.Gate));
            }
            foreach (var target in FindAll<HitTarget>())
            {
                sources.Add((target, "On Hit Effect", target.OnHitEffect, RecordSourceKind.HitShared));
                sources.Add((target, "On Hit Count Changed", target.OnHitCountChanged, RecordSourceKind.HitShared));
            }
            return sources;
        }

        /// <summary>
        /// Record Store, One Per Person (and the budget of every store): Begin and per-attempt calls from events that
        /// run on every device, shared inputs, a networked button that mixes the store with per-device targets, and
        /// the 32 KB estimate.
        /// </summary>
        private static void CheckRecordStorePerPerson(List<SdkFinding> findings)
        {
            var stores = FindAll<RecordStore>();
            if (stores.Count == 0) return;

            var perPerson = stores.Where(s => s.concurrentAttempts == RecordStoreConcurrency.OnePerPerson).ToList();
            if (perPerson.Count > 0)
            {
                RecordPerPersonSharedCalls(findings);
                RecordPerPersonSharedInput(findings, perPerson);
                RecordPerPersonNetworkedButton(findings);
            }

            var writes = RecordTableCollectWrites();
            foreach (var store in stores)
            {
                RecordBudgetEstimate(store, out var perAttempt, out var fits, out var marks, out var values, writes);
                var estimate = RecordBudgetBytes(store, perAttempt);
                var share = estimate / (float)RecordBudgetLimitBytes;
                if (share < 0.8f) continue;

                findings.Add(new SdkFinding
                {
                    Severity = share > 1f ? SdkFindingSeverity.Warning : SdkFindingSeverity.Info,
                    Area = "Content",
                    Code = "record-budget",
                    Message = $"Record Store '{store.name}': about {fits} attempts fit in 32 KB ({perAttempt} B each: {marks} mark names, {values} value keys); Max Records is {store.maxRecords}. Lower Max Records or record less (repeated marks such as laps add 32 B each).",
                    Target = store
                });
            }
        }

        private static void RecordPerPersonSharedCalls(List<SdkFinding> findings)
        {
            foreach (var (source, eventName, evt, kind) in RecordSharedSources())
            {
                if (evt == null) continue;

                for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                {
                    if (!(evt.GetPersistentTarget(i) is RecordStore store) || store.concurrentAttempts != RecordStoreConcurrency.OnePerPerson) continue;
                    var method = evt.GetPersistentMethodName(i);
                    var origin = $"{source.name} → {eventName}";

                    void Add(SdkFindingSeverity severity, string code, string message) =>
                        findings.Add(new SdkFinding { Severity = severity, Area = "Content", Code = code, Message = message, Target = store });

                    if (method == nameof(RecordStore.Begin))
                    {
                        Add(SdkFindingSeverity.Warning, "record-per-person-begin-state",
                            $"Record Store '{store.name}' (One Per Person) gets Begin() from {origin}, which runs on every device: everyone present — and every late joiner — starts their own attempt. Start from a local event: a button's On Clicked, On Local Entered, On Local Gained.");
                        continue;
                    }

                    var perAttempt = method == nameof(RecordStore.Mark) || method == nameof(RecordStore.MarkOnce) || method == nameof(RecordStore.RecordValue) ||
                                     method == nameof(RecordStore.Complete) || method == nameof(RecordStore.Abort);
                    var everyone = method == nameof(RecordStore.Abort) || method == nameof(RecordStore.AbortAll) || method == nameof(RecordStore.Mark) ||
                                   method == nameof(RecordStore.MarkOnce) || method == nameof(RecordStore.RecordValue);

                    if (kind == RecordSourceKind.Timer)
                    {
                        if (method == nameof(RecordStore.Complete))
                            Add(SdkFindingSeverity.Warning, "record-per-person-mark-state",
                                $"Record Store '{store.name}' (One Per Person) gets Complete() from the timer's {eventName} ({source.name}): On Change Denied fires on every device without an attempt. Use Complete All() for 'time's up' (everyone's attempt completed with its values), Abort All() when the round needs no score, or Complete() from each person's Done button.");
                        else if (everyone)
                            Add(SdkFindingSeverity.Info, "record-per-person-mark-state",
                                $"Record Store '{store.name}' (One Per Person) gets {method}() from the timer's {eventName} ({source.name}) and acts on everyone's running attempt (ends or marks everyone's attempt). Fine for 'time's up'.");
                    }
                    else if (perAttempt)
                    {
                        Add(SdkFindingSeverity.Warning, "record-per-person-mark-state",
                            $"Record Store '{store.name}' (One Per Person) gets {method}() from {origin}, which runs on every device: it acts on every running attempt, also of people who did nothing here. Drive it from the person's own button or a local event.");
                    }
                }
            }
        }

        private static void RecordPerPersonSharedInput(List<SdkFinding> findings, List<RecordStore> perPerson)
        {
            var objects = RecordValueObjects();
            foreach (var store in perPerson)
            {
                var names = new List<string>();
                // SDK-130 / SDK-152: Complete reads the value on the completing device, so a value with Networked off is
                // per person there too — only networked ones are shared numbers
                if (store.recordAtComplete != null)
                    foreach (var synced in store.recordAtComplete)
                        if (synced != null && synced.networked) names.Add(synced.name);

                if (objects.TryGetValue(store, out var recorded))
                {
                    foreach (var obj in recorded)
                    {
                        if (obj is SyncedValue value && value.networked) names.Add(value.name);
                        else if (obj is SyncedSelector selector && selector.networked) names.Add(selector.name);
                    }
                }

                names = names.Distinct().ToList();
                if (names.Count == 0) continue;

                findings.Add(new SdkFinding
                {
                    Severity = SdkFindingSeverity.Info,
                    Area = "Content",
                    Code = "record-per-person-shared-input",
                    Message = $"Record Store '{store.name}' records {string.Join(", ", names.Select(n => "'" + n + "'"))}: shared numbers — every person's record gets the same value. For per-person inputs use a Synced Selector with Networked off and Record Value (that selector) or a Synced Value with Networked off.",
                    Target = store
                });
            }
        }

        private static void RecordPerPersonNetworkedButton(List<SdkFinding> findings)
        {
            var selectorMethods = new HashSet<string>
            {
                nameof(SyncedSelector.Select), nameof(SyncedSelector.SelectNext), nameof(SyncedSelector.SelectPrevious),
                nameof(SyncedSelector.SelectRandom), nameof(SyncedSelector.Deselect)
            };

            var valueMethods = new HashSet<string>
            {
                nameof(SyncedValue.SetValue), nameof(SyncedValue.SetNormalized), nameof(SyncedValue.ResetValue),
                nameof(SyncedValue.Add), nameof(SyncedValue.Increment), nameof(SyncedValue.Decrement)
            };

            foreach (var button in FindAll<InteractiveButton>().Where(b => b.networked))
            {
                foreach (var (eventName, evt) in new[] { ("On Clicked", button.OnClicked), ("On Press Started", button.OnPressStarted) })
                {
                    if (evt == null) continue;

                    var callsStore = false;
                    var perDevice = new List<(string target, string method, UnityEngine.Object obj)>();
                    for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                    {
                        var target = evt.GetPersistentTarget(i);
                        var method = evt.GetPersistentMethodName(i);
                        if (target is RecordStore store && store.concurrentAttempts == RecordStoreConcurrency.OnePerPerson) callsStore = true;
                        else if (target is SyncedSelector selector && !selector.networked && selectorMethods.Contains(method)) perDevice.Add((selector.name, method, selector));
                        else if (target is SyncedValue value && !value.networked && valueMethods.Contains(method)) perDevice.Add((value.name, method, value));
                        else if (target is GameObject go && method == "SetActive") perDevice.Add((go.name, method, go));
                    }
                    if (!callsStore) continue;

                    foreach (var (target, method, obj) in perDevice)
                    {
                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Content",
                            Code = "record-per-person-networked-button",
                            Message = $"Button '{button.name}' (Networked) → {eventName}: the store acts once, for the presser, but {target}.{method} runs on every device. Turn Networked off on the learners' buttons.",
                            Target = obj
                        });
                    }
                }
            }
        }

        /// <summary>Objects (Synced Value / Synced Selector) that persistent Record Value calls hand to each Record Store.</summary>
        private static Dictionary<RecordStore, List<UnityEngine.Object>> RecordValueObjects()
        {
            var result = new Dictionary<RecordStore, List<UnityEngine.Object>>();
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
                                if (!(call.FindPropertyRelative("m_Target")?.objectReferenceValue is RecordStore store)) continue;
                                if (call.FindPropertyRelative("m_MethodName")?.stringValue != nameof(RecordStore.RecordValue)) continue;
                                if ((call.FindPropertyRelative("m_Mode")?.intValue ?? -1) != 2) continue;

                                var obj = call.FindPropertyRelative("m_Arguments")?.FindPropertyRelative("m_ObjectArgument")?.objectReferenceValue;
                                if (obj == null) continue;
                                if (!result.TryGetValue(store, out var list)) result[store] = list = new List<UnityEngine.Object>();
                                list.Add(obj);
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

        private const int RecordBudgetLimitBytes = 32 * 1024;

        private static int RecordBudgetBytes(RecordStore store, int perAttempt) =>
            612 + RecordBudgetOps(store) + store.maxRecords * perAttempt;

        private static int RecordBudgetOps(RecordStore store) =>
            15 * (store.concurrentAttempts == RecordStoreConcurrency.OnePerPerson ? 32 : 16);

        /// <summary>
        /// Estimate of one attempt in the shared document: 250 + 10 (round) + 32 per distinct mark name + 26 per distinct value key + 26 + key length per computed key
        /// (+5 of each when a call takes its name from the event); fits = attempts that fit in 32 KB. Used by the
        /// record-budget rule and the Record Store inspector.
        /// </summary>
        internal static void RecordBudgetEstimate(RecordStore store, out int perAttempt, out int fits, out int marks, out int values) =>
            RecordBudgetEstimate(store, out perAttempt, out fits, out marks, out values, null);

        private static void RecordBudgetEstimate(RecordStore store, out int perAttempt, out int fits, out int marks, out int values,
            Dictionary<RecordStore, RecordTableWrites> writes)
        {
            if (writes == null) writes = RecordTableCollectWrites();
            writes.TryGetValue(store, out var known);

            marks = (known?.Marks.Count ?? 0) + (known != null && known.DynamicMarks ? 5 : 0);
            values = (known?.Values.Count ?? 0) + (known != null && known.DynamicValues ? 5 : 0);
            perAttempt = 250 + 32 * marks + 26 * values + 10; // + the round each attempt carries
            foreach (var computedKey in RecordComputedKeys(store)) perAttempt += 26 + computedKey.Length; // Computed At Complete results are values too
            fits = Mathf.Max(0, (RecordBudgetLimitBytes - 612 - RecordBudgetOps(store)) / perAttempt);
        }
    }
}
