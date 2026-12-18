using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using _App.AppAssets.Tools.ToolFactory;
using UnityEngine;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// Proves that the facts on the members are complete and agree (SDK-158): every wireable member and component carries
    /// its attribute, siblings with one name say the same, the dump is stable. Called from the editor with
    /// <c>unity cmd eval "return Raum.Sdk.Editor.SdkFactsCheck.Run();"</c> (reflection over about 70 types, well under a
    /// second); <see cref="Write"/> refreshes the committed copy that RAUM checks without Unity.
    /// Uses public API only (this file ships with the window).
    /// </summary>
    public static class SdkFactsCheck
    {
        /// <summary>
        /// Names that exist with another reach on another component, on purpose. "Type.Member # reason". The side that
        /// differs from the rest is listed; RAUM keeps the same entries for its check without Unity.
        /// </summary>
        private static readonly string[] SiblingAllowList =
        {
            "SnapDropZoneSpawner.SetLocked # acts for everyone; Hinge / Slide SetLocked act for this person; kept for wired content, SetLockedForEveryone is the honest name (M32)",
            "HoldAction.OnCompleted # one device; OnDone is the shared sibling; name frozen (M33)",
            "StepSequence.OnCompleted # state; Timer's is a moment; name frozen (M33)",
            // Bot Conversation is core-only (SDK-148): its names mirror the Bot's for the same wiring, its reach is this device / person
            "BotConversation.OnAppeared # this device moment; the Bot's is a shared state; core-only (SDK-148)",
            "BotConversation.OnDisappeared # this device moment; the Bot's is a shared state; core-only (SDK-148)",
            "BotConversation.OnCue # this device; the Bot's cue is for everyone; core-only (SDK-148)",
            "BotConversation.OnCaptionChanged # this device; the Bot's caption is shared; core-only (SDK-148)",
            "BotConversation.Appear # acts for this person; the Bot's Appear is for everyone; core-only (SDK-148)",
            "BotConversation.Disappear # acts for this person; the Bot's Disappear is for everyone; core-only (SDK-148)",
            "BotConversation.SetVolume # acts for this person; the Bot's SetVolume is this device; core-only (SDK-148)",
            // ResetToStart = what a Reset Area does to the component: shared components write the start state for everyone,
            // the two components without shared state reset on the device that runs the call (SDK-162)
            "Feedback.ResetToStart # this device: Feedback has no shared state (SDK-162)",
            "MotionRecorder.ResetToStart # this device: paths are per device (SDK-162)",
            "SoundZone.SetZoneActive # this device: local audio; the Voice Zone's acts for this person's voice routing"
        };

        /// <summary>Public MonoBehaviours in the SDK namespace that are declared in Internal/ for the app only (never shipped,
        /// no [SdkComponent]).</summary>
        private static readonly string[] CoreOnlyTypes = { "PersonaBotSpike", "SdkGrabbableItem" };

        private const int MaxListed = 60;

        /// <summary>"PASS: n components, e events, m methods, s states" or "FAIL: " and every problem, "; "-joined.</summary>
        public static string Run()
        {
            var problems = new List<string>();

            // 1. Attribution (unattributed events / methods / classes, syncId without DisallowMultipleComponent, step calls)
            problems.AddRange(SdkFacts.Problems());

            // 2. Every shipped MonoBehaviour of the runtime assembly carries [SdkComponent]
            problems.AddRange(MissingComponentFacts());

            // 3. Every state member of the two source enums carries [RunsOn]
            problems.AddRange(MissingStateFacts(typeof(EventGateSourceState), "None"));
            problems.AddRange(MissingStateFacts(typeof(FormulaSourceMember), "Unbound", "Constant"));

            // 4. The gate's own "this device" test follows the attribute
            foreach (EventGateSourceState state in Enum.GetValues(typeof(EventGateSourceState)))
            {
                var expected = SdkFacts.RunsOn(state)?.Reach == SdkReach.ThisDevice;
                if (EventGateSource.IsLocalState(state) != expected)
                    problems.Add($"EventGateSource.IsLocalState({state}) is {!expected}, the attribute says {expected}");
            }

            // 5. Siblings: one name, one fact
            problems.AddRange(SiblingProblems());

            // 6. The dump is stable and ends with a newline
            var first = SdkFacts.Dump();
            var second = SdkFacts.Dump();
            if (first != second) problems.Add("SdkFacts.Dump() differs between two calls");
            if (!first.EndsWith("\n", StringComparison.Ordinal)) problems.Add("SdkFacts.Dump() does not end with a line feed");

            if (problems.Count > 0)
            {
                var shown = problems.Take(MaxListed).ToList();
                if (problems.Count > MaxListed) shown.Add($"... and {problems.Count - MaxListed} more");
                return "FAIL: " + string.Join("; ", shown);
            }

            var components = SdkFacts.ComponentTypes();
            var events = components.Sum(t => SdkFacts.EventFields(t).Count());
            var methods = components.Sum(t => SdkFacts.WireableMethods(t).Count());
            var states = StateMembers(typeof(EventGateSourceState)).Count(f => SdkFacts.RunsOn(f) != null) +
                         StateMembers(typeof(FormulaSourceMember)).Count(f => SdkFacts.RunsOn(f) != null);
            return $"PASS: {components.Length} components, {events} events, {methods} methods, {states} states";
        }

        /// <summary>Writes the dump into the RAUM source project; returns the line count (or why nothing was written).</summary>
        public static string Write()
        {
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "dev", "SDK"));
            if (!Directory.Exists(folder)) return "Not written: the facts dump is only kept in the RAUM source project, not needed here.";

            var path = Path.Combine(folder, "sdk-facts.txt");
            SdkFacts.Dump(path);
            var lines = SdkFacts.Dump().Split('\n').Count(l => l.Length > 0);
            return $"Wrote {lines} lines to {path}";
        }

        // ---------------------------------------------------------------------------------------------------------

        private static IEnumerable<string> MissingComponentFacts()
        {
            Type[] types;
            try { types = typeof(SdkFacts).Assembly.GetTypes(); }
            catch (ReflectionTypeLoadException e) { types = Array.FindAll(e.Types, t => t != null); }

            foreach (var t in types.OrderBy(t => t.FullName, StringComparer.Ordinal))
            {
                if (!t.IsClass || t.IsAbstract || t.IsNested || !t.IsPublic || !typeof(MonoBehaviour).IsAssignableFrom(t)) continue;

                var inSdk = t.Namespace == "Raum.Sdk";
                var spawner = t.Namespace == "_App.AppAssets.Tools.ToolFactory" && t != typeof(ToolSpawnerBase) &&
                              (typeof(ToolSpawnerBase).IsAssignableFrom(t) || t.Name.EndsWith("Spawner", StringComparison.Ordinal));
                if (!inSdk && !spawner) continue;
                if (Array.IndexOf(CoreOnlyTypes, t.Name) >= 0) continue;

                if (SdkFacts.Of(t) == null) yield return $"{t.Name}: no [SdkComponent]";
            }
        }

        private static IEnumerable<FieldInfo> StateMembers(Type enumType)
        {
            return enumType.GetFields(BindingFlags.Public | BindingFlags.Static);
        }

        private static IEnumerable<string> MissingStateFacts(Type enumType, params string[] exempt)
        {
            foreach (var member in StateMembers(enumType))
            {
                if (Array.IndexOf(exempt, member.Name) >= 0) continue;
                if (SdkFacts.RunsOn(member) == null) yield return $"{enumType.Name}.{member.Name}: no [RunsOn]";
            }
        }

        /// <summary>The same event name across component types has one (kind, reach), the same wireable method name one
        /// reach, unless every member outside one agreeing group is on the allow list.</summary>
        private static IEnumerable<string> SiblingProblems()
        {
            var allowed = new HashSet<string>(SiblingAllowList.Select(line =>
            {
                var hash = line.IndexOf('#');
                return (hash < 0 ? line : line.Substring(0, hash)).Trim();
            }));

            var events = new Dictionary<string, List<(string member, string fact)>>();
            var methods = new Dictionary<string, List<(string member, string fact)>>();
            foreach (var type in SdkFacts.ComponentTypes())
            {
                foreach (var (owner, field) in SdkFacts.EventFields(type))
                {
                    var facts = SdkFacts.RunsOn(field);
                    if (facts == null) continue;
                    // A nested class (RideStop, GroupRankingTeam ...) is named after its owner path: "Type.Nested.Event"
                    var member = owner.Length > type.FullName.Length ? type.Name + owner.Substring(type.FullName.Length) : type.Name;
                    Add(events, field.Name, $"{member}.{field.Name}", $"{facts.Kind}/{facts.Reach}");
                }

                foreach (var method in SdkFacts.WireableMethods(type))
                {
                    var acts = SdkFacts.ActsFor(method);
                    if (acts == null) continue;
                    Add(methods, method.Name, $"{type.Name}.{method.Name}", acts.Reach.ToString());
                }
            }

            foreach (var line in Disagreements("event", events, allowed)) yield return line;
            foreach (var line in Disagreements("method", methods, allowed)) yield return line;
        }

        private static void Add(Dictionary<string, List<(string member, string fact)>> table, string name, string member, string fact)
        {
            if (!table.TryGetValue(name, out var list)) table[name] = list = new List<(string member, string fact)>();
            list.Add((member, fact));
        }

        private static IEnumerable<string> Disagreements(string what, Dictionary<string, List<(string member, string fact)>> table, HashSet<string> allowed)
        {
            foreach (var pair in table.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                var groups = pair.Value.GroupBy(m => m.fact).ToList();
                if (groups.Count < 2) continue;

                // Fine when one group is the "rule" and every member outside it is listed on purpose
                var explained = groups.Any(g => pair.Value.Where(m => m.fact != g.Key).All(m => allowed.Contains(m.member)));
                if (explained) continue;

                var detail = string.Join(" / ", groups.Select(g => g.Key + ": " + string.Join(", ", g.Select(m => m.member).Distinct())));
                yield return $"sibling {what} {pair.Key} differs ({detail})";
            }
        }
    }
}
