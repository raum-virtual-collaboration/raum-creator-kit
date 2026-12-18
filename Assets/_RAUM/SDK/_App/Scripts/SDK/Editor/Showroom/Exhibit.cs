using System;
using System.Collections.Generic;

namespace RaumSdkTest.Showroom
{
    /// <summary>Zones of the Showroom, one per README chapter; the order is the walking order from the spawn.</summary>
    public enum ShowroomZone
    {
        Basics,
        MovingParts,
        ObjectsAndPlaces,
        LogicAndValues,
        PeopleAndRoles,
        TrainingAndResults,
        Movement,
        Characters,
        /// <summary>Internal edge-case benches (Lab scene, never shipped): LabCatalog in Assets/_Dev/RAUM_SdkTest/Editor/Lab.</summary>
        Lab,
    }

    /// <summary>Plinth size of an exhibit (width x depth in m); Floor = no plinth (doors, areas, rides).</summary>
    public enum ExhibitFootprint
    {
        Small,
        Medium,
        Large,
        Wide,
        Floor,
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
    /// One use case, built the way a customer would build it. The builder puts it on a
    /// plinth with a sign (Title, Try, Expect, Built with) and a Reset button, and saves it as a prefab of its
    /// own. Checks are data: the runner (core only) plays them on one client, on two clients and for a late joiner.
    /// </summary>
    public sealed class ExhibitSpec
    {
        /// <summary>Stable id: a slug, unique in the Showroom (also the prefab name).</summary>
        public string Id;
        public ShowroomZone Zone;
        /// <summary>The goal in customer words: "A light switch everyone sees".</summary>
        public string Title;
        /// <summary>What to do, one short sentence per step.</summary>
        public string Try;
        /// <summary>What must happen, and for whom.</summary>
        public string Expect;
        /// <summary>Components and the key setting: "Interactive Button (Toggle) · Active When On".</summary>
        public string BuiltWith;
        public ExhibitFootprint Footprint = ExhibitFootprint.Medium;
        /// <summary>Width along the aisle for Floor exhibits (m).</summary>
        public float FloorWidth = 3f;
        /// <summary>Depth for Floor exhibits (m).</summary>
        public float FloorDepth = 3f;
        /// <summary>How far a Floor exhibit's content stands in front of its root (m; the control post: 0.45). The row
        /// moves back by it, so the aisle in front stays free.</summary>
        public float FloorFront = 0.45f;
        /// <summary>Own Reset Area on the exhibit root + a Reset button on the plinth. Off: the exhibit builds its own.</summary>
        public bool HasReset = true;
        /// <summary>Height of the sign's top edge (m); raise it above walls the exhibit builds (TextMesh shows through walls).</summary>
        public float SignTop = 2.0f;
        /// <summary>Why some behaviour is only checked by a person (audio, roles of the login, a service) — on the sign.</summary>
        public string ManualCheck;
        /// <summary>Indicator objects (paths below the root) that show per-person state: excluded from the late-join compare.</summary>
        public readonly List<string> LocalIndicators = new List<string>();
        public Action<ExhibitBuilder> Build;
        public readonly List<ExhibitCheck> Checks = new List<ExhibitCheck>();

        public ExhibitCheck Check(string name)
        {
            var check = new ExhibitCheck { Name = name };
            Checks.Add(check);
            return check;
        }
    }

    public enum CheckStepKind
    {
        Act,
        Expect,
    }

    /// <summary>
    /// One step of a check. Act verbs: press (click), down / up (hold a button), grab / release / use / unuse (a Grabbable
    /// Spawner's model), snap (Target = place, Arg = the part's spawner; forced, ignores tags) / unsnap, offer (Target =
    /// place, Arg = part: grab it, hold it into the place, let go — the place decides, like a hand), move (Target = part,
    /// Arg = a point's path), swing (Target = Interactive Hinge, Arg = angle: grab, turn, let go), slide (Target =
    /// Interactive Slide, Arg = position: grab a handle, move the hand along the axis, let go), enter / leave (the
    /// client's player stands in an area / back), call (Arg = public method name without arguments, on a component at
    /// Target — only where no input path exists), wait (Arg = seconds), test-person (Target = a point: every test person
    /// standing in for another player moves there — their head). test-hand (Target = a point, Arg = right / left: every
    /// test person's hand moves there and is tracked; Arg right-off / left-off: that hand is untracked, Target unused).
    /// With the real VRTK hand (only in the app: the Showroom loaded as a location, the simulator rig): hand-grab
    /// (Target = part; the grab button pressed through the hand's VRTK_ControllerEvents, VRTK_InteractGrab's own grab),
    /// hand-move (Target = a point), hand-release (the button released; a toggle grab gets its second press), hand-offer
    /// (Target = place, Arg = part: grab, hold it into the place, let go), hand-use / hand-unuse (Target = part: the use
    /// button on the touched or held object, VRTK_InteractUse's own use), hand-down / hand-up (Target = grip / trigger /
    /// touchpad / touchpad2 / one / two / menu / grip-click / trigger-click: that VRTK button alias pressed / released on
    /// the right hand, Arg = left for the left one). Controller state without a rig, read by everything on XRInput.Get
    /// (UI pointer, menu, hand colliders): xr-down / xr-up (Target = trigger / grip / one / two / stick / menu, Arg = left),
    /// xr-axis (Target = trigger|grip|curl=&lt;0..1&gt;), xr-stick (Target = &lt;x&gt;,&lt;y&gt;), xr-clear (everything up).
    /// Expect states: on / off (GameObject active), text:&lt;s&gt; (a TextMesh shows s, contains), notext:&lt;s&gt; (the TextMesh does NOT show s), grabbable / locked
    /// (VRTK interactable below Target), param:&lt;name&gt;=true|false (Animator bool), value:&lt;n&gt; (Synced Value),
    /// angle:&lt;deg&gt; (Interactive Hinge, ±2°), position:&lt;m&gt; (Interactive Slide, ±0.01), snapped:&lt;part path&gt;
    /// (the place holds that part) / snapped:none, feedback:&lt;s&gt;/&lt;f&gt; (the Feedback at Target played s successes and f fails
    /// on this device since the last reset). Attach To Player at Target: onme / notonme (this person wears a copy),
    /// attached:&lt;n&gt; (copies shown on this device, test persons of other clients included), follows:&lt;root|head|gaze|hand-left|hand-right&gt;
    /// (the own copy sits at that anchor plus the offset, 0.01 m / 1°), colliders-off (no enabled collider in any copy). Position Value at Target: pv-inside / pv-outside, pv-mine / pv-notmine
    /// (the person playing is this device's), pv-x:&lt;n&gt; / pv-y:&lt;n&gt; / pv-z:&lt;n&gt; / pv-dist:&lt;n&gt; (the readable, ±0.02 when |n| ≤ 2, else ±1 %).
    /// An Expect may wait longer than one eval (the driver retries).
    /// Targets are paths below the exhibit root ("Switch", "Panel/Lamp").
    /// </summary>
    public sealed class CheckStep
    {
        public CheckStepKind Kind;
        public Who Who;
        public string Verb;
        public string Target;
        public string Arg;
        /// <summary>Expect: how long to wait for the state (s); Act: frames to run after the action (s).</summary>
        public float Seconds;

        public override string ToString() => Kind == CheckStepKind.Act
            ? $"{Who} {Verb} {Target}{(string.IsNullOrEmpty(Arg) ? "" : " " + Arg)}"
            : $"{Who} expects {Target} {Verb}";
    }

    public sealed class ExhibitCheck
    {
        public string Name;
        /// <summary>Only meaningful with two clients (B is refused, B sees A's state): skipped when run alone.</summary>
        public bool DualOnly;
        public readonly List<CheckStep> Steps = new List<CheckStep>();

        public ExhibitCheck OnlyWithTwo()
        {
            DualOnly = true;
            return this;
        }

        public ExhibitCheck Do(Who who, string verb, string target = null, string arg = null, float seconds = 0.4f)
        {
            Steps.Add(new CheckStep { Kind = CheckStepKind.Act, Who = who, Verb = verb, Target = target, Arg = arg, Seconds = seconds });
            return this;
        }

        public ExhibitCheck Expect(Who who, string target, string state, float within = 2f)
        {
            Steps.Add(new CheckStep { Kind = CheckStepKind.Expect, Who = who, Verb = state, Target = target, Seconds = within });
            return this;
        }
    }

    /// <summary>Marks a static method of ShowroomCatalog that returns the exhibits of one zone (one file per zone).</summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ShowroomZoneAttribute : Attribute
    {
        public readonly ShowroomZone Zone;
        public ShowroomZoneAttribute(ShowroomZone zone) => Zone = zone;
    }

    /// <summary>All exhibits: one partial file per zone with a [ShowroomZone] method returning its specs.</summary>
    public static partial class ShowroomCatalog
    {
        public static List<ExhibitSpec> All() => Collect(typeof(ShowroomCatalog));

        /// <summary>The Lab's benches (core project only: the Lab folder is not deployed); empty when it is missing.</summary>
        public static List<ExhibitSpec> Lab()
        {
            var lab = ShowroomKit.FindType("RaumSdkTest.Showroom.LabCatalog");
            return lab != null ? Collect(lab) : new List<ExhibitSpec>();
        }

        /// <summary>Every [ShowroomZone] method of a catalog class, its specs in file order, zones in walking order.</summary>
        public static List<ExhibitSpec> Collect(Type catalog)
        {
            var specs = new List<ExhibitSpec>();
            foreach (var method in catalog.GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
            {
                var zone = (ShowroomZoneAttribute)Attribute.GetCustomAttribute(method, typeof(ShowroomZoneAttribute));
                if (zone == null) continue;

                foreach (var spec in (IEnumerable<ExhibitSpec>)method.Invoke(null, null))
                {
                    spec.Zone = zone.Zone;
                    specs.Add(spec);
                }
            }

            // Stable: the order inside a zone is the order in its file
            return System.Linq.Enumerable.ToList(System.Linq.Enumerable.OrderBy(specs, s => s.Zone));
        }

        public static ExhibitSpec Find(string id) => All().Find(s => s.Id == id) ?? Lab().Find(s => s.Id == id);
    }
}
