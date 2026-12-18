using System.Collections.Generic;
using _App.Scripts.VR.Interaction;
using Raum.Sdk;
using UnityEngine;

namespace RaumSdkTest.Demo
{
    public static partial class DemoCatalog
    {
        // Chunk C1 owns this file (O-01 … O-06). Copied and adapted from the Showroom's light-switch, doors-and-drawers,
        // height-table, grab-and-use and shooting-gallery (ring + plate parts only).
        private static readonly Color IaWood = new Color(0.6f, 0.45f, 0.3f);
        private static readonly Color IaMetal = new Color(0.5f, 0.52f, 0.56f);
        private static readonly Color IaHandle = new Color(0.15f, 0.6f, 0.9f);

        /// <summary>A shape that keeps a solid box collider (handles, leaves, plates).</summary>
        private static GameObject IaSolid(DemoStationBuilder ctx, string name, Vector3 localPosition, Vector3 scale, Color color, Transform parent = null)
        {
            var go = ctx.Shape(name, PrimitiveType.Cube, localPosition, scale, color, parent);
            go.AddComponent<BoxCollider>();
            return go;
        }

        /// <summary>
        /// A small label for a thing without a button (a grabbable, a plate): upright just above the plinth top (or at the
        /// given height), in front of the thing. Named "… label caption": the budget counts it as a static text.
        /// </summary>
        private static void IaLabel(DemoStationBuilder ctx, string text, Vector3 anchorPosition)
        {
            var anchor = ctx.Group(text + " label", anchorPosition);
            ctx.Caption(anchor, text);
        }

        private static ParticleSystem IaSparks(DemoStationBuilder ctx, Transform parent)
        {
            var spark = ctx.Add<ParticleSystem>(ctx.Group("Sparks", Vector3.zero, parent).gameObject);
            spark.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = spark.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startSpeed = 1.5f;
            main.startLifetime = 0.5f;
            main.startSize = 0.03f;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = spark.emission;
            emission.rateOverTime = 0f;
            var shape = spark.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.02f;
            spark.GetComponent<ParticleSystemRenderer>().sharedMaterial = DemoKit.Material(DemoKit.ColorName("Spark Light", Amber), Amber, true);
            return spark;
        }

        [DemoGroup(DemoArea.Object, "Interact", 1)]
        private static IEnumerable<DemoSpec> InteractA()
        {
            // --- O-01 Interactive Button
            var button = new DemoSpec
            {
                Id = "o-interactive-button",
                Feature = "Interactive Button",
                WhatItDoes = "An Interactive Button is a button, switch or hold-button on your object. A press counts once for everyone. A switch keeps its state for people who come in later.",
                Try = "1. Press Switch two times. 2. Hold the Hold button. 3. Press Click. 4. Put the key on the sensor plate. 5. Press Only me.",
                Expect = "Switch lights lamp 1 for everyone. Hold keeps lamp 2 on. Pressed shows a press. The key lights lamp 4. Only me lights lamp 5 for you.",
                BuiltWith = "Interactive Button ×6 — Toggle + Active When On; Hold + Active When On; Button (On Press Started / On Clicked → the Pressed light); Hold with Hands Press off + Trigger Tags `demo-key` (the key: a Grabbable Spawner model with a Tag Component); Toggle with Networked off (its state stays on the presser's device); Toggle with Allowed Roles host, admin, owner, support, superadmin + When Role Not Allowed Hide · In a placed model: on any part; a collider with Is Trigger",
                Needed = "Grabbable Spawner, Tag Component",
                AlsoIn = Everywhere,
                ManualCheck = "a hand does not press the sensor; a guest does not see Presenter only",
                Footprint = Footprint.Wide,
                SyncedBudget = 7,
                Build = ctx =>
                {
                    var xs = new[] { -1.25f, -0.75f, -0.25f, 0.25f, 0.75f, 1.25f };
                    GameObject LampAt(string name, float x) => ctx.Lamp(name, ctx.OnTop(x, 0.3f, 0.1f), Green);

                    // 1 Switch: a Toggle, shared state (kept for people who come in later)
                    var toggle = ctx.Button("Switch", ctx.OnTop(xs[0], 0.12f), InteractiveButtonMode.Toggle, ObjectAccent, "Switch");
                    toggle.activeWhenOn = new[] { LampAt("Lamp 1 light", xs[0]) };

                    // 2 Hold: on while held
                    var hold = ctx.Button("Hold", ctx.OnTop(xs[1], 0.12f), InteractiveButtonMode.Hold, ObjectAccent, "Hold");
                    hold.activeWhenOn = new[] { LampAt("Lamp 2 light", xs[1]) };

                    // 3 Click: a Button, On Press Started → the light on, On Clicked → off
                    var click = ctx.Button("Click", ctx.OnTop(xs[2], 0.12f), InteractiveButtonMode.Button, ObjectAccent, "Click");
                    var pressed = LampAt("Pressed light", xs[2]);
                    Wire.SetActive(click.OnPressStarted, pressed, true);
                    Wire.SetActive(click.OnClicked, pressed, false);

                    // 4 Sensor: pressed by the key (tag demo-key), not by a hand
                    var sensor = ctx.Button("Sensor", ctx.OnTop(xs[3], 0.12f), InteractiveButtonMode.Hold, ObjectAccent, "Sensor");
                    sensor.transform.localScale = new Vector3(0.12f, 0.05f, 0.12f);
                    sensor.triggerTags = new[] { "demo-key" };
                    sensor.handsPress = false;
                    sensor.triggerObjectNames = new[] { "DemoKey" }; // fallback for apps before 2026-10-08
                    sensor.activeWhenOn = new[] { LampAt("Lamp 4 light", xs[3]) };

                    var key = ctx.Grabbable("Key", PrimitiveType.Cube, ctx.OnTop(xs[3], 0.5f), Vector3.one * 0.05f, Amber);
                    var keyTrigger = new GameObject("DemoKey");
                    keyTrigger.transform.SetParent(key.transform.GetChild(0), false);
                    keyTrigger.transform.localPosition = Vector3.zero;
                    keyTrigger.transform.localScale = new Vector3(1.4f, 1.2f, 1.4f);
                    keyTrigger.AddComponent<BoxCollider>().isTrigger = true;
                    DemoKit.SetTags(keyTrigger, "demo-key");
                    ctx.Group("Key on sensor", ctx.OnTop(xs[3], 0.12f, 0.04f));
                    ctx.Group("Key rest", ctx.OnTop(xs[3], 0.5f, 0.03f));
                    IaLabel(ctx, "Key", ctx.OnTop(xs[3], 0.4f, -0.025f));

                    // 5 Only me: a Toggle whose state stays on this device
                    var onlyMe = ctx.Button("Only me", ctx.OnTop(xs[4], 0.12f), InteractiveButtonMode.Toggle, ObjectAccent, "Only me");
                    onlyMe.networked = false;
                    onlyMe.activeWhenOn = new[] { LampAt("Lamp 5 light", xs[4]) };

                    // 6 Presenter only: a Toggle for presenters; the others do not see it (its lamp is shared)
                    var presenter = ctx.Button("Presenter only", ctx.OnTop(xs[5], 0.12f), InteractiveButtonMode.Toggle, ObjectAccent, "Presenter only");
                    presenter.allowedRoles = UserRoleFlags.host | UserRoleFlags.admin | UserRoleFlags.owner | UserRoleFlags.support | UserRoleFlags.superadmin;
                    presenter.whenRoleNotAllowed = RoleDeniedBehavior.Hide;
                    presenter.activeWhenOn = new[] { LampAt("Lamp 6 light", xs[5]) };
                },
            };
            button.LocalIndicators.Add("Lamp 5 light");
            button.Check("the switch is on for everyone, again: off")
                .Do(Who.A, "press", "Switch").Expect(Who.Everyone, "Lamp 1 light", "on")
                .Do(Who.B, "press", "Switch").Expect(Who.Everyone, "Lamp 1 light", "off");
            button.Check("the hold button is on while held")
                .Do(Who.A, "down", "Hold").Expect(Who.Everyone, "Lamp 2 light", "on")
                .Do(Who.A, "up").Expect(Who.Everyone, "Lamp 2 light", "off");
            button.Check("the click button shows a press")
                .Do(Who.A, "down", "Click").Expect(Who.Everyone, "Pressed light", "on")
                .Do(Who.A, "up").Expect(Who.Everyone, "Pressed light", "off");
            button.Check("the key presses the sensor, a hand does not")
                .Do(Who.A, "press", "Sensor").Expect(Who.Everyone, "Lamp 4 light", "off")
                .Do(Who.A, "move", "Key", "Key on sensor", 0.6f).Expect(Who.Everyone, "Lamp 4 light", "on")
                .Do(Who.A, "move", "Key", "Key rest", 0.6f).Expect(Who.Everyone, "Lamp 4 light", "off");
            button.Check("only me: lit for the presser, dark for the other person").OnlyWithTwo()
                .Do(Who.A, "press", "Only me").Expect(Who.A, "Lamp 5 light", "on").Expect(Who.B, "Lamp 5 light", "off");
            button.Check("left on for the late joiner")
                .Do(Who.A, "press", "Switch").Expect(Who.Everyone, "Lamp 1 light", "on");
            yield return button;

            // --- O-02 Interactive Hinge
            var hinge = new DemoSpec
            {
                Id = "o-interactive-hinge",
                Feature = "Interactive Hinge",
                WhatItDoes = "An Interactive Hinge is a door, flap or lid that turns around one edge. People open it by hand or by button. A lever can spring back.",
                Try = "1. Swing the door by its handle. 2. Press the button next to the flap. 3. Pull the lever down. 4. Let the lever go.",
                Expect = "The door stays where you let it go. Open lights past 15 degrees. The flap swings by itself. The lever returns to 0.",
                BuiltWith = "Interactive Hinge ×3 — Door (Axis Y, Min 0 / Max 100, Open Threshold 15, Momentum), Flap (Axis X, −90 … 0, Operated By Button, Open/Close Button, Swing Speed 60), Lever (Axis X, 0 … 78, Return On Release, Swing Speed 40) · On Opened / On Closed → the Open light, On Angle Changed → Value Display · the hinge object's pivot sits at the hinge; the moving part is its child · In a placed model: see the handle pitfall (Ignore Grab Collider, O-33)",
                Needed = "Interactive Button, Value Display",
                AlsoIn = Everywhere,
                ManualCheck = "swing by hand in the headset",
                Footprint = Footprint.Wide,
                SyncedBudget = 4,
                Build = ctx =>
                {
                    // Door: turned by hand, the leaf is the hinge's child (pivot at the hinge edge)
                    ctx.Decor("Door cabinet body", PrimitiveType.Cube, ctx.OnTop(-1.15f, 0.4f, 0.16f), new Vector3(0.46f, 0.32f, 0.32f), IaMetal);
                    var door = ctx.Add<InteractiveHinge>(ctx.Group("Door", ctx.OnTop(-1.37f, 0.25f)).gameObject);
                    door.axis = HingeAxis.Y;
                    door.minAngle = 0f;
                    door.maxAngle = 100f;
                    door.openThreshold = 15f;
                    IaSolid(ctx, "Leaf", new Vector3(0.22f, 0.16f, -0.012f), new Vector3(0.42f, 0.3f, 0.02f), IaWood, door.transform);
                    IaSolid(ctx, "Handle", new Vector3(0.38f, 0.16f, -0.04f), new Vector3(0.03f, 0.12f, 0.03f), IaHandle, door.transform);
                    var openLight = ctx.Light("Open light", ctx.OnTop(-1.15f, 0.4f, 0.42f), Amber);
                    Wire.SetActive(door.OnOpened, openLight, true);
                    Wire.SetActive(door.OnClosed, openLight, false);
                    var angle = ctx.Readout("Door angle", ctx.OnTop(-1.15f, 0.4f, 0.6f), "Door angle: ");
                    Wire.Call<float>(door.OnAngleChanged, angle.SetNumber);

                    // Flap: hinged at its front edge, opened by a button (the leaf lifts to −90°)
                    ctx.Decor("Flap box body", PrimitiveType.Cube, ctx.OnTop(-0.35f, 0.45f, 0.08f), new Vector3(0.4f, 0.16f, 0.3f), IaMetal);
                    var flapButton = ctx.Button("Flap button", ctx.OnTop(-0.35f, 0.12f), InteractiveButtonMode.Button, DriverGrey, "Open / close");
                    var flap = ctx.Add<InteractiveHinge>(ctx.Group("Flap", ctx.OnTop(-0.35f, 0.3f, 0.16f)).gameObject);
                    flap.axis = HingeAxis.X;
                    flap.minAngle = -90f;
                    flap.maxAngle = 0f;
                    flap.operatedBy = HingeOperation.Button;
                    flap.openCloseButton = flapButton;
                    flap.swingSpeed = 60f;
                    IaSolid(ctx, "Leaf", new Vector3(0f, 0.01f, 0.15f), new Vector3(0.4f, 0.02f, 0.3f), IaWood, flap.transform);

                    // Lever: an arm on a stand, pulled down, springs back to 0
                    ctx.Decor("Lever stand", PrimitiveType.Cylinder, ctx.OnTop(0.55f, 0.35f, 0.12f), new Vector3(0.04f, 0.12f, 0.04f), IaMetal);
                    var lever = ctx.Add<InteractiveHinge>(ctx.Group("Lever", ctx.OnTop(0.55f, 0.35f, 0.25f)).gameObject);
                    lever.axis = HingeAxis.X;
                    lever.minAngle = 0f;
                    lever.maxAngle = 78f;
                    lever.returnOnRelease = true;
                    lever.swingSpeed = 40f;
                    IaSolid(ctx, "Arm", new Vector3(0f, 0f, 0.1f), new Vector3(0.03f, 0.03f, 0.22f), IaMetal, lever.transform);
                    IaSolid(ctx, "Knob", new Vector3(0f, 0f, 0.22f), Vector3.one * 0.06f, IaHandle, lever.transform);
                },
            };
            hinge.Check("the door follows the hand, the Open light and the angle follow the door")
                .Do(Who.A, "swing", "Door", "60").Expect(Who.Everyone, "Door", "angle:60", 3f).Expect(Who.Everyone, "Open light", "on")
                .Do(Who.B, "swing", "Door", "0").Expect(Who.Everyone, "Door", "angle:0", 3f).Expect(Who.Everyone, "Open light", "off");
            hinge.Check("the button swings the flap open and shut for everyone")
                .Do(Who.A, "press", "Flap button", null, 1.8f).Expect(Who.Everyone, "Flap", "angle:-90", 3f)
                .Do(Who.B, "press", "Flap button", null, 1.8f).Expect(Who.Everyone, "Flap", "angle:0", 3f);
            hinge.Check("the lever springs back when let go")
                .Do(Who.A, "swing", "Lever", "70").Do(Who.A, "wait", null, "4").Expect(Who.Everyone, "Lever", "angle:0", 6f);
            hinge.Check("left open for the late joiner")
                .Do(Who.A, "swing", "Door", "60").Expect(Who.Everyone, "Door", "angle:60", 3f);
            yield return hinge;

            // --- O-03 Interactive Slide
            var slide = new DemoSpec
            {
                Id = "o-interactive-slide",
                Feature = "Interactive Slide",
                WhatItDoes = "An Interactive Slide is a drawer, a tray or a table top that slides along one straight line. It stops at both ends. One person at a time can hold it. Buttons can move it too.",
                Try = "1. Pull the drawer out by its handle. 2. Let go. 3. Push it closed. 4. Press Up under the table. 5. Press Down.",
                Expect = "The drawer stays where you let it go, for everyone. Closed lights when it is pushed in. The table top rises and sinks slowly.",
                BuiltWith = "Interactive Slide ×2 — Drawer (on the fixed guide; Axis Z; Min 0 / Max 0.3; Grab Colliders = handle), Height table (Axis Y; −0.1 … 0.1; Grab Colliders; Move Speed 0.1; Up / Down → `SetNormalized(1 / 0)`) · On At Min Changed → the Closed light, On Position Changed → Value Display · In a placed model: Keep Grab When Moved for a slide on a held model",
                Needed = "Interactive Button ×2 (Up, Down), Value Display",
                AlsoIn = Everywhere,
                ManualCheck = "slide by hand",
                Footprint = Footprint.Wide,
                SyncedBudget = 4,
                Build = ctx =>
                {
                    // Drawer: the guide stays on the cabinet, turned so that its +Z (the pull) points to the visitor
                    ctx.Decor("Drawer cabinet body", PrimitiveType.Cube, ctx.OnTop(-0.95f, 0.42f, 0.16f), new Vector3(0.46f, 0.32f, 0.32f), IaMetal);
                    var drawer = ctx.Add<InteractiveSlide>(ctx.Group("Drawer", ctx.OnTop(-0.95f, 0.26f, 0.16f)).gameObject);
                    drawer.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    drawer.axis = SlideAxis.Z;
                    drawer.minPosition = 0f;
                    drawer.maxPosition = 0.3f;
                    ctx.Shape("Front", PrimitiveType.Cube, new Vector3(0f, 0f, 0.01f), new Vector3(0.42f, 0.14f, 0.02f), IaWood, drawer.transform);
                    ctx.Shape("Box", PrimitiveType.Cube, new Vector3(0f, -0.02f, -0.13f), new Vector3(0.38f, 0.08f, 0.26f), IaWood, drawer.transform);
                    var drawerHandle = IaSolid(ctx, "Handle", new Vector3(0f, 0f, 0.04f), new Vector3(0.16f, 0.03f, 0.03f), IaHandle, drawer.transform);
                    drawer.grabColliders = new[] { drawerHandle.GetComponent<Collider>() };
                    var closed = ctx.Light("Closed light", ctx.OnTop(-0.95f, 0.42f, 0.42f), Green, on: true);
                    Wire.SetActive(drawer.OnAtMinChanged, closed);
                    var pulled = ctx.Readout("Pulled out", ctx.OnTop(-0.95f, 0.42f, 0.6f), "Pulled out: ", "0.00");
                    Wire.Call<float>(drawer.OnPositionChanged, pulled.SetNumber);

                    // Height table: a fixed foot and leg, the top (with its column and handle) slides on Y
                    ctx.Decor("Table foot", PrimitiveType.Cube, ctx.OnTop(0.65f, 0.45f, 0.02f), new Vector3(0.5f, 0.04f, 0.36f), IaMetal);
                    ctx.Decor("Table leg", PrimitiveType.Cube, ctx.OnTop(0.65f, 0.45f, 0.17f), new Vector3(0.1f, 0.26f, 0.1f), IaMetal);
                    var table = ctx.Add<InteractiveSlide>(ctx.Group("Table", ctx.OnTop(0.65f, 0.45f, 0.42f)).gameObject);
                    table.axis = SlideAxis.Y;
                    table.minPosition = -0.1f;
                    table.maxPosition = 0.1f;
                    table.moveSpeed = 0.1f;
                    IaSolid(ctx, "Table top", Vector3.zero, new Vector3(0.5f, 0.03f, 0.3f), IaWood, table.transform);
                    ctx.Shape("Column", PrimitiveType.Cube, new Vector3(0f, -0.14f, 0f), new Vector3(0.06f, 0.26f, 0.06f), IaMetal, table.transform);
                    var tableHandle = IaSolid(ctx, "Handle", new Vector3(0f, -0.04f, -0.18f), new Vector3(0.24f, 0.03f, 0.03f), IaHandle, table.transform);
                    table.grabColliders = new[] { tableHandle.GetComponent<Collider>() };
                    var up = ctx.Button("Up", ctx.OnTop(0.3f, 0.12f), InteractiveButtonMode.Button, DriverGrey, "Up");
                    Wire.Call(up.OnClicked, table.SetNormalized, 1f);
                    var down = ctx.Button("Down", ctx.OnTop(0.46f, 0.12f), InteractiveButtonMode.Button, DriverGrey, "Down");
                    Wire.Call(down.OnClicked, table.SetNormalized, 0f);
                },
            };
            slide.Check("the drawer stays where it is let go, Closed follows")
                .Do(Who.A, "slide", "Drawer", "0.2").Expect(Who.Everyone, "Drawer", "position:0.2", 3f).Expect(Who.Everyone, "Closed light", "off")
                .Do(Who.B, "slide", "Drawer", "0").Expect(Who.Everyone, "Drawer", "position:0", 3f).Expect(Who.Everyone, "Closed light", "on");
            slide.Check("Up and Down move the table top slowly")
                .Do(Who.A, "press", "Up", null, 2.5f).Expect(Who.Everyone, "Table", "position:0.1", 4f)
                .Do(Who.A, "press", "Down", null, 2.5f).Expect(Who.Everyone, "Table", "position:-0.1", 4f);
            slide.Check("left pulled out for the late joiner")
                .Do(Who.A, "slide", "Drawer", "0.2").Expect(Who.Everyone, "Drawer", "position:0.2", 3f);
            yield return slide;

            // --- O-04 Grabbable Spawner
            var spawner = new DemoSpec
            {
                Id = "o-grabbable-spawner",
                Feature = "Grabbable Spawner",
                WhatItDoes = "A Grabbable Spawner makes your model something people can pick up. Everyone sees where the thing is now, also people who come in later. Things you let go stay where they are.",
                Try = "1. Pick up the grey sample. 2. Hand it to another person. 3. Hold the big cube with two hands and pull them apart. 4. Pick up the torch and pull the trigger. 5. Press Back.",
                Expect = "Everyone sees the sample move and the cube grow. The torch light shows only on your device. Back puts all three things on the plinth.",
                BuiltWith = "Grabbable Spawner ×3 — Sample (default), Big (Allow Scaling), Torch (Enable Use; On Use Started / Stopped → the light's SetActive — these events run only on the holder's device; call a synced thing from them to reach everyone, see Demos: Games / Trigger tool) · Back → `ResetPosition()` ×3 · In a placed model: the model is grabbable by itself — use Grab Events (O-05)",
                Needed = "none",
                AlsoIn = "location, add-on (in a placed model use Grab Events)",
                ManualCheck = "hand-over between two people; the holder leaves the session",
                Footprint = Footprint.Medium,
                SyncedBudget = 4,
                Build = ctx =>
                {
                    // Scaling is off on the sample and the torch so that only Big shows what Allow Scaling does
                    var sample = ctx.Grabbable("Sample", PrimitiveType.Cube, ctx.OnTop(-0.42f, 0.3f), Vector3.one * 0.08f, new Color(0.7f, 0.72f, 0.75f));
                    sample.allowScaling = false;
                    var big = ctx.Grabbable("Big", PrimitiveType.Cube, ctx.OnTop(-0.08f, 0.3f), Vector3.one * 0.12f, ObjectAccent);
                    big.allowScaling = true;
                    var torch = ctx.Grabbable("Torch", PrimitiveType.Cylinder, ctx.OnTop(0.22f, 0.3f), new Vector3(0.035f, 0.07f, 0.035f), Blue);
                    torch.allowScaling = false;
                    torch.enableUse = true;
                    // A lamp on the plinth (a light under the model would leave the station when the spawner adopts the model); only the holder switches it
                    var torchLight = ctx.Lamp("Torch in use light", ctx.OnTop(0.22f, 0.45f, 0.1f), Amber);
                    Wire.SetActive(torch.OnUseStarted, torchLight, true);
                    Wire.SetActive(torch.OnUseStopped, torchLight, false);

                    IaLabel(ctx, "Sample", ctx.OnTop(-0.42f, 0.14f, -0.025f));
                    IaLabel(ctx, "Big", ctx.OnTop(-0.08f, 0.14f, -0.025f));
                    IaLabel(ctx, "Torch", ctx.OnTop(0.22f, 0.14f, -0.025f));

                    var back = ctx.Button("Back", ctx.OnTop(0.38f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Back");
                    Wire.Call(back.OnClicked, sample.ResetPosition);
                    Wire.Call(back.OnClicked, big.ResetPosition);
                    Wire.Call(back.OnClicked, torch.ResetPosition);
                },
            };
            spawner.LocalIndicators.Add("Torch in use light");
            spawner.Check("the sample can be picked up, it comes back with Back")
                .Do(Who.A, "grab", "Sample")
                .Do(Who.A, "move", "Sample", "Torch label").Do(Who.A, "release", "Sample")
                .Do(Who.A, "press", "Back", null, 0.8f).Expect(Who.Everyone, "Sample", "grabbable");
            spawner.Check("the torch light shows only for the person who uses the torch")
                .Do(Who.A, "grab", "Torch").Do(Who.A, "use", "Torch")
                .Expect(Who.A, "Torch in use light", "on").Expect(Who.B, "Torch in use light", "off")
                .Do(Who.A, "unuse", "Torch").Expect(Who.A, "Torch in use light", "off")
                .Do(Who.A, "release", "Torch");
            yield return spawner;

            // --- O-05 Grab Events
            var events = new DemoSpec
            {
                Id = "o-grab-events",
                Feature = "Grab Events",
                WhatItDoes = "Grab Events tell you when people pick up or use a placed model. A model from the library is grabbable by itself. Held is the same for everyone. Grabbed and used happen only on the holder's device.",
                Try = "1. Pick up the scanner. 2. Pull the trigger. 3. Hand it to another person.",
                Expect = "Held is on for everyone while anyone holds it. You hold it and Using show only on your device. To show a use to everyone, call a shared thing from it.",
                BuiltWith = "Grab Events (Enable Use) on the model's root · On Held Changed → the Held light (state, every device), On Grabbed / On Released → You hold it, On Use Started / On Use Stopped → Using (holder's device) · In a placed model: on the root; here below a Grabbable Spawner",
                Needed = "Grabbable Spawner",
                AlsoIn = "a location below a Grabbable Spawner",
                Footprint = Footprint.Medium,
                SyncedBudget = 2,
                Build = ctx =>
                {
                    var scanner = ctx.Grabbable("Scanner", PrimitiveType.Cube, ctx.OnTop(-0.35f, 0.3f), new Vector3(0.05f, 0.05f, 0.16f), ObjectAccent);
                    scanner.enableUse = true;
                    var grabEvents = ctx.Add<GrabEvents>(scanner.transform.GetChild(0).gameObject);
                    grabEvents.enableUse = true;
                    IaLabel(ctx, "Scanner", ctx.OnTop(-0.35f, 0.14f, -0.025f));

                    var held = ctx.Lamp("Held light", ctx.OnTop(0.0f, 0.35f, 0.1f), Green);
                    Wire.SetActive(grabEvents.OnHeldChanged, held);
                    var mine = ctx.Lamp("You hold it light", ctx.OnTop(0.22f, 0.35f, 0.1f), Green);
                    Wire.SetActive(grabEvents.OnGrabbed, mine, true);
                    Wire.SetActive(grabEvents.OnReleased, mine, false);
                    var using_ = ctx.Lamp("Using light", ctx.OnTop(0.44f, 0.35f, 0.1f), Green);
                    Wire.SetActive(grabEvents.OnUseStarted, using_, true);
                    Wire.SetActive(grabEvents.OnUseStopped, using_, false);
                },
            };
            events.LocalIndicators.Add("You hold it light");
            events.LocalIndicators.Add("Using light");
            events.Check("held for everyone, grabbed and used only for the holder")
                .Do(Who.A, "grab", "Scanner").Expect(Who.Everyone, "Held light", "on")
                .Expect(Who.A, "You hold it light", "on").Expect(Who.B, "You hold it light", "off")
                .Do(Who.A, "use", "Scanner").Expect(Who.A, "Using light", "on").Expect(Who.B, "Using light", "off")
                .Do(Who.A, "unuse", "Scanner").Expect(Who.A, "Using light", "off")
                .Do(Who.A, "release", "Scanner").Expect(Who.Everyone, "Held light", "off");
            events.Check("held for the late joiner")
                .Do(Who.B, "grab", "Scanner").Expect(Who.Everyone, "Held light", "on");
            yield return events;

            // --- O-06 Hit Target and Hit Source
            var hit = new DemoSpec
            {
                Id = "o-hit-target-and-hit-source",
                Feature = "Hit Target and Hit Source",
                WhatItDoes = "A Hit Source hits: a blaster, a ball. A Hit Target can be hit. The shooter's device decides. The target counts hits for everyone.",
                Try = "1. Pick up the blaster and shoot the plate. 2. Shoot past the plate. 3. Drop the ball through the ring from above. 4. Push the ball up through the ring. 5. Press Reset count.",
                Expect = "Hits counts for everyone. Hit! and Miss show only on your device. The ring counts only from above. Reset count sets both to 0.",
                BuiltWith = "Hit Source ×2 — Ray (Shoot On Use; Muzzle; Range 10; Radius 0.02; Cooldown 0.3), Contact (Min Speed 0.5) · Hit Target ×2 — Plate (This Object; Effect Point), Ring (This Object; Direction Check From Above) · On Hit Count Changed → Value Display, On Hit Effect → particles (every device), On Shot / On Scored / On Missed → the holder's lights · `ResetCount()` · Targets People works in a location, an add-on or a display scene — Demos / Laser tag (phase 2) · In a placed model: on the tool's model with Grab Events; This Object targets work in a model",
                Needed = "Grabbable Spawner ×2, Value Display ×2, Interactive Button",
                AlsoIn = "location, add-on, placed model, display scene (targets People: not in a placed model or a prefab on a display)",
                ManualCheck = "shoot and drop the ball by hand; the hit decision is made on the shooter's device",
                Footprint = Footprint.Floor,
                FloorWidth = 6f,
                FloorDepth = 4f,
                SyncedBudget = 5,
                Build = ctx =>
                {
                    // The blaster on a stand at hand height, facing the plate 2 m away
                    ctx.Decor("Blaster stand", PrimitiveType.Cube, new Vector3(-1.6f, 0.5f, 0.9f), new Vector3(0.16f, 1f, 0.16f), IaMetal, solid: true);
                    var blaster = ctx.Grabbable("Blaster", PrimitiveType.Cube, new Vector3(-1.6f, 1.0f, 0.9f), new Vector3(0.05f, 0.08f, 0.2f), ObjectAccent);
                    blaster.enableUse = true;
                    var blasterModel = blaster.transform.GetChild(0);
                    var blasterSource = ctx.Add<HitSource>(blasterModel.gameObject);
                    blasterSource.mode = HitSourceMode.Ray;
                    blasterSource.shootOnUse = true;
                    blasterSource.muzzle = ctx.Group("Muzzle", new Vector3(0f, 0f, 0.55f), blasterModel);
                    blasterSource.range = 10f;
                    blasterSource.radius = 0.02f;
                    blasterSource.cooldown = 0.3f;
                    IaLabel(ctx, "Blaster", new Vector3(-1.6f, 0.84f, 0.83f));

                    // The holder's lights on a board beside the blaster
                    ctx.Decor("Light board post", PrimitiveType.Cube, new Vector3(-2.4f, 0.45f, 1.2f), new Vector3(0.06f, 0.9f, 0.06f), IaMetal);
                    ctx.Decor("Light board", PrimitiveType.Cube, new Vector3(-2.4f, 1.3f, 1.23f), new Vector3(0.42f, 0.8f, 0.03f), new Color(0.13f, 0.14f, 0.17f));
                    var shot = ctx.Lamp("Shot light", new Vector3(-2.4f, 1.5f, 1.17f), Amber);
                    var hitLamp = ctx.Lamp("Hit! light", new Vector3(-2.4f, 1.3f, 1.17f), Green);
                    var miss = ctx.Lamp("Miss light", new Vector3(-2.4f, 1.1f, 1.17f), Red);
                    Wire.SetActive(blasterSource.OnShot, shot, true);
                    Wire.SetActive(blasterSource.OnScored, hitLamp, true);
                    Wire.SetActive(blasterSource.OnMissed, miss, true);
                    Wire.SetActive(blaster.OnUseStopped, shot, false);
                    Wire.SetActive(blaster.OnUseStopped, hitLamp, false);
                    Wire.SetActive(blaster.OnUseStopped, miss, false);

                    // The plate: a Hit Target with an effect point and a spark burst
                    ctx.Decor("Plate post", PrimitiveType.Cube, new Vector3(-1.6f, 0.47f, 3.1f), new Vector3(0.06f, 0.94f, 0.06f), IaMetal);
                    var plateGroup = ctx.Group("Plate", new Vector3(-1.6f, 1.2f, 3.0f));
                    var plate = ctx.Add<HitTarget>(plateGroup.gameObject);
                    IaSolid(ctx, "Plate face", Vector3.zero, new Vector3(0.5f, 0.5f, 0.04f), Amber, plateGroup);
                    var effectPoint = ctx.Group("Effect point", new Vector3(0f, 0f, -0.03f), plateGroup);
                    plate.effectPoint = effectPoint;
                    var sparks = IaSparks(ctx, effectPoint);
                    Wire.Call(plate.OnHitEffect, sparks.Emit, 20);
                    var plateHits = ctx.Readout("Hits", new Vector3(-1.6f, 1.65f, 3.0f), "Hits: ");
                    Wire.Call<int>(plate.OnHitCountChanged, plateHits.SetNumber);

                    // The ring: counts a ball that goes down through it; the ball waits on a stand
                    ctx.Decor("Ring post", PrimitiveType.Cube, new Vector3(1.6f, 0.5f, 2.87f), new Vector3(0.06f, 1f, 0.06f), IaMetal);
                    ctx.Decor("Ring arm", PrimitiveType.Cube, new Vector3(1.6f, 0.99f, 2.75f), new Vector3(0.04f, 0.04f, 0.2f), IaMetal);
                    var ringGroup = ctx.Group("Ring", new Vector3(1.6f, 1.0f, 2.4f));
                    var ringBox = ctx.Add<BoxCollider>(ringGroup.gameObject);
                    ringBox.isTrigger = true;
                    ringBox.size = new Vector3(0.5f, 0.1f, 0.5f);
                    ctx.Shape("Ring face", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.5f, 0.01f, 0.5f), Green, ringGroup, emissive: true);
                    var ring = ctx.Add<HitTarget>(ringGroup.gameObject);
                    ring.directionCheck = HitDirection.FromAbove;
                    var ringHits = ctx.Readout("Through", new Vector3(1.6f, 1.65f, 2.4f), "Through: ");
                    Wire.Call<int>(ring.OnHitCountChanged, ringHits.SetNumber);
                    ctx.Group("Ball above", new Vector3(1.6f, 1.45f, 2.4f));
                    ctx.Group("Ball in", new Vector3(1.6f, 1.0f, 2.4f));
                    ctx.Group("Ball below", new Vector3(1.6f, 0.55f, 2.4f));
                    ctx.Decor("Ball stand", PrimitiveType.Cube, new Vector3(0.6f, 0.5f, 1.0f), new Vector3(0.16f, 1f, 0.16f), IaMetal, solid: true);
                    var ball = ctx.Grabbable("Ball", PrimitiveType.Sphere, new Vector3(0.6f, 1.0f, 1.0f), Vector3.one * 0.12f, White);
                    var ballSource = ctx.Add<HitSource>(ball.transform.GetChild(0).gameObject);
                    ballSource.mode = HitSourceMode.Contact;
                    ballSource.minSpeed = 0.5f;
                    IaLabel(ctx, "Ball", new Vector3(0.6f, 0.84f, 0.93f));

                    var reset = ctx.Button("Reset count", ctx.OnPost(-0.2f), InteractiveButtonMode.Button, DriverGrey, "Reset count");
                    Wire.Call(reset.OnClicked, plate.ResetCount);
                    Wire.Call(reset.OnClicked, ring.ResetCount);
                },
            };
            hit.LocalIndicators.Add("Shot light");
            hit.LocalIndicators.Add("Hit! light");
            hit.LocalIndicators.Add("Miss light");
            hit.Check("one shot at the plate: Hits counts for everyone, Hit! shows for the shooter")
                .Do(Who.A, "grab", "Blaster").Do(Who.A, "use", "Blaster")
                .Expect(Who.Everyone, "Hits", "text:Hits: 1", 3f).Expect(Who.A, "Hit! light", "on").Expect(Who.B, "Hit! light", "off")
                .Do(Who.A, "unuse", "Blaster").Do(Who.A, "release", "Blaster");
            hit.Check("the ring counts the ball going down, not going up")
                .Do(Who.A, "grab", "Ball")
                .Do(Who.A, "move", "Ball", "Ball above", 0.5f).Do(Who.A, "move", "Ball", "Ball in", 0.5f).Do(Who.A, "move", "Ball", "Ball below", 0.5f)
                .Expect(Who.Everyone, "Through", "text:Through: 1", 3f)
                .Do(Who.A, "move", "Ball", "Ball in", 0.5f).Do(Who.A, "move", "Ball", "Ball above", 0.5f).Do(Who.A, "wait", null, "1")
                .Expect(Who.Everyone, "Through", "text:Through: 1")
                .Do(Who.A, "release", "Ball");
            hit.Check("Reset count sets both counts to 0")
                .Do(Who.B, "press", "Reset count")
                .Expect(Who.Everyone, "Hits", "text:Hits: 0", 3f).Expect(Who.Everyone, "Through", "text:Through: 0", 3f);
            hit.Check("one hit stays for the late joiner")
                .Do(Who.A, "grab", "Blaster").Do(Who.A, "use", "Blaster")
                .Expect(Who.Everyone, "Hits", "text:Hits: 1", 3f)
                .Do(Who.A, "unuse", "Blaster").Do(Who.A, "release", "Blaster");
            yield return hit;
        }
    }
}
