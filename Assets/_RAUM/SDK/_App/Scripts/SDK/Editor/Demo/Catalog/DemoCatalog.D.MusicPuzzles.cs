using System.Collections.Generic;
using _App.AppAssets.Tools.ToolFactory;
using Raum.Sdk;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using static RaumSdkTest.Demo.DemoCatalog.MusicPuzzlesKit;

namespace RaumSdkTest.Demo
{
    public static partial class DemoCatalog
    {
        // Chunk C10 owns this file (D-M1, D-M2, D-P1 … D-P3, shelf). The build code of the demos is copied from the
        // Showroom exhibits theremin, two-rooms-music, code-lock, puzzle-run and right-or-wrong (never referenced) and
        // adapted to the DESIGN §7 texts; the Showroom's colours and helpers live in MusicPuzzlesKit below.
        [DemoGroup(DemoArea.Demos, "Music & Instruments", 1)]
        private static IEnumerable<DemoSpec> Music()
        {
            // --- D-M1 Theremin (exhibit theremin): the right hand near a rod sets the pitch, the left hand over a ring the loudness
            var theremin = new DemoSpec
            {
                Id = "demo-music-theremin",
                Title = "Theremin: play a tone with your hands",
                WhatItDoes = "A theremin. Move your hands in the air and play a tone. No touching.",
                Try = "1. Hold your right hand near the rod. 2. Move it away. 3. Lift your left hand over the ring. 4. Take both hands out.",
                Expect = "The tone gets higher as your hand goes away from the rod. It gets louder as your left hand rises. Everyone hears the same tone.",
                BuiltWith = "Position Value \"Pitch\" (Distance to a Line, Hand Right, Exponential, 220 to 880 Hz) → Audio Source `pitch` · Position Value \"Volume\" (Box, Hand Left, Y 0 to 1, Go To Rest 0) → `volume` · Unity Audio Source (looping tone), no script",
                Needed = "Hand tracking or controllers (the hands are measured)",
                Source = "exhibit theremin, 7.27",
                ManualCheck = "play it with both hands; a second person hears the same tone",
                SyncedBudget = 1,
                Footprint = Footprint.Large,
                Build = ctx =>
                {
                    var rod = ctx.Group("Antenna", ctx.OnTop(0.4f, 0.4f));
                    ctx.Shape("Rod", PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0f), new Vector3(0.015f, 0.25f, 0.015f), RecipeStone, rod);
                    var pitch = ctx.Add<PositionValue>(rod.gameObject);
                    pitch.shape = PositionShape.Distance;
                    pitch.distanceTo = PositionDistanceTo.Line;
                    pitch.lineLength = 0.5f;
                    pitch.minDistance = 0.05f;
                    pitch.maxDistance = 0.6f;
                    pitch.source = PositionSource.Person;
                    pitch.anchor = PlayerAnchor.HandRight;
                    pitch.who = PositionWho.WhoeverIsInside;
                    pitch.distance = new PositionAxis { valueAtStart = 2f, valueAtEnd = 0.5f, curve = PositionCurve.Exponential, onExit = PositionExit.Hold, restValue = 1f };
                    pitch.smoothSeconds = 0.05f;
                    pitch.roundDigits = -1;
                    ctx.Group("Near point", new Vector3(0.10f, 0.25f, 0f), rod);
                    ctx.Group("Far point", new Vector3(0.55f, 0.25f, 0f), rod);

                    var ring = ctx.Group("Loop volume", ctx.OnTop(-0.4f, 0.4f));
                    ctx.Shape("Ring N", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.15f), new Vector3(0.3f, 0.02f, 0.02f), Warm, ring);
                    ctx.Shape("Ring S", PrimitiveType.Cube, new Vector3(0f, 0.02f, -0.15f), new Vector3(0.3f, 0.02f, 0.02f), Warm, ring);
                    ctx.Shape("Ring E", PrimitiveType.Cube, new Vector3(0.15f, 0.02f, 0f), new Vector3(0.02f, 0.02f, 0.3f), Warm, ring);
                    ctx.Shape("Ring W", PrimitiveType.Cube, new Vector3(-0.15f, 0.02f, 0f), new Vector3(0.02f, 0.02f, 0.3f), Warm, ring);
                    var volume = ctx.Add<PositionValue>(ring.gameObject);
                    volume.shape = PositionShape.Box;
                    volume.center = new Vector3(0f, 0.2f, 0f);
                    volume.size = new Vector3(0.3f, 0.25f, 0.3f);
                    volume.source = PositionSource.Person;
                    volume.anchor = PlayerAnchor.HandLeft;
                    volume.who = PositionWho.WhoeverIsInside;
                    volume.y = new PositionAxis { valueAtStart = 0f, valueAtEnd = 1f, onExit = PositionExit.GoToRest, restValue = 0f };
                    volume.smoothSeconds = 0.05f;
                    volume.roundDigits = -1;
                    ctx.Group("Top point", new Vector3(0f, 0.32f, 0f), ring);
                    ctx.Group("Mid point", new Vector3(0f, 0.2f, 0f), ring);

                    var speaker = ctx.Group("Speaker", ctx.OnTop(0f, 0.6f, 0.1f));
                    ctx.Shape("Box", PrimitiveType.Cube, Vector3.zero, new Vector3(0.16f, 0.2f, 0.12f), RecipeStone, speaker);
                    var audio = speaker.gameObject.AddComponent<AudioSource>();
                    audio.clip = DemoAudio.Tone(220, 1f);
                    audio.loop = true;
                    audio.playOnAwake = true;
                    audio.volume = 0f;
                    audio.pitch = 1f;
                    audio.spatialBlend = 1f;
                    audio.spatialize = true;
                    audio.minDistance = 1f;
                    audio.maxDistance = 10f;
                    speaker.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 3000f; // untested in a bundle: drop this line if it sounds worse

                    Wire.Call<float>(pitch.OnDistanceChanged, _setter(audio, "set_pitch"));
                    Wire.Call<float>(volume.OnYChanged, _setter(audio, "set_volume"));

                    var playing = ctx.Light("Playing light", ctx.OnTop(-0.4f, 0.1f, 0.05f), Green);
                    Wire.SetActive(volume.OnEntered, playing, true);
                    Wire.SetActive(volume.OnExited, playing, false);
                    ctx.Caption(playing.transform, "Playing");
                },
            };
            theremin.Check("silent at start")
                .Expect(Who.Everyone, "Loop volume", "pv-outside").Expect(Who.Everyone, "Loop volume", "pv-y:0")
                .Expect(Who.Everyone, "Antenna", "pv-outside").Expect(Who.Everyone, "Playing light", "off");
            theremin.Check("another player's hands play it").OnlyWithTwo()
                .Do(Who.A, "test-hand", "Antenna/Near point", "right").Do(Who.B, "test-hand", "Antenna/Near point", "right")
                .Expect(Who.Everyone, "Antenna", "pv-inside").Expect(Who.Everyone, "Antenna", "pv-notmine").Expect(Who.Everyone, "Antenna", "pv-dist:1.763", 3f)
                .Do(Who.A, "test-hand", "Antenna/Far point", "right").Do(Who.B, "test-hand", "Antenna/Far point", "right")
                .Expect(Who.Everyone, "Antenna", "pv-dist:0.567", 3f)
                .Do(Who.A, "test-hand", "Loop volume/Top point", "left").Do(Who.B, "test-hand", "Loop volume/Top point", "left")
                .Expect(Who.Everyone, "Loop volume", "pv-y:0.98", 3f).Expect(Who.Everyone, "Playing light", "on")
                .Do(Who.A, "test-hand", null, "left-off").Do(Who.B, "test-hand", null, "left-off")
                .Expect(Who.Everyone, "Loop volume", "pv-y:0", 3f).Expect(Who.Everyone, "Playing light", "off")
                .Do(Who.A, "test-hand", null, "right-off").Do(Who.B, "test-hand", null, "right-off")
                .Expect(Who.Everyone, "Antenna", "pv-outside").Expect(Who.Everyone, "Antenna", "pv-dist:0.567"); // Hold
            yield return theremin;

            // --- D-M2 Two rooms, two doors, voices and music per room (exhibit two-rooms-music)
            var rooms = new DemoSpec
            {
                Id = "demo-music-two-rooms",
                Title = "Two rooms, two doors, voices and music per room",
                WhatItDoes = "Two meeting rooms. Each has its own music and its own voices.",
                Try = "1. Start music at both Music Boxes. 2. Go into room A and close the door. 3. Talk. 4. Open the door.",
                Expect = "With the door closed you hear only room A. With the door open you hear both rooms. The other room's music comes through the doorway.",
                BuiltWith = "Voice Zone per room (Medium, Private Room; the location-wide Low zone of this scene is the fallback) · two Interactive Hinges (the doors) → Event Gate (Any Of: door 1 Open, door 2 Open) → On Satisfied: both room zones `SetZoneActive(false)`, doorway Music Speaker Group `FadeIn()`; On Unsatisfied: `SetZoneActive(true)`, `FadeOut()` · Spawner_MusicStation per room · Spawner_MusicSpeaker x4 (Range 6 m, Station set; the two doorway speakers start at level 0)",
                Needed = "Two people for the voices; a Music Box in each room",
                Source = "exhibit two-rooms-music, 7.6",
                ManualCheck = "voices and music: closed doors separate the rooms, an open door joins them",
                SyncedBudget = 2,
                Footprint = Footprint.Floor,
                FloorWidth = 4.6f,
                FloorDepth = 3.2f,
                SignTop = 3.1f,
                Build = ctx =>
                {
                    var roomsRoot = ctx.Group("Rooms", new Vector3(0.3f, 0f, 1.7f));
                    var wallColor = new Color(0.55f, 0.56f, 0.6f);
                    _movingSolid(ctx, "Back wall", new Vector3(0f, 1.1f, 1.4f), new Vector3(4.0f, 2.2f, 0.06f), wallColor, roomsRoot);
                    _movingSolid(ctx, "Left wall", new Vector3(-2.0f, 1.1f, 0f), new Vector3(0.06f, 2.2f, 2.8f), wallColor, roomsRoot);
                    _movingSolid(ctx, "Right wall", new Vector3(2.0f, 1.1f, 0f), new Vector3(0.06f, 2.2f, 2.8f), wallColor, roomsRoot);
                    // The dividing wall with two door openings (0.8 m each): a piece before, between and behind them
                    _movingSolid(ctx, "Divider front", new Vector3(0f, 1.1f, -1.2f), new Vector3(0.06f, 2.2f, 0.4f), wallColor, roomsRoot);
                    _movingSolid(ctx, "Divider middle", new Vector3(0f, 1.1f, 0f), new Vector3(0.06f, 2.2f, 1.2f), wallColor, roomsRoot);
                    _movingSolid(ctx, "Divider back", new Vector3(0f, 1.1f, 1.2f), new Vector3(0.06f, 2.2f, 0.4f), wallColor, roomsRoot);

                    VoiceZone RoomZone(string name, float x)
                    {
                        var room = ctx.Group(name, new Vector3(x, 0f, 0f), roomsRoot);
                        var zone = ctx.Add<VoiceZone>(room.gameObject);
                        zone.size = new Vector3(1.9f, 4f, 2.8f); // floor to 4 m, like a location room zone
                        zone.center = new Vector3(0f, 2f, 0f);
                        zone.voiceGroup = "demo-" + name.ToLowerInvariant().Replace(' ', '-');
                        zone.priority = VoicePriority.Medium;
                        zone.privateRoom = true; // closed: hears only itself, not the location-wide zone
                        ctx.Text(name + " sign", new Vector3(0f, 2.0f, 1.35f), name, 0.012f, room);
                        return zone;
                    }

                    var hallZone = RoomZone("Room A", -1.0f);
                    var lobbyZone = RoomZone("Room B", 1.0f);

                    InteractiveHinge Door(string name, float z)
                    {
                        var door = ctx.Group(name, new Vector3(0f, 0f, z), roomsRoot);
                        var hinge = ctx.Add<InteractiveHinge>(door.gameObject);
                        hinge.axis = HingeAxis.Y;
                        hinge.minAngle = -110f; // swings into both rooms, like the location doors
                        hinge.maxAngle = 110f;
                        var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        leaf.name = "Leaf";
                        leaf.transform.SetParent(door, false);
                        leaf.transform.localPosition = new Vector3(0f, 1.0f, 0.4f);
                        leaf.transform.localScale = new Vector3(0.04f, 2.0f, 0.8f);
                        leaf.GetComponent<Renderer>().sharedMaterial = DemoKit.Material("Paint_Door", new Color(0.6f, 0.45f, 0.3f));
                        // A handle on both sides: the door has to read as a door
                        _movingSolid(ctx, "Handle", new Vector3(0f, 1.0f, 0.7f), new Vector3(0.12f, 0.03f, 0.03f), MovingHandle, door);
                        return hinge;
                    }

                    var door1 = Door("Door 1", -1.0f);
                    var door2 = Door("Door 2", 0.6f);

                    // Music: a station per room (on the floor, facing the visitor), the room's speaker high on the back
                    // wall, a doorway speaker over each door playing the other room into this one. All speakers reach 6 m.
                    var hallStation = _musicStation(roomsRoot, "Room A music station", new Vector3(-1.5f, 0f, 1.0f));
                    var lobbyStation = _musicStation(roomsRoot, "Room B music station", new Vector3(1.5f, 0f, 1.0f));
                    _musicSpeaker(roomsRoot, "Room A speaker", new Vector3(-1.0f, 1.9f, 1.3f), hallStation, 1f);
                    _musicSpeaker(roomsRoot, "Room B speaker", new Vector3(1.0f, 1.9f, 1.3f), lobbyStation, 1f);
                    var doorway = ctx.Group("Doorway speakers", Vector3.zero, roomsRoot);
                    var doorwayGroup = ctx.Add<MusicSpeakerGroup>(doorway.gameObject);
                    var toHall = _musicSpeaker(doorway, "Room B music into room A", new Vector3(-0.3f, 1.9f, -1.0f), lobbyStation, 0f, Quaternion.Euler(0f, -90f, 0f));
                    var toLobby = _musicSpeaker(doorway, "Room A music into room B", new Vector3(0.3f, 1.9f, 0.6f), hallStation, 0f, Quaternion.Euler(0f, 90f, 0f));
                    var doorwaySpeakers = new List<MusicSpeakerSpawner>();
                    if (toHall != null) doorwaySpeakers.Add(toHall);
                    if (toLobby != null) doorwaySpeakers.Add(toLobby);
                    doorwayGroup.speakers = doorwaySpeakers.ToArray();

                    // One gate over both doors drives the zones and the doorway music, the same for everyone
                    var gateObject = ctx.Group("Doors gate", new Vector3(0f, 0f, -0.2f), roomsRoot);
                    var gate = ctx.Add<EventGate>(gateObject.gameObject);
                    gate.inputs = new[] { "Door 1 open", "Door 2 open" };
                    gate.sources = new[]
                    {
                        new EventGateSource { component = door1, state = EventGateSourceState.HingeOpen },
                        new EventGateSource { component = door2, state = EventGateSourceState.HingeOpen },
                    };
                    gate.mode = EventGateMode.AnyOf;
                    Wire.Call(gate.OnSatisfied, hallZone.SetZoneActive, false);
                    Wire.Call(gate.OnSatisfied, lobbyZone.SetZoneActive, false);
                    Wire.Call(gate.OnSatisfied, doorwayGroup.FadeIn);
                    Wire.Call(gate.OnUnsatisfied, hallZone.SetZoneActive, true);
                    Wire.Call(gate.OnUnsatisfied, lobbyZone.SetZoneActive, true);
                    Wire.Call(gate.OnUnsatisfied, doorwayGroup.FadeOut);
                    var openLight = ctx.Light("Doors open light", new Vector3(0f, 2.35f, -0.2f), Warm, parent: roomsRoot);
                    Wire.SetActive(gate.OnSatisfied, openLight, true);
                    Wire.SetActive(gate.OnUnsatisfied, openLight, false);
                },
            };
            rooms.Check("a door open joins the rooms for everyone, both closed separates them")
                .Expect(Who.Everyone, "Rooms/Doors open light", "off")
                .Do(Who.A, "call", "Rooms/Door 1", "Open", 1.5f).Expect(Who.Everyone, "Rooms/Doors open light", "on", 3f)
                .Do(Who.B, "call", "Rooms/Door 2", "Open", 1.5f).Expect(Who.Everyone, "Rooms/Doors open light", "on")
                .Do(Who.A, "call", "Rooms/Door 1", "Close", 1.5f).Expect(Who.Everyone, "Rooms/Doors open light", "on", 3f)
                .Do(Who.B, "call", "Rooms/Door 2", "Close", 1.5f).Expect(Who.Everyone, "Rooms/Doors open light", "off", 3f);
            rooms.Check("closed rooms: inside is out of every other zone, an open door lets them back")
                .Do(Who.A, "enter", "Rooms/Room A", seconds: 0.5f)
                .Expect(Who.A, "Rooms/Room A", "voice:private", 3f)
                .Do(Who.B, "call", "Rooms/Door 1", "Open", 1.5f)
                .Expect(Who.A, "Rooms/Room A", "voice:open", 3f)
                .Do(Who.B, "call", "Rooms/Door 1", "Close", 1.5f)
                .Expect(Who.A, "Rooms/Room A", "voice:private", 3f)
                .Do(Who.A, "leave", seconds: 0.5f)
                .Expect(Who.A, "Rooms/Room A", "voice:open", 3f);
            yield return rooms;
        }

        [DemoGroup(DemoArea.Demos, "Puzzles & Escape", 2)]
        private static IEnumerable<DemoSpec> Puzzles()
        {
            // --- D-P1 Code lock (exhibit code-lock): Step(id) without sources, Reset All on a wrong digit, Fire Once, the keypad locks
            var codeLock = new DemoSpec
            {
                Id = "demo-puzzle-code-lock",
                Title = "Code lock: 1-9-1-9 opens the door",
                WhatItDoes = "A code lock. Press the digits in the right order.",
                Try = "1. Press 1 9 1 9. 2. Press Reset. 3. Press a wrong digit first. 4. After the door opened, press any key.",
                Expect = "A wrong digit buzzes and starts the code over. The right code opens the door for everyone. Then the keys stop working.",
                BuiltWith = "Step Sequence (Ids 1, 9, 1, 9; keys → `Step(id)`; On Wrong Step Reset All; Fire Once; On Completed → Interactive Hinge `Open()`) · ten Interactive Buttons (digits 0 to 9) · Interaction Scope on the keys (Sequence Completed, Invert) · Feedback (On Wrong Step → `PlayFail()`, On Completed → `PlaySuccess()`) · Synced Selector for the stars · Synced Value + Value Display for the presses",
                Needed = "Nobody else: one person can open it",
                Source = "exhibit code-lock",
                ManualCheck = "the buzz sounds on a wrong digit",
                SyncedBudget = 14,
                Footprint = Footprint.Large,
                Build = ctx =>
                {
                    var sequenceObject = ctx.Group("Code sequence", ctx.OnTop(0.1f, 0.5f));
                    var sequence = ctx.Add<StepSequence>(sequenceObject.gameObject);
                    sequence.steps = new[]
                    {
                        new SequenceStep { name = "1", id = 1 },
                        new SequenceStep { name = "9", id = 9 },
                        new SequenceStep { name = "1", id = 1 },
                        new SequenceStep { name = "9", id = 9 },
                    };
                    sequence.onWrongStep = WrongStepAction.ResetAll;
                    sequence.fireOnce = true;
                    sequence.saveWithSession = false;
                    var feedback = ctx.Add<Feedback>(sequenceObject.gameObject);
                    Wire.Call<int>(sequence.OnWrongStep, feedback.PlayFail);
                    Wire.Call(sequence.OnCompleted, feedback.PlaySuccess);

                    var presses = ctx.Counter("Presses", ctx.OnTop(-0.75f, 0.45f, 0.2f), "Presses ");

                    // The keypad locks once the code is complete (Sequence Completed, Invert)
                    var keypad = ctx.Group("Keypad", ctx.OnTop(-0.8f, 0f));
                    var scope = ctx.Add<InteractionScope>(keypad.gameObject);
                    scope.conditions = new[]
                    {
                        new ScopeCondition { kind = ScopeConditionKind.SequenceCompleted, sequence = sequence, invert = true },
                    };
                    for (var digit = 0; digit <= 9; digit++)
                    {
                        // Two rows of five: 1 2 3 4 5 behind, 6 7 8 9 0 in front
                        var row = digit >= 1 && digit <= 5 ? 1 : 0;
                        var column = digit >= 1 && digit <= 5 ? digit - 1 : (digit == 0 ? 4 : digit - 6);
                        var key = ctx.Button("Key " + digit, new Vector3(column * 0.15f, 0f, 0.1f + row * 0.16f), InteractiveButtonMode.Button, White, digit.ToString(), keypad);
                        Wire.Call(key.OnClicked, sequence.Step, digit);
                        Wire.Call(key.OnClicked, presses.Increment);
                    }

                    // The stars (shared, late joiners too): one text per step reached
                    var display = ctx.Group("Code display", ctx.OnTop(0.1f, 0.45f, 0.2f));
                    var selector = ctx.Add<SyncedSelector>(display.gameObject);
                    var options = new List<SelectorOption>();
                    var shown = new[] { "_ _ _ _", "* _ _ _", "* * _ _", "* * * _", "OPEN" };
                    for (var i = 0; i < shown.Length; i++)
                    {
                        var page = ctx.Text("Code " + i, Vector3.zero, shown[i], 0.012f, display).gameObject;
                        var option = new SelectorOption { label = "Code " + i, activeWhenSelected = new[] { page } };
                        DemoKit.InitEvents(option);
                        options.Add(option);
                    }

                    selector.options = options.ToArray();
                    selector.startSelection = 0;
                    selector.networked = false;
                    Wire.Call<int>(sequence.OnStepReached, selector.Select);

                    // The door: opened by the sequence, not by hand
                    var cabinet = _movingCabinet(ctx, "Door cabinet", 0.85f, "The door");
                    var hinge = ctx.Add<InteractiveHinge>(ctx.Group("Door", new Vector3(-0.22f, 0f, -0.15f), cabinet).gameObject);
                    hinge.axis = HingeAxis.Y;
                    hinge.minAngle = 0f;
                    hinge.maxAngle = 100f;
                    hinge.operatedBy = HingeOperation.Button;
                    hinge.swingSpeed = 120f;
                    _movingSolid(ctx, "Leaf", new Vector3(0.22f, 0.16f, -0.012f), new Vector3(0.42f, 0.3f, 0.02f), MovingWood, hinge.transform);
                    Wire.Call(sequence.OnCompleted, hinge.Open);
                },
            };
            codeLock.Check("a wrong digit starts again, the full code opens the door")
                .Do(Who.A, "press", "Keypad/Key 1").Do(Who.A, "press", "Keypad/Key 9").Do(Who.A, "press", "Keypad/Key 9")
                .Expect(Who.Everyone, "Code display/Code 0", "on")
                .Do(Who.A, "press", "Keypad/Key 1").Do(Who.A, "press", "Keypad/Key 9").Do(Who.A, "press", "Keypad/Key 1")
                .Expect(Who.Everyone, "Code display/Code 3", "on")
                .Do(Who.A, "press", "Keypad/Key 9")
                .Expect(Who.Everyone, "Code display/Code 4", "on").Expect(Who.Everyone, "Door cabinet/Door", "angle:100", 4f);
            codeLock.Check("the keypad locks once open")
                .Do(Who.A, "press", "Keypad/Key 1")
                .Expect(Who.Everyone, "Presses", "value:7").Expect(Who.Everyone, "Code display/Code 4", "on");
            codeLock.Check("two people type one code").OnlyWithTwo()
                .Do(Who.A, "press", "Reset").Expect(Who.Everyone, "Code display/Code 0", "on", 3f)
                .Do(Who.A, "press", "Keypad/Key 1").Do(Who.B, "press", "Keypad/Key 9").Do(Who.A, "press", "Keypad/Key 1").Do(Who.B, "press", "Keypad/Key 9")
                .Expect(Who.Everyone, "Code display/Code 4", "on").Expect(Who.Everyone, "Door cabinet/Door", "angle:100", 4f);
            yield return codeLock;

            // --- D-P2 Puzzle run (exhibit puzzle-run): collect the parts, place them, the gate opens. Three gems (the exhibit had two).
            var puzzle = new DemoSpec
            {
                Id = "demo-puzzle-run",
                Title = "Puzzle run: place the gems, the gate opens",
                WhatItDoes = "A puzzle run. Find the three gems and put them on the altar.",
                Try = "1. Press Start. 2. Find the gems around the court. 3. Put each gem on its place.",
                Expect = "When all three are placed, the gate opens for everyone — once. Your run time is on the board. Reset puts the gems back.",
                BuiltWith = "Grabbable Spawners x3 with Tag Components · Spawner_SnapDropZone x3 (Allowed Tags, Lock Snapped Object) below a Snap Zone Group · Event Gate (All Of, Fire Once, source All zones occupied) → Interactive Hinge `Open()`, Record Store `Complete()`, Synced Selector `Select(1)` · Start → Record Store `Begin()`; On Attempt Started → Reset Area `ResetAll()` + Synced Timer `Restart()` · On Wrong Object Released → `Mark(\"wrong\")` · Record Table · Reset Area (Ordered Reset, Keep Record Stores)",
                Needed = "Nobody else: one person can solve it",
                Source = "exhibit puzzle-run, 7.5",
                SyncedBudget = 14,
                Footprint = Footprint.Wide,
                HasReset = false,
                Build = ctx =>
                {
                    // 1 Station root: ordered reset that keeps the records
                    var area = ctx.Add<ResetArea>(ctx.Root.gameObject);
                    area.orderedReset = true;
                    area.keepRecordStores = true;
                    var store = _trainingStore(ctx, "Run store", 10);
                    var open = ctx.Light("Round open light", ctx.OnTop(-1.45f, 0.3f, 0.08f), Green, size: 0.05f);
                    Wire.SetActive(store.OnAttemptRunning, open, true);
                    Wire.SetActive(store.OnNoAttemptRunning, open, false);
                    ctx.Caption(open.transform, "Run open");

                    // 2 Parts and slots
                    ctx.Grabbable("Gem red", PrimitiveType.Cylinder, ctx.OnTop(-1.15f, 0.55f), new Vector3(0.05f, 0.03f, 0.05f), Red, "gem-red");
                    ctx.Grabbable("Gem blue", PrimitiveType.Cube, ctx.OnTop(-0.95f, 0.55f), new Vector3(0.06f, 0.06f, 0.06f), Blue, "gem-blue");
                    ctx.Grabbable("Gem green", PrimitiveType.Sphere, ctx.OnTop(-0.75f, 0.55f), Vector3.one * 0.06f, Green, "gem-green");
                    var slots = ctx.Group("Slots", Vector3.zero);
                    var group = ctx.Add<SnapZoneGroup>(slots.gameObject);
                    var zones = new List<SnapDropZoneSpawner>();
                    foreach (var (name, tag, x, color) in new[] { ("Slot red", "gem-red", -0.5f, Red), ("Slot blue", "gem-blue", -0.2f, Blue), ("Slot green", "gem-green", 0.1f, Green) })
                    {
                        var zone = ctx.Place(name, ctx.OnTop(x, 0.5f, 0.02f), new Vector3(0.1f, 0.08f, 0.1f), name, new[] { tag }, color);
                        if (zone == null) continue;
                        zone.transform.SetParent(slots, true);
                        zone.lockSnappedObject = true;
                        Wire.Call(zone.OnWrongObjectReleased, store.Mark, "wrong");
                        ctx.Changed(zone);
                        zones.Add(zone);
                    }

                    group.zones = zones.ToArray();

                    // 3 The gate and the treasure behind it
                    var gateFrame = ctx.Group("Gate", ctx.OnTop(0.55f, 0.5f));
                    ctx.Shape("Post left", PrimitiveType.Cube, new Vector3(-0.22f, 0.2f, 0f), new Vector3(0.04f, 0.4f, 0.04f), RecipeStone, gateFrame);
                    ctx.Shape("Post right", PrimitiveType.Cube, new Vector3(0.22f, 0.2f, 0f), new Vector3(0.04f, 0.4f, 0.04f), RecipeStone, gateFrame);
                    var door = ctx.Group("Door", new Vector3(-0.2f, 0f, 0f), gateFrame);
                    var hinge = ctx.Add<InteractiveHinge>(door.gameObject);
                    hinge.axis = HingeAxis.Y;
                    hinge.minAngle = 0f;
                    hinge.maxAngle = 100f;
                    hinge.operatedBy = HingeOperation.Button; // no Open/Close Button: the gate opens it (hinge-no-button is intended)
                    hinge.swingSpeed = 120f;
                    _movingSolid(ctx, "Leaf", new Vector3(0.2f, 0.2f, 0f), new Vector3(0.38f, 0.38f, 0.02f), MovingWood, door);
                    var openLight = ctx.Light("Open light", new Vector3(0f, 0.48f, 0f), Warm, parent: gateFrame);
                    Wire.SetActive(hinge.OnOpenChanged, openLight);

                    var revealObject = ctx.Group("Reveal", ctx.OnTop(0.55f, 0.8f));
                    var reveal = ctx.Add<SyncedSelector>(revealObject.gameObject);
                    var treasure = ctx.Shape("Treasure", PrimitiveType.Sphere, new Vector3(0f, 0.1f, 0f), Vector3.one * 0.12f, RecipeGold, revealObject, emissive: true);
                    var hidden = new SelectorOption { label = "Hidden" };
                    DemoKit.InitEvents(hidden);
                    var shown = new SelectorOption { label = "Shown", activeWhenSelected = new[] { treasure } };
                    DemoKit.InitEvents(shown);
                    reveal.options = new[] { hidden, shown };
                    reveal.startSelection = 0;

                    var solvedObject = ctx.Group("Solved gate", ctx.OnTop(0.25f, 0.8f));
                    var solved = ctx.Add<EventGate>(solvedObject.gameObject);
                    solved.inputs = new[] { "All gems placed" };
                    solved.sources = new[] { new EventGateSource { component = group, state = EventGateSourceState.SnapGroupAllOccupied } };
                    solved.mode = EventGateMode.AllOf;
                    solved.fireOnce = true;
                    Wire.Call(solved.OnSatisfied, hinge.Open);
                    Wire.Call(solved.OnSatisfied, store.Complete);
                    Wire.Call(solved.OnSatisfied, reveal.Select, 1);

                    // 4 A run: Start begins it, the ordered reset prepares the station, the stopwatch runs
                    var timerObject = ctx.Group("Stopwatch", ctx.OnTop(1.1f, 0.45f, 0.3f));
                    var timer = ctx.Add<SyncedTimer>(timerObject.gameObject);
                    timer.mode = SyncedTimerMode.Stopwatch;
                    timer.saveWithSession = false;
                    var display = ctx.Add<TimerDisplay>(timerObject.gameObject);
                    display.timer = timer;
                    display.show = TimerDisplayValue.Elapsed;
                    display.format = TimerDisplayFormat.MinutesSecondsTenths;
                    Wire.Text(display.OnTextChanged, ctx.Text("Time", Vector3.zero, "00:00.0", 0.009f, timerObject));

                    var start = ctx.Button("Start", ctx.OnTop(-1.45f, 0.12f), InteractiveButtonMode.Button, Green, "Start");
                    Wire.Call(start.OnClicked, store.Begin);
                    Wire.Call(store.OnAttemptStarted, area.ResetAll);
                    Wire.Call(store.OnAttemptStarted, timer.Restart);
                    Wire.Call(store.OnAttemptCompleted, timer.Pause);

                    _trainingTable(ctx, store, ctx.OnTop(1.1f, 0.85f, 0.25f), new[]
                    {
                        new RecordTableColumn { show = RecordTableColumnKind.Attempt, header = "#" },
                        new RecordTableColumn { show = RecordTableColumnKind.Duration, header = "Time" },
                        new RecordTableColumn { show = RecordTableColumnKind.MarkCount, key = "wrong", header = "Wrong" },
                        new RecordTableColumn { show = RecordTableColumnKind.Status, header = "Status" },
                    });

                    var reset = ctx.Button("Reset", ctx.OnTop(ctx.Width * 0.5f - 0.07f, 0.08f), InteractiveButtonMode.Button, DriverGrey, "Reset");
                    Wire.Call(reset.OnClicked, area.ResetAll);
                },
            };
            puzzle.Check("all gems placed: the gate opens, the treasure shows, the run is recorded")
                .Do(Who.A, "press", "Start", seconds: 1.5f).Expect(Who.Everyone, "Round open light", "on")
                .Do(Who.A, "wait", null, "1")
                .Do(Who.A, "snap", "Slots/Slot red", "Gem red", 0.8f).Expect(Who.Everyone, "Gate/Open light", "off")
                .Do(Who.B, "snap", "Slots/Slot blue", "Gem blue", 0.8f).Expect(Who.Everyone, "Gate/Open light", "off")
                .Do(Who.A, "snap", "Slots/Slot green", "Gem green", 0.8f)
                .Expect(Who.Everyone, "Gate/Open light", "on", 3f).Expect(Who.Everyone, "Reveal/Treasure", "on")
                .Expect(Who.Everyone, "Results/Table", "text:done", 3f).Expect(Who.Everyone, "Round open light", "off");
            puzzle.Check("a wrong slot counts an error; Start prepares the next run")
                .Do(Who.B, "press", "Start", seconds: 1.5f).Expect(Who.Everyone, "Round open light", "on")
                .Expect(Who.Everyone, "Gate/Open light", "off", 3f).Expect(Who.Everyone, "Reveal/Treasure", "off")
                .Do(Who.A, "wait", null, "1")
                .Do(Who.A, "offer", "Slots/Slot red", "Gem blue", 0.8f).Expect(Who.Everyone, "Slots/Slot red", "snapped:none")
                .Do(Who.A, "snap", "Slots/Slot red", "Gem red", 0.8f)
                .Do(Who.A, "snap", "Slots/Slot blue", "Gem blue", 0.8f)
                .Do(Who.A, "snap", "Slots/Slot green", "Gem green", 0.8f)
                .Expect(Who.Everyone, "Gate/Open light", "on", 3f)
                .Expect(Who.Everyone, "Results/Table", "text:1   done", 3f);
            yield return puzzle;

            // --- D-P3 Sorting board (exhibit right-or-wrong): every part snaps, the place says which (Accept Wrong Parts + Feedback)
            var sorting = new DemoSpec
            {
                Id = "demo-puzzle-sorting",
                Title = "Sorting board: right or wrong, the place tells you",
                WhatItDoes = "A sorting board. Put each shape on a place. The place says if it is right.",
                Try = "1. Put a shape on any place. 2. Put a wrong shape on a place. 3. Sort all three right.",
                Expect = "Green and a chime for a right part, red and a buzz for a wrong one, for everyone. With all three right the panel says Done.",
                BuiltWith = "Spawner_SnapDropZone x3 (Allowed Tags, Accept Wrong Parts; On Snapped → green light + Feedback `PlaySuccess()` on the place's mark, On Snapped Wrong → red light + `PlayFail()`, On Unsnapped → both off) · Grabbable Spawners x3 with Tag Components · Snap Zone Group (All Occupied counts right parts only) → Synced Selector `Select(1)` (the panel)",
                Needed = "Nobody else: one person can sort",
                Source = "exhibit right-or-wrong, 7.19",
                ManualCheck = "the chime and the buzz by ear, the flashes by eye in the headset",
                SyncedBudget = 8,
                Footprint = Footprint.Large,
                Build = ctx =>
                {
                    ctx.Grabbable("Round part", PrimitiveType.Cylinder, ctx.OnTop(-0.85f, 0.45f), new Vector3(0.06f, 0.02f, 0.06f), ObjectsPart, "round");
                    ctx.Grabbable("Square part", PrimitiveType.Cube, ctx.OnTop(-0.65f, 0.45f), new Vector3(0.07f, 0.04f, 0.07f), Red, "square");
                    ctx.Grabbable("Ball part", PrimitiveType.Sphere, ctx.OnTop(-0.45f, 0.45f), Vector3.one * 0.06f, Blue, "ball");
                    ctx.Group("Parking spot", ctx.OnTop(-0.85f, 0.1f, 0.05f));
                    var round = ctx.Place("Round place", ctx.OnTop(-0.15f, 0.45f), ObjectsPlaceSize, "Round parts", new[] { "round" });
                    var square = ctx.Place("Square place", ctx.OnTop(0.2f, 0.45f), ObjectsPlaceSize, "Square parts", new[] { "square" });
                    var ball = ctx.Place("Ball place", ctx.OnTop(0.55f, 0.45f), ObjectsPlaceSize, "Balls", new[] { "ball" });

                    GameObject Right(string name, float x)
                    {
                        var light = ctx.Light(name, ctx.OnTop(x - 0.07f, 0.45f, 0.3f), Green);
                        ctx.Caption(light.transform, "Right");
                        return light;
                    }

                    GameObject Wrong(string name, float x)
                    {
                        var light = ctx.Light(name, ctx.OnTop(x + 0.07f, 0.45f, 0.3f), Red);
                        ctx.Caption(light.transform, "Wrong");
                        return light;
                    }

                    var roundRight = Right("Round right", -0.15f);
                    var roundWrong = Wrong("Round wrong", -0.15f);
                    var squareRight = Right("Square right", 0.2f);
                    var squareWrong = Wrong("Square wrong", 0.2f);
                    var ballRight = Right("Ball right", 0.55f);
                    var ballWrong = Wrong("Ball wrong", 0.55f);

                    // The panel: "Sort the shapes" until all three places hold a right part, then "Done"
                    var panel = ctx.Group("Panel", ctx.OnTop(0.82f, 0.45f, 0.1f));
                    var selector = ctx.Add<SyncedSelector>(panel.gameObject);
                    var sortPage = ctx.Text("Sort", Vector3.zero, "Sort", 0.012f, panel).gameObject;
                    var donePage = ctx.Text("Done", Vector3.zero, "Done", 0.012f, panel).gameObject;
                    var sortOption = new SelectorOption { label = "Sort", activeWhenSelected = new[] { sortPage } };
                    DemoKit.InitEvents(sortOption);
                    var doneOption = new SelectorOption { label = "Done", activeWhenSelected = new[] { donePage } };
                    DemoKit.InitEvents(doneOption);
                    selector.options = new[] { sortOption, doneOption };
                    selector.startSelection = 0;
                    if (round == null || square == null || ball == null) return;

                    // The Feedback goes on the place's mark: the zone itself shows only its outline, hidden while a part is in
                    void WirePlace(SnapDropZoneSpawner zone, GameObject right, GameObject wrong)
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
                    WirePlace(ball, ballRight, ballWrong);

                    var group = ctx.Add<SnapZoneGroup>(ctx.Group("Snap Zone Group", ctx.OnTop(0.55f, 0.45f)).gameObject);
                    group.zones = new[] { round, square, ball };
                    Wire.Call(group.OnAllOccupied, selector.Select, 1);
                    Wire.Call(group.OnNotAllOccupied, selector.Select, 0);
                },
            };
            // One Reset per station, checks in sequence on one state: the counters add up (played since the last reset).
            // Each check first waits out the Feedbacks' Quiet Seconds (1 s after the reset / the last registration).
            sorting.Check("the right part: right light and success feedback, for everyone")
                .Do(Who.A, "wait", null, "1.2")
                .Do(Who.A, "snap", "Round place", "Round part", 0.6f).Expect(Who.Everyone, "Round right", "on")
                .Expect(Who.Everyone, "Round place mark", "feedback:1/0");
            sorting.Check("a wrong part snaps but is wrong; the group does not count it")
                .Do(Who.B, "unsnap", "Round place", null, 0.6f).Expect(Who.Everyone, "Round right", "off")
                .Do(Who.A, "offer", "Square place", "Round part", 0.8f).Expect(Who.Everyone, "Square place", "snapped:Round part")
                .Expect(Who.Everyone, "Square wrong", "on").Expect(Who.Everyone, "Square right", "off")
                .Expect(Who.Everyone, "Panel/Sort", "on")
                .Expect(Who.Everyone, "Square place mark", "feedback:0/1");
            sorting.Check("all three right: the panel says Done")
                .Do(Who.B, "unsnap", "Square place", null, 0.6f).Expect(Who.Everyone, "Square wrong", "off")
                .Do(Who.A, "snap", "Round place", "Round part", 0.6f)
                .Do(Who.A, "snap", "Square place", "Square part", 0.6f)
                .Do(Who.A, "snap", "Ball place", "Ball part", 0.6f)
                .Expect(Who.Everyone, "Panel/Done", "on", 3f).Expect(Who.Everyone, "Panel/Sort", "off");
            sorting.Check("reset is quiet: the panel starts again, the reset plays nothing")
                .Do(Who.A, "press", "Reset", null, 1.2f).Expect(Who.Everyone, "Panel/Sort", "on", 3f)
                .Expect(Who.Everyone, "Round place mark", "feedback:0/0").Expect(Who.Everyone, "Square place mark", "feedback:0/0");
            // Last: a wrong part stays in for `run-demo.sh late` (the joiner sees the red light, hears nothing)
            sorting.Check("left in for the late joiner")
                .Do(Who.A, "wait", null, "1.2")
                .Do(Who.A, "offer", "Square place", "Round part", 0.8f).Expect(Who.Everyone, "Square wrong", "on")
                .Expect(Who.Everyone, "Square place mark", "feedback:0/1");
            yield return sorting;

            // --- Shelf: Connect the Dots (Model Book item): a pad and a post sign, nothing else
            yield return _modelBookShelfPad("demo-puzzle-shelf-connect-the-dots", "Connect the Dots",
                "Connect the Dots: a crime whiteboard with pins and threads. Connect the right suspects and evidence. Right pairs glow green over time, wrong ones red. A clock counts your time.",
                "Take Connect the Dots from the Archive — if this workspace has it.",
                "Three items: the board, a thread, a rope. Everyone sees the same board.",
                "Model Book item: bundle showroom_connectthedots · needs a RAUM app with API level 3");
        }

        /// <summary>A Model Book shelf pad (DESIGN §7): a post sign and a floor mark in front of it, no behaviour.</summary>
        private static DemoSpec _modelBookShelfPad(string id, string title, string what, string take, string see, string builtWith)
        {
            return new DemoSpec
            {
                Id = id,
                Title = title,
                WhatItDoes = what,
                Try = take,
                Expect = see,
                BuiltWith = builtWith,
                Source = "Model Book shelf",
                Footprint = Footprint.Post,
                HasReset = false,
                Build = ctx => ctx.Decor("Shelf pad", PrimitiveType.Cube, new Vector3(0f, 0.004f, -0.4f), new Vector3(DemoSignKit.PostSignWidth, 0.008f, 0.5f), new Color(0.3f, 0.34f, 0.42f)),
            };
        }

        /// <summary>The Showroom's colours and helpers that the copied demos use (copied, not referenced: the Showroom is frozen).</summary>
        internal static class MusicPuzzlesKit
        {
            public static readonly Color Warm = new Color(1f, 0.85f, 0.5f);
            public static readonly Color RecipeGold = new Color(1f, 0.8f, 0.2f);
            public static readonly Color RecipeStone = new Color(0.45f, 0.46f, 0.5f);
            public static readonly Color MovingWood = new Color(0.6f, 0.45f, 0.3f);
            public static readonly Color MovingMetal = new Color(0.5f, 0.52f, 0.56f);
            public static readonly Color MovingHandle = new Color(0.15f, 0.6f, 0.9f);
            public static readonly Color ObjectsPart = new Color(0.85f, 0.65f, 0.3f);
            public static readonly Vector3 ObjectsPlaceSize = new Vector3(0.14f, 0.1f, 0.14f);

            /// <summary>The RAUM placeholders' front is their +Z; the visitor stands at -Z of every station, so they turn around.</summary>
            public static readonly Quaternion FaceVisitor = Quaternion.Euler(0f, 180f, 0f);

            /// <summary>A Unity property setter (set_pitch, set_volume) as a Dynamic float call.</summary>
            public static UnityAction<float> _setter(Object target, string setter) =>
                (UnityAction<float>)System.Delegate.CreateDelegate(typeof(UnityAction<float>), target, setter);

            /// <summary>A shape that keeps a solid box collider (handles, leaves, walls).</summary>
            public static GameObject _movingSolid(DemoStationBuilder ctx, string name, Vector3 localPosition, Vector3 scale, Color color, Transform parent = null)
            {
                var go = ctx.Shape(name, PrimitiveType.Cube, localPosition, scale, color, parent);
                go.AddComponent<BoxCollider>();
                return go;
            }

            /// <summary>A small cabinet body on the plinth with a label above it; its parts go below the returned group.</summary>
            public static Transform _movingCabinet(DemoStationBuilder ctx, string name, float x, string label)
            {
                var cabinet = ctx.Group(name, ctx.OnTop(x, 0.4f));
                ctx.Shape("Body", PrimitiveType.Cube, new Vector3(0f, 0.16f, 0.02f), new Vector3(0.46f, 0.32f, 0.32f), MovingMetal, cabinet);
                ctx.Text("Label", new Vector3(0f, 0.52f, 0f), label, 0.0055f, cabinet);
                return cabinet;
            }

            /// <summary>A Spawner_MusicStation placeholder facing the visitor (null when the SDK prefab is missing).</summary>
            public static ToolSpawnerBase _musicStation(Transform parent, string name, Vector3 localPosition)
            {
                var prefab = DemoKit.SpawnerPrefab("Spawner_MusicStation");
                if (prefab == null) return null;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.name = name;
                instance.transform.localPosition = localPosition;
                instance.transform.localRotation = FaceVisitor;
                return instance.GetComponent<ToolSpawnerBase>();
            }

            /// <summary>
            /// A Spawner_MusicSpeaker placeholder playing <paramref name="station"/> at <paramref name="startLevel"/>, Range 6 m,
            /// facing the visitor unless <paramref name="localRotation"/> says otherwise (null when the SDK prefab is missing).
            /// </summary>
            public static MusicSpeakerSpawner _musicSpeaker(Transform parent, string name, Vector3 localPosition, ToolSpawnerBase station, float startLevel, Quaternion? localRotation = null)
            {
                var prefab = DemoKit.SpawnerPrefab("Spawner_MusicSpeaker");
                if (prefab == null) return null;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.name = name;
                instance.transform.localPosition = localPosition;
                instance.transform.localRotation = localRotation ?? FaceVisitor;
                var speaker = instance.GetComponent<MusicSpeakerSpawner>();
                if (speaker == null) return null;
                var so = new SerializedObject(speaker);
                so.FindProperty("startLevel").floatValue = startLevel;
                so.FindProperty("range").floatValue = 6f;
                if (station != null) so.FindProperty("station").objectReferenceValue = station;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(speaker);
                return speaker;
            }

            /// <summary>A Record Store on its own object (Save With Session off: the demo starts empty).</summary>
            public static RecordStore _trainingStore(DemoStationBuilder ctx, string name, int maxRecords)
            {
                var go = ctx.Group(name, ctx.OnTop(-ctx.Width * 0.5f + 0.1f, ctx.Depth - 0.1f));
                var store = ctx.Add<RecordStore>(go.gameObject);
                store.maxRecords = maxRecords;
                store.saveWithSession = false;
                return store;
            }

            /// <summary>A small results board standing on the plinth: "Results/Table" shows the Record Table's text.</summary>
            public static RecordTable _trainingTable(DemoStationBuilder ctx, RecordStore store, Vector3 position, RecordTableColumn[] columns, string boardName = "Results")
            {
                var board = ctx.Group(boardName, position);
                ctx.Shape("Board", PrimitiveType.Cube, new Vector3(0f, 0f, 0.012f), new Vector3(0.6f, 0.24f, 0.02f), new Color(0.1f, 0.12f, 0.16f), board);
                var table = ctx.Add<RecordTable>(board.gameObject);
                table.recordStore = store;
                table.columns = columns;
                table.sort = RecordTableSort.NewestFirst;
                table.maxRows = 5;
                table.noRowsText = "No results yet";
                var text = ctx.Text("Table", new Vector3(-0.28f, 0.1f, 0f), "No results yet", 0.0035f, board, TextAnchor.UpperLeft);
                Wire.Text(table.OnTextChanged, text);
                return table;
            }
        }
    }
}
