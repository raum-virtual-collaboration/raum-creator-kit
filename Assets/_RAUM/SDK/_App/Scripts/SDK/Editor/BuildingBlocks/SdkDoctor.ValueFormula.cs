using System;
using System.Collections.Generic;
using System.Linq;
using _App.AppAssets.Tools.ToolFactory;
using Raum.Sdk;
using Raum.Sdk.Formulas;
using UnityEditor;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    internal static partial class SdkDoctor
    {
        private sealed class FormulaInfo
        {
            public ValueFormula Formula;
            public FormulaProgram Program;
            public FormulaDiagnostic Error;
            public bool Compiled;
        }

        /// <summary>
        /// Value Formula: syntax, rows without a source, cycles (through other formulas, gates and event wiring),
        /// division by zero, local values mixed into shared ones, Evaluate() from shared state events, pick lists that
        /// are too short, a Target that is ignored and formulas that are never evaluated.
        /// </summary>
        private static void CheckValueFormula(List<SdkFinding> findings)
        {
            var formulas = FindAll<ValueFormula>();
            if (formulas.Count == 0) return;

            void Add(SdkFindingSeverity severity, string code, string message, UnityEngine.Object target) =>
                findings.Add(new SdkFinding { Severity = severity, Area = "Content", Code = code, Message = message, Target = target });

            foreach (var formula in formulas)
            {
                if (formula == null) continue;
                FormulaOwnChecks(FormulaInfoOf(formula), Add);
            }

            FormulaCycles(formulas, Add);
            FormulaEventCycles(formulas, Add);
            FormulaSharedSinks(formulas, Add);
            FormulaEvaluateFromState(formulas, Add);
            FormulaNeverEvaluated(formulas, Add);
        }

        private static FormulaInfo FormulaInfoOf(ValueFormula formula)
        {
            var info = new FormulaInfo { Formula = formula };
            info.Compiled = FormulaCompiler.TryCompile(formula.expression ?? "", FormulaSymbols.Collecting(),
                new FormulaCompileOptions(false), out info.Program, out info.Error);
            return info;
        }

        /// <summary>
        /// The rules that look at one formula alone (its expression, rows, target and mode) — the whole-scene rules (cycles,
        /// shared sinks, Evaluate() wiring) come after. Also what the Value Formula inspector shows (FindingsFor).
        /// </summary>
        private static void FormulaOwnChecks(FormulaInfo info, Action<SdkFindingSeverity, string, string, UnityEngine.Object> add)
        {
            FormulaSyntaxAndRows(info, add);
            FormulaTargetAndMode(info, add);
            FormulaLocalMix(info, add);
            FormulaPickShort(info, add);
            FormulaTimerUnrounded(info, add);
            FormulaRideClipStop(info, add);

            if (!Application.isPlaying && !info.Formula.gameObject.activeInHierarchy)
            {
                add(SdkFindingSeverity.Info, "formula-inactive-at-start",
                    $"Value Formula '{info.Formula.name}' is on an inactive object: it starts computing only when the object is first activated, so its events and the gates reading it have no value until then.", info.Formula);
            }
        }

        private static FormulaVariable FormulaRowOf(ValueFormula formula, string name)
        {
            var rows = formula.variables;
            if (rows == null) return null;
            for (var i = 0; i < rows.Length; i++)
                if (rows[i] != null && string.Equals(rows[i].name, name, StringComparison.Ordinal)) return rows[i];
            return null;
        }

        private static void FormulaSyntaxAndRows(FormulaInfo info, Action<SdkFindingSeverity, string, string, UnityEngine.Object> add)
        {
            var formula = info.Formula;
            if (!info.Compiled)
            {
                add(SdkFindingSeverity.Error, "formula-syntax",
                    $"Value Formula '{formula.name}': {info.Error.Message}", formula);
                return;
            }

            var program = info.Program;
            for (var i = 0; i < program.Variables.Count; i++)
            {
                var use = program.Variables[i];
                var row = FormulaRowOf(formula, use.Name);
                if (row == null || row.member == FormulaSourceMember.Unbound)
                {
                    add(SdkFindingSeverity.Error, "formula-unbound",
                        $"Value Formula '{formula.name}': '{use.Name}' is not bound to a value. Choose a source and a value for it in the Variables list, or set it to Constant.", formula);
                    continue;
                }
                if (row.member == FormulaSourceMember.Constant) continue;

                var type = FormulaSourceMembers.ComponentTypeOf(row.member);
                if (type == null)
                {
                    add(SdkFindingSeverity.Error, "formula-unbound",
                        $"Value Formula '{formula.name}': '{use.Name}' reads \"{FormulaSourceMembers.Label(row.member)}\", which is not available in this SDK version. Choose another value.", formula);
                }
                else if (row.source == null)
                {
                    add(SdkFindingSeverity.Error, "formula-unbound",
                        $"Value Formula '{formula.name}': '{use.Name}' has no source. Drag the {FormulaTypeName(type)} it reads into Source.", formula);
                }
                else if (!type.IsInstanceOfType(row.source))
                {
                    add(SdkFindingSeverity.Error, "formula-unbound",
                        $"Value Formula '{formula.name}': '{use.Name}' reads \"{FormulaSourceMembers.Label(row.member)}\", which needs a {FormulaTypeName(type)}, but its source '{row.source.name}' is a {row.source.GetType().Name}. Choose a matching source or value.", formula);
                }
            }

            if (formula.variables != null)
            {
                foreach (var row in formula.variables)
                {
                    if (row == null || string.IsNullOrEmpty(row.name)) continue;
                    var used = false;
                    for (var i = 0; i < program.Variables.Count && !used; i++)
                        used = string.Equals(program.Variables[i].Name, row.name, StringComparison.Ordinal);
                    if (used) continue;
                    add(SdkFindingSeverity.Info, "formula-unbound",
                        $"Value Formula '{formula.name}' has a row '{row.name}' that the formula does not use. Remove the row, or use the name in the formula.", formula);
                }
            }

            for (var i = 0; i < program.Warnings.Count; i++)
            {
                var warning = program.Warnings[i];
                if (warning.Code == FormulaError.DivisionByZero)
                {
                    add(SdkFindingSeverity.Warning, "formula-div-zero",
                        $"Value Formula '{formula.name}': {warning.Message} It has an error whenever that part is evaluated.", formula);
                }
                else if (warning.Code == FormulaError.DecimalComma)
                {
                    add(SdkFindingSeverity.Info, "formula-decimal-comma",
                        $"Value Formula '{formula.name}': {warning.Message}", formula);
                }
            }
        }

        private static string FormulaTypeName(Type type) =>
            type == typeof(SnapDropZoneSpawner) ? "Snap Drop Zone" :
            System.Text.RegularExpressions.Regex.Replace(type.Name, "(?<=[a-z])(?=[A-Z])", " ");

        private static void FormulaTargetAndMode(FormulaInfo info, Action<SdkFindingSeverity, string, string, UnityEngine.Object> add)
        {
            var formula = info.Formula;
            if (formula.target == null) return;

            if (formula.mode == ValueFormulaMode.Continuous)
            {
                add(SdkFindingSeverity.Warning, "formula-target-ignored",
                    $"Value Formula '{formula.name}' is Continuous but has a Target: the Target is only written in On Call mode. Switch the mode to On Call, or clear the Target and wire the events.", formula);
            }
            else if (!(formula.target is SyncedValue) && !(formula.target is SyncedSelector) && !(formula.target is GroupValue))
            {
                add(SdkFindingSeverity.Warning, "formula-target-ignored",
                    $"Value Formula '{formula.name}' has a Target '{formula.target.name}' that is a {formula.target.GetType().Name}: only a Synced Value, Synced Selector or Group Value can be a Target. Clear it, or wire On Value Changed instead.", formula);
            }
        }

        /// <summary>The rows the compiled formula actually reads (leftover rows are ignored); all rows while it does not compile.</summary>
        private static List<FormulaVariable> FormulaUsedRows(ValueFormula formula)
        {
            var rows = new List<FormulaVariable>();
            if (formula.variables == null) return rows;
            if (!FormulaCompiler.TryCompile(formula.expression ?? "", FormulaSymbols.Collecting(), new FormulaCompileOptions(false), out var program, out _))
            {
                rows.AddRange(formula.variables.Where(r => r != null));
                return rows;
            }
            for (var i = 0; i < program.Variables.Count; i++)
            {
                var row = FormulaRowOf(formula, program.Variables[i].Name);
                if (row != null) rows.Add(row);
            }
            return rows;
        }

        private static bool FormulaIsLocalUsed(ValueFormula formula) =>
            FormulaUsedRows(formula).Any(r => FormulaSourceMembers.IsLocal(r));

        private static void FormulaLocalMix(FormulaInfo info, Action<SdkFindingSeverity, string, string, UnityEngine.Object> add)
        {
            var formula = info.Formula;
            if (formula.variables == null) return;

            string localName = null, sharedName = null;
            foreach (var row in FormulaUsedRows(formula))
            {
                if (row == null || row.member == FormulaSourceMember.Unbound || row.member == FormulaSourceMember.Constant) continue;
                if (FormulaSourceMembers.IsLocal(row)) localName = localName ?? row.name;
                else sharedName = sharedName ?? row.name;
            }
            if (localName == null || sharedName == null) return;

            add(SdkFindingSeverity.Warning, "formula-local-in-shared",
                $"Value Formula '{formula.name}' mixes a value that differs per person ('{localName}': this person's value or a source with Networked off) with a shared one ('{sharedName}'): the result differs between devices. Use only shared values, or keep the result local (do not write it into a networked component).", formula);
        }

        private static void FormulaPickShort(FormulaInfo info, Action<SdkFindingSeverity, string, string, UnityEngine.Object> add)
        {
            if (!info.Compiled) return;
            var formula = info.Formula;
            var program = info.Program;
            for (var p = 0; p < program.Picks.Count; p++)
            {
                var pick = program.Picks[p];
                if (pick.IndexSlot < 0) continue;

                FormulaVariable row = null;
                for (var v = 0; v < program.Variables.Count; v++)
                {
                    if (program.Variables[v].Slot != pick.IndexSlot) continue;
                    row = FormulaRowOf(formula, program.Variables[v].Name);
                    break;
                }
                if (row == null || row.source == null) continue;

                string reason = null;
                if (row.member == FormulaSourceMember.SelectorIndex && row.source is SyncedSelector selector &&
                    selector.options != null && selector.options.Length > pick.ValueCount)
                    reason = $"Synced Selector '{selector.name}' has {selector.options.Length} options (0-{selector.options.Length - 1})";
                else if (row.member == FormulaSourceMember.HitLastPart && pick.ValueCount < 5)
                    reason = "the last hit part can be 0 to 4 (None, Head 1, Torso 2, Hands 4)";
                else if (row.member == FormulaSourceMember.SequenceStep && row.source is StepSequence sequence &&
                         pick.ValueCount < sequence.StepCount + 1)
                    reason = $"Step Sequence '{sequence.name}' has {sequence.StepCount} steps (current step 0-{sequence.StepCount})";
                if (reason == null) continue;

                add(SdkFindingSeverity.Warning, "formula-pick-short",
                    $"Value Formula '{formula.name}': pick({row.name}, …) has {pick.ValueCount} value{(pick.ValueCount == 1 ? "" : "s")} but {reason}: the other values give the error \"pick index out of range\". Add the missing values.", formula);
            }
        }

        /// <summary>A stop number read from a Ride Area that plays a clip is always -1.</summary>
        private static void FormulaRideClipStop(FormulaInfo info, Action<SdkFindingSeverity, string, string, UnityEngine.Object> add)
        {
            var formula = info.Formula;
            if (formula.variables == null) return;

            foreach (var row in formula.variables)
            {
                if (row == null || (row.member != FormulaSourceMember.RideCurrentStop && row.member != FormulaSourceMember.RideTargetStop)) continue;
                if (!(row.source is RideArea ride) || ride.motion != RideMotion.Clip) continue;

                add(SdkFindingSeverity.Warning, "formula-ride-clip-stop",
                    $"Value Formula '{formula.name}': '{row.name}' reads a stop number of Ride Area '{ride.name}', which plays a clip and has no stops: the value is always -1. Read 'Moving' for a clip.", formula);
            }
        }

        private static void FormulaTimerUnrounded(FormulaInfo info, Action<SdkFindingSeverity, string, string, UnityEngine.Object> add)
        {
            var formula = info.Formula;
            if (formula.roundDigits == 0 || formula.variables == null) return;
            if (formula.OnTextChanged == null || formula.OnTextChanged.GetPersistentEventCount() == 0) return;

            foreach (var row in formula.variables)
            {
                if (row == null) continue;
                if (row.member != FormulaSourceMember.TimerElapsed && row.member != FormulaSourceMember.TimerRemaining &&
                    row.member != FormulaSourceMember.SlidePosition && row.member != FormulaSourceMember.SlideNormalized &&
                    row.member != FormulaSourceMember.HoldProgress && row.member != FormulaSourceMember.DelayRemaining) continue;

                add(SdkFindingSeverity.Info, "formula-timer-unrounded",
                    $"Value Formula '{formula.name}' shows a text from a changing value ('{row.name}': timer, delay, slide or hold progress) with Round Digits {(formula.roundDigits < 0 ? "Off" : formula.roundDigits.ToString())}: the text changes on every small step, many times per second. Set Round Digits to 0 to update it once per whole number.", formula);
                return;
            }
        }

        // ---------- cycles through formulas and gates ----------

        private static bool FormulaGateSourceIsFormula(EventGateSource source) =>
            source != null && source.IsSet && (source.state == EventGateSourceState.FormulaAtLeast || source.state == EventGateSourceState.FormulaAtMost) &&
            source.component is ValueFormula;

        private static string FormulaNodeName(Component node) => node is EventGate ? "gate " + node.name : node.name;

        /// <summary>The nodes a formula or gate reads, as the runtime ranks them: formulas through rows 32 / 33, gates through their formula sources.</summary>
        private static void FormulaEdges(Component node, List<Component> edges)
        {
            edges.Clear();
            if (node is ValueFormula formula)
            {
                if (formula.variables == null) return;
                foreach (var row in formula.variables)
                {
                    if (row == null || row.source == null) continue;
                    if (row.member == FormulaSourceMember.FormulaValue && row.source is ValueFormula other) edges.Add(other);
                    else if (row.member == FormulaSourceMember.GateSatisfied && row.source is EventGate gate) edges.Add(gate);
                }
            }
            else if (node is EventGate eventGate && eventGate.sources != null)
            {
                foreach (var source in eventGate.sources)
                    if (FormulaGateSourceIsFormula(source)) edges.Add(source.component);
            }
        }

        private static void FormulaCycles(List<ValueFormula> formulas, Action<SdkFindingSeverity, string, string, UnityEngine.Object> add)
        {
            var state = new Dictionary<Component, int>(); // 1 = on the stack, 2 = done
            var stack = new List<Component>();
            var reported = new HashSet<string>();

            void Visit(Component node)
            {
                state[node] = 1;
                stack.Add(node);
                var edges = new List<Component>();
                FormulaEdges(node, edges);
                foreach (var next in edges)
                {
                    if (next == null) continue;
                    state.TryGetValue(next, out var nextState);
                    if (nextState == 0) Visit(next);
                    else if (nextState == 1)
                    {
                        var start = stack.IndexOf(next);
                        var cycle = stack.GetRange(start, stack.Count - start);
                        var key = string.Join("|", cycle.Select(c => c.GetInstanceID()).OrderBy(id => id));
                        if (!reported.Add(key)) continue;

                        var path = string.Join(" → ", cycle.Select(FormulaNodeName)) + " → " + FormulaNodeName(next);
                        var first = cycle.OfType<ValueFormula>().FirstOrDefault();
                        add(SdkFindingSeverity.Error, "formula-cycle",
                            $"Value Formula cycle{(first != null ? " at '" + first.name + "'" : "")}: {path}. Every formula in it has the error \"cycle\" and no value. Break the loop: a formula must not read itself, directly or through another formula or an Event Gate.", first);
                    }
                }
                stack.RemoveAt(stack.Count - 1);
                state[node] = 2;
            }

            foreach (var formula in formulas)
            {
                if (formula == null) continue;
                state.TryGetValue(formula, out var s);
                if (s == 0) Visit(formula);
            }
        }

        // ---------- cycles through event wiring ----------

        private static readonly Dictionary<Type, HashSet<string>> FormulaLoopSetters = new Dictionary<Type, HashSet<string>>
        {
            { typeof(SyncedValue), new HashSet<string> { nameof(SyncedValue.SetValue), nameof(SyncedValue.SetNormalized), nameof(SyncedValue.Add), nameof(SyncedValue.Increment), nameof(SyncedValue.Decrement), nameof(SyncedValue.ResetValue) } },
            { typeof(SyncedSelector), new HashSet<string> { nameof(SyncedSelector.Select), nameof(SyncedSelector.SelectNext), nameof(SyncedSelector.SelectPrevious), nameof(SyncedSelector.SelectRandom), nameof(SyncedSelector.Deselect) } },
            { typeof(GroupValue), new HashSet<string> { nameof(GroupValue.SetMine), nameof(GroupValue.AddMine), nameof(GroupValue.IncrementMine), nameof(GroupValue.DecrementMine), nameof(GroupValue.ResetMine) } },
            { typeof(EventGate), new HashSet<string> { nameof(EventGate.SetInputOn), nameof(EventGate.SetInputOff), nameof(EventGate.SetInput) } },
            { typeof(InteractiveButton), new HashSet<string> { nameof(InteractiveButton.SetOn), nameof(InteractiveButton.ToggleState), nameof(InteractiveButton.Press) } }
        };

        private static List<(string eventName, UnityEngine.Events.UnityEventBase evt)> FormulaEventsOf(ValueFormula formula) =>
            new List<(string eventName, UnityEngine.Events.UnityEventBase evt)>
            {
                ("On Value Changed", formula.OnValueChanged),
                ("On Integer Changed", formula.OnIntegerChanged),
                ("On Text Changed", formula.OnTextChanged),
                ("On Error", formula.OnError),
                ("On Error Cleared", formula.OnErrorCleared)
            };

        private static bool FormulaIsSetter(Component target, string method) =>
            target != null && FormulaLoopSetters.TryGetValue(target.GetType(), out var methods) && methods.Contains(method);

        /// <summary>Every component the formula's value depends on: the rows' sources and, through formulas and gates, theirs.</summary>
        private static HashSet<Component> FormulaUpstream(ValueFormula root)
        {
            var upstream = new HashSet<Component>();
            var visited = new HashSet<Component>();

            void Walk(Component node)
            {
                if (node == null || !visited.Add(node)) return;
                if (node is ValueFormula formula)
                {
                    if (formula.variables == null) return;
                    foreach (var row in formula.variables)
                    {
                        if (row == null || row.source == null) continue;
                        if (row.member == FormulaSourceMember.Unbound || row.member == FormulaSourceMember.Constant) continue;
                        upstream.Add(row.source);
                        Walk(row.source);
                    }
                }
                else if (node is EventGate gate && gate.sources != null)
                {
                    foreach (var source in gate.sources)
                    {
                        if (source == null || !source.IsSet || source.component == null) continue;
                        upstream.Add(source.component);
                        Walk(source.component);
                    }
                }
            }

            Walk(root);
            return upstream;
        }

        private static void FormulaEventCycles(List<ValueFormula> formulas, Action<SdkFindingSeverity, string, string, UnityEngine.Object> add)
        {
            foreach (var formula in formulas)
            {
                if (formula == null || formula.mode != ValueFormulaMode.Continuous) continue;
                var upstream = FormulaUpstream(formula);
                if (upstream.Count == 0) continue;

                var reported = new HashSet<Component>();
                var visited = new HashSet<Component>();
                var queue = new Queue<(string origin, UnityEngine.Events.UnityEventBase evt)>();
                foreach (var (eventName, evt) in FormulaEventsOf(formula)) queue.Enqueue(($"{formula.name} → {eventName}", evt));

                while (queue.Count > 0)
                {
                    var (origin, evt) = queue.Dequeue();
                    if (evt == null) continue;
                    for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                    {
                        var target = evt.GetPersistentTarget(i) as Component;
                        if (target == null) continue;
                        var method = evt.GetPersistentMethodName(i);

                        if (FormulaIsSetter(target, method) && upstream.Contains(target) && reported.Add(target))
                        {
                            add(SdkFindingSeverity.Error, "formula-cycle",
                                $"Value Formula '{formula.name}' (Continuous) is a loop: {origin} calls {method}() on {target.GetType().Name} '{target.name}', which is a source of the same formula. Every change recomputes and writes again. Use On Call mode with Evaluate(), or write a different component.", formula);
                        }

                        // Follow what the call feeds: a gate's own events, a formula's events after Evaluate()
                        if (!visited.Add(target)) continue;
                        if (target is EventGate gate && FormulaIsSetter(gate, method))
                        {
                            queue.Enqueue(($"{origin} → gate {gate.name} → On Satisfied", gate.OnSatisfied));
                            queue.Enqueue(($"{origin} → gate {gate.name} → On Unsatisfied", gate.OnUnsatisfied));
                        }
                        else if (target is ValueFormula other && method == nameof(ValueFormula.Evaluate))
                        {
                            foreach (var (otherEvent, otherEvt) in FormulaEventsOf(other))
                                queue.Enqueue(($"{origin} → {other.name} → {otherEvent}", otherEvt));
                        }
                    }
                }
            }
        }

        // ---------- shared sinks, shared events ----------

        private static bool FormulaIsNetworkedSink(Component target, string method)
        {
            if (!FormulaIsSetter(target, method)) return false;
            if (target is SyncedValue value) return value.networked;
            if (target is SyncedSelector selector) return selector.networked;
            if (target is InteractiveButton button) return button.networked;
            return false;
        }

        private static void FormulaSharedSinks(List<ValueFormula> formulas, Action<SdkFindingSeverity, string, string, UnityEngine.Object> add)
        {
            foreach (var formula in formulas)
            {
                if (formula == null || formula.mode != ValueFormulaMode.Continuous || !FormulaIsLocalUsed(formula)) continue;

                foreach (var (eventName, evt) in FormulaEventsOf(formula))
                {
                    for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                    {
                        var target = evt.GetPersistentTarget(i) as Component;
                        var method = evt.GetPersistentMethodName(i);
                        if (!FormulaIsNetworkedSink(target, method)) continue;
                        add(SdkFindingSeverity.Warning, "formula-local-in-shared",
                            $"Value Formula '{formula.name}' has a value that differs per person, and {eventName} calls {method}() on the shared {target.GetType().Name} '{target.name}': every device writes its own result and they overwrite each other. Write a component with Networked off, or use only shared values in the formula.", formula);
                    }
                }
            }

            foreach (var gate in FindAll<EventGate>())
            {
                if (gate == null || !gate.fireOnce || gate.sources == null) continue;
                foreach (var source in gate.sources)
                {
                    if (!FormulaGateSourceIsFormula(source)) continue;
                    var formula = (ValueFormula)source.component;
                    if (!FormulaIsLocalUsed(formula)) continue;
                    add(SdkFindingSeverity.Warning, "formula-local-in-shared",
                        $"Event Gate '{gate.name}' (Fire Once) follows Value Formula '{formula.name}', whose value differs per person: the gate fires on every device at a different moment, or only for some people. Use only shared values in the formula, or turn Fire Once off.", gate);
                }
            }
        }

        /// <summary>
        /// The events that run on every device: the shared state events from the facts (SharedStateEvents). A formula's
        /// events count only in Continuous mode; in On Call mode they follow an Evaluate() and are no state event.
        /// </summary>
        private static List<(Component source, string eventName, UnityEngine.Events.UnityEventBase evt)> FormulaSharedEventSources() =>
            SharedStateEvents(c => !(c is ValueFormula formula) || formula.mode == ValueFormulaMode.Continuous);

        private static void FormulaEvaluateFromState(List<ValueFormula> formulas, Action<SdkFindingSeverity, string, string, UnityEngine.Object> add)
        {
            if (!formulas.Any(f => f != null && f.target != null)) return;

            var reported = new HashSet<(ValueFormula, Component, string)>();
            foreach (var (source, eventName, evt) in FormulaSharedEventSources())
            {
                if (evt == null) continue;
                for (var i = 0; i < evt.GetPersistentEventCount(); i++)
                {
                    if (!(evt.GetPersistentTarget(i) is ValueFormula formula) || formula.target == null) continue;
                    if (evt.GetPersistentMethodName(i) != nameof(ValueFormula.Evaluate)) continue;
                    if (!reported.Add((formula, source, eventName))) continue;

                    // A Synced Timer's start or end is the same moment on every device: evaluating there is the intended
                    // way to take a result at that moment. Fine into a Group Value (each device writes its own entry), and
                    // into a shared Target as long as the formula reads only shared values (every device writes one number).
                    if (source is SyncedTimer && (eventName == "On Started" || eventName == "On Completed") &&
                        (formula.target is GroupValue || !FormulaIsLocalUsed(formula)))
                    {
                        var perPerson = formula.target is GroupValue;
                        add(SdkFindingSeverity.Info, "formula-from-timer-moment",
                            perPerson
                                ? $"Value Formula '{formula.name}' gets Evaluate() from Synced Timer '{source.name}' → {eventName}, a moment every device sees: each device evaluates the formula and writes its own entry in Group Value '{formula.target.name}', and again for everyone joining later. Right for a result per person; for one shared result use a Synced Value as Target."
                                : $"Value Formula '{formula.name}' gets Evaluate() from Synced Timer '{source.name}' → {eventName}, a moment every device sees: every device writes the same number into '{formula.target.name}' (one write per device, and again for everyone joining later). Fine for a result taken at that moment; for a result per person use a Group Value as Target.",
                            source);
                        continue;
                    }

                    add(SdkFindingSeverity.Warning, "formula-evaluate-from-state",
                        $"Value Formula '{formula.name}' (with a Target) gets Evaluate() from {source.name} → {eventName}, which runs on every device and again for everyone joining later: each device writes the Target. Call Evaluate() from On Clicked or another event that runs on one device, or use Continuous mode and wire the result.", source);
                }
            }
        }

        // ---------- never evaluated ----------

        private static void FormulaNeverEvaluated(List<ValueFormula> formulas, Action<SdkFindingSeverity, string, string, UnityEngine.Object> add)
        {
            var onCall = formulas.Where(f => f != null && f.mode == ValueFormulaMode.OnCall).ToList();
            if (onCall.Count == 0) return;

            var called = new HashSet<ValueFormula>();
            foreach (var behaviour in FindAll<MonoBehaviour>())
            {
                if (behaviour == null) continue;
                var serialized = new SerializedObject(behaviour);
                var property = serialized.GetIterator();
                var enter = true;
                while (property.Next(enter))
                {
                    enter = property.propertyType == SerializedPropertyType.Generic;
                    if (property.name != "m_Calls" || !property.isArray || !property.propertyPath.EndsWith("m_PersistentCalls.m_Calls")) continue;
                    for (var c = 0; c < property.arraySize; c++)
                    {
                        var call = property.GetArrayElementAtIndex(c);
                        if (call.FindPropertyRelative("m_Target")?.objectReferenceValue is ValueFormula formula &&
                            call.FindPropertyRelative("m_MethodName")?.stringValue == nameof(ValueFormula.Evaluate))
                            called.Add(formula);
                    }
                }
            }

            foreach (var formula in onCall)
            {
                if (called.Contains(formula)) continue;
                add(SdkFindingSeverity.Info, "formula-never-evaluated",
                    $"Value Formula '{formula.name}' is On Call but nothing calls its Evaluate() in the open scenes: it never computes. Wire a button (On Clicked → Evaluate), or call it from your own script.", formula);
            }
        }
    }
}
