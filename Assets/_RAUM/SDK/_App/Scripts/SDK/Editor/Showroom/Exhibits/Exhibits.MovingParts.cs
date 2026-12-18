using System.Collections.Generic;
using Raum.Sdk;
using UnityEngine;

namespace RaumSdkTest.Showroom
{
    public static partial class ShowroomCatalog
    {
        private static readonly Color MovingWood = new Color(0.6f, 0.45f, 0.3f);
        private static readonly Color MovingMetal = new Color(0.5f, 0.52f, 0.56f);
        private static readonly Color MovingHandle = new Color(0.15f, 0.6f, 0.9f);

        /// <summary>A shape that keeps a solid box collider (handles, leaves, floors).</summary>
        private static GameObject _movingSolid(ExhibitBuilder ctx, string name, Vector3 localPosition, Vector3 scale, Color color, Transform parent = null)
        {
            var go = ctx.Shape(name, PrimitiveType.Cube, localPosition, scale, color, parent);
            go.AddComponent<BoxCollider>();
            return go;
        }

        /// <summary>A small cabinet body on the plinth with a label above it; its parts go below the returned group.</summary>
        private static Transform _movingCabinet(ExhibitBuilder ctx, string name, float x, string label)
        {
            var cabinet = ctx.Group(name, ctx.OnTop(x, 0.4f));
            ctx.Shape("Body", PrimitiveType.Cube, new Vector3(0f, 0.16f, 0.02f), new Vector3(0.46f, 0.32f, 0.32f), MovingMetal, cabinet);
            ctx.Text("Label", new Vector3(0f, 0.52f, 0f), label, 0.0055f, cabinet);
            return cabinet;
        }

        [ShowroomZone(ShowroomZone.MovingParts)]
        private static IEnumerable<ExhibitSpec> MovingParts()
        {
            // --- Doors and drawers: by hand or by a button (one cabinet per way)
            var doors = new ExhibitSpec
            {
                Id = "doors-and-drawers",
                Title = "Doors and drawers: by hand or by a button",
                Try = "Swing the first door open by its blue handle. Press the button of the second door. Pull the third cabinet's drawer by its blue handle. Press the button of the last drawer.",
                Expect = "Everything moves for everyone and stays where it ended — also for people who join later. The light above a cabinet shows it open. A door let go near closed snaps shut; the button door cannot be grabbed.",
                BuiltWith = "Door by hand: Interactive Hinge (Axis Y, 0…100, pivot at the hinge, the leaf as its child). Door by button: Interactive Hinge (Operated By = Button, Open/Close Button). Drawer by hand: Interactive Slide on the fixed guide (Axis Z, Min −0.25 / Max 0, Grab Colliders = the handle). Drawer by button: Synced Mover (Position Offset z −0.25) + Toggle button → MoveToDestination / MoveToRest. On Open Changed / On At Min Changed / On At Destination Changed → the lights",
                ManualCheck = "swing and pull by hand: door and drawer follow the hand, stop at their ends and stay where released",
                Footprint = ExhibitFootprint.Wide,
                Build = ctx =>
                {
                    // 1 A door swung by hand
                    var handDoor = _movingCabinet(ctx, "Hand door", -1.15f, "By hand");
                    var hinge = ctx.Add<InteractiveHinge>(ctx.Group("Door", new Vector3(-0.22f, 0f, -0.15f), handDoor).gameObject);
                    hinge.axis = HingeAxis.Y;
                    hinge.minAngle = 0f;
                    hinge.maxAngle = 100f;
                    hinge.openThreshold = 5f;
                    _movingSolid(ctx, "Leaf", new Vector3(0.22f, 0.16f, -0.012f), new Vector3(0.42f, 0.3f, 0.02f), MovingWood, hinge.transform);
                    _movingSolid(ctx, "Handle", new Vector3(0.38f, 0.16f, -0.04f), new Vector3(0.03f, 0.12f, 0.03f), MovingHandle, hinge.transform);
                    Wire.SetActive(hinge.OnOpenChanged, ctx.Light("Open light", new Vector3(0f, 0.42f, 0f), Warm, parent: handDoor));

                    // 2 A door opened by a button (not grabbable)
                    var buttonDoor = _movingCabinet(ctx, "Button door", -0.4f, "By a button");
                    var doorButton = ctx.Button("Door button", ctx.OnTop(-0.4f, 0.1f), InteractiveButtonMode.Button, Blue, "Open / close");
                    var buttonHinge = ctx.Add<InteractiveHinge>(ctx.Group("Door", new Vector3(-0.22f, 0f, -0.15f), buttonDoor).gameObject);
                    buttonHinge.axis = HingeAxis.Y;
                    buttonHinge.minAngle = 0f;
                    buttonHinge.maxAngle = 100f;
                    buttonHinge.operatedBy = HingeOperation.Button;
                    buttonHinge.openCloseButton = doorButton;
                    buttonHinge.swingSpeed = 120f;
                    _movingSolid(ctx, "Leaf", new Vector3(0.22f, 0.16f, -0.012f), new Vector3(0.42f, 0.3f, 0.02f), MovingWood, buttonHinge.transform);
                    Wire.SetActive(buttonHinge.OnOpenChanged, ctx.Light("Open light", new Vector3(0f, 0.42f, 0f), Warm, parent: buttonDoor));

                    // 3 A drawer pulled by hand: the guide does not move, its local -Z points to the visitor
                    var handDrawer = _movingCabinet(ctx, "Hand drawer", 0.4f, "By hand");
                    var guide = ctx.Group("Drawer guide", new Vector3(0f, 0.16f, -0.15f), handDrawer);
                    var slide = ctx.Add<InteractiveSlide>(guide.gameObject);
                    slide.axis = SlideAxis.Z;
                    slide.minPosition = -0.25f;
                    slide.maxPosition = 0f;
                    ctx.Shape("Front", PrimitiveType.Cube, new Vector3(0f, 0f, -0.01f), new Vector3(0.42f, 0.14f, 0.02f), MovingWood, guide);
                    ctx.Shape("Box", PrimitiveType.Cube, new Vector3(0f, -0.02f, 0.13f), new Vector3(0.38f, 0.08f, 0.26f), MovingWood, guide);
                    var handle = _movingSolid(ctx, "Handle", new Vector3(0f, 0f, -0.04f), new Vector3(0.16f, 0.03f, 0.03f), MovingHandle, guide);
                    slide.grabColliders = new[] { handle.GetComponent<Collider>() };
                    Wire.SetActive(slide.OnAtMinChanged, ctx.Light("Open light", new Vector3(0f, 0.42f, 0f), Warm, parent: handDrawer));

                    // 4 A drawer moved by a button
                    var buttonDrawer = _movingCabinet(ctx, "Button drawer", 1.15f, "By a button");
                    var drawer = ctx.Group("Drawer", new Vector3(0f, 0.16f, -0.15f), buttonDrawer);
                    ctx.Shape("Front", PrimitiveType.Cube, new Vector3(0f, 0f, -0.01f), new Vector3(0.42f, 0.14f, 0.02f), MovingWood, drawer);
                    ctx.Shape("Box", PrimitiveType.Cube, new Vector3(0f, -0.02f, 0.13f), new Vector3(0.38f, 0.08f, 0.26f), MovingWood, drawer);
                    var mover = ctx.Add<SyncedMover>(drawer.gameObject);
                    mover.positionOffset = new Vector3(0f, 0f, -0.25f);
                    mover.duration = 0.6f;
                    var drawerButton = ctx.Button("Drawer button", ctx.OnTop(1.0f, 0.1f), InteractiveButtonMode.Toggle, Blue, "Drawer out");
                    Wire.Call(drawerButton.OnToggleOn, mover.MoveToDestination);
                    Wire.Call(drawerButton.OnToggleOff, mover.MoveToRest);
                    Wire.SetActive(mover.OnAtDestinationChanged, ctx.Light("Open light", new Vector3(0f, 0.42f, 0f), Warm, parent: buttonDrawer));
                },
            };
            doors.Check("the hand door can be grabbed, opens and closes for everyone")
                .Expect(Who.Everyone, "Hand door/Door", "grabbable")
                .Expect(Who.Everyone, "Hand door/Open light", "off")
                .Do(Who.A, "call", "Hand door/Door", "Open", 1.4f).Expect(Who.Everyone, "Hand door/Open light", "on")
                .Do(Who.B, "call", "Hand door/Door", "Close", 1.4f).Expect(Who.Everyone, "Hand door/Open light", "off");
            doors.Check("the button opens and closes its door for everyone")
                .Do(Who.A, "press", "Door button", seconds: 1.2f).Expect(Who.Everyone, "Button door/Open light", "on")
                .Do(Who.B, "press", "Door button", seconds: 1.2f).Expect(Who.Everyone, "Button door/Open light", "off");
            doors.Check("the hand drawer is closed and its handle can be grabbed")
                .Expect(Who.Everyone, "Hand drawer/Open light", "off")
                .Expect(Who.Everyone, "Hand drawer/Drawer guide/Handle", "grabbable");
            doors.Check("the button drawer moves out and back for everyone")
                .Do(Who.A, "press", "Drawer button", seconds: 0.8f).Expect(Who.Everyone, "Button drawer/Open light", "on")
                .Do(Who.B, "press", "Drawer button", seconds: 0.8f).Expect(Who.Everyone, "Button drawer/Open light", "off");
            doors.Check("left open for the late joiner")
                .Do(Who.A, "call", "Hand door/Door", "Open", 1.4f).Expect(Who.Everyone, "Hand door/Open light", "on")
                .Do(Who.A, "press", "Door button", seconds: 1.2f).Expect(Who.Everyone, "Button door/Open light", "on")
                .Do(Who.A, "press", "Drawer button", seconds: 0.8f).Expect(Who.Everyone, "Button drawer/Open light", "on");
            yield return doors;

            // --- A height-adjustable table
            var table = new ExhibitSpec
            {
                Id = "height-table",
                Title = "A height-adjustable table",
                Try = "Press Up or Down; or grab the blue bar under the top and move it.",
                Expect = "The table top moves up or down for everyone and stays there; the lights show top and bottom.",
                BuiltWith = "Interactive Slide (Axis Y, Min −0.1 / Max 0.1, Move Speed 0.2) · table top as children · Up/Down buttons → SetNormalized(1 / 0) · On At Min / At Max Changed → the lights",
                Footprint = ExhibitFootprint.Floor,
                FloorWidth = 2.0f,
                FloorDepth = 1.3f,
                Build = ctx =>
                {
                    var tableRoot = ctx.Group("Table", new Vector3(0.4f, 0f, 0.75f));
                    ctx.Shape("Leg", PrimitiveType.Cube, new Vector3(0f, 0.3f, 0f), new Vector3(0.12f, 0.6f, 0.12f), MovingMetal, tableRoot);
                    ctx.Shape("Foot", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(0.5f, 0.04f, 0.4f), MovingMetal, tableRoot);

                    var guide = ctx.Group("Height guide", new Vector3(0f, 0.75f, 0f), tableRoot);
                    var slide = ctx.Add<InteractiveSlide>(guide.gameObject);
                    slide.axis = SlideAxis.Y;
                    slide.minPosition = -0.1f;
                    slide.maxPosition = 0.1f;
                    slide.moveSpeed = 0.2f;
                    _movingSolid(ctx, "Table top", Vector3.zero, new Vector3(0.9f, 0.04f, 0.55f), MovingWood, guide);
                    ctx.Shape("Column", PrimitiveType.Cube, new Vector3(0f, -0.2f, 0f), new Vector3(0.08f, 0.4f, 0.08f), MovingMetal, guide);
                    var handle = _movingSolid(ctx, "Handle", new Vector3(0f, -0.05f, -0.3f), new Vector3(0.3f, 0.03f, 0.03f), MovingHandle, guide);
                    slide.grabColliders = new[] { handle.GetComponent<Collider>() };

                    var up = ctx.Button("Up", ctx.OnPost(-0.3f), InteractiveButtonMode.Button, Green, "Up");
                    Wire.Call(up.OnClicked, slide.SetNormalized, 1f);
                    var down = ctx.Button("Down", ctx.OnPost(-0.12f), InteractiveButtonMode.Button, Red, "Down");
                    Wire.Call(down.OnClicked, slide.SetNormalized, 0f);

                    var lights = ctx.Group("Lights", ctx.OnPost(0.1f) + new Vector3(0f, 0.15f, 0f));
                    var top = ctx.Light("Top light", new Vector3(0f, 0.1f, 0f), Green, parent: lights);
                    var bottom = ctx.Light("Bottom light", Vector3.zero, Red, parent: lights);
                    Wire.SetActive(slide.OnAtMaxChanged, top);
                    Wire.SetActive(slide.OnAtMinChanged, bottom);
                },
            };
            table.Check("up and down for everyone")
                .Expect(Who.Everyone, "Lights/Top light", "off")
                .Do(Who.A, "press", "Up", seconds: 1.2f).Expect(Who.Everyone, "Lights/Top light", "on", 3f)
                .Do(Who.B, "press", "Down", seconds: 1.5f).Expect(Who.Everyone, "Lights/Bottom light", "on", 3f).Expect(Who.Everyone, "Lights/Top light", "off");
            table.Check("left at the top for the late joiner")
                .Do(Who.A, "press", "Up", seconds: 1.5f).Expect(Who.Everyone, "Lights/Top light", "on", 3f);
            yield return table;

            // --- An exploded view
            var exploded = new ExhibitSpec
            {
                Id = "exploded-view",
                Title = "An exploded view",
                Try = "Switch Explode on and off.",
                Expect = "The three parts of the product move apart and back together, for everyone.",
                BuiltWith = "Synced Mover per part (different Position Offsets) · one Interactive Button (Toggle) → On Toggle On / Off: MoveToDestination / MoveToRest of every part",
                Footprint = ExhibitFootprint.Medium,
                Build = ctx =>
                {
                    var product = ctx.Group("Product", ctx.OnTop(0.2f, 0.3f));
                    var button = ctx.Button("Explode", ctx.OnTop(-0.4f, 0.1f), InteractiveButtonMode.Toggle, Blue, "Explode");

                    SyncedMover Part(string name, PrimitiveType shape, float y, Vector3 scale, Color color, Vector3 offset)
                    {
                        var part = ctx.Shape(name, shape, new Vector3(0f, y, 0f), scale, color, product);
                        var mover = ctx.Add<SyncedMover>(part);
                        mover.positionOffset = offset;
                        mover.duration = 0.8f;
                        mover.easing = MoverEasing.EaseInOut;
                        Wire.Call(button.OnToggleOn, mover.MoveToDestination);
                        Wire.Call(button.OnToggleOff, mover.MoveToRest);
                        return mover;
                    }

                    // About twice the size of a hand: the movement is easy to see
                    Part("Base", PrimitiveType.Cylinder, 0.05f, new Vector3(0.38f, 0.05f, 0.38f), MovingMetal, Vector3.zero);
                    Part("Body", PrimitiveType.Cylinder, 0.2f, new Vector3(0.3f, 0.1f, 0.3f), Blue, new Vector3(0f, 0.25f, 0f));
                    var cap = Part("Cap", PrimitiveType.Sphere, 0.34f, new Vector3(0.26f, 0.1f, 0.26f), Red, new Vector3(0f, 0.55f, 0f));

                    var light = ctx.Light("Exploded light", new Vector3(-0.4f, 0.35f, 0f), Warm, parent: product);
                    Wire.SetActive(cap.OnAtDestinationChanged, light);
                    ctx.Caption(light.transform, "Apart");
                },
            };
            exploded.Check("apart and together for everyone")
                .Do(Who.A, "press", "Explode", seconds: 1f).Expect(Who.Everyone, "Product/Exploded light", "on")
                .Do(Who.B, "press", "Explode", seconds: 1f).Expect(Who.Everyone, "Product/Exploded light", "off");
            yield return exploded;

            // --- A tray that carries parts
            var tray = new ExhibitSpec
            {
                Id = "tray-carries-parts",
                Title = "A tray that carries parts",
                Try = "Put the part into the marked place on the tray, then press Right (or slide the tray by its blue handle).",
                Expect = "The part stays on the tray while it moves, for everyone; the lights show the part on the tray and the tray at the right end.",
                BuiltWith = "Interactive Slide (Axis X, −0.45…0.45) · Snap Drop Zone on the tray with Carry Snapped Object · Grabbable Spawner for the part (outside the slide) · Left/Right → SetNormalized(0 / 1)",
                Footprint = ExhibitFootprint.Large,
                Build = ctx =>
                {
                    ctx.Shape("Rail", PrimitiveType.Cube, ctx.OnTop(-0.05f, 0.45f, 0.01f), new Vector3(1.3f, 0.02f, 0.06f), MovingMetal);

                    var guide = ctx.Group("Tray guide", ctx.OnTop(-0.05f, 0.45f, 0.025f));
                    var slide = ctx.Add<InteractiveSlide>(guide.gameObject);
                    slide.axis = SlideAxis.X;
                    slide.minPosition = -0.45f;
                    slide.maxPosition = 0.45f;
                    slide.moveSpeed = 0.5f;
                    var trayGo = ctx.Group("Tray", Vector3.zero, guide);
                    _movingSolid(ctx, "Plate", Vector3.zero, new Vector3(0.3f, 0.02f, 0.25f), Green, trayGo);
                    var handle = _movingSolid(ctx, "Handle", new Vector3(0f, 0.025f, -0.11f), new Vector3(0.1f, 0.03f, 0.03f), MovingHandle, trayGo);
                    slide.grabColliders = new[] { handle.GetComponent<Collider>() };

                    var place = ShowroomKit.SnapZone(trayGo, "Place", new Vector3(0f, 0.02f, 0.02f));
                    if (place != null)
                    {
                        place.size = new Vector3(0.14f, 0.1f, 0.14f);
                        place.carrySnappedObject = true;
                        // The mark rides on the tray with the place
                        ctx.PlaceMark(place.transform, place.size, null);
                        var onTray = ctx.Light("Part on tray light", ctx.OnTop(-0.75f, 0.45f, 0.3f), Green);
                        ctx.Caption(onTray.transform, "Part on tray");
                        Wire.SetActive(place.OnSnapped, onTray, true);
                        Wire.SetActive(place.OnUnsnapped, onTray, false);
                        ctx.Changed(place);
                    }

                    ctx.Grabbable("Part", PrimitiveType.Cylinder, ctx.OnTop(0.55f, 0.5f), new Vector3(0.07f, 0.03f, 0.07f), Warm);

                    var left = ctx.Button("Left", ctx.OnTop(-0.85f, 0.1f), InteractiveButtonMode.Button, White, "Left");
                    Wire.Call(left.OnClicked, slide.SetNormalized, 0f);
                    var right = ctx.Button("Right", ctx.OnTop(-0.68f, 0.1f), InteractiveButtonMode.Button, White, "Right");
                    Wire.Call(right.OnClicked, slide.SetNormalized, 1f);

                    var atRight = ctx.Light("Tray right light", ctx.OnTop(0.5f, 0.75f, 0.3f), Warm);
                    ctx.Caption(atRight.transform, "Right end");
                    Wire.SetActive(slide.OnAtMaxChanged, atRight);
                },
            };
            tray.Check("the part rides on the tray for everyone")
                .Do(Who.A, "snap", "Tray guide/Tray/Place", "Part", 0.8f).Expect(Who.Everyone, "Part on tray light", "on")
                .Do(Who.B, "press", "Right", seconds: 2f).Expect(Who.Everyone, "Tray right light", "on", 3f).Expect(Who.Everyone, "Part on tray light", "on")
                .Do(Who.A, "press", "Left", seconds: 2f).Expect(Who.Everyone, "Tray right light", "off", 3f).Expect(Who.Everyone, "Part on tray light", "on");
            yield return tray;
        }
    }
}
