using System.Collections.Generic;
using _App.Scripts.Animations.Animator;
using _App.Scripts.VR.Interaction;
using Raum.Sdk;
using UnityEditor;
using UnityEngine;

namespace RaumSdkTest.Demo
{
    public static partial class DemoCatalog
    {
        // Chunk C2 owns this file (O-07 … O-13). Copied and adapted from the Showroom's exploded-view,
        // product-demo-animation, who-may-use (scope part) and right-or-wrong (Feedback wiring).
        private static readonly Color IbMetal = new Color(0.5f, 0.52f, 0.56f);
        private static readonly Color IbWood = new Color(0.6f, 0.45f, 0.3f);
        private static readonly Color IbPad = new Color(0.17f, 0.19f, 0.23f);

        /// <summary>A label for a thing without a button, upright just above the plinth top (see O-04). Named "… label caption": a static text.</summary>
        private static void IbLabel(DemoStationBuilder ctx, string text, Vector3 anchorPosition)
        {
            var anchor = ctx.Group(text + " label", anchorPosition);
            ctx.Caption(anchor, text);
        }

        /// <summary>A text lying flat on the floor of a pad, readable from the visitor's side; static (in the dressing).</summary>
        private static void IbFloorText(DemoStationBuilder ctx, string text, Vector3 position)
        {
            var label = ctx.Text(text + " caption", position, text, 0.0045f, ctx.Dressing);
            label.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        [DemoGroup(DemoArea.Object, "Interact", 1)]
        private static IEnumerable<DemoSpec> InteractB()
        {
            // --- O-07 Tool Vibration
            var vibration = new DemoSpec
            {
                Id = "o-tool-vibration",
                Feature = "Tool Vibration",
                WhatItDoes = "A Tool Vibration shakes the controller of the hand that holds a tool. While you press the trigger, or as long as you hold the tool. Only your own hand feels it. Nobody else feels anything.",
                Try = "1. Pick up the drill and pull the trigger. 2. Pick up the rattle and hold it. 3. Hold the drill and press Pulse.",
                Expect = "The drill buzzes evenly while you use it. The rattle shakes slowly while you hold it. Pulse gives one short pulse to the hand with the drill.",
                BuiltWith = "Tool Vibration ×2 — Drill (While Using; Strength 0.7; Pulse Interval 0.08), Rattle (While Using off; Strength 0.4; Pulse Interval 0.4) · Pulse → `Pulse()` from On Clicked · Only While Running (a Hold Action) in Demos: Training station · In a placed model: on the root with Grab Events",
                Needed = "Grabbable Spawner ×2, Interactive Button",
                AlsoIn = Everywhere,
                ManualCheck = "headset only; tracked hands feel nothing",
                Footprint = Footprint.Medium,
                SyncedBudget = 3,
                Build = ctx =>
                {
                    var drill = ctx.Grabbable("Drill", PrimitiveType.Cube, ctx.OnTop(-0.3f, 0.35f), new Vector3(0.06f, 0.06f, 0.18f), ObjectAccent);
                    drill.enableUse = true;
                    var drillVibration = ctx.Add<ToolVibration>(drill.gameObject);
                    drillVibration.whileUsing = true;
                    drillVibration.strength = 0.7f;
                    drillVibration.pulseInterval = 0.08f;

                    var rattle = ctx.Grabbable("Rattle", PrimitiveType.Sphere, ctx.OnTop(0.05f, 0.35f), Vector3.one * 0.08f, Blue);
                    var rattleVibration = ctx.Add<ToolVibration>(rattle.gameObject);
                    rattleVibration.whileUsing = false;
                    rattleVibration.strength = 0.4f;
                    rattleVibration.pulseInterval = 0.4f;

                    IbLabel(ctx, "Drill", ctx.OnTop(-0.3f, 0.2f, -0.025f));
                    IbLabel(ctx, "Rattle", ctx.OnTop(0.05f, 0.2f, -0.025f));

                    // Networked button: every device calls Pulse(), only the device whose hand holds the drill vibrates
                    var pulse = ctx.Button("Pulse", ctx.OnTop(0.3f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Pulse");
                    Wire.Call(pulse.OnClicked, drillVibration.Pulse);
                },
            };
            yield return vibration;

            // --- O-08 Feedback
            var feedback = new DemoSpec
            {
                Id = "o-feedback",
                Feature = "Feedback",
                WhatItDoes = "A Feedback is a ready-made \"yes\" or \"no\": a sound and a colour flash. You need no sound file. Any event can call it. It plays on every device where the event runs.",
                Try = "1. Press Success. 2. Press Fail. 3. Press Coin. 4. Press Thud. 5. Press Reset, then Success right after.",
                Expect = "Plate A flashes green with a chime, red with a buzz — for everyone, because the buttons are shared. Plate B uses other sounds and a long yellow flash. Right after Reset it stays quiet for one second.",
                BuiltWith = "Feedback ×2 — A (defaults), B (Success Sound Coin, Fail Sound Thud, Success Color, Flash Seconds 1) · `PlaySuccess()` / `PlayFail()` from On Clicked · Quiet Seconds 1 after start, join and reset; Min Interval 0.15 · In a placed model: on the part that should flash",
                Needed = "Interactive Button ×4",
                AlsoIn = Everywhere,
                ManualCheck = "sounds in the RAUM app; Success right after Reset stays quiet",
                Footprint = Footprint.Small,
                SyncedBudget = 4,
                Build = ctx =>
                {
                    var plateA = ctx.Shape("Plate A", PrimitiveType.Cube, ctx.OnTop(-0.12f, 0.35f, 0.015f), new Vector3(0.18f, 0.03f, 0.14f), White);
                    var feedbackA = ctx.Add<Feedback>(plateA);
                    var plateB = ctx.Shape("Plate B", PrimitiveType.Cube, ctx.OnTop(0.12f, 0.35f, 0.015f), new Vector3(0.18f, 0.03f, 0.14f), White);
                    var feedbackB = ctx.Add<Feedback>(plateB);
                    feedbackB.successSound = FeedbackSound.Coin;
                    feedbackB.failSound = FeedbackSound.Thud;
                    feedbackB.successColor = new Color(1f, 0.85f, 0.2f);
                    feedbackB.flashSeconds = 1f;
                    IbLabel(ctx, "Plate A", ctx.OnTop(-0.12f, 0.24f, -0.025f));
                    IbLabel(ctx, "Plate B", ctx.OnTop(0.12f, 0.24f, -0.025f));

                    var success = ctx.Button("Success", ctx.OnTop(-0.25f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Success");
                    Wire.Call(success.OnClicked, feedbackA.PlaySuccess);
                    var fail = ctx.Button("Fail", ctx.OnTop(-0.13f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Fail");
                    Wire.Call(fail.OnClicked, feedbackA.PlayFail);
                    var coin = ctx.Button("Coin", ctx.OnTop(-0.01f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Coin");
                    Wire.Call(coin.OnClicked, feedbackB.PlaySuccess);
                    var thud = ctx.Button("Thud", ctx.OnTop(0.11f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Thud");
                    Wire.Call(thud.OnClicked, feedbackB.PlayFail);
                },
            };
            feedback.Check("Plate A counts a success and a fail for everyone")
                .Do(Who.A, "wait", null, "1.2")
                .Do(Who.A, "press", "Success").Expect(Who.Everyone, "Plate A", "feedback:1/0")
                .Do(Who.B, "press", "Fail").Expect(Who.Everyone, "Plate A", "feedback:1/1");
            feedback.Check("Plate B plays its own sounds")
                .Do(Who.A, "press", "Coin").Expect(Who.Everyone, "Plate B", "feedback:1/0")
                .Do(Who.B, "press", "Thud").Expect(Who.Everyone, "Plate B", "feedback:1/1");
            // The runner needs seconds per step, so "Success right after Reset" (Quiet Seconds) is a check by hand
            feedback.Check("Reset clears the counters")
                .Do(Who.A, "press", "Reset", null, 0.5f)
                .Expect(Who.Everyone, "Plate A", "feedback:0/0", 3f).Expect(Who.Everyone, "Plate B", "feedback:0/0", 3f);
            yield return feedback;

            // --- O-09 Interaction Scope
            var scope = new DemoSpec
            {
                Id = "o-interaction-scope",
                Feature = "Interaction Scope",
                WhatItDoes = "An Interaction Scope decides who may use a group of buttons, doors and drawers, and when. It does not hide them. Everyone still sees them move.",
                Try = "1. Press Lamp A. 2. Switch Unlock on. 3. Press Lamp A again. 4. Switch Unlock off. 5. Try the switch on panel 2.",
                Expect = "Nothing happens before Unlock. The Usable light tells you if you may press now. Panel 2 works only for presenters, but everyone sees its lamp.",
                BuiltWith = "Interaction Scope on Panel 1 (Conditions: Button On = Unlock, Reach Shared; End When Not Usable) · Interaction Scope on Panel 2 (Allowed Roles host, admin, owner, support, superadmin) · the Unlock switch stands outside both panels · On Usable / On Not Usable → the Usable light · In a placed model: on the parent of the model's controls",
                Needed = "Interactive Button ×4",
                AlsoIn = Everywhere,
                ManualCheck = "the editor allows every role: join as a guest and try the switch on panel 2",
                Footprint = Footprint.Large,
                SyncedBudget = 4,
                Build = ctx =>
                {
                    ctx.Decor("Panel 1 slab", PrimitiveType.Cube, ctx.OnTop(-0.55f, 0.3f, 0.006f), new Vector3(0.66f, 0.012f, 0.5f), new Color(0.3f, 0.32f, 0.38f));
                    ctx.Decor("Panel 2 slab", PrimitiveType.Cube, ctx.OnTop(0.5f, 0.3f, 0.006f), new Vector3(0.46f, 0.012f, 0.5f), new Color(0.3f, 0.32f, 0.38f));

                    // The Unlock switch stands outside both panels
                    var unlock = ctx.Button("Unlock", ctx.OnTop(-0.02f, 0.12f), InteractiveButtonMode.Toggle, DriverGrey, "Unlock");

                    // Panel 1: two lamp switches, usable only while Unlock is on
                    var panel1 = ctx.Group("Panel 1", ctx.OnTop(-0.55f, 0f));
                    var panel1Scope = ctx.Add<InteractionScope>(panel1.gameObject);
                    panel1Scope.conditions = new[] { new ScopeCondition { kind = ScopeConditionKind.ButtonOn, button = unlock, reach = ScopeConditionReach.Shared } };
                    var lampA = ctx.Button("Lamp A", new Vector3(-0.15f, 0f, 0.12f), InteractiveButtonMode.Toggle, ObjectAccent, "Lamp A", panel1);
                    lampA.activeWhenOn = new[] { ctx.Lamp("A light", ctx.OnTop(-0.7f, 0.3f, 0.1f), Green) };
                    var lampB = ctx.Button("Lamp B", new Vector3(0.15f, 0f, 0.12f), InteractiveButtonMode.Toggle, ObjectAccent, "Lamp B", panel1);
                    lampB.activeWhenOn = new[] { ctx.Lamp("B light", ctx.OnTop(-0.4f, 0.3f, 0.1f), Green) };
                    Wire.SetActive(panel1Scope.OnUsableChanged, ctx.Lamp("Panel 1 usable light", ctx.OnTop(-0.55f, 0.52f, 0.1f), White));

                    // Panel 2: usable only for presenters; its lamp is the same for everyone
                    var panel2 = ctx.Group("Panel 2", ctx.OnTop(0.5f, 0f));
                    var panel2Scope = ctx.Add<InteractionScope>(panel2.gameObject);
                    panel2Scope.allowedRoles = UserRoleFlags.host | UserRoleFlags.admin | UserRoleFlags.owner | UserRoleFlags.support | UserRoleFlags.superadmin;
                    var panel2Switch = ctx.Button("Panel 2 switch", new Vector3(0f, 0f, 0.12f), InteractiveButtonMode.Toggle, ObjectAccent, "Switch", panel2);
                    panel2Switch.activeWhenOn = new[] { ctx.Lamp("Panel 2 light", ctx.OnTop(0.5f, 0.3f, 0.1f), Green) };
                    Wire.SetActive(panel2Scope.OnUsableChanged, ctx.Lamp("Panel 2 usable light", ctx.OnTop(0.5f, 0.52f, 0.1f), White));
                },
            };
            scope.LocalIndicators.Add("Panel 1 usable light");
            scope.LocalIndicators.Add("Panel 2 usable light");
            scope.Check("before Unlock the lamp switch does nothing")
                .Do(Who.A, "press", "Lamp A").Expect(Who.Everyone, "A light", "off").Expect(Who.Everyone, "Panel 1 usable light", "off");
            scope.Check("after Unlock the lamp switch works for everyone")
                .Do(Who.A, "press", "Unlock").Expect(Who.Everyone, "Panel 1 usable light", "on", 3f)
                .Do(Who.A, "press", "Lamp A").Expect(Who.Everyone, "A light", "on");
            scope.Check("locked again: the other person cannot switch Lamp B")
                .Do(Who.A, "press", "Unlock").Expect(Who.Everyone, "Panel 1 usable light", "off", 3f)
                .Do(Who.B, "press", "Lamp B").Expect(Who.Everyone, "B light", "off");
            scope.Check("left unlocked for the late joiner")
                .Do(Who.A, "press", "Unlock").Expect(Who.Everyone, "Panel 1 usable light", "on", 3f);
            yield return scope;

            // --- O-10 Synced Mover
            var mover = new DemoSpec
            {
                Id = "o-synced-mover",
                Feature = "Synced Mover",
                WhatItDoes = "A Synced Mover moves an object between two poses: in and out, closed and open, small and big. The motion plays for everyone. People who come in later see it at its end pose.",
                Try = "1. Switch Open on. 2. Switch Open off. 3. Press Flip two times.",
                Expect = "The drawer slides out and back in half a second, for everyone. The lid turns to its marker and grows a little. At destination lights at the end pose.",
                BuiltWith = "Synced Mover ×2 — Drawer (Position Offset z 0.3, Duration 0.5, Ease Out; `SetAtDestination` from the Toggle's On Changed), Lid (Destination marker, Scale Factor 1.2; `Toggle()` from On Clicked — a step call, never from a state event) · On Reached Destination / Rest → the lights · In a placed model: on the moving part",
                Needed = "Interactive Button ×2",
                AlsoIn = Everywhere,
                Footprint = Footprint.Medium,
                SyncedBudget = 4,
                Build = ctx =>
                {
                    // The drawer cabinet is turned by 180°: its +Z (the offset) points to the visitor
                    ctx.Decor("Drawer cabinet body", PrimitiveType.Cube, ctx.OnTop(-0.38f, 0.42f, 0.08f), new Vector3(0.3f, 0.16f, 0.3f), IbMetal);
                    var cabinet = ctx.Group("Drawer cabinet", ctx.OnTop(-0.38f, 0.42f));
                    cabinet.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    var drawer = ctx.Group("Drawer", new Vector3(0f, 0.08f, 0.15f), cabinet);
                    ctx.Shape("Front", PrimitiveType.Cube, new Vector3(0f, 0f, 0.01f), new Vector3(0.26f, 0.12f, 0.02f), IbWood, drawer);
                    ctx.Shape("Box", PrimitiveType.Cube, new Vector3(0f, -0.01f, -0.13f), new Vector3(0.24f, 0.08f, 0.24f), IbWood, drawer);
                    var drawerMover = ctx.Add<SyncedMover>(drawer.gameObject);
                    drawerMover.positionOffset = new Vector3(0f, 0f, 0.3f);
                    drawerMover.duration = 0.5f;
                    drawerMover.easing = MoverEasing.EaseOut;
                    var drawerLight = ctx.Lamp("Drawer at destination light", ctx.OnTop(-0.38f, 0.42f, 0.195f), Green);
                    Wire.SetActive(drawerMover.OnAtDestinationChanged, drawerLight);

                    var open = ctx.Button("Open", ctx.OnTop(-0.1f, 0.1f), InteractiveButtonMode.Toggle, DriverGrey, "Open");
                    Wire.Call<bool>(open.OnChanged, drawerMover.SetAtDestination);

                    // The lid turns about its back edge to the marker (read once at start) and grows
                    ctx.Decor("Lid cabinet body", PrimitiveType.Cube, ctx.OnTop(0.25f, 0.4f, 0.06f), new Vector3(0.3f, 0.12f, 0.3f), IbMetal);
                    var lid = ctx.Group("Lid", ctx.OnTop(0.25f, 0.55f, 0.12f));
                    ctx.Shape("Lid face", PrimitiveType.Cube, new Vector3(0f, 0.01f, -0.15f), new Vector3(0.3f, 0.02f, 0.3f), ObjectAccent, lid);
                    var marker = ctx.Group("Lid marker", ctx.OnTop(0.25f, 0.55f, 0.12f));
                    marker.localRotation = Quaternion.Euler(70f, 0f, 0f);
                    var lidMover = ctx.Add<SyncedMover>(lid.gameObject);
                    lidMover.destination = marker;
                    lidMover.scaleFactor = Vector3.one * 1.2f;
                    var lidLight = ctx.Lamp("Lid at destination light", ctx.OnTop(0.48f, 0.4f, 0.04f), Green);
                    Wire.SetActive(lidMover.OnAtDestinationChanged, lidLight);

                    var flip = ctx.Button("Flip", ctx.OnTop(0.25f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Flip");
                    Wire.Call(flip.OnClicked, lidMover.Toggle);
                },
            };
            mover.Check("the drawer moves out and back for everyone")
                .Do(Who.A, "press", "Open", null, 0.9f).Expect(Who.Everyone, "Drawer at destination light", "on", 3f)
                .Do(Who.B, "press", "Open", null, 0.9f).Expect(Who.Everyone, "Drawer at destination light", "off", 3f);
            mover.Check("Flip turns the lid to its marker, again: back")
                .Do(Who.A, "press", "Flip", null, 0.9f).Expect(Who.Everyone, "Lid at destination light", "on", 3f)
                .Do(Who.B, "press", "Flip", null, 0.9f).Expect(Who.Everyone, "Lid at destination light", "off", 3f);
            mover.Check("left at the end poses for the late joiner")
                .Do(Who.A, "press", "Open", null, 0.9f).Expect(Who.Everyone, "Drawer at destination light", "on", 3f)
                .Do(Who.A, "press", "Flip", null, 0.9f).Expect(Who.Everyone, "Lid at destination light", "on", 3f);
            yield return mover;

            // --- O-11 Synced Animator
            var animator = new DemoSpec
            {
                Id = "o-synced-animator",
                Feature = "Synced Animator",
                WhatItDoes = "A Synced Animator keeps an Animator's values the same for everyone. Switch a machine on, and people who come in later see it running. A trigger is a one-time effect everyone present sees.",
                Try = "1. Press Run on. 2. Press Jump. 3. Press Run off.",
                Expect = "The wheel spins for everyone, also for people who come in later. Jump makes the machine hop once for everyone here now.",
                BuiltWith = "Synced Animator (Parameters: all; Save With Session) · Run on / off (Button mode): On Clicked → Animator Set Bool `SetValue` (the Synced Animator shares the value; a Button click does not replay for late joiners — the Synced Animator is what they get) · Jump → `SetTrigger(\"jump\")` from On Clicked · In a placed model: on the part with the Animator",
                Needed = "Animator Set Bool (partner), Interactive Button ×3",
                AlsoIn = Everywhere,
                Footprint = Footprint.Medium,
                SyncedBudget = 4,
                Build = ctx =>
                {
                    var machine = ctx.Group("Machine", ctx.OnTop(0.15f, 0.35f));
                    var body = ctx.Group("Body", Vector3.zero, machine);
                    ctx.Shape("Box", PrimitiveType.Cube, new Vector3(0f, 0.06f, 0f), new Vector3(0.24f, 0.12f, 0.2f), IbMetal, body);
                    var wheel = ctx.Group("Wheel", new Vector3(0f, 0.15f, 0f), body);
                    ctx.Shape("Disc", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.18f, 0.01f, 0.18f), ObjectAccent, wheel);
                    ctx.Shape("Bar", PrimitiveType.Cube, new Vector3(0f, 0.015f, 0f), new Vector3(0.16f, 0.02f, 0.03f), White, wheel);

                    var unityAnimator = machine.gameObject.AddComponent<Animator>();
                    unityAnimator.runtimeAnimatorController = DemoAnimators.Controller("SyncedAnimatorMachine",
                        new[] { ("run", AnimatorControllerParameterType.Bool), ("jump", AnimatorControllerParameterType.Trigger) },
                        new[] { ("Idle", (AnimationClip)null), ("Run", DemoAnimators.Spin("Body/Wheel")), ("Hop", DemoAnimators.Hop("Body", 0.08f, 0.5f)) },
                        DemoAnimators.Transition.When("Idle", "Run", "run"),
                        DemoAnimators.Transition.When("Run", "Idle", "run", false),
                        DemoAnimators.Transition.When(null, "Hop", "jump"),
                        DemoAnimators.Transition.After("Hop", "Idle"));

                    var setBool = machine.gameObject.AddComponent<AnimatorSetBool>();
                    var so = new SerializedObject(setBool);
                    so.FindProperty("parameterName").stringValue = "run";
                    so.FindProperty("animator").objectReferenceValue = unityAnimator;
                    so.ApplyModifiedPropertiesWithoutUndo();

                    var synced = ctx.Add<SyncedAnimator>(machine.gameObject);
                    synced.animator = unityAnimator;
                    synced.saveWithSession = true;

                    // Networked off: the call runs once, on the presser's device; the Synced Animator shares the result
                    var on = ctx.Button("Run on", ctx.OnTop(-0.45f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Run on");
                    on.networked = false;
                    Wire.Call(on.OnClicked, setBool.SetValue, true);
                    var off = ctx.Button("Run off", ctx.OnTop(-0.3f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Run off");
                    off.networked = false;
                    Wire.Call(off.OnClicked, setBool.SetValue, false);
                    var jump = ctx.Button("Jump", ctx.OnTop(-0.15f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Jump");
                    jump.networked = false;
                    Wire.Call(jump.OnClicked, synced.SetTrigger, "jump");
                },
            };
            animator.Check("Run on and Run off reach everyone")
                .Do(Who.A, "press", "Run on").Expect(Who.Everyone, "Machine", "param:run=true", 3f)
                .Do(Who.B, "press", "Run off").Expect(Who.Everyone, "Machine", "param:run=false", 3f);
            animator.Check("left running for the late joiner")
                .Do(Who.A, "press", "Run on").Expect(Who.Everyone, "Machine", "param:run=true", 3f);
            yield return animator;

            // --- O-12 Physics preset _PHYS (a pad with a sign and a picture; demo objects follow in phase 2)
            var phys = new DemoSpec
            {
                Id = "o-phys-suffix",
                Feature = "Physics preset _PHYS",
                WhatItDoes = "A placed model can fall, roll and bounce. How it behaves comes from a code in its name: `_PHYS` and a preset. A preset is a ready-made setting like basketball or wood. People switch physics on in the menu.",
                Try = "1. Take the three balls from the Archive. 2. Put them on this pad. 3. Switch physics on in each ball's menu. 4. Throw them.",
                Expect = "The basketball bounces. The block drops and stays. The floating ball floats. Everyone sees the same. No balls yet: this workspace has none in its Archive.",
                BuiltWith = "root names `ball_PHYS1c`, `block_PHYSnL`, `ball_PHYSpC` (one `_`-separated part, case matters, no dot in the name)",
                Needed = "none",
                AlsoIn = "placed model only",
                ManualCheck = "phase 2: place the three demo objects, switch physics on, throw",
                Footprint = Footprint.Floor,
                FloorWidth = 2f,
                FloorDepth = 2f,
                HasReset = false,
                Build = ctx =>
                {
                    ctx.Decor("Pad", PrimitiveType.Cube, new Vector3(0f, 0.01f, 1f), new Vector3(2f, 0.02f, 2f), IbPad);
                    // Three balls drawn on the pad: a basketball, a block and a floating ball
                    ctx.Decor("Picture ball_PHYS1c", PrimitiveType.Cylinder, new Vector3(-0.6f, 0.025f, 1.1f), new Vector3(0.5f, 0.005f, 0.5f), new Color(0.95f, 0.5f, 0.15f));
                    ctx.Decor("Picture block_PHYSnL", PrimitiveType.Cube, new Vector3(0f, 0.025f, 1.1f), new Vector3(0.45f, 0.01f, 0.45f), new Color(0.65f, 0.67f, 0.7f));
                    ctx.Decor("Picture ball_PHYSpC", PrimitiveType.Cylinder, new Vector3(0.6f, 0.025f, 1.1f), new Vector3(0.5f, 0.005f, 0.5f), new Color(0.45f, 0.75f, 1f));
                    IbFloorText(ctx, "ball_PHYS1c", new Vector3(-0.6f, 0.03f, 0.55f));
                    IbFloorText(ctx, "block_PHYSnL", new Vector3(0f, 0.03f, 0.55f));
                    IbFloorText(ctx, "ball_PHYSpC", new Vector3(0.6f, 0.03f, 0.55f));
                },
            };
            yield return phys;

            // --- O-13 Magnetic snap _SNAP (a pad with a 2 m wall and a small table; demo objects follow in phase 2)
            var snap = new DemoSpec
            {
                Id = "o-snap-suffix",
                Feature = "Magnetic snap _SNAP",
                WhatItDoes = "A placed model can stick to the surface you hold it against: a floor, a table, a wall. The side that sticks comes from its name: `_SNAP` and an axis. Everyone sees the snap.",
                Try = "1. Take the three models from the Archive. 2. Hold the pin against the wall. 3. Put the lamp on the table. 4. Hold the hook under the table top.",
                Expect = "Near the surface a thin line appears, the snap ray. Closer, the model snaps and sits flat. Pull it 8 cm away to take it off.",
                BuiltWith = "root names `pin_SNAP-Z` (back), `lamp_SNAP-Y` (underside), `hook_SNAP+Y` (top) · snaps to any collider, triggers included — sensors near a snap target need the tag `Unsnappable`; the snap raises no SDK event; a Hold button with Trigger Object Names reacts",
                Needed = "none",
                AlsoIn = "placed model only",
                ManualCheck = "phase 2: place the three demo objects and hold them against the wall and the table",
                Footprint = Footprint.Floor,
                FloorWidth = 2f,
                FloorDepth = 2f,
                HasReset = false,
                Build = ctx =>
                {
                    ctx.Decor("Pad", PrimitiveType.Cube, new Vector3(0f, 0.01f, 1f), new Vector3(2f, 0.02f, 2f), IbPad);
                    // The wall (2 m wide, 2 m high) and the table keep solid colliders
                    ctx.Decor("Snap wall", PrimitiveType.Cube, new Vector3(0f, 1f, 1.95f), new Vector3(2f, 2f, 0.1f), new Color(0.82f, 0.82f, 0.8f), solid: true);
                    ctx.Decor("Snap table top", PrimitiveType.Cube, new Vector3(0.5f, 0.75f, 0.9f), new Vector3(0.9f, 0.04f, 0.5f), IbWood, solid: true);
                    ctx.Decor("Snap table leg left", PrimitiveType.Cube, new Vector3(0.1f, 0.365f, 0.9f), new Vector3(0.05f, 0.73f, 0.45f), IbMetal, solid: true);
                    ctx.Decor("Snap table leg right", PrimitiveType.Cube, new Vector3(0.9f, 0.365f, 0.9f), new Vector3(0.05f, 0.73f, 0.45f), IbMetal, solid: true);
                    IbFloorText(ctx, "pin_SNAP-Z", new Vector3(-0.6f, 0.03f, 1.6f));
                    IbFloorText(ctx, "lamp_SNAP-Y", new Vector3(0.5f, 0.03f, 0.45f));
                    IbFloorText(ctx, "hook_SNAP+Y", new Vector3(0.5f, 0.03f, 0.2f));
                },
            };
            yield return snap;
        }
    }
}
