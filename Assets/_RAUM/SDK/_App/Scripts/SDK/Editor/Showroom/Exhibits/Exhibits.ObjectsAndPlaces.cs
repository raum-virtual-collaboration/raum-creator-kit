using System.Collections.Generic;
using Raum.Sdk;
using UnityEngine;

namespace RaumSdkTest.Showroom
{
    public static partial class ShowroomCatalog
    {
        private static readonly Color ObjectsPart = new Color(0.85f, 0.65f, 0.3f);
        private static readonly Vector3 ObjectsPlaceSize = new Vector3(0.14f, 0.1f, 0.14f);

        [ShowroomZone(ShowroomZone.ObjectsAndPlaces)]
        private static IEnumerable<ExhibitSpec> ObjectsAndPlaces()
        {
            // --- Pick up, hand on and use an object (Grabbable Spawner + Grab Events on one model)
            var grabAndUse = new ExhibitSpec
            {
                Id = "grab-and-use",
                Title = "Pick up, hand on and use an object",
                Try = "Pick up the tool, turn it, hand it to someone; scale it with your second hand. Pull the trigger while you hold it.",
                Expect = "Everyone sees it move in your hand and where you put it down, and the colored light shows that someone holds it. The white light shows your trigger — on your device only.",
                BuiltWith = "Grabbable Spawner (your model as its child, Allow Scaling, Enable Use) · On Use Started / On Use Stopped → the white light (they run for the holder) · Grab Events on the model → On Held Changed (Dynamic bool) → the colored light's SetActive (for everyone)",
                ManualCheck = "hand it over: the other person takes it out of your hand; the holder leaves the session: the colored light goes off for the others",
                Footprint = ExhibitFootprint.Medium,
                Build = ctx =>
                {
                    var spawner = ctx.Grabbable("Tool", PrimitiveType.Cube, ctx.OnTop(-0.25f, 0.3f), new Vector3(0.05f, 0.05f, 0.16f), new Color(0.2f, 0.9f, 0.9f));
                    spawner.allowScaling = true;
                    spawner.enableUse = true;
                    var events = ctx.Add<GrabEvents>(spawner.transform.GetChild(0).gameObject);
                    events.enableUse = true;

                    var held = ctx.Light("Held light", ctx.OnTop(0.15f, 0.35f, 0.25f), new Color(0.2f, 0.9f, 0.9f));
                    ctx.Caption(held.transform, "Someone holds it");
                    Wire.SetActive(events.OnHeldChanged, held);
                    var use = ctx.Light("In use light", ctx.OnTop(0.4f, 0.35f, 0.25f), White);
                    ctx.Caption(use.transform, "Your trigger");
                    Wire.SetActive(spawner.OnUseStarted, use, true);
                    Wire.SetActive(spawner.OnUseStopped, use, false);
                },
            };
            grabAndUse.LocalIndicators.Add("In use light");
            grabAndUse.Check("held for everyone, the trigger for the holder")
                .Do(Who.A, "grab", "Tool").Expect(Who.Everyone, "Held light", "on")
                .Do(Who.A, "use", "Tool").Expect(Who.A, "In use light", "on").Expect(Who.B, "In use light", "off")
                .Do(Who.A, "unuse", "Tool").Expect(Who.A, "In use light", "off")
                .Do(Who.A, "release", "Tool").Expect(Who.Everyone, "Held light", "off").Expect(Who.Everyone, "Tool", "grabbable");
            grabAndUse.Check("the second person picks it up")
                .Do(Who.B, "grab", "Tool").Expect(Who.Everyone, "Held light", "on")
                .Do(Who.B, "release", "Tool").Expect(Who.Everyone, "Tool", "grabbable");
            yield return grabAndUse;

            // --- A place for a part: the right part, lock, close, something shown while it lies there
            var place = new ExhibitSpec
            {
                Id = "place-parts",
                Title = "A place for a part: only the right one, lock and close",
                Try = "Lay the round part into the glowing frame, then try the square one. Switch Lock on and try to take the part out.",
                Expect = "The round part snaps in and the light turns on for everyone. The square one does not fit (red hint). Locked: nobody can take the part out. Close: the place takes nothing.",
                BuiltWith = "Spawner_SnapDropZone (Size, Allowed Tags = round) · Tag Component on each part · On Snapped / On Unsnapped → the light and the screen · On Wrong Object Entered / On Object Entered → the hint (one device) · Toggle buttons → SetLocked(true / false), SetSnapEnabled(false / true)",
                ManualCheck = "bring the square part in by hand: the hint lights only for you; with Close on, nothing snaps",
                Footprint = ExhibitFootprint.Large,
                Build = ctx =>
                {
                    ctx.Grabbable("Round part", PrimitiveType.Cylinder, ctx.OnTop(-0.8f, 0.45f), new Vector3(0.06f, 0.02f, 0.06f), ObjectsPart, "round");
                    ctx.Grabbable("Square part", PrimitiveType.Cube, ctx.OnTop(-0.6f, 0.45f), new Vector3(0.07f, 0.04f, 0.07f), Red, "square");
                    var zone = ctx.Place("Place", ctx.OnTop(-0.2f, 0.45f), ObjectsPlaceSize, "Round parts", new[] { "round" });

                    var occupied = ctx.Light("Occupied light", ctx.OnTop(-0.2f, 0.45f, 0.3f), Green);
                    ctx.Caption(occupied.transform, "Occupied");
                    var hint = ctx.Light("Wrong part hint", ctx.OnTop(0.0f, 0.45f, 0.3f), Red);
                    ctx.Caption(hint.transform, "Wrong part (you)");

                    // Shown while a part lies in the place
                    var screen = ctx.Shape("Screen", PrimitiveType.Cube, ctx.OnTop(0.5f, 0.6f, 0.2f), new Vector3(0.4f, 0.25f, 0.02f), new Color(0.08f, 0.08f, 0.1f));
                    var picture = ctx.Light("Picture", Vector3.zero, Blue, parent: screen.transform, socket: false);
                    picture.transform.localPosition = new Vector3(0f, 0f, -0.6f);
                    picture.transform.localScale = new Vector3(0.9f, 0.85f, 0.2f);
                    picture.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");

                    var lockButton = ctx.Button("Lock", ctx.OnTop(0.1f, 0.1f), InteractiveButtonMode.Toggle, Warm, "Lock");
                    lockButton.activeWhenOn = new[] { ctx.Light("Locked light", ctx.OnTop(0.1f, 0.1f, 0.15f), Warm, size: 0.05f) };
                    var closeButton = ctx.Button("Close", ctx.OnTop(0.3f, 0.1f), InteractiveButtonMode.Toggle, Red, "Close");
                    closeButton.activeWhenOn = new[] { ctx.Light("Closed light", ctx.OnTop(0.3f, 0.1f, 0.15f), Red, size: 0.05f) };
                    if (zone == null) return;

                    Wire.SetActive(zone.OnSnapped, occupied, true);
                    Wire.SetActive(zone.OnUnsnapped, occupied, false);
                    Wire.SetActive(zone.OnSnapped, picture, true);
                    Wire.SetActive(zone.OnUnsnapped, picture, false);
                    Wire.SetActive(zone.OnWrongObjectEntered, hint, true);
                    Wire.SetActive(zone.OnObjectEntered, hint, false);
                    Wire.SetActive(zone.OnSnapped, hint, false);
                    Wire.Call(lockButton.OnToggleOn, zone.SetLocked, true);
                    Wire.Call(lockButton.OnToggleOff, zone.SetLocked, false);
                    Wire.Call(closeButton.OnToggleOn, zone.SetSnapEnabled, false);
                    Wire.Call(closeButton.OnToggleOff, zone.SetSnapEnabled, true);
                    ctx.Changed(zone);
                },
            };
            place.LocalIndicators.Add("Wrong part hint");
            place.Check("the round part snaps in and out, for everyone")
                .Do(Who.A, "snap", "Place", "Round part", 0.6f).Expect(Who.Everyone, "Occupied light", "on").Expect(Who.Everyone, "Screen/Picture", "on")
                .Do(Who.B, "unsnap", "Place", null, 0.6f).Expect(Who.Everyone, "Occupied light", "off").Expect(Who.Everyone, "Screen/Picture", "off");
            place.Check("the square part does not fit")
                .Do(Who.A, "offer", "Place", "Square part", 0.8f).Expect(Who.Everyone, "Place", "snapped:none");
            place.Check("locked, nobody can take the part out; unlocked again")
                .Do(Who.A, "snap", "Place", "Round part", 0.6f).Expect(Who.Everyone, "Occupied light", "on")
                .Do(Who.A, "press", "Lock").Expect(Who.Everyone, "Locked light", "on").Expect(Who.Everyone, "Round part", "locked")
                .Do(Who.B, "press", "Lock").Expect(Who.Everyone, "Round part", "grabbable");
            place.Check("closed for everyone")
                .Do(Who.A, "press", "Close").Expect(Who.Everyone, "Closed light", "on")
                .Do(Who.B, "press", "Close").Expect(Who.Everyone, "Closed light", "off");
            // Checks run one after another on the same state (one Reset per exhibit): the part is still in from above
            place.Check("left in for the late joiner")
                .Expect(Who.Everyone, "Occupied light", "on").Expect(Who.Everyone, "Screen/Picture", "on");
            yield return place;

            // --- Right or wrong: every part snaps, the place says which (Accept Wrong Parts + Feedback, SDK-122/123)
            var rightOrWrong = new ExhibitSpec
            {
                Id = "right-or-wrong",
                Title = "Right or wrong: the place tells you",
                Try = "Lay the round part onto the round place, then onto the square one. Take the wrong part out. Press Good and Bad.",
                Expect = "Every part snaps in, but the place lights green or red and chimes or buzzes — for everyone. A wrong part can always be taken out, even when locked.",
                BuiltWith = "Spawner_SnapDropZone (Allowed Tags, Accept Wrong Parts) · On Snapped → green light + Feedback.PlaySuccess on the place's mark · On Snapped Wrong → red light + PlayFail · On Unsnapped → both off · Snap Zone Group over both → Both right · Event Gate Any, sources Holds a wrong part → Something wrong · Toggle → SetLocked · networked buttons → a Feedback on a lamp",
                ManualCheck = "sounds and flashes by ear and eye in the headset",
                Footprint = ExhibitFootprint.Large,
                Build = ctx =>
                {
                    ctx.Grabbable("Round part", PrimitiveType.Cylinder, ctx.OnTop(-0.85f, 0.45f), new Vector3(0.06f, 0.02f, 0.06f), ObjectsPart, "round");
                    ctx.Grabbable("Square part", PrimitiveType.Cube, ctx.OnTop(-0.65f, 0.45f), new Vector3(0.07f, 0.04f, 0.07f), Red, "square");
                    ctx.Group("Parking spot", ctx.OnTop(-0.85f, 0.1f, 0.05f));
                    var round = ctx.Place("Round place", ctx.OnTop(-0.3f, 0.45f), ObjectsPlaceSize, "Round parts", new[] { "round" });
                    var square = ctx.Place("Square place", ctx.OnTop(0.1f, 0.45f), ObjectsPlaceSize, "Square parts", new[] { "square" });

                    var roundRight = ctx.Light("Round right", ctx.OnTop(-0.38f, 0.45f, 0.3f), Green);
                    ctx.Caption(roundRight.transform, "Right");
                    var roundWrong = ctx.Light("Round wrong", ctx.OnTop(-0.22f, 0.45f, 0.3f), Red);
                    ctx.Caption(roundWrong.transform, "Wrong");
                    var squareRight = ctx.Light("Square right", ctx.OnTop(0.02f, 0.45f, 0.3f), Green);
                    ctx.Caption(squareRight.transform, "Right");
                    var squareWrong = ctx.Light("Square wrong", ctx.OnTop(0.18f, 0.45f, 0.3f), Red);
                    ctx.Caption(squareWrong.transform, "Wrong");
                    var bothRight = ctx.Light("Both right", ctx.OnTop(0.5f, 0.45f, 0.3f), Green);
                    ctx.Caption(bothRight.transform, "Both right");
                    var somethingWrong = ctx.Light("Something wrong", ctx.OnTop(0.7f, 0.45f, 0.3f), Red);
                    ctx.Caption(somethingWrong.transform, "Something wrong");

                    var lockButton = ctx.Button("Lock", ctx.OnTop(0.1f, 0.1f), InteractiveButtonMode.Toggle, Warm, "Lock square");
                    lockButton.activeWhenOn = new[] { ctx.Light("Locked light", ctx.OnTop(0.1f, 0.1f, 0.15f), Warm, size: 0.05f) };

                    // Zero setup: a Feedback on a lamp, played from two networked buttons
                    var lamp = ctx.Light("Lamp", ctx.OnTop(0.85f, 0.25f, 0.2f), White, on: true);
                    var lampFeedback = ctx.Add<Feedback>(lamp);
                    Wire.Call(ctx.Button("Good", ctx.OnTop(0.5f, 0.1f), InteractiveButtonMode.Button, Green, "Good").OnClicked, lampFeedback.PlaySuccess);
                    Wire.Call(ctx.Button("Bad", ctx.OnTop(0.7f, 0.1f), InteractiveButtonMode.Button, Red, "Bad").OnClicked, lampFeedback.PlayFail);
                    if (round == null || square == null) return;

                    // The Feedback goes on the place's mark: the zone itself shows only its outline, hidden while a part is in
                    void WirePlace(_App.AppAssets.Tools.ToolFactory.SnapDropZoneSpawner zone, GameObject right, GameObject wrong)
                    {
                        zone.acceptWrongParts = true;
                        var feedback = ctx.Add<Feedback>(ctx.Root.Find(zone.name + " mark").gameObject);
                        Wire.SetActive(zone.OnSnapped, right, true);
                        Wire.Call(zone.OnSnapped, feedback.PlaySuccess);
                        Wire.SetActive(zone.OnSnappedWrong, wrong, true);
                        Wire.Call(zone.OnSnappedWrong, feedback.PlayFail);
                        Wire.SetActive(zone.OnUnsnapped, right, false);
                        Wire.SetActive(zone.OnUnsnapped, wrong, false);
                        ctx.Changed(zone);
                    }

                    WirePlace(round, roundRight, roundWrong);
                    WirePlace(square, squareRight, squareWrong);
                    Wire.Call(lockButton.OnToggleOn, square.SetLocked, true);
                    Wire.Call(lockButton.OnToggleOff, square.SetLocked, false);

                    var group = ctx.Add<SnapZoneGroup>(ctx.Group("Snap Zone Group", ctx.OnTop(0.5f, 0.45f)).gameObject);
                    group.zones = new[] { round, square };
                    Wire.SetActive(group.OnAllOccupied, bothRight, true);
                    Wire.SetActive(group.OnNotAllOccupied, bothRight, false);

                    var gate = ctx.Add<EventGate>(ctx.Group("Wrong gate", ctx.OnTop(0.7f, 0.45f)).gameObject);
                    gate.inputs = new[] { "Round holds a wrong part", "Square holds a wrong part" };
                    gate.sources = new[]
                    {
                        new EventGateSource { component = round, state = EventGateSourceState.SnapZoneWrong },
                        new EventGateSource { component = square, state = EventGateSourceState.SnapZoneWrong },
                    };
                    gate.mode = EventGateMode.AnyOf;
                    Wire.SetActive(gate.OnSatisfied, somethingWrong, true);
                    Wire.SetActive(gate.OnUnsatisfied, somethingWrong, false);
                },
            };
            // One Reset per exhibit, checks in sequence on one state: the counters add up (played since the last reset).
            // Each check first waits out the Feedbacks' Quiet Seconds (1 s after the reset / the last registration).
            rightOrWrong.Check("the right part: right light and success feedback, for everyone")
                .Do(Who.A, "wait", null, "1.2")
                .Do(Who.A, "snap", "Round place", "Round part", 0.6f).Expect(Who.Everyone, "Round right", "on")
                .Expect(Who.Everyone, "Round place mark", "feedback:1/0");
            rightOrWrong.Check("a wrong part snaps but is wrong; the group does not count it")
                .Do(Who.B, "unsnap", "Round place", null, 0.6f).Expect(Who.Everyone, "Round right", "off")
                .Do(Who.A, "offer", "Square place", "Round part", 0.8f).Expect(Who.Everyone, "Square place", "snapped:Round part")
                .Expect(Who.Everyone, "Square wrong", "on").Expect(Who.Everyone, "Square right", "off")
                .Expect(Who.Everyone, "Something wrong", "on").Expect(Who.Everyone, "Both right", "off")
                .Expect(Who.Everyone, "Square place mark", "feedback:0/1");
            rightOrWrong.Check("a wrong part can be taken out even when locked")
                .Do(Who.A, "press", "Lock").Expect(Who.Everyone, "Locked light", "on").Expect(Who.Everyone, "Round part", "grabbable")
                // "grabbable" above is the lock check (a hand may take it); the runner's grab + move cannot leave the
                // snapped trigger, so B takes it out with unsnap, then lays it aside
                .Do(Who.B, "grab", "Round part").Do(Who.B, "unsnap", "Square place", null, 0.6f)
                .Do(Who.B, "move", "Round part", "Parking spot").Do(Who.B, "release", "Round part", null, 0.6f)
                .Expect(Who.Everyone, "Square wrong", "off").Expect(Who.Everyone, "Square place", "snapped:none")
                .Expect(Who.Everyone, "Something wrong", "off")
                .Do(Who.A, "press", "Lock").Expect(Who.Everyone, "Locked light", "off");
            rightOrWrong.Check("both right")
                .Do(Who.A, "snap", "Round place", "Round part", 0.6f).Do(Who.A, "snap", "Square place", "Square part", 0.6f)
                .Expect(Who.Everyone, "Both right", "on").Expect(Who.Everyone, "Something wrong", "off")
                .Expect(Who.Everyone, "Round place mark", "feedback:2/0").Expect(Who.Everyone, "Square place mark", "feedback:1/1");
            rightOrWrong.Check("Good / Bad buttons: a Feedback with no setup")
                .Do(Who.A, "press", "Good").Expect(Who.Everyone, "Lamp", "feedback:1/0")
                .Do(Who.B, "press", "Bad").Expect(Who.Everyone, "Lamp", "feedback:1/1");
            rightOrWrong.Check("reset is quiet: the counters start again, the reset plays nothing")
                .Do(Who.A, "press", "Reset", null, 1.2f).Expect(Who.Everyone, "Both right", "off", 3f)
                .Expect(Who.Everyone, "Round place mark", "feedback:0/0").Expect(Who.Everyone, "Square place mark", "feedback:0/0")
                .Expect(Who.Everyone, "Lamp", "feedback:0/0");
            // Last: a wrong part stays in for `run-showroom.sh late` (the joiner sees the red lights, hears nothing)
            rightOrWrong.Check("left in for the late joiner")
                .Do(Who.A, "wait", null, "1.2")
                .Do(Who.A, "offer", "Square place", "Round part", 0.8f).Expect(Who.Everyone, "Square wrong", "on")
                .Expect(Who.Everyone, "Something wrong", "on").Expect(Who.Everyone, "Square place mark", "feedback:0/1");
            yield return rightOrWrong;

            // --- Shoot, hit, score: Hit Source and Hit Target (SDK-118)
            var gallery = new ExhibitSpec
            {
                Id = "shooting-gallery",
                Title = "Shoot, hit, score: targets, a ring and people",
                Try = "Press the fire buttons. Shoot the plates with the blaster. Push the ball down through the ring.",
                Expect = "Each plate counts its hits for everyone; Plate A lights after three. Fire back and Fire wall count nothing on purpose: shots from behind or through a wall do not hit. The ball counts only going down.",
                BuiltWith = "Hit Source (Ray, Shoot On Use off) on each turret, fired by a networked button → Shoot() · Hit Source (Particles) on the dart emitter · Hit Source (Contact) on the ball · Hit Target on each plate (Plate B: From Front) and on the ring (From Above) → On Hit Count Changed → a Value Display · Event Gate: Hit at least 3 → the lamp · People Hit Target (Head, Torso) → On Hit → Score.IncrementMine(), On Local Hit → HP.AddMine(-25)",
                ManualCheck = "headset: shoot a real person with the blaster; Teleport Me into a jail (stand point and seat) in a test location",
                Footprint = ExhibitFootprint.Floor,
                FloorWidth = 5.2f,
                FloorDepth = 3.6f,
                FloorFront = 1.8f, // the shooters stand at the fire buttons, 1.6 m in front
                Build = _shootingGallery,
            };
            gallery.LocalIndicators.Add("Score mine");
            gallery.LocalIndicators.Add("HP mine");
            gallery.Check("one shot, one hit")
                .Do(Who.A, "press", "Fire plate").Expect(Who.Everyone, "Plate A hits", "text:Hits 1");
            gallery.Check("three hits light the lamp (Event Gate: hit at least 3)")
                .Do(Who.A, "press", "Fire plate", null, 0.5f).Do(Who.A, "press", "Fire plate", null, 0.5f)
                .Expect(Who.Everyone, "Plate A hits", "text:Hits 3").Expect(Who.Everyone, "Plate A lamp", "on");
            gallery.Check("a plate shot from behind counts nothing (From Front)")
                .Do(Who.A, "press", "Fire back").Do(Who.A, "wait", null, "1").Expect(Who.Everyone, "Plate B hits", "text:Hits 0");
            gallery.Check("a wall stops the shot")
                .Do(Who.A, "press", "Fire wall").Do(Who.A, "wait", null, "1").Expect(Who.Everyone, "Plate C hits", "text:Hits 0");
            gallery.Check("point-blank: the muzzle inside the plate still hits")
                .Do(Who.A, "press", "Fire close").Expect(Who.Everyone, "Plate E hits", "text:Hits 1");
            gallery.Check("a dart hits once, decided by the host")
                .Do(Who.A, "press", "Fire darts", null, 1.5f).Expect(Who.Everyone, "Plate D hits", "text:Hits 1", 3f);
            gallery.Check("the second person's dart counts once").OnlyWithTwo()
                .Do(Who.B, "press", "Fire darts", null, 1.5f).Expect(Who.Everyone, "Plate D hits", "text:Hits 2", 3f)
                .Do(Who.A, "wait", null, "1").Expect(Who.Everyone, "Plate D hits", "notext:Hits 3");
            // The ball is a room object owned by the host until someone grabs it: grab first, the grabber decides (plan correction 4)
            gallery.Check("the ball counts going down through the ring, not going up")
                .Do(Who.A, "grab", "Ball")
                .Do(Who.A, "move", "Ball", "Ball above", 0.5f).Do(Who.A, "move", "Ball", "Ball in", 0.5f).Do(Who.A, "move", "Ball", "Ball below", 0.5f)
                .Expect(Who.Everyone, "Ring hits", "text:Hits 1")
                .Do(Who.A, "move", "Ball", "Ball in", 0.5f).Do(Who.A, "move", "Ball", "Ball above", 0.5f).Do(Who.A, "wait", null, "1")
                .Expect(Who.Everyone, "Ring hits", "text:Hits 1")
                .Do(Who.A, "release", "Ball");
            gallery.Check("automatic fire while the trigger is held")
                .Do(Who.A, "grab", "Blaster").Do(Who.A, "use", "Blaster").Do(Who.A, "wait", null, "1")
                .Do(Who.A, "unuse", "Blaster").Do(Who.A, "release", "Blaster")
                .Expect(Who.Everyone, "Board hits", "notext:Hits 0");
            gallery.Check("the shooter scores, the person hit loses points")
                .Do(Who.A, "test-person", "Spot").Do(Who.B, "test-person", "Spot")
                .Do(Who.A, "press", "Fire dummy")
                .Expect(Who.Everyone, "People hits", "text:Hits 1")
                .Expect(Who.A, "Score mine", "text:Score 1").Expect(Who.A, "HP mine", "text:HP 100")
                .Expect(Who.B, "HP mine", "text:HP 75").Expect(Who.B, "Score mine", "text:Score 0");
            gallery.Check("the other way round: B's press shoots only on B's device").OnlyWithTwo()
                .Do(Who.B, "press", "Fire dummy")
                .Expect(Who.Everyone, "People hits", "text:Hits 2")
                .Expect(Who.A, "HP mine", "text:HP 75").Expect(Who.B, "Score mine", "text:Score 1").Expect(Who.A, "Score mine", "text:Score 1");
            gallery.Check("reset clears every count; one hit stays for the late joiner")
                .Do(Who.A, "press", "Reset", null, 1.2f)
                .Expect(Who.Everyone, "Plate A hits", "text:Hits 0").Expect(Who.Everyone, "People hits", "text:Hits 0")
                .Expect(Who.Everyone, "Plate A lamp", "off").Expect(Who.A, "HP mine", "text:HP 100")
                .Do(Who.A, "press", "Fire plate").Expect(Who.Everyone, "Plate A hits", "text:Hits 1");
            yield return gallery;

            // --- A blaster with a magazine: bursts of three, the empty click, reload (SDK-178)
            var magazine = new ExhibitSpec
            {
                Id = "magazine-and-reload",
                Title = "A blaster with a magazine: bursts, the empty click, reload",
                Try = "Grab the blaster and pull the trigger: three shots per pull, four shots in the magazine. Press Reload.",
                Expect = "The first pull fires three (Ammo 4 → 1, the board counts 3); the second fires the last one and clicks empty (Ammo 0, the Empty lamp on the shooter's device); Reload fills the magazine to 4 for everyone after half a second.",
                BuiltWith = "Grabbable Spawner (Enable Use) · Hit Source (Ray, Shoot On Use, Burst 3, Hit Interval 0, Ammo = a Synced Value 0..4 Integer Start 4, Reload Seconds 0.5) · On Shot → a tracer · On Empty → the Empty lamp, On Reload Started → Empty off + Reloading on, On Reloaded → Reloading off · Reload button (Networked) → Reload() · Hit Target on the board → Value Display · Ammo → Value Display",
                ManualCheck = "headset: the click and the lamps are yours only — the person next to you sees the magazine count and the board, not your Empty lamp",
                Footprint = ExhibitFootprint.Floor,
                FloorWidth = 2.6f,
                FloorDepth = 3.2f,
                FloorFront = 1.6f,
                Build = _magazine,
            };
            magazine.LocalIndicators.Add("Empty light");
            magazine.LocalIndicators.Add("Reloading light");
            // Hit Interval 0 on the source: its default 0.2 s per target would drop the burst's second shot on the one
            // board (lesson from the Lab bench, 2026-10-20)
            magazine.Check("a pull is a burst of three; the magazine counts for everyone")
                .Do(Who.A, "grab", "Blaster").Do(Who.A, "use", "Blaster", null, 0.8f).Do(Who.A, "unuse", "Blaster")
                .Expect(Who.Everyone, "Ammo", "value:1").Expect(Who.Everyone, "Ammo text", "text:Ammo 1").Expect(Who.Everyone, "Board hits", "text:Hits 3");
            magazine.Check("the last shot, then the empty click; the burst stops")
                .Do(Who.A, "use", "Blaster", null, 0.8f).Do(Who.A, "unuse", "Blaster").Do(Who.A, "release", "Blaster")
                .Expect(Who.Everyone, "Ammo", "value:0").Expect(Who.Everyone, "Board hits", "text:Hits 4")
                .Expect(Who.A, "Empty light", "on").Expect(Who.B, "Empty light", "off");
            magazine.Check("Reload fills the magazine after Reload Seconds, for everyone")
                .Do(Who.A, "press", "Reload").Expect(Who.A, "Empty light", "off")
                .Expect(Who.Everyone, "Ammo", "value:4", 3f).Expect(Who.A, "Reloading light", "off", 3f);
            magazine.Check("reset: the magazine is full again, the board clean")
                .Do(Who.A, "press", "Reset", null, 1.2f)
                .Expect(Who.Everyone, "Ammo", "value:4").Expect(Who.Everyone, "Board hits", "text:Hits 0");
            yield return magazine;
        }

        // A Ray shot is invisible (user test 2026-10-13: "most fire buttons show nothing"). A tracer: one stretched,
        // glowing particle per shot from the muzzle, dying on the first collider it meets (plate, wall). Only a
        // look: no Hit Source reads it, the Ray decides the hit.
        private static ParticleSystem _tracer(ExhibitBuilder ctx, Transform muzzle, float range)
        {
            var tracer = ctx.Add<ParticleSystem>(ctx.Group("Tracer", Vector3.zero, muzzle).gameObject);
            tracer.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var tracerMain = tracer.main;
            tracerMain.loop = false;
            tracerMain.playOnAwake = false;
            tracerMain.startSpeed = 15f;
            tracerMain.startLifetime = range / 15f;
            tracerMain.startSize = 0.025f;
            tracerMain.gravityModifier = 0f;
            tracerMain.simulationSpace = ParticleSystemSimulationSpace.World;
            var tracerEmission = tracer.emission;
            tracerEmission.rateOverTime = 0f;
            var tracerShape = tracer.shape;
            tracerShape.enabled = false; // a straight line along the muzzle's +Z
            var collision = tracer.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.lifetimeLoss = 1f; // gone at the plate or the wall
            collision.bounce = 0f;
            var tracerRenderer = tracer.GetComponent<ParticleSystemRenderer>();
            tracerRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            tracerRenderer.velocityScale = 0.04f; // a ~60 cm streak at 15 m/s
            tracerRenderer.lengthScale = 1f;
            tracerRenderer.sharedMaterial = ShowroomKit.Material(ShowroomKit.ColorName("Tracer Light", Warm), Warm, true);
            return tracer;
        }

        // The magazine blaster (SDK-178): the shooter stands at the blaster 1.2 m in front of the root, the board 1.2 m
        // behind it; every check target is a direct child of the exhibit root
        private static void _magazine(ExhibitBuilder ctx)
        {
            const float shooterZ = -1.2f, targetZ = 1.2f;

            var ammo = ctx.Add<SyncedValue>(ctx.Group("Ammo", new Vector3(-0.6f, 1.0f, shooterZ)).gameObject);
            ammo.min = 0f;
            ammo.max = 4f;
            ammo.startValue = 4f;
            ammo.integer = true;
            ammo.saveWithSession = false;
            var ammoText = ctx.Text("Ammo text", new Vector3(-0.6f, 1.4f, shooterZ), "Ammo 4", 0.008f);
            var ammoDisplay = ctx.Add<ValueDisplay>(ammoText.gameObject);
            ammoDisplay.value = ammo;
            ammoDisplay.prefix = "Ammo ";
            Wire.Text(ammoDisplay.OnTextChanged, ammoText);

            var blaster = ctx.Grabbable("Blaster", PrimitiveType.Cube, new Vector3(0f, 1.1f, shooterZ), new Vector3(0.05f, 0.08f, 0.2f), Red);
            blaster.enableUse = true;
            var model = blaster.transform.GetChild(0);
            var source = ctx.Add<HitSource>(model.gameObject);
            source.mode = HitSourceMode.Ray;
            source.shootOnUse = true;
            source.automatic = false;
            source.cooldown = 0.1f;
            source.hitInterval = 0f; // every shot of a burst counts on the one board
            source.burst = 3;
            source.ammo = ammo;
            source.reloadSeconds = 0.5f;
            source.range = 4f;
            source.muzzle = ctx.Group("Muzzle", new Vector3(0f, 0f, 0.55f), model);
            // the tracer: On Shot runs on the holder's device only (README: "This person only")
            Wire.Call(source.OnShot, _tracer(ctx, source.muzzle, 4f).Emit, 1);

            var empty = ctx.Light("Empty light", new Vector3(0.6f, 1.45f, shooterZ), Red);
            ctx.Caption(empty.transform, "Empty");
            Wire.SetActive(source.OnEmpty, empty, true);
            Wire.SetActive(source.OnReloadStarted, empty, false);
            var reloading = ctx.Light("Reloading light", new Vector3(0.8f, 1.45f, shooterZ), Warm);
            ctx.Caption(reloading.transform, "Reloading");
            Wire.SetActive(source.OnReloadStarted, reloading, true);
            Wire.SetActive(source.OnReloaded, reloading, false);

            var reload = ctx.Button("Reload", new Vector3(0.6f, 0.95f, -1.6f), InteractiveButtonMode.Button, Blue, "Reload");
            reload.networked = true;
            Wire.Call(reload.OnClicked, source.Reload);

            var board = ctx.Shape("Board", PrimitiveType.Cube, new Vector3(0f, 1.1f, targetZ), new Vector3(0.6f, 0.6f, 0.03f), Blue);
            ctx.Add<BoxCollider>(board);
            ctx.Caption(board.transform, "Board");
            var target = ctx.Add<HitTarget>(board);
            var hitsText = ctx.Text("Board hits", new Vector3(0f, 1.6f, targetZ), "Hits 0", 0.008f);
            var hitsDisplay = ctx.Add<ValueDisplay>(hitsText.gameObject);
            hitsDisplay.prefix = "Hits ";
            Wire.Text(hitsDisplay.OnTextChanged, hitsText);
            Wire.Call<int>(target.OnHitCountChanged, hitsDisplay.SetNumber);
        }

        // The shooting gallery (SDK-118, plan D13): lanes along +Z, every object is a direct child of the exhibit root
        // (the check targets resolve as root.Find(name)) except turret visuals, muzzles and the ring's visual
        private static void _shootingGallery(ExhibitBuilder ctx)
        {
            const float shooterZ = -1.2f, targetZ = 1.2f, buttonZ = -1.6f, laneY = 1.2f;
            var steel = new Color(0.5f, 0.52f, 0.56f);

            // A turret: an empty group with an un-collidered visual and a Muzzle child; identity rotation fires along +Z
            HitSource Turret(string name, float x, float y, float z, float yaw, float muzzleZ = 0.12f)
            {
                var group = ctx.Group(name, new Vector3(x, y, z));
                group.localRotation = Quaternion.Euler(0f, yaw, 0f);
                ctx.Shape(name + " visual", PrimitiveType.Cube, Vector3.zero, new Vector3(0.1f, 0.1f, 0.24f), steel, group);
                var muzzle = ctx.Group("Muzzle", new Vector3(0f, 0f, muzzleZ), group);
                var source = ctx.Add<HitSource>(group.gameObject);
                source.mode = HitSourceMode.Ray;
                source.shootOnUse = false;
                source.muzzle = muzzle;
                source.range = 4f;
                return source;
            }

            // A Ray shot is invisible (user test 2026-10-13: "most fire buttons show nothing"). A tracer: one stretched,
            // glowing particle per shot from the muzzle, dying on the first collider it meets (plate, wall). Only a
            // look: no Hit Source reads it, the Ray decides the hit.
            ParticleSystem Tracer(Transform muzzle, float range) => _tracer(ctx, muzzle, range);

            // The networked button that fires a turret. Its On Clicked runs on every device, the turret's Shoot() only on
            // the presser's (replays are skipped), so the tracer hangs on the button: everyone sees the shot
            InteractiveButton Fire(string name, float x, Color color, HitSource turret = null)
            {
                var button = ctx.Button(name, new Vector3(x, 0.95f, buttonZ), InteractiveButtonMode.Button, color, "Fire");
                button.networked = true;
                if (turret == null) return button; // the dart lane wires its own emitter
                Wire.Call(button.OnClicked, turret.Shoot);
                Wire.Call(button.OnClicked, Tracer(turret.muzzle, turret.range).Emit, 1);
                return button;
            }

            // A plate: a thin cube with a solid collider and a Hit Target, plus its hit count on a text
            HitTarget Plate(string name, float x, float y, float z, float yaw, Color color)
            {
                var plate = ctx.Shape(name, PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(0.4f, 0.4f, 0.03f), color);
                plate.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                ctx.Add<BoxCollider>(plate);
                ctx.Caption(plate.transform, name);
                var target = ctx.Add<HitTarget>(plate);
                Count(name + " hits", target, new Vector3(x, 1.7f, z));
                return target;
            }

            void Count(string name, HitTarget target, Vector3 position)
            {
                var text = ctx.Text(name, position, "Hits 0");
                var display = ctx.Add<ValueDisplay>(text.gameObject);
                display.prefix = "Hits ";
                Wire.Text(display.OnTextChanged, text);
                Wire.Call<int>(target.OnHitCountChanged, display.SetNumber);
            }

            // Lane -2.2: Plate A, the lamp (Event Gate: hit at least 3) and a personal-space capsule in the line of fire
            var turretPlate = Turret("Turret plate", -2.2f, laneY, shooterZ, 0f);
            Fire("Fire plate", -2.2f, Red, turretPlate);
            var plateA = Plate("Plate A", -2.2f, laneY, targetZ, 0f, Warm);
            var lamp = ctx.Light("Plate A lamp", new Vector3(-2.2f, 1.95f, targetZ), Green);
            var gate = ctx.Add<EventGate>(ctx.Group("Plate A gate", new Vector3(-2.2f, 1.9f, targetZ)).gameObject);
            gate.inputs = new[] { "Hit at least 3" };
            gate.sources = new[] { new EventGateSource { component = plateA, state = EventGateSourceState.HitCountAtLeast, number = 3f } };
            gate.mode = EventGateMode.AllOf;
            Wire.SetActive(gate.OnSatisfied, lamp, true);
            Wire.SetActive(gate.OnUnsatisfied, lamp, false);
            var personalSpace = ctx.Group("Personal space", new Vector3(-2.2f, laneY, 0f));
            personalSpace.gameObject.layer = 2;
            var capsule = ctx.Add<CapsuleCollider>(personalSpace.gameObject);
            capsule.radius = 0.15f;
            capsule.height = 1.0f;

            // Lane -1.5: Plate B faces the visitors (blue Z towards -Z), the turret shoots it from behind
            var turretBack = Turret("Turret back", -1.5f, laneY, 1.9f, 180f);
            Fire("Fire back", -1.5f, Red, turretBack);
            var plateB = Plate("Plate B", -1.5f, laneY, targetZ, 180f, Blue);
            plateB.directionCheck = HitDirection.FromFront;

            // Lane -0.8: a wall between the turret and Plate C
            var turretWall = Turret("Turret wall", -0.8f, laneY, shooterZ, 0f);
            Fire("Fire wall", -0.8f, Red, turretWall);
            var wall = ctx.Shape("Wall", PrimitiveType.Cube, new Vector3(-0.8f, laneY, 0.5f), new Vector3(0.6f, 0.6f, 0.05f), steel);
            ctx.Add<BoxCollider>(wall);
            Plate("Plate C", -0.8f, laneY, targetZ, 0f, Warm);

            // Lane -0.1: darts. The networked click emits one dart on every device; the deciding device counts it once
            var emitter = ctx.Group("Dart emitter", new Vector3(-0.1f, laneY, shooterZ));
            ctx.Shape("Dart emitter visual", PrimitiveType.Cube, Vector3.zero, new Vector3(0.1f, 0.1f, 0.24f), Warm, emitter);
            var darts = ctx.Add<ParticleSystem>(emitter.gameObject);
            darts.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = darts.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startSpeed = 11f;
            main.startLifetime = 0.6f;
            main.startSize = 0.03f;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = darts.emission;
            emission.rateOverTime = 0f;
            var shape = darts.shape;
            shape.enabled = false; // a straight line along +Z, no cone
            darts.GetComponent<ParticleSystemRenderer>().sharedMaterial = ShowroomKit.Material(ShowroomKit.ColorName("Dart Light", Warm), Warm, true);
            var dartSource = ctx.Add<HitSource>(emitter.gameObject);
            dartSource.mode = HitSourceMode.Particles;
            dartSource.particles = darts;
            var fireDarts = Fire("Fire darts", -0.1f, Red);
            Wire.Call(fireDarts.OnClicked, darts.Emit, 1);
            Plate("Plate D", -0.1f, laneY, targetZ, 0f, Warm);

            // Lane +0.6: the muzzle sits inside Plate E (its world position is the plate's centre)
            var turretClose = Turret("Turret close", 0.6f, laneY, shooterZ, 0f, 0.3f);
            Fire("Fire close", 0.6f, Red, turretClose);
            Plate("Plate E", 0.6f, laneY, -0.9f, 0f, Warm);

            // Lane +1.3: a blaster (grab + trigger, automatic) at the board, and the ring with its ball
            var blaster = ctx.Grabbable("Blaster", PrimitiveType.Cube, new Vector3(1.3f, 1.1f, shooterZ), new Vector3(0.05f, 0.08f, 0.2f), Red);
            blaster.enableUse = true;
            var blasterModel = blaster.transform.GetChild(0);
            var blasterSource = ctx.Add<HitSource>(blasterModel.gameObject);
            blasterSource.mode = HitSourceMode.Ray;
            blasterSource.shootOnUse = true;
            blasterSource.automatic = true;
            blasterSource.cooldown = 0.1f;
            blasterSource.muzzle = ctx.Group("Muzzle", new Vector3(0f, 0f, 0.55f), blasterModel);
            // the blaster's tracer: On Shot runs on the holder's device only (README: "This person only")
            Wire.Call(blasterSource.OnShot, Tracer(blasterSource.muzzle, 4f).Emit, 1);
            var board = ctx.Shape("Board", PrimitiveType.Cube, new Vector3(1.3f, 1.1f, 1.6f), new Vector3(0.6f, 0.6f, 0.03f), Blue);
            ctx.Add<BoxCollider>(board);
            ctx.Caption(board.transform, "Board");
            Count("Board hits", ctx.Add<HitTarget>(board), new Vector3(1.3f, 1.6f, 1.6f));

            var ring = ctx.Group("Ring", new Vector3(1.3f, 1.0f, 0f));
            var ringBox = ctx.Add<BoxCollider>(ring.gameObject);
            ringBox.isTrigger = true;
            ringBox.size = new Vector3(0.5f, 0.1f, 0.5f);
            ctx.Shape("Ring visual", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.5f, 0.01f, 0.5f), Green, ring, emissive: true);
            var ringTarget = ctx.Add<HitTarget>(ring.gameObject);
            ringTarget.directionCheck = HitDirection.FromAbove;
            Count("Ring hits", ringTarget, new Vector3(1.3f, 1.6f, 0f));
            ctx.Group("Ball above", new Vector3(1.3f, 1.4f, 0f));
            ctx.Group("Ball in", new Vector3(1.3f, 1.0f, 0f));
            ctx.Group("Ball below", new Vector3(1.3f, 0.6f, 0f));
            // On a stand at hand height (skill: grab heights 0.9-1.3 m), not on the floor
            _movingSolid(ctx, "Ball stand", new Vector3(1.3f, 0.45f, -0.5f), new Vector3(0.16f, 0.9f, 0.16f), steel);
            var ball = ctx.Grabbable("Ball", PrimitiveType.Sphere, new Vector3(1.3f, 0.96f, -0.5f), Vector3.one * 0.12f, White);
            var ballSource = ctx.Add<HitSource>(ball.transform.GetChild(0).gameObject);
            ballSource.mode = HitSourceMode.Contact;

            // Lane +2.1: a person at the Spot. Shooting them scores for the shooter and costs the one hit 25 points
            var turretDummy = Turret("Turret dummy", 2.1f, 1.6f, shooterZ, 0f);
            Fire("Fire dummy", 2.1f, Red, turretDummy);
            var blaster2 = ctx.Grabbable("Blaster 2", PrimitiveType.Cube, new Vector3(2.45f, 1.1f, -1.5f), new Vector3(0.05f, 0.08f, 0.2f), Red); // hand height, beside the Fire dummy button
            blaster2.enableUse = true;
            var blaster2Model = blaster2.transform.GetChild(0);
            var blaster2Source = ctx.Add<HitSource>(blaster2Model.gameObject);
            blaster2Source.mode = HitSourceMode.Ray;
            blaster2Source.shootOnUse = true;
            blaster2Source.automatic = true;
            blaster2Source.cooldown = 0.1f;
            blaster2Source.muzzle = ctx.Group("Muzzle", new Vector3(0f, 0f, 0.55f), blaster2Model);
            // the blaster's tracer: On Shot runs on the holder's device only (README: "This person only")
            Wire.Call(blaster2Source.OnShot, Tracer(blaster2Source.muzzle, 4f).Emit, 1);
            ctx.Group("Spot", new Vector3(2.1f, 1.6f, targetZ));

            var score = ctx.Add<GroupValue>(ctx.Group("Score", new Vector3(2.1f, 1.0f, -1.6f)).gameObject);
            score.whoCounts = GroupValueWhoCounts.WhoSetAValue;
            score.integer = true;
            score.min = 0f;
            score.max = 1000f;
            score.step = 1f;
            var hp = ctx.Add<GroupValue>(ctx.Group("HP", new Vector3(2.1f, 1.0f, -1.7f)).gameObject);
            hp.startValue = 100f;
            hp.min = 0f;
            hp.max = 100f;
            hp.integer = true;
            hp.whoCounts = GroupValueWhoCounts.EveryonePresent;

            var people = ctx.Add<HitTarget>(ctx.Group("People", new Vector3(2.1f, 1.0f, targetZ)).gameObject);
            people.targets = HitTargetKind.People;
            people.bodyParts = HitBodyParts.Head | HitBodyParts.Torso;
            Count("People hits", people, new Vector3(2.1f, 2.3f, targetZ));
            Wire.Call(people.OnHit, score.IncrementMine);
            Wire.Call(people.OnLocalHit, hp.AddMine, -25f);

            var scoreText = ctx.Text("Score mine", new Vector3(2.1f, 2.0f, buttonZ), "Score 0");
            var scoreDisplay = ctx.Add<ValueDisplay>(scoreText.gameObject);
            scoreDisplay.prefix = "Score ";
            Wire.Text(scoreDisplay.OnTextChanged, scoreText);
            Wire.Call<float>(score.OnMineChanged, scoreDisplay.SetNumber);
            var hpText = ctx.Text("HP mine", new Vector3(2.1f, 1.85f, buttonZ), "HP 100");
            var hpDisplay = ctx.Add<ValueDisplay>(hpText.gameObject);
            hpDisplay.prefix = "HP ";
            Wire.Text(hpDisplay.OnTextChanged, hpText);
            Wire.Call<float>(hp.OnMineChanged, hpDisplay.SetNumber);
        }
    }
}
