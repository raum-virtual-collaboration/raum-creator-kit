using System;
using System.Collections.Generic;
using System.Linq;

namespace RaumSdkTest.Demo
{
    /// <summary>The three areas of the Demo (DESIGN §0): what you put on an object, into the room, finished examples.</summary>
    public enum DemoArea
    {
        Object,
        Location,
        Demos,
    }

    public enum DemoPriority
    {
        P1,
        P2,
        P3,
    }

    /// <summary>
    /// Plinth size of a station (width x depth in m). Floor = no plinth (doors, areas, rides; a control post front left).
    /// Post = no plinth and no control post: only a compact post sign (placeholder posts, shelf pads; DESIGN §6.7).
    /// </summary>
    public enum Footprint
    {
        Small,
        Medium,
        Large,
        Wide,
        Floor,
        Post,
    }

    /// <summary>Who acts or who must see an expectation in a check.</summary>
    public enum Who
    {
        /// <summary>The first client (alone: the only one).</summary>
        A,
        /// <summary>The second client (alone: the same client as A; B-only expectations are skipped).</summary>
        B,
        /// <summary>Every client in the room.</summary>
        Everyone,
    }

    /// <summary>
    /// One station: exactly one SDK feature (O, L) or one complete use case (D), built the way a customer would build it.
    /// The builder puts it on a plinth with a sign (Title · WHAT · DO · SEE on the front, How it is built on the back)
    /// and a Reset button, and saves it as a prefab of its own. Checks are data: the runner (core only) plays them on
    /// one client, on two clients and for a late joiner. Texts are copied verbatim from DESIGN §5–§7.
    /// </summary>
    public sealed class DemoSpec
    {
        /// <summary>Stable id: o-&lt;slug&gt;, l-&lt;slug&gt;, demo-&lt;theme&gt;-&lt;slug&gt;; also the prefab name. Never a Showroom id.</summary>
        public string Id;
        /// <summary>Set by the catalog from the [DemoGroup] attribute.</summary>
        public DemoArea Area;
        /// <summary>Group (O, L) or theme (D) title; set by the catalog from the [DemoGroup] attribute.</summary>
        public string Group;
        /// <summary>D only: the theme title (= Group); empty for O and L.</summary>
        public string Theme;
        /// <summary>The exact SDK feature name (README heading / Inspector); O and L: also the Title.</summary>
        public string Feature;
        /// <summary>The sign's title (bold). O and L: = Feature. Unique in the catalog (the runner finds stations by it).</summary>
        public string Title;
        /// <summary>WHAT: 2–3 sentences, what it is and what everyone / people who come in later see.</summary>
        public string WhatItDoes;
        /// <summary>DO: one action per sentence (numbers "1. " optional — the sign numbers the steps).</summary>
        public string Try;
        /// <summary>SEE: what happens, and for whom.</summary>
        public string Expect;
        /// <summary>Back: "Built with" — components and the key settings.</summary>
        public string BuiltWith;
        /// <summary>Back: drivers and partners ("Needed to operate").</summary>
        public string Needed;
        /// <summary>Back: "Also works in" from README 3.3.</summary>
        public string AlsoIn;
        /// <summary>Back: "Check by hand" (audio, roles of the login, a service); collected into ManualChecks.md.</summary>
        public string ManualCheck;
        /// <summary>D: where the build code comes from ("exhibit theremin, 7.27").</summary>
        public string Source;
        public DemoPriority Priority = DemoPriority.P1;
        /// <summary>Synced components the design allows (DESIGN §5–§7 "Synced: n"); the budget warns above max(soft, this).</summary>
        public int SyncedBudget;
        /// <summary>Audio Sources the design needs above the per-station limit (L-22 Sounds: 3); raises the soft AND hard limit to it.</summary>
        public int AudioBudget;
        /// <summary>SDK Check finding ids this station produces on purpose (per-person gates, local formulas) — G3.</summary>
        public readonly List<string> AcceptedFindings = new List<string>();

        public Footprint Footprint = Footprint.Medium;
        /// <summary>Width along the aisle for Floor stations (m).</summary>
        public float FloorWidth = 3f;
        /// <summary>Depth for Floor stations (m).</summary>
        public float FloorDepth = 3f;
        /// <summary>How far a Floor station's content stands in front of its root (m; the control post: 0.45). The row
        /// moves back by it, so the aisle in front stays free.</summary>
        public float FloorFront = 0.45f;
        /// <summary>Own Reset Area on the station root + a Reset button on the plinth / post. Off: the station builds its own.</summary>
        public bool HasReset = true;
        /// <summary>Height of the sign's top edge (m); raise it above walls the station builds (booth 2.4, rooms 2.6).</summary>
        public float SignTop = 2.0f;
        /// <summary>
        /// A fixed place instead of the area layout: "Spawn", "BayWall", "BayFloor", "Pole", or a street slot named after
        /// its placeholder prefab ("Spawner_ToolBox", "Spawner_MusicStation" = Music Box + Double, "Spawner_Chair" =
        /// Chair + Lounge, …; see DemoSceneBuilder.Slots). The root stands beside the placeholder, its visitor side (-Z)
        /// to the walkway. Null = laid out in the area's rows.
        /// </summary>
        public string Slot;
        /// <summary>Indicator objects (paths below the root) that show per-person state: excluded from the late-join compare.</summary>
        public readonly List<string> LocalIndicators = new List<string>();
        public Action<DemoStationBuilder> Build;
        public readonly List<DemoCheck> Checks = new List<DemoCheck>();

        public DemoCheck Check(string name)
        {
            var check = new DemoCheck { Name = name };
            Checks.Add(check);
            return check;
        }

        /// <summary>A demo (area D): budget limits of a demo, not of a pure station.</summary>
        public bool IsDemo => Area == DemoArea.Demos;
    }

    public enum DemoCheckStepKind
    {
        Act,
        Expect,
    }

    /// <summary>
    /// One step of a check — the runner's vocabulary, unchanged from the Showroom (see Showroom Exhibit.cs CheckStep for
    /// the full verb / state list). Act verbs: press, down / up, grab / release / use / unuse, snap / unsnap, offer, move,
    /// swing, slide, enter / leave, call, wait, test-person, test-hand, hand-grab / hand-move / hand-release / hand-offer,
    /// hand-use / hand-unuse, hand-down / hand-up (VRTK button aliases), xr-down / xr-up / xr-axis / xr-stick / xr-clear
    /// (XRInput state).
    /// Expect states: on / off, text:&lt;s&gt;, notext:&lt;s&gt;, grabbable / locked, param:&lt;name&gt;=&lt;value&gt; (bool
    /// true|false, int, float ±0.01 — by the Animator parameter's type), value:&lt;n&gt;, angle:&lt;deg&gt;,
    /// position:&lt;m&gt;, snapped:&lt;part&gt; / snapped:none, feedback:&lt;s&gt;/&lt;f&gt;, onme / notonme, attached:&lt;n&gt;,
    /// follows:&lt;anchor&gt;, colliders-off, pv-*. Targets are paths below the station root ("Switch", "Panel/Lamp").
    /// </summary>
    public sealed class DemoCheckStep
    {
        public DemoCheckStepKind Kind;
        public Who Who;
        public string Verb;
        public string Target;
        public string Arg;
        /// <summary>Expect: how long to wait for the state (s); Act: frames to run after the action (s).</summary>
        public float Seconds;

        public override string ToString() => Kind == DemoCheckStepKind.Act
            ? $"{Who} {Verb} {Target}{(string.IsNullOrEmpty(Arg) ? "" : " " + Arg)}"
            : $"{Who} expects {Target} {Verb}";
    }

    public sealed class DemoCheck
    {
        public string Name;
        /// <summary>Only meaningful with two clients (B is refused, B sees A's state): skipped when run alone.</summary>
        public bool DualOnly;
        public readonly List<DemoCheckStep> Steps = new List<DemoCheckStep>();

        public DemoCheck OnlyWithTwo()
        {
            DualOnly = true;
            return this;
        }

        public DemoCheck Do(Who who, string verb, string target = null, string arg = null, float seconds = 0.4f)
        {
            Steps.Add(new DemoCheckStep { Kind = DemoCheckStepKind.Act, Who = who, Verb = verb, Target = target, Arg = arg, Seconds = seconds });
            return this;
        }

        public DemoCheck Expect(Who who, string target, string state, float within = 2f)
        {
            Steps.Add(new DemoCheckStep { Kind = DemoCheckStepKind.Expect, Who = who, Verb = state, Target = target, Seconds = within });
            return this;
        }
    }

    /// <summary>
    /// Marks a static method of DemoCatalog that returns the stations of one group (O, L) or theme (D). Methods with the
    /// same area and title are concatenated in method-name order (InteractA, InteractB); the group's place in the area
    /// is its order (1, 2, …). A method may yield nothing: the group still gets its header, teleport and hub pad.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class DemoGroupAttribute : Attribute
    {
        public readonly DemoArea Area;
        public readonly string Title;
        public readonly int Order;

        public DemoGroupAttribute(DemoArea area, string title, int order)
        {
            Area = area;
            Title = title;
            Order = order;
        }
    }

    /// <summary>A group / theme as the builder lays it out: its stations in catalog order (may be empty).</summary>
    public sealed class DemoGroupInfo
    {
        public DemoArea Area;
        public string Title;
        public int Order;
        public readonly List<DemoSpec> Specs = new List<DemoSpec>();
    }

    /// <summary>All stations: one partial file per chunk (Catalog/DemoCatalog.&lt;area&gt;.&lt;name&gt;.cs) with [DemoGroup] methods.</summary>
    public static partial class DemoCatalog
    {
        public static List<DemoSpec> All() => Collect(typeof(DemoCatalog));

        public static DemoSpec Find(string id) => All().Find(s => s.Id == id);

        /// <summary>Every group and theme in walking order (area, order), stations included; empty groups too.</summary>
        public static List<DemoGroupInfo> Groups() => _groups(typeof(DemoCatalog));

        /// <summary>Every [DemoGroup] method of a catalog class, its specs in file order, groups in walking order.</summary>
        public static List<DemoSpec> Collect(Type catalog) => _groups(catalog).SelectMany(g => g.Specs).ToList();

        private static List<DemoGroupInfo> _groups(Type catalog)
        {
            var methods = new List<(DemoGroupAttribute attribute, System.Reflection.MethodInfo method)>();
            foreach (var method in catalog.GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
            {
                var attribute = (DemoGroupAttribute)Attribute.GetCustomAttribute(method, typeof(DemoGroupAttribute));
                if (attribute != null) methods.Add((attribute, method));
            }

            var groups = new List<DemoGroupInfo>();
            foreach (var (attribute, method) in methods.OrderBy(m => m.attribute.Area).ThenBy(m => m.attribute.Order).ThenBy(m => m.method.Name, StringComparer.Ordinal))
            {
                var group = groups.Find(g => g.Area == attribute.Area && g.Title == attribute.Title);
                if (group == null)
                {
                    group = new DemoGroupInfo { Area = attribute.Area, Title = attribute.Title, Order = attribute.Order };
                    groups.Add(group);
                }
                else if (group.Order != attribute.Order)
                    throw new InvalidOperationException($"[Demo] group '{attribute.Title}' has two orders ({group.Order}, {attribute.Order}) — {method.Name}");

                var specs = (IEnumerable<DemoSpec>)method.Invoke(null, null);
                if (specs == null) continue;
                foreach (var spec in specs)
                {
                    spec.Area = attribute.Area;
                    spec.Group = attribute.Title;
                    spec.Theme = attribute.Area == DemoArea.Demos ? attribute.Title : "";
                    if (string.IsNullOrEmpty(spec.Title)) spec.Title = spec.Feature;
                    group.Specs.Add(spec);
                }
            }

            return groups;
        }
    }
}
