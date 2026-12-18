using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>Where a member or a component takes effect (README 1 "How to read the component tables", 3.8 "Reach").</summary>
    public enum SdkReach
    {
        /// <summary>Events: runs on every device. Methods: the result is shared. Components: one state for everyone (syncId).</summary>
        Everyone = 0,
        /// <summary>Methods: acts for the person whose device runs it (Mine, ToMe, FromMe). Components: each person writes
        /// their own entry, everyone sees all of them (Group Value, Player Badge).</summary>
        ThisPerson = 1,
        /// <summary>Nothing is sent: each device for its own person. Events "this device", methods "this device", components "no".</summary>
        ThisDevice = 2,
        /// <summary>Events only: fires on one device, the one acting (the holder's, the grabber's, the device that decided the hit).</summary>
        OneDevice = 3
    }

    /// <summary>Kind of an event: state (reported once at start, on every change and for late joiners; set calls only)
    /// or moment (only when it happens; not repeated for late joiners).</summary>
    public enum SdkKind { State = 0, Moment = 1 }

    /// <summary>README 3.8 "Roles": what a component is in the chain inputs → stores → derived → outputs.</summary>
    public enum SdkRole { Input = 0, Store = 1, Derived = 2, Output = 3, Helper = 4, Placeholder = 5 }

    /// <summary>What the component keeps in the workspace's saved state (README 1 "State is saved with the workspace").</summary>
    public enum SdkPersist
    {
        /// <summary>No state of its own.</summary>
        None = 0,
        /// <summary>Its state is saved (with Save With Session on, or always).</summary>
        Saved = 1,
        /// <summary>It has state, but it is never saved (badges, counts, grab positions, snap zones, motion paths).</summary>
        Never = 2,
        /// <summary>Nothing of its own: it follows the saved state of its sources.</summary>
        Follows = 3
    }

    /// <summary>Inspector header texts for event groups. A component-specific header starts with one of these
    /// (constant + " — detail"), so the Inspector, the README and the Check tab say the same things.</summary>
    public static class SdkHeaders
    {
        public const string SharedState = "Shared state — for everyone, once at start and for people joining later";
        public const string Moments = "Moments — for everyone, never repeated for people joining later";
        public const string ThisPerson = "This person only";
        public const string ThisDevice = "This device only";
        public const string OneDevice = "One device only — the person acting";
    }

    /// <summary>Facts about a RAUM component: its reach, its role and what it saves. One per shipped MonoBehaviour,
    /// on the public part only (the attribute does not allow two).</summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public sealed class SdkComponentAttribute : Attribute
    {
        public SdkReach Reach { get; }
        public SdkRole Role { get; }
        public SdkPersist Persist { get; }
        /// <summary>Tile group in RAUM → Building Blocks: "Interact", "Logic & Values", "People & Zones", "Stations",
        /// "Platforms", "Bot", "Audio"; null = no tile (helpers, placeholders).</summary>
        public string Group { get; set; }
        /// <summary>One sentence for the tile and the component index.</summary>
        public string Description { get; set; }
        /// <summary>Order inside the group (the hand order of the window today); ties by name.</summary>
        public int Order { get; set; }

        public SdkComponentAttribute(SdkReach reach, SdkRole role, SdkPersist persist)
        {
            Reach = reach;
            Role = role;
            Persist = persist;
        }
    }

    /// <summary>On a UnityEvent field (also on an enum member that names a component state, e.g. EventGateSourceState,
    /// FormulaSourceMember): where the event runs and whether it is a state or a moment. The reach with Networked on.</summary>
    [AttributeUsage(AttributeTargets.Field, Inherited = false, AllowMultiple = false)]
    public sealed class RunsOnAttribute : Attribute
    {
        public SdkReach Reach { get; }
        public SdkKind Kind { get; }

        public RunsOnAttribute(SdkReach reach, SdkKind kind)
        {
            Reach = reach;
            Kind = kind;
        }
    }

    /// <summary>On a wireable method: for whom the call acts. The reach with Networked on; Networked off makes every
    /// shared call this device's.</summary>
    [AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
    public sealed class ActsForAttribute : Attribute
    {
        public SdkReach Reach { get; }
        public ActsForAttribute(SdkReach reach) { Reach = reach; }
    }

    /// <summary>A call with a fixed result: safe from any event (README "Set or step").</summary>
    [AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
    public sealed class SetCallAttribute : Attribute
    {
    }

    /// <summary>A call that changes something relative to how it is now: from On Clicked only, never from a state
    /// event. Alternative = the call with a fixed result the Check tab names instead ("Select(n)").</summary>
    [AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
    public sealed class StepCallAttribute : Attribute
    {
        public string Alternative { get; }
        public StepCallAttribute(string alternative) { Alternative = alternative; }
    }

    /// <summary>Reads the facts by reflection, cached per type. Dump writes them as text, sorted, byte-identical on
    /// every run (README appendix A "Facts by reflection").</summary>
    public static class SdkFacts
    {
        /// <summary>The one sentence every step call's tooltip and every Check message carries.</summary>
        public const string NeverFromStateEvent =
            "From On Clicked or a Reset Area only, never from a state event (On Toggle On / Off, On Opened, On Snapped …): " +
            "state events run on every device and again for people joining later, so each adds a step.";

        private static readonly Dictionary<Type, SdkComponentAttribute> _components = new Dictionary<Type, SdkComponentAttribute>();
        private static readonly Dictionary<Type, RunsOnAttribute[]> _enumReach = new Dictionary<Type, RunsOnAttribute[]>();
        private static Type[] _componentTypes;

        /// <summary>The component facts of a type, null when it carries none. Cached (AttachToPlayer calls it per copy).</summary>
        public static SdkComponentAttribute Of(Type type)
        {
            if (type == null) return null;
            lock (_components)
            {
                if (_components.TryGetValue(type, out var cached)) return cached;
                var attribute = (SdkComponentAttribute)Attribute.GetCustomAttribute(type, typeof(SdkComponentAttribute), false);
                _components[type] = attribute;
                return attribute;
            }
        }

        /// <summary>Whether copies of the component would share state: its reach is Everyone or ThisPerson and its
        /// role is Input, Store or Placeholder (Derived / Output / Helper compute or show, they own nothing).</summary>
        public static bool OwnsSharedState(Type type)
        {
            var facts = Of(type);
            if (facts == null) return false;
            if (facts.Reach != SdkReach.Everyone && facts.Reach != SdkReach.ThisPerson) return false;
            return facts.Role == SdkRole.Input || facts.Role == SdkRole.Store || facts.Role == SdkRole.Placeholder;
        }

        /// <summary>The facts of a UnityEvent field or an enum member, null when unattributed.</summary>
        public static RunsOnAttribute RunsOn(FieldInfo field)
        {
            return field == null ? null : (RunsOnAttribute)Attribute.GetCustomAttribute(field, typeof(RunsOnAttribute), false);
        }

        /// <summary>The facts of an enum value (EventGateSourceState, FormulaSourceMember), cached per enum type.</summary>
        public static RunsOnAttribute RunsOn<TEnum>(TEnum value) where TEnum : struct, Enum
        {
            var type = typeof(TEnum);
            RunsOnAttribute[] table;
            lock (_enumReach)
            {
                if (!_enumReach.TryGetValue(type, out table))
                {
                    var values = (TEnum[])Enum.GetValues(type);
                    var max = 0;
                    foreach (var v in values) max = Math.Max(max, Convert.ToInt32(v));
                    table = new RunsOnAttribute[max + 1];
                    foreach (var v in values)
                    {
                        var member = type.GetField(v.ToString(), BindingFlags.Public | BindingFlags.Static);
                        var index = Convert.ToInt32(v);
                        if (member != null && index >= 0) table[index] = RunsOn(member);
                    }
                    _enumReach[type] = table;
                }
            }
            var i = Convert.ToInt32(value);
            return i >= 0 && i < table.Length ? table[i] : null;
        }

        public static ActsForAttribute ActsFor(MethodInfo method)
        {
            return method == null ? null : (ActsForAttribute)Attribute.GetCustomAttribute(method, typeof(ActsForAttribute), false);
        }

        public static StepCallAttribute StepCall(MethodInfo method)
        {
            return method == null ? null : (StepCallAttribute)Attribute.GetCustomAttribute(method, typeof(StepCallAttribute), false);
        }

        public static bool IsSetCall(MethodInfo method)
        {
            return method != null && Attribute.IsDefined(method, typeof(SetCallAttribute), false);
        }

        /// <summary>A method the Inspector can wire: public instance void, declared on the component, no or one
        /// parameter of bool / int / float / string / a UnityEngine.Object type, not a Unity message (Awake, Start,
        /// Update …, Reset, OnValidate).</summary>
        public static bool IsWireable(MethodInfo m)
        {
            if (m == null || !m.IsPublic || m.IsStatic || m.IsSpecialName || m.ReturnType != typeof(void)) return false;
            if (Array.IndexOf(UnityMessages, m.Name) >= 0) return false;
            // An override (ConfigureTool of a spawner) is declared by the internal part for the app, not a call the customer wires
            if (m.IsVirtual && m.GetBaseDefinition().DeclaringType != m.DeclaringType) return false;
            var parameters = m.GetParameters();
            if (parameters.Length == 0) return true;
            if (parameters.Length > 1) return false;
            var p = parameters[0].ParameterType;
            return p == typeof(bool) || p == typeof(int) || p == typeof(float) || p == typeof(string) || typeof(UnityEngine.Object).IsAssignableFrom(p);
        }

        private static readonly string[] UnityMessages =
        {
            "Awake", "Start", "Update", "LateUpdate", "FixedUpdate", "OnEnable", "OnDisable", "OnDestroy", "Reset", "OnValidate",
            "OnTriggerEnter", "OnTriggerExit", "OnTriggerStay", "OnCollisionEnter", "OnCollisionExit", "OnCollisionStay",
            "OnDrawGizmos", "OnDrawGizmosSelected", "OnTransformParentChanged", "OnApplicationPause", "OnApplicationQuit"
        };

        /// <summary>Every public UnityEvent field of the type and of its helper classes (RideStop, SelectorOption,
        /// GroupRankingTeam: the element type of a public array / List field, or a public nested class), as (owner path,
        /// field) with the owner "Component.FullName.HelperName". Each helper class is listed once per component.</summary>
        public static IEnumerable<(string owner, FieldInfo field)> EventFields(Type type)
        {
            const BindingFlags Own = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
            foreach (var f in type.GetFields(Own))
                if (typeof(UnityEventBase).IsAssignableFrom(f.FieldType)) yield return (type.FullName, f);

            var helpers = new List<Type>();
            foreach (var nested in type.GetNestedTypes(BindingFlags.Public))
                if (nested.IsClass && !helpers.Contains(nested)) helpers.Add(nested);
            foreach (var f in type.GetFields(Own))
            {
                var element = f.FieldType.IsArray ? f.FieldType.GetElementType()
                    : f.FieldType.IsGenericType && f.FieldType.GetGenericTypeDefinition() == typeof(List<>) ? f.FieldType.GetGenericArguments()[0]
                    : null;
                if (element == null || !element.IsClass || element == typeof(string) || typeof(UnityEngine.Object).IsAssignableFrom(element)) continue;
                if (!helpers.Contains(element)) helpers.Add(element);
            }
            foreach (var helper in helpers)
                foreach (var f in helper.GetFields(Own))
                    if (typeof(UnityEventBase).IsAssignableFrom(f.FieldType)) yield return (type.FullName + "." + helper.Name, f);
        }

        /// <summary>Every wireable method of the type (declared on it).</summary>
        public static IEnumerable<MethodInfo> WireableMethods(Type type)
        {
            foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                if (IsWireable(m)) yield return m;
        }

        /// <summary>Every [SdkComponent] MonoBehaviour in the SDK assembly, sorted by full name.</summary>
        public static Type[] ComponentTypes()
        {
            if (_componentTypes != null) return _componentTypes;
            var list = new List<Type>();
            Type[] types;
            try { types = typeof(SdkFacts).Assembly.GetTypes(); }
            catch (ReflectionTypeLoadException e) { types = Array.FindAll(e.Types, t => t != null); }
            foreach (var t in types)
                if (t.IsClass && !t.IsAbstract && typeof(MonoBehaviour).IsAssignableFrom(t) && Of(t) != null) list.Add(t);
            list.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName));
            return _componentTypes = list.ToArray();
        }

        /// <summary>Every [StepCall] member with its reach.</summary>
        public static IEnumerable<(Type type, MethodInfo method, StepCallAttribute step, ActsForAttribute acts)> StepCalls()
        {
            foreach (var t in ComponentTypes())
                foreach (var m in WireableMethods(t))
                {
                    var step = StepCall(m);
                    if (step != null) yield return (t, m, step, ActsFor(m));
                }
        }

        /// <summary>Whether the type carries an edit-time syncId (SyncedBehaviour, or a serialized "syncId" field of its own).</summary>
        public static bool HasSyncId(Type type)
        {
            if (typeof(SyncedBehaviour).IsAssignableFrom(type)) return true;
            for (var t = type; t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                if (t.GetField("syncId", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly) != null) return true;
            return false;
        }

        /// <summary>What is missing: unattributed wireable members and classes, a syncId type without
        /// DisallowMultipleComponent, a [StepCall] without an alternative, both markers on one method.</summary>
        public static List<string> Problems()
        {
            var problems = new List<string>();
            foreach (var t in ComponentTypes())
            {
                if (HasSyncId(t) && !Attribute.IsDefined(t, typeof(DisallowMultipleComponent), false))
                    problems.Add($"{t.Name}: has a syncId but no [DisallowMultipleComponent]");
                foreach (var (owner, f) in EventFields(t))
                    if (RunsOn(f) == null) problems.Add($"{owner}.{f.Name}: UnityEvent without [RunsOn]");
                foreach (var m in WireableMethods(t))
                {
                    var acts = ActsFor(m);
                    var step = StepCall(m);
                    var set = IsSetCall(m);
                    if (acts == null) problems.Add($"{t.Name}.{Signature(m)}: wireable method without [ActsFor]");
                    if (step != null && set) problems.Add($"{t.Name}.{Signature(m)}: both [StepCall] and [SetCall]");
                    if (step != null && string.IsNullOrEmpty(step.Alternative)) problems.Add($"{t.Name}.{Signature(m)}: [StepCall] without an alternative");
                }
            }
            return problems;
        }

        public static string Signature(MethodInfo m)
        {
            var p = m.GetParameters();
            return p.Length == 0 ? m.Name + "()" : m.Name + "(" + TypeWord(p[0].ParameterType) + ")";
        }

        private static string TypeWord(Type t)
        {
            if (t == typeof(bool)) return "bool";
            if (t == typeof(int)) return "int";
            if (t == typeof(float)) return "float";
            if (t == typeof(string)) return "string";
            return t.Name;
        }

        /// <summary>One line per fact, tab-separated, sorted ordinal, LF. Identical on every run for the same code.</summary>
        public static string Dump()
        {
            var lines = new List<string>();
            foreach (var t in ComponentTypes())
            {
                var c = Of(t);
                lines.Add($"component\t{t.FullName}\treach={c.Reach}\trole={c.Role}\tpersist={c.Persist}\tsyncId={(HasSyncId(t) ? "yes" : "no")}" +
                          $"\tmultiple={(Attribute.IsDefined(t, typeof(DisallowMultipleComponent), false) ? "no" : "yes")}\tgroup={c.Group ?? "-"}");
                foreach (var (owner, f) in EventFields(t))
                {
                    var r = RunsOn(f);
                    lines.Add($"event\t{owner}.{f.Name}\tkind={(r == null ? "?" : r.Kind.ToString())}\trunsOn={(r == null ? "?" : r.Reach.ToString())}");
                }
                foreach (var m in WireableMethods(t))
                {
                    var acts = ActsFor(m);
                    var step = StepCall(m);
                    var kind = step != null ? "Step" : IsSetCall(m) ? "Set" : "-";
                    var line = $"method\t{t.FullName}.{Signature(m)}\tkind={kind}\tactsFor={(acts == null ? "?" : acts.Reach.ToString())}";
                    if (step != null) line += "\talt=" + step.Alternative;
                    lines.Add(line);
                }
            }
            foreach (var e in new[] { typeof(EventGateSourceState), typeof(FormulaSourceMember) })
                foreach (var member in e.GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    var r = RunsOn(member);
                    if (r != null) lines.Add($"state\t{e.FullName}.{member.Name}\tkind={r.Kind}\trunsOn={r.Reach}");
                }
            lines.Sort(string.CompareOrdinal);
            return string.Join("\n", lines) + "\n";
        }

        /// <summary>Writes Dump() to the path, UTF-8 without BOM.</summary>
        public static void Dump(string path)
        {
            File.WriteAllText(path, Dump(), new UTF8Encoding(false));
        }
    }
}
