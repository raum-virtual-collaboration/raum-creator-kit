using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Raum.Sdk;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// Doctor tables that used to be written by hand, derived from the facts on the members (SDK-158): the step-call
    /// tables, the events that run on every device, the "Deactivate Children" filters, and the rule that a set call for
    /// everyone must not hang on an event that differs per person. Every table tolerates an empty attribute set: no
    /// finding and no exception.
    /// </summary>
    internal static partial class SdkDoctor
    {
        // ------------------------------------------------------------------------------------------------------
        // Step calls
        // ------------------------------------------------------------------------------------------------------

        /// <summary>
        /// (target type, method) → (customer name of the target, call with a fixed result), from the [StepCall] members
        /// that act for everyone or this person (a step on this device alone is not shared, so it cannot add up). The
        /// filter keeps the tables apart that have their own rule: Synced Value (the button rule) and Group Value (the
        /// aggregate / Hit Target rules).
        /// </summary>
        internal static Dictionary<(Type, string), (string target, string alternative)> BuildStepCallTable(Func<Type, bool> includeType)
        {
            var table = new Dictionary<(Type, string), (string target, string alternative)>();
            foreach (var (type, method, step, acts) in SdkFacts.StepCalls())
            {
                if (acts != null && acts.Reach == SdkReach.ThisDevice) continue;
                if (!includeType(type)) continue;
                table[(type, method.Name)] = (CustomerName(type), step.Alternative);
            }

            return table;
        }

        /// <summary>"Synced Selector", "Teleport Destination" (a trailing "Spawner" is the customer's placeholder, not part of the name).</summary>
        internal static string CustomerName(Type type)
        {
            var name = ObjectNames.NicifyVariableName(type.Name);
            const string spawner = " Spawner";
            return name.EndsWith(spawner, StringComparison.Ordinal) ? name.Substring(0, name.Length - spawner.Length) : name;
        }

        /// <summary>The one message of every "step call from a state event" rule. The origin is "source → event".</summary>
        internal static string StepFromStateMessage(string targetName, string objectName, string method, string origin, string alternative)
        {
            return $"{targetName} '{objectName}' gets {method}() from {origin}. {SdkFacts.NeverFromStateEvent} Use a call with a fixed result ({alternative}).";
        }

        // ------------------------------------------------------------------------------------------------------
        // Events that run on every device
        // ------------------------------------------------------------------------------------------------------

        /// <summary>One UnityEvent of a component with its facts and its customer-facing name ("On Value Changed",
        /// "Team 1 On Value Changed", "On Row Text Changed [0]").</summary>
        private readonly struct EventSlot
        {
            public readonly string Name;
            public readonly UnityEventBase Event;
            public readonly RunsOnAttribute Facts;

            public EventSlot(string name, UnityEventBase evt, RunsOnAttribute facts)
            {
                Name = name;
                Event = evt;
                Facts = facts;
            }
        }

        private static Dictionary<Type, FieldInfo[]> _publicFields;

        private static FieldInfo[] PublicFields(Type type)
        {
            if (_publicFields == null) _publicFields = new Dictionary<Type, FieldInfo[]>();
            if (!_publicFields.TryGetValue(type, out var fields))
                _publicFields[type] = fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
            return fields;
        }

        private static Dictionary<FieldInfo, RunsOnAttribute> _runsOnCache;

        /// <summary>SdkFacts.RunsOn(field), cached: the rules walk every event of every component in the scene.</summary>
        private static RunsOnAttribute RunsOnOf(FieldInfo field)
        {
            if (_runsOnCache == null) _runsOnCache = new Dictionary<FieldInfo, RunsOnAttribute>();
            if (!_runsOnCache.TryGetValue(field, out var facts)) _runsOnCache[field] = facts = SdkFacts.RunsOn(field);
            return facts;
        }

        /// <summary>
        /// Every UnityEvent of a component: its public event fields, arrays of events, and the events of its public nested
        /// serializable classes (Ride Area stops, Synced Selector options, Group Ranking teams), whose facts come from the
        /// field they are declared on.
        /// </summary>
        private static IEnumerable<EventSlot> EventSlotsOf(Component component)
        {
            var type = component.GetType();
            foreach (var field in PublicFields(type))
            {
                var fieldType = field.FieldType;
                object value;
                try { value = field.GetValue(component); }
                catch (Exception) { continue; }
                if (value == null) continue;

                if (typeof(UnityEventBase).IsAssignableFrom(fieldType))
                {
                    yield return new EventSlot(ObjectNames.NicifyVariableName(field.Name), (UnityEventBase)value, RunsOnOf(field));
                    continue;
                }

                if (value is IList list)
                {
                    var elementType = fieldType.IsArray ? fieldType.GetElementType()
                        : fieldType.IsGenericType ? fieldType.GetGenericArguments()[0]
                        : null;
                    if (elementType == null) continue;

                    if (typeof(UnityEventBase).IsAssignableFrom(elementType))
                    {
                        var facts = RunsOnOf(field);
                        for (var i = 0; i < list.Count; i++)
                            if (list[i] is UnityEventBase evt) yield return new EventSlot($"{ObjectNames.NicifyVariableName(field.Name)} [{i}]", evt, facts);
                    }
                    else if (elementType.DeclaringType == type)
                    {
                        var prefix = Singular(ObjectNames.NicifyVariableName(field.Name));
                        for (var i = 0; i < list.Count; i++)
                        {
                            var item = list[i];
                            if (item == null) continue;
                            foreach (var nested in NestedEvents(elementType, item, $"{prefix} {i + 1} ")) yield return nested;
                        }
                    }

                    continue;
                }

                if (fieldType.DeclaringType == type)
                {
                    foreach (var nested in NestedEvents(fieldType, value, ObjectNames.NicifyVariableName(field.Name) + " ")) yield return nested;
                }
            }
        }

        private static IEnumerable<EventSlot> NestedEvents(Type nestedType, object instance, string prefix)
        {
            foreach (var field in PublicFields(nestedType))
            {
                if (!typeof(UnityEventBase).IsAssignableFrom(field.FieldType)) continue;
                if (field.GetValue(instance) is UnityEventBase evt)
                    yield return new EventSlot(prefix + ObjectNames.NicifyVariableName(field.Name), evt, RunsOnOf(field));
            }
        }

        private static string Singular(string plural)
        {
            return plural.Length > 1 && plural.EndsWith("s", StringComparison.Ordinal) ? plural.Substring(0, plural.Length - 1) : plural;
        }

        /// <summary>The component's own Networked switch: off makes every shared event and call of it this device's.</summary>
        private static bool IsNotNetworked(Component component)
        {
            var field = component.GetType().GetField("networked", BindingFlags.Public | BindingFlags.Instance);
            return field != null && field.FieldType == typeof(bool) && !(bool)field.GetValue(component);
        }

        /// <summary>
        /// The events that run on every device and again for people joining later, so a call that must happen once or for
        /// one person is wrong on them: the Record Store list (its sources depend on the instance: Networked, sensors,
        /// personal timers) plus every [RunsOn(Everyone, State)] event of every RAUM component in the open scenes with
        /// Networked on. One list for the Group Value, Group Ranking and Hit Target rules; <paramref name="only"/> keeps
        /// the components it accepts (the Record Store list stays whole).
        /// </summary>
        private static List<(Component source, string eventName, UnityEventBase evt)> SharedStateEvents(Func<Component, bool> only = null)
        {
            var sources = new List<(Component source, string eventName, UnityEventBase evt)>();
            var seen = new HashSet<UnityEventBase>();
            foreach (var (source, eventName, evt, _) in RecordSharedSources())
            {
                sources.Add((source, eventName, evt));
                if (evt != null) seen.Add(evt);
            }

            foreach (var behaviour in FindAll<MonoBehaviour>())
            {
                if (behaviour == null || SdkFacts.Of(behaviour.GetType()) == null || IsNotNetworked(behaviour)) continue;
                if (only != null && !only(behaviour)) continue;

                foreach (var slot in EventSlotsOf(behaviour))
                {
                    if (slot.Facts == null || slot.Facts.Reach != SdkReach.Everyone || slot.Facts.Kind != SdkKind.State) continue;
                    if (slot.Event == null || !seen.Add(slot.Event)) continue;
                    sources.Add((behaviour, slot.Name, slot.Event));
                }
            }

            return sources;
        }

        // ------------------------------------------------------------------------------------------------------
        // Deactivate Children filters
        // ------------------------------------------------------------------------------------------------------

        /// <summary>Whether the component is a Role / Badge / Debug Visibility in Deactivate Children mode (null and any other component: no).</summary>
        internal static bool IsDeactivatingFilter(Component component)
        {
            switch (component)
            {
                case RoleVisibility role: return role.whenNotAllowed == HideMode.DeactivateChildren;
                case BadgeVisibility badge: return badge.whenNotAllowed == HideMode.DeactivateChildren;
                case DebugVisibility debug: return debug.whenHidden == HideMode.DeactivateChildren;
                default: return false;
            }
        }

        /// <summary>Every Deactivate Children filter in the open scenes (Role, then Badge, then Debug Visibility).</summary>
        private static List<Component> DeactivatingFilters()
        {
            return FindAll<RoleVisibility>().Where(IsDeactivatingFilter).Cast<Component>()
                .Concat(FindAll<BadgeVisibility>().Where(IsDeactivatingFilter))
                .Concat(FindAll<DebugVisibility>().Where(IsDeactivatingFilter))
                .ToList();
        }

        /// <summary>
        /// The nearest Deactivate Children filter strictly above t (its own object does not count). A filter that also
        /// covers coveredToo (coveredToo is below it) is skipped: both are switched off together, so that is no difference
        /// between them.
        /// </summary>
        private static MonoBehaviour FilterAbove(Transform t, Transform coveredToo = null)
        {
            if (t == null) return null;
            for (var p = t.parent; p != null; p = p.parent)
            {
                foreach (var behaviour in p.GetComponents<MonoBehaviour>())
                {
                    if (!IsDeactivatingFilter(behaviour)) continue;
                    if (coveredToo != null && coveredToo.IsChildOf(p)) return null;
                    return behaviour;
                }
            }

            return null;
        }

        // ------------------------------------------------------------------------------------------------------
        // A set call for everyone from an event that differs per person
        // ------------------------------------------------------------------------------------------------------

        /// <summary>
        /// A [RunsOn(ThisDevice, State)] event (Interaction Scope usable, Group Value Mine events, Role / Badge Visibility
        /// allowed ...) differs per person. A call wired to it that acts for everyone writes one shared result from each
        /// device in turn: it follows whoever's device changed last.
        /// </summary>
        private static void CheckSharedSetterFromLocalEvent(List<SdkFinding> findings)
        {
            foreach (var behaviour in FindAll<MonoBehaviour>())
            {
                if (behaviour == null || SdkFacts.Of(behaviour.GetType()) == null) continue;

                foreach (var slot in EventSlotsOf(behaviour))
                {
                    if (slot.Facts == null || slot.Facts.Reach != SdkReach.ThisDevice || slot.Facts.Kind != SdkKind.State || slot.Event == null) continue;

                    for (var i = 0; i < slot.Event.GetPersistentEventCount(); i++)
                    {
                        var target = slot.Event.GetPersistentTarget(i) as Component;
                        if (target == null) continue;
                        var method = slot.Event.GetPersistentMethodName(i);
                        if (!ActsForEveryone(target, method)) continue;

                        findings.Add(new SdkFinding
                        {
                            Severity = SdkFindingSeverity.Warning,
                            Area = "Content",
                            Code = "shared-setter-from-local-event",
                            Message = $"{CustomerName(target.GetType())} '{target.name}'.{method} is set for everyone from {behaviour.name} → {slot.Name}, which differs per person: " +
                                      $"the shared result follows whoever's device changed last. Drive it from a shared state (a Toggle, a door, an Event Gate with shared inputs), " +
                                      $"or use the per-person control (an Interaction Scope{PersonSiblings(target.GetType(), method)}).",
                            Target = behaviour
                        });
                    }
                }
            }
        }

        /// <summary>Whether the method of a RAUM component acts for everyone (every overload with facts says so) and its
        /// Networked switch is on. Targets without facts (Game Object, Animator, helpers) never match.</summary>
        private static bool ActsForEveryone(Component target, string method)
        {
            if (SdkFacts.Of(target.GetType()) == null || IsNotNetworked(target)) return false;

            var any = false;
            foreach (var candidate in target.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (candidate.Name != method) continue;
                var acts = SdkFacts.ActsFor(candidate);
                if (acts == null) continue;
                if (acts.Reach != SdkReach.Everyone) return false;
                any = true;
            }

            return any;
        }

        /// <summary>", or Group Value ResetMine() / Interactive Hinge SetLocked() (acts for this person)" when a per-person
        /// sibling of the call exists; otherwise empty.</summary>
        private static string PersonSiblings(Type type, string method)
        {
            var siblings = new List<string>();
            foreach (var name in new[] { method.Replace("All", "Mine"), method + "Mine" })
            {
                if (name == method) continue;
                foreach (var m in SdkFacts.WireableMethods(type))
                    if (m.Name == name && SdkFacts.ActsFor(m)?.Reach == SdkReach.ThisPerson) siblings.Add($"{CustomerName(type)} {SdkFacts.Signature(m)}");
            }

            foreach (var other in SdkFacts.ComponentTypes())
            {
                if (other == type) continue;
                foreach (var m in SdkFacts.WireableMethods(other))
                    if (m.Name == method && SdkFacts.ActsFor(m)?.Reach == SdkReach.ThisPerson) siblings.Add($"{CustomerName(other)} {SdkFacts.Signature(m)}");
            }

            siblings = siblings.Distinct().Take(3).ToList();
            return siblings.Count == 0 ? "" : ", or " + string.Join(" / ", siblings) + " (acts for this person)";
        }
    }
}
