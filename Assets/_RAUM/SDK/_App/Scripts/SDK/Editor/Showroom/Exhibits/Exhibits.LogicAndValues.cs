using System.Collections.Generic;
using Raum.Sdk;
using UnityEngine;

namespace RaumSdkTest.Showroom
{
    public static partial class ShowroomCatalog
    {
        [ShowroomZone(ShowroomZone.LogicAndValues)]
        private static IEnumerable<ExhibitSpec> LogicAndValues()
        {
            // --- Combine conditions: two of three, all three, all three and the cover closed
            var combine = new ExhibitSpec
            {
                Id = "combine-conditions",
                Title = "Combine conditions: two of three, all three, and the cover closed",
                Try = "Put the parts into the three glowing frames one after the other; take one out. Switch the cover open and closed.",
                Expect = "The count shows how many parts are in. Two: the first light. All three: the second light. All three and the cover closed: Ready — for everyone.",
                BuiltWith = "Three Spawner_SnapDropZones · Snap Zone Group (Zones, Required Count 2) → On Count Changed → Value Display (Suffix ' of 3 placed'), On Required Reached / Lost, On All Occupied / Not All Occupied → the lights · Event Gate (All Of), each input with a source: Snap Group All Occupied, Interactive Button On (Invert) → Ready — no Set Input wiring",
                Footprint = ExhibitFootprint.Large,
                Build = ctx =>
                {
                    var zones = new List<_App.AppAssets.Tools.ToolFactory.SnapDropZoneSpawner>();
                    for (var i = 0; i < 3; i++)
                    {
                        ctx.Grabbable("Part " + (i + 1), PrimitiveType.Cylinder, ctx.OnTop(-0.85f + i * 0.13f, 0.55f), new Vector3(0.05f, 0.02f, 0.05f), ObjectsPart);
                        var zone = ctx.Place("Place " + (i + 1), ctx.OnTop(-0.3f + i * 0.22f, 0.5f), ObjectsPlaceSize, "Place " + (i + 1));
                        if (zone != null) zones.Add(zone);
                    }

                    var groupObject = ctx.Group("Snap Zone Group", ctx.OnTop(-0.08f, 0.5f));
                    var group = ctx.Add<SnapZoneGroup>(groupObject.gameObject);
                    group.zones = zones.ToArray();
                    group.requiredCount = 2;
                    var two = ctx.Light("Two placed light", ctx.OnTop(0.4f, 0.5f, 0.3f), Warm);
                    ctx.Caption(two.transform, "2 of 3");
                    var all = ctx.Light("All placed light", ctx.OnTop(0.58f, 0.5f, 0.3f), Green);
                    ctx.Caption(all.transform, "All 3");
                    Wire.SetActive(group.OnRequiredReached, two, true);
                    Wire.SetActive(group.OnRequiredLost, two, false);
                    Wire.SetActive(group.OnAllOccupied, all, true);
                    Wire.SetActive(group.OnNotAllOccupied, all, false);
                    // The count makes the rule readable from the first part on (before: one part in showed nothing)
                    var count = ctx.Add<ValueDisplay>(groupObject.gameObject);
                    count.suffix = " of 3 placed";
                    Wire.Text(count.OnTextChanged, ctx.Text("Placed count", ctx.OnTop(-0.08f, 0.5f, 0.22f), "0 of 3 placed", 0.007f));
                    Wire.Call<int>(group.OnCountChanged, count.SetNumber);

                    var cover = ctx.Button("Cover", ctx.OnTop(-0.85f, 0.1f), InteractiveButtonMode.Toggle, White, "Cover open");
                    cover.activeWhenOn = new[] { ctx.Light("Cover open light", ctx.OnTop(-0.85f, 0.1f, 0.15f), Warm, size: 0.05f) };

                    var gateObject = ctx.Group("Ready gate", ctx.OnTop(0.8f, 0.5f));
                    var ready = ctx.Light("Ready light", new Vector3(0f, 0.3f, 0f), Green, size: 0.1f, parent: gateObject);
                    var gate = ctx.Add<EventGate>(gateObject.gameObject);
                    gate.inputs = new[] { "All parts placed", "Cover closed" };
                    gate.sources = new[]
                    {
                        new EventGateSource { component = group, state = EventGateSourceState.SnapGroupAllOccupied },
                        new EventGateSource { component = cover, state = EventGateSourceState.ButtonOn, invert = true },
                    };
                    gate.mode = EventGateMode.AllOf;
                    Wire.SetActive(gate.OnSatisfied, ready, true);
                    Wire.SetActive(gate.OnUnsatisfied, ready, false);
                    ctx.Caption(ready.transform, "Ready");
                },
            };
            combine.Check("one, two, three parts, then one out")
                .Do(Who.A, "snap", "Place 1", "Part 1", 0.6f).Expect(Who.Everyone, "Two placed light", "off").Expect(Who.Everyone, "Placed count", "text:1 of 3 placed")
                .Do(Who.B, "snap", "Place 2", "Part 2", 0.6f).Expect(Who.Everyone, "Two placed light", "on").Expect(Who.Everyone, "All placed light", "off")
                .Do(Who.A, "snap", "Place 3", "Part 3", 0.6f).Expect(Who.Everyone, "All placed light", "on").Expect(Who.Everyone, "Ready gate/Ready light", "on")
                .Do(Who.B, "unsnap", "Place 1", null, 0.6f).Expect(Who.Everyone, "All placed light", "off").Expect(Who.Everyone, "Two placed light", "on")
                .Expect(Who.Everyone, "Ready gate/Ready light", "off");
            // Runs on after the check above (one Reset per exhibit): parts 2 and 3 are still in
            combine.Check("the open cover keeps it from being ready")
                .Do(Who.A, "snap", "Place 1", "Part 1", 0.6f)
                .Expect(Who.Everyone, "Ready gate/Ready light", "on")
                .Do(Who.B, "press", "Cover").Expect(Who.Everyone, "Ready gate/Ready light", "off")
                .Do(Who.A, "press", "Cover").Expect(Who.Everyone, "Ready gate/Ready light", "on");
            yield return combine;

            // --- Assemble in order: three snap places, the order is the condition (Step Sequence with sources)
            var assembly = new ExhibitSpec
            {
                Id = "assembly-in-order",
                Title = "Assemble in the right order: foundation, wall, roof",
                Try = "Place the parts — foundation, wall, roof. Try the roof first. Take the wall out again.",
                Expect = "The next step lights up for everyone; the roof first counts one error (once, for everyone); taking the wall out goes back to the wall; all three in order: Done.",
                BuiltWith = "Step Sequence: three steps, each with a Source (Snap Drop Zone Occupied), Count Only, Regression · On Step Reached (dynamic) → Synced Selector Select: the step lights · On Wrong Step → Synced Value Errors Increment() · Reset Area with Ordered Reset",
                Footprint = ExhibitFootprint.Large,
                HasReset = false,
                Build = ctx =>
                {
                    var names = new[] { "Foundation", "Wall", "Roof" };
                    var places = new List<_App.AppAssets.Tools.ToolFactory.SnapDropZoneSpawner>();
                    for (var i = 0; i < names.Length; i++)
                    {
                        ctx.Grabbable(names[i] + " part", PrimitiveType.Cylinder, ctx.OnTop(-0.85f + i * 0.13f, 0.55f), new Vector3(0.05f, 0.02f, 0.05f), ObjectsPart);
                        places.Add(ctx.Place(names[i], ctx.OnTop(-0.3f + i * 0.22f, 0.5f), ObjectsPlaceSize, names[i]));
                    }

                    var sequenceObject = ctx.Group("Assembly sequence", ctx.OnTop(0.4f, 0.5f));
                    var sequence = ctx.Add<StepSequence>(sequenceObject.gameObject);
                    sequence.steps = new SequenceStep[names.Length];
                    for (var i = 0; i < names.Length; i++)
                    {
                        sequence.steps[i] = new SequenceStep
                        {
                            name = names[i],
                            id = i,
                            source = new EventGateSource { component = places[i], state = EventGateSourceState.SnapZoneOccupied },
                        };
                    }

                    sequence.onWrongStep = WrongStepAction.CountOnly;
                    sequence.regression = true;
                    sequence.fireOnce = false;
                    sequence.saveWithSession = false;

                    var lights = ctx.Group("Step lights", ctx.OnTop(0.8f, 0.5f));
                    var selector = ctx.Add<SyncedSelector>(lights.gameObject);
                    var options = new List<SelectorOption>();
                    var lightNames = new[] { "Next Foundation light", "Next Wall light", "Next Roof light", "Done light" };
                    var lightCaptions = new[] { "Foundation next", "Wall next", "Roof next", "Done" };
                    for (var i = 0; i < lightNames.Length; i++)
                    {
                        var light = ctx.Light(lightNames[i], new Vector3(0f, 0.3f, 0f), i == lightNames.Length - 1 ? Green : Warm, size: 0.1f, parent: lights);
                        ctx.Caption(light.transform, lightCaptions[i]);
                        var option = new SelectorOption { label = lightCaptions[i], activeWhenSelected = new[] { light } };
                        ShowroomKit.InitEvents(option);
                        options.Add(option);
                    }

                    selector.options = options.ToArray();
                    selector.startSelection = 0;
                    selector.networked = false;
                    Wire.Call<int>(sequence.OnStepReached, selector.Select);

                    var errors = ctx.Counter("Errors", ctx.OnTop(-0.5f, 0.2f, 0.2f), "Errors ");
                    Wire.Call(sequence.OnWrongStep, errors.Increment);

                    // The Reset Area of the root, as ShowroomBuilder._reset builds it, but with Ordered Reset
                    var area = ctx.Add<ResetArea>(ctx.Root.gameObject);
                    area.orderedReset = true;
                    var position = ctx.Post != null ? ctx.OnPost(0.33f) : ctx.OnTop(ctx.Width * 0.5f - 0.07f, 0.08f);
                    var reset = ctx.Button("Reset", position, InteractiveButtonMode.Button, new Color(0.55f, 0.55f, 0.6f), "Reset");
                    Wire.Call(reset.OnClicked, area.ResetAll);
                },
            };
            assembly.Check("in order")
                .Do(Who.A, "snap", "Foundation", "Foundation part", 0.6f).Expect(Who.Everyone, "Step lights/Next Wall light", "on")
                .Do(Who.B, "snap", "Wall", "Wall part", 0.6f).Expect(Who.Everyone, "Step lights/Next Roof light", "on")
                .Do(Who.A, "snap", "Roof", "Roof part", 0.6f).Expect(Who.Everyone, "Step lights/Done light", "on").Expect(Who.Everyone, "Errors", "value:0");
            assembly.Check("taking the wall out sets it back")
                .Do(Who.B, "unsnap", "Wall", null, 0.6f).Expect(Who.Everyone, "Step lights/Next Wall light", "on").Expect(Who.Everyone, "Step lights/Done light", "off")
                .Do(Who.A, "snap", "Wall", "Wall part", 0.6f).Expect(Who.Everyone, "Step lights/Done light", "on");
            assembly.Check("reset clears everything")
                .Do(Who.A, "press", "Reset").Expect(Who.Everyone, "Errors", "value:0", 4f).Expect(Who.Everyone, "Step lights/Next Foundation light", "on", 4f)
                .Expect(Who.Everyone, "Roof", "snapped:none");
            assembly.Check("roof first is an error, counted once")
                // The 1.5 s reset grace runs from the end of the Ordered Reset hold
                .Do(Who.A, "wait", null, "3")
                .Do(Who.A, "snap", "Roof", "Roof part", 0.6f).Expect(Who.Everyone, "Errors", "value:1").Expect(Who.Everyone, "Step lights/Next Foundation light", "on")
                .Do(Who.B, "snap", "Foundation", "Foundation part", 0.6f)
                .Do(Who.A, "snap", "Wall", "Wall part", 0.6f).Expect(Who.Everyone, "Step lights/Done light", "on").Expect(Who.Everyone, "Errors", "value:1");
            yield return assembly;

            // --- A code lock: Step(id) without sources, Reset All on a wrong digit, Fire Once, the keypad locks
            var codeLock = new ExhibitSpec
            {
                Id = "code-lock",
                Title = "A code lock: 1-9-1-9 opens the door",
                Try = "Press 1, 9, 1, 9. Try a wrong digit.",
                Expect = "Each right digit shows one more star; a wrong digit starts again; the full code opens the door for everyone and locks the keypad — also for people who join later.",
                BuiltWith = "Step Sequence: four steps without a Source, Ids 1, 9, 1, 9, Reset All, Fire Once · keys (Button mode) → On Clicked: Step(1 / 5 / 9) · On Step Reached → Synced Selector Select: the stars · On Completed → Interactive Hinge Open() · Interaction Scope on the keypad: Sequence Completed, Invert",
                Footprint = ExhibitFootprint.Large,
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

                    var presses = ctx.Counter("Presses", ctx.OnTop(-0.75f, 0.45f, 0.2f), "Presses ");

                    // The keypad locks once the code is complete (Sequence Completed, Invert)
                    var keypad = ctx.Group("Keypad", ctx.OnTop(-0.45f, 0f));
                    var scope = ctx.Add<InteractionScope>(keypad.gameObject);
                    scope.conditions = new[]
                    {
                        new ScopeCondition { kind = ScopeConditionKind.SequenceCompleted, sequence = sequence, invert = true },
                    };
                    var digits = new[] { 1, 5, 9 };
                    for (var i = 0; i < digits.Length; i++)
                    {
                        var key = ctx.Button("Key " + digits[i], new Vector3(i * 0.17f, 0f, 0.1f), InteractiveButtonMode.Button, White, digits[i].ToString(), keypad);
                        Wire.Call(key.OnClicked, sequence.Step, digits[i]);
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
                        ShowroomKit.InitEvents(option);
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

            // --- A countdown with pause, and what happens at 0
            var timer = new ExhibitSpec
            {
                Id = "timer",
                Title = "A countdown with pause, and what happens at 0",
                Try = "Press Start. Press Pause / Resume, then press it again. Wait until 0.",
                Expect = "Everyone sees the same seconds counting down and the Paused light while it stands still. At 0 the timer fires its event On Completed: here it turns on the big light and the panel says \"Time is up\" — also for people who join later.",
                BuiltWith = "Synced Timer (Countdown 6) + Timer Display (Remaining, Seconds) · Start → Restart (from the full time, also after 0), Pause / Resume → TogglePause · On Paused Changed (Dynamic bool) → the Paused light · On Started / On Completed → Synced Selector Select(n): the panel's text and the On Completed light",
                Footprint = ExhibitFootprint.Medium,
                Build = ctx =>
                {
                    var timerObject = ctx.Group("Timer", ctx.OnTop(-0.25f, 0.45f, 0.2f));
                    ctx.Shape("Frame", PrimitiveType.Cube, new Vector3(0f, 0f, 0.012f), new Vector3(0.3f, 0.14f, 0.02f), new Color(0.1f, 0.1f, 0.12f), timerObject);
                    var countdown = ctx.Add<SyncedTimer>(timerObject.gameObject);
                    countdown.mode = SyncedTimerMode.Countdown;
                    countdown.duration = 6f;
                    countdown.saveWithSession = false;
                    var display = ctx.Add<TimerDisplay>(timerObject.gameObject);
                    display.timer = countdown;
                    display.show = TimerDisplayValue.Remaining;
                    display.format = TimerDisplayFormat.Seconds;
                    Wire.Text(display.OnTextChanged, ctx.Text("Seconds", Vector3.zero, "6", 0.012f, timerObject));

                    var paused = ctx.Light("Paused light", ctx.OnTop(-0.5f, 0.45f, 0.2f), Warm, size: 0.05f);
                    ctx.Caption(paused.transform, "Paused");
                    Wire.SetActive(countdown.OnPausedChanged, paused);

                    // The panel and the big light follow the timer's moments through a selector (shared, late joiners too)
                    var panel = ctx.Group("Panel", ctx.OnTop(0.15f, 0.45f, 0.2f));
                    var selector = ctx.Add<SyncedSelector>(panel.gameObject);
                    var completedLight = ctx.Light("Completed light", ctx.OnTop(0.47f, 0.45f, 0.2f), Red, size: 0.1f);
                    ctx.Caption(completedLight.transform, "On Completed");
                    var options = new List<SelectorOption>();
                    foreach (var (name, text) in new[] { ("Ready", "Press Start"), ("Running", "Counting down"), ("Time is up", "Time is up") })
                    {
                        var page = ctx.Text(name, Vector3.zero, text, 0.007f, panel).gameObject;
                        var shown = name == "Time is up" ? new[] { page, completedLight } : new[] { page };
                        var option = new SelectorOption { label = name, activeWhenSelected = shown };
                        ShowroomKit.InitEvents(option);
                        options.Add(option);
                    }

                    selector.options = options.ToArray();
                    selector.startSelection = 0;
                    Wire.Call(countdown.OnStarted, selector.Select, 1);
                    Wire.Call(countdown.OnCompleted, selector.Select, 2);

                    var start = ctx.Button("Start", ctx.OnTop(-0.4f, 0.1f), InteractiveButtonMode.Button, Green, "Start");
                    Wire.Call(start.OnClicked, countdown.Restart);
                    var pause = ctx.Button("Pause", ctx.OnTop(-0.2f, 0.1f), InteractiveButtonMode.Button, Warm, "Pause / Resume");
                    Wire.Call(pause.OnClicked, countdown.TogglePause);
                },
            };
            // "Time is up" is checked right after "Running" (On Completed must not fire at the start): every runner step
            // is one eval of about 1.4 s per editor, a wait before the check put B's look at the 6 s countdown's end
            timer.Check("start: counts down for everyone, at 0 the On Completed light")
                .Do(Who.A, "press", "Start").Expect(Who.Everyone, "Panel/Running", "on").Expect(Who.Everyone, "Panel/Time is up", "off")
                .Do(Who.A, "wait", null, "2.5").Do(Who.A, "wait", null, "2").Expect(Who.Everyone, "Panel/Time is up", "on", 2f).Expect(Who.Everyone, "Completed light", "on");
            timer.Check("pause and resume for everyone")
                .Do(Who.A, "press", "Start").Do(Who.A, "wait", null, "0.8")
                .Do(Who.A, "press", "Pause").Expect(Who.Everyone, "Paused light", "on")
                .Do(Who.B, "press", "Pause").Expect(Who.Everyone, "Paused light", "off")
                // End paused: a late joiner must see the same frozen time. A fresh run first: the runner needs 4-6 s
                // between B's resume and this press (one eval per step), the 6 s countdown would be over
                .Do(Who.A, "press", "Start").Do(Who.A, "press", "Pause").Expect(Who.Everyone, "Paused light", "on");
            yield return timer;

            // --- A round clock that starts over by itself, and bonus seconds (SDK-178)
            var roundClock = new ExhibitSpec
            {
                Id = "round-clock",
                Title = "A round clock that starts over by itself, and bonus seconds",
                Try = "Watch the round clock. Press +40 s and −50 s on the long clock; press Start again when it is over.",
                Expect = "The round clock never stops: every 3 s a new round, the Rounds count on your device goes up (On Completed fires once per round, on every device). +40 s moves the long clock's end for everyone — also beyond its full minute; −50 s takes it away.",
                BuiltWith = "Synced Timer (Countdown 3, Auto Start, Auto Reset) + Timer Display (Remaining) · On Completed → Rounds.Increment() — a Synced Value with Networked off, because On Completed fires on every device · Event Gate (Rounds at least 2) → the lamp · Synced Timer (Countdown 60, Auto Start) + Timer Display (Remaining) · +40 s / −50 s (Networked) → AddTime(40) / AddTime(−50) · Start again → Restart()",
                Footprint = ExhibitFootprint.Medium,
                Build = ctx =>
                {
                    var round = ctx.Add<SyncedTimer>(ctx.Group("Round", ctx.OnTop(-0.3f, 0.45f)).gameObject);
                    round.mode = SyncedTimerMode.Countdown;
                    round.duration = 3f;
                    round.autoStart = true;
                    round.autoReset = true;
                    round.saveWithSession = false;
                    var roundText = ctx.Text("Round clock", ctx.OnTop(-0.3f, 0.45f, 0.35f), "00:03", 0.012f);
                    var roundDisplay = ctx.Add<TimerDisplay>(roundText.gameObject);
                    roundDisplay.timer = round;
                    roundDisplay.show = TimerDisplayValue.Remaining;
                    Wire.Text(roundDisplay.OnTextChanged, roundText);
                    ctx.Caption(roundText.transform, "Round clock");

                    // Each device counts the rounds it saw: a local Synced Value (Networked off) incremented from the moment
                    var rounds = ctx.Add<SyncedValue>(ctx.Group("Rounds", ctx.OnTop(-0.3f, 0.25f)).gameObject);
                    rounds.networked = false;
                    rounds.min = 0f;
                    rounds.max = 100000f;
                    rounds.integer = true;
                    Wire.Call(round.OnCompleted, rounds.Increment);
                    var roundsText = ctx.Text("Rounds text", ctx.OnTop(-0.3f, 0.25f, 0.2f), "Rounds 0");
                    var roundsDisplay = ctx.Add<ValueDisplay>(roundsText.gameObject);
                    roundsDisplay.value = rounds;
                    roundsDisplay.prefix = "Rounds ";
                    Wire.Text(roundsDisplay.OnTextChanged, roundsText);
                    var cycled = ctx.Light("Cycled light", ctx.OnTop(-0.52f, 0.25f, 0.2f), Green, size: 0.05f);
                    ctx.Caption(cycled.transform, "2+ rounds");
                    var cycledGate = ctx.Add<EventGate>(ctx.Group("Cycled gate", ctx.OnTop(-0.52f, 0.35f)).gameObject);
                    cycledGate.inputs = new[] { "two rounds" };
                    cycledGate.sources = new[] { new EventGateSource { component = rounds, state = EventGateSourceState.ValueAtLeast, number = 2f } };
                    cycledGate.mode = EventGateMode.AllOf;
                    Wire.SetActive(cycledGate.OnSatisfied, cycled, true);
                    Wire.SetActive(cycledGate.OnUnsatisfied, cycled, false);

                    var longTimer = ctx.Add<SyncedTimer>(ctx.Group("Long", ctx.OnTop(0.3f, 0.45f)).gameObject);
                    longTimer.mode = SyncedTimerMode.Countdown;
                    longTimer.duration = 60f;
                    longTimer.autoStart = true;
                    longTimer.saveWithSession = false;
                    var longText = ctx.Text("Long clock", ctx.OnTop(0.3f, 0.45f, 0.35f), "01:00", 0.012f);
                    var longDisplay = ctx.Add<TimerDisplay>(longText.gameObject);
                    longDisplay.timer = longTimer;
                    longDisplay.show = TimerDisplayValue.Remaining;
                    Wire.Text(longDisplay.OnTextChanged, longText);
                    ctx.Caption(longText.transform, "Long clock");

                    var plus = ctx.Button("Plus", ctx.OnTop(0.1f, 0.1f), InteractiveButtonMode.Button, Green, "+40 s");
                    plus.networked = true;
                    Wire.Call(plus.OnClicked, longTimer.AddTime, 40f);
                    var minus = ctx.Button("Minus", ctx.OnTop(0.3f, 0.1f), InteractiveButtonMode.Button, Red, "−50 s");
                    minus.networked = true;
                    Wire.Call(minus.OnClicked, longTimer.AddTime, -50f);
                    var start = ctx.Button("Start again", ctx.OnTop(0.5f, 0.1f), InteractiveButtonMode.Button, Warm, "Start again");
                    Wire.Call(start.OnClicked, longTimer.Restart);
                },
            };
            roundClock.LocalIndicators.Add("Rounds");
            roundClock.LocalIndicators.Add("Rounds text");
            roundClock.LocalIndicators.Add("Cycled light");
            roundClock.LocalIndicators.Add("Cycled gate");
            // Both clocks run on: the late-join compare reads the two clients seconds apart, so their texts never match
            roundClock.LocalIndicators.Add("Round clock");
            roundClock.LocalIndicators.Add("Long clock");
            // The long clock right after the reset (under a minute): +40 takes it past the full minute ("01:"), −50 brings it
            // back under it ("00:"); only the minute digit is checked — the tens digit is timing-fragile (one runner step is about 1.4 s)
            roundClock.Check("bonus seconds move the end for everyone, beyond the full time too")
                .Expect(Who.Everyone, "Long clock", "text:00:", 4f)
                .Do(Who.A, "press", "Plus").Expect(Who.Everyone, "Long clock", "text:01:", 3f)
                .Do(Who.B, "press", "Minus").Expect(Who.Everyone, "Long clock", "text:00:", 3f);
            roundClock.Check("the round clock starts over by itself: a new round every 3 s, counted on every device")
                .Expect(Who.Everyone, "Cycled light", "on", 8f)
                .Expect(Who.Everyone, "Round clock", "text:00:0")
                .Expect(Who.Everyone, "Rounds text", "notext:Rounds 0");
            roundClock.Check("Start again runs the long clock from the full time")
                .Do(Who.A, "press", "Start again").Expect(Who.Everyone, "Long clock", "text:00:5", 4f);
            yield return roundClock;

            // --- A shared counter
            var counter = new ExhibitSpec
            {
                Id = "counter",
                Title = "A shared counter: add and take away",
                Try = "Press +1, +5 and −1.",
                Expect = "Everyone sees the same number; presses of two people at once all count. It never goes below 0.",
                BuiltWith = "Synced Value (Integer, Min 0) + Value Display · buttons → Increment() / Add(5) / Decrement()",
                Footprint = ExhibitFootprint.Medium,
                Build = ctx =>
                {
                    var value = ctx.Counter("Count", ctx.OnTop(0.1f, 0.35f, 0.2f), "Count ");
                    Wire.Call(ctx.Button("Plus", ctx.OnTop(-0.45f, 0.1f), InteractiveButtonMode.Button, Green, "+1").OnClicked, value.Increment);
                    Wire.Call(ctx.Button("Plus five", ctx.OnTop(-0.3f, 0.1f), InteractiveButtonMode.Button, Green, "+5").OnClicked, value.Add, 5f);
                    Wire.Call(ctx.Button("Minus", ctx.OnTop(-0.15f, 0.1f), InteractiveButtonMode.Button, Red, "−1").OnClicked, value.Decrement);
                },
            };
            counter.Check("all presses count, the same number for everyone")
                .Do(Who.A, "press", "Plus").Do(Who.B, "press", "Plus five")
                .Expect(Who.Everyone, "Count", "value:6").Expect(Who.Everyone, "Count text", "text:Count 6")
                .Do(Who.A, "press", "Minus").Expect(Who.Everyone, "Count", "value:5");
            yield return counter;

            // --- A poll: a number per person, the average and the turnout for everyone (Group Value)
            var pollWall = new ExhibitSpec
            {
                Id = "poll-wall",
                Title = "A poll: everyone a grade, the average and turnout for all",
                Try = "Press a grade 1 to 5. Press another one. Press Withdraw. Someone else votes too.",
                Expect = "Everyone sees the same average and number of votes; each person sees their own grade; a new grade replaces your old one; Withdraw takes your vote back; Reset clears everyone's vote.",
                BuiltWith = "Group Value (Min 1, Max 5, Integer, Who Set A Value) · buttons 1–5 (Networked on) → On Clicked: SetMine(n) · Withdraw → ResetMine() · On Average Changed → Value Display (0.0) · On Count Changed → Value Display · On Mine Changed → Value Display (this device) · Event Gate *Average at least (someone counts)* 4 → Good light · Event Gate *This person's value is counted* → Voted light (this device) · Reset Area",
                Footprint = ExhibitFootprint.Medium,
                Build = _pollWall,
            };
            pollWall.LocalIndicators.Add("Mine text");
            pollWall.LocalIndicators.Add("Voted light");
            pollWall.LocalIndicators.Add("Voted gate");
            pollWall.Check("own vote")
                .Do(Who.A, "press", "Vote 4")
                .Expect(Who.A, "Mine text", "text:Mine 4")
                .Expect(Who.Everyone, "Votes text", "text:Votes 1")
                .Expect(Who.Everyone, "Average text", "text:Average 4.0")
                .Expect(Who.Everyone, "Good light", "on")
                .Expect(Who.A, "Voted light", "on");
            pollWall.Check("a new grade replaces the old one")
                .Do(Who.A, "press", "Vote 2")
                .Expect(Who.Everyone, "Average text", "text:Average 2.0")
                .Expect(Who.Everyone, "Votes text", "text:Votes 1")
                .Expect(Who.Everyone, "Good light", "off");
            // B's networked presses replay on A's device: they must never change A's value (attribution)
            pollWall.Check("two people, each their own grade").OnlyWithTwo()
                .Do(Who.A, "press", "Vote 5").Do(Who.B, "press", "Vote 3")
                .Expect(Who.Everyone, "Votes text", "text:Votes 2")
                .Expect(Who.Everyone, "Average text", "text:Average 4.0")
                .Expect(Who.Everyone, "Good light", "on")
                .Expect(Who.A, "Mine text", "text:Mine 5")
                .Expect(Who.B, "Mine text", "text:Mine 3")
                .Do(Who.B, "press", "Vote 1")
                .Expect(Who.Everyone, "Average text", "text:Average 3.0")
                .Expect(Who.A, "Mine text", "text:Mine 5")
                .Expect(Who.B, "Mine text", "text:Mine 1");
            pollWall.Check("withdraw takes the vote back")
                .Do(Who.A, "press", "Withdraw").Do(Who.B, "press", "Withdraw")
                .Expect(Who.Everyone, "Votes text", "text:Votes 0")
                .Expect(Who.Everyone, "Average text", "text:Average 1.0")
                .Expect(Who.A, "Mine text", "text:Mine 1")
                .Expect(Who.A, "Voted light", "off");
            pollWall.Check("reset clears everyone's vote")
                .Do(Who.A, "press", "Vote 5").Do(Who.B, "press", "Vote 4")
                .Expect(Who.Everyone, "Votes text", "notext:Votes 0")
                .Do(Who.A, "press", "Reset")
                .Expect(Who.Everyone, "Votes text", "text:Votes 0", 4f)
                .Expect(Who.Everyone, "Good light", "off")
                .Expect(Who.A, "Mine text", "text:Mine 1");
            pollWall.Check("a vote after the reset counts")
                .Do(Who.A, "wait", null, "1")
                .Do(Who.A, "press", "Vote 3")
                .Expect(Who.Everyone, "Votes text", "text:Votes 1")
                .Expect(Who.Everyone, "Average text", "text:Average 3.0");
            // Left standing for the late-join run: the clone's vote must come back after its rejoin
            pollWall.Check("the second person votes too").OnlyWithTwo()
                .Do(Who.B, "press", "Vote 5")
                .Expect(Who.Everyone, "Votes text", "text:Votes 2")
                .Expect(Who.Everyone, "Average text", "text:Average 4.0");
            yield return pollWall;

            // --- The same poll a second time: its votes must stay its own (distinct sync ids)
            var pollWallB = new ExhibitSpec
            {
                Id = "poll-wall-b",
                Title = "The same poll, a second copy",
                Try = "Vote here and on the first poll.",
                Expect = "Each copy counts its own votes.",
                BuiltWith = "The same build as the poll above: a second copy with its own sync ids.",
                Footprint = ExhibitFootprint.Medium,
                Build = _pollWall,
            };
            pollWallB.LocalIndicators.Add("Mine text");
            pollWallB.LocalIndicators.Add("Voted light");
            pollWallB.LocalIndicators.Add("Voted gate");
            pollWallB.Check("this copy counts its own votes")
                .Do(Who.A, "press", "Vote 2")
                .Expect(Who.Everyone, "Votes text", "text:Votes 1")
                .Expect(Who.Everyone, "Average text", "text:Average 2.0");
            yield return pollWallB;

            // --- A vote and a quiz: one voice per person, closed by hand or by itself (SDK-178, SDK-103)
            var vote = new ExhibitSpec
            {
                Id = "vote-and-quiz",
                Title = "A vote and a quiz: one voice per person, closed by hand or by itself",
                Try = "Left: vote Yes or No, change your mind, Withdraw, then Close. Right: answer the quiz with A, B or C — it closes by itself once two people have answered.",
                Expect = "Everyone sees the same counts and which option leads; the Voted lamp is yours only. A closed vote takes no more votes. The quiz keeps its counts secret until it closes, then everyone sees them and the Right / Wrong lamp tells each person their own result.",
                BuiltWith = "Vote (Yes / No, Change Vote) · Yes / No / Withdraw / Close (Networked) → VoteFor(0) / VoteFor(1) / WithdrawMyVote() / Close() · Options → On Count Changed → Value Displays, On Leading / On Not Leading → the lamp · On Vote Closed / On Vote Open → the Closed lamp · Event Gate (This person has voted) → the Voted lamp · Value Formula (Leader) → text · Vote (A / B / C, Secret, Correct Option C, Close When = Required Votes 2) · On My Vote Correct / Wrong / Undecided → the Right / Wrong lamps",
                ManualCheck = "headset: vote from two devices — your Voted lamp and your Right / Wrong lamp are yours; the counts and the Closed lamp are the same everywhere",
                Footprint = ExhibitFootprint.Wide,
                Build = _voteAndQuiz,
            };
            vote.LocalIndicators.Add("Voted light");
            vote.LocalIndicators.Add("Voted gate");
            vote.LocalIndicators.Add("Right light");
            vote.LocalIndicators.Add("Wrong light");
            vote.Check("one vote per person, the leader for everyone, 'I voted' only on the voter's device")
                .Do(Who.A, "press", "Yes").Expect(Who.Everyone, "Total text", "text:Votes 1").Expect(Who.Everyone, "Yes text", "text:Yes 1")
                .Expect(Who.Everyone, "Yes leads", "on").Expect(Who.Everyone, "Leader text", "text:Leader 1")
                .Expect(Who.A, "Voted light", "on").Expect(Who.B, "Voted light", "off");
            vote.Check("a tie: nobody leads; a changed vote moves the count").OnlyWithTwo()
                .Do(Who.B, "press", "No").Expect(Who.Everyone, "Total text", "text:Votes 2").Expect(Who.Everyone, "No text", "text:No 1")
                .Expect(Who.Everyone, "Yes leads", "off").Expect(Who.Everyone, "Leader text", "text:Leader 0")
                .Do(Who.B, "press", "Yes").Expect(Who.Everyone, "Yes text", "text:Yes 2").Expect(Who.Everyone, "No text", "text:No 0")
                .Expect(Who.Everyone, "Yes leads", "on");
            vote.Check("withdraw, vote again, close: a closed vote takes no more votes")
                .Do(Who.A, "press", "Withdraw").Expect(Who.Everyone, "Yes text", "notext:Yes 2").Expect(Who.A, "Voted light", "off")
                .Do(Who.A, "press", "Yes").Expect(Who.A, "Voted light", "on")
                .Do(Who.A, "press", "Close").Expect(Who.Everyone, "Closed light", "on")
                .Do(Who.B, "press", "No").Do(Who.A, "wait", null, "1").Expect(Who.Everyone, "No text", "text:No 0");
            vote.Check("the quiz is secret until it closes by itself at two answers, then judged per person").OnlyWithTwo()
                .Do(Who.A, "press", "Answer C").Expect(Who.Everyone, "Answers text", "text:Answers 1").Expect(Who.Everyone, "C text", "text:C 0")
                .Expect(Who.Everyone, "Quiz closed", "off").Expect(Who.A, "Right light", "off")
                .Do(Who.B, "press", "Answer A").Expect(Who.Everyone, "Quiz closed", "on", 3f).Expect(Who.Everyone, "C text", "text:C 1")
                .Expect(Who.A, "Right light", "on").Expect(Who.B, "Wrong light", "on").Expect(Who.B, "Right light", "off");
            vote.Check("reset opens both again with no votes")
                .Do(Who.A, "press", "Reset", null, 1.2f)
                .Expect(Who.Everyone, "Closed light", "off").Expect(Who.Everyone, "Total text", "text:Votes 0")
                .Expect(Who.Everyone, "Quiz closed", "off").Expect(Who.Everyone, "Answers text", "text:Answers 0")
                .Expect(Who.A, "Voted light", "off").Expect(Who.A, "Right light", "off");
            // Left standing for the late-join run: the clone's vote must come back after its rejoin
            vote.Check("the second person votes too").OnlyWithTwo()
                .Do(Who.B, "press", "No").Expect(Who.Everyone, "Total text", "text:Votes 1").Expect(Who.Everyone, "No text", "text:No 1");
            yield return vote;

            // --- Hold on for a while: a button for 1.5 s, a tool at a spot for 5 s
            var hold = new ExhibitSpec
            {
                Id = "hold-for-a-while",
                Title = "Hold on for a while: a button for 1.5 s, a tool at a spot for 5 s",
                Try = "Left: add points, then hold Clear until 0. Right: hold the tool into the glowing box and pull the trigger.",
                Expect = "Clear clears only when held 1.5 s; letting go early starts over. The tool's seconds count only in the box while in use; at 0 the Done light is on.",
                BuiltWith = "Hold Action (Source Button: an Interactive Button in Hold mode, 1.5 s, Start Over, Repeatable) · On Completed → Synced Value ResetValue() · Hold Action (Source Tool = the tool's Grabbable Spawner, Tool Needs Use, Work Zone, 5 s, Keep Progress) · the work zone: Snap Drop Zone (Snap Enabled off, Report While Snap Off, Allowed Tags) · On Remaining Changed → Timer Display Set Seconds",
                Footprint = ExhibitFootprint.Large,
                Build = ctx =>
                {
                    // Left: hold a button to confirm
                    var points = ctx.Counter("Points", ctx.OnTop(-0.65f, 0.45f, 0.2f), "Points ");
                    Wire.Call(ctx.Button("Add", ctx.OnTop(-0.85f, 0.1f), InteractiveButtonMode.Button, Green, "+1").OnClicked, points.Increment);
                    var clear = ctx.Button("Clear", ctx.OnTop(-0.5f, 0.1f), InteractiveButtonMode.Hold, Red, "Hold to clear");
                    var clearHold = ctx.Add<HoldAction>(clear.gameObject);
                    clearHold.source = HoldActionSource.Button;
                    clearHold.button = clear;
                    clearHold.requiredSeconds = 1.5f;
                    clearHold.whenInterrupted = HoldActionInterruption.StartOver;
                    clearHold.repeatable = true;
                    Wire.Call(clearHold.OnCompleted, points.ResetValue);
                    var holdText = ctx.Group("Hold time", ctx.OnTop(-0.5f, 0.45f, 0.1f));
                    var clearDisplay = ctx.Add<TimerDisplay>(holdText.gameObject);
                    clearDisplay.format = TimerDisplayFormat.SecondsTenths;
                    Wire.Call(clearHold.OnRemainingChanged, clearDisplay.SetSeconds);
                    Wire.Text(clearDisplay.OnTextChanged, ctx.Text("Seconds", Vector3.zero, "1.5", 0.008f, holdText));

                    // Right: a tool held into a spot
                    var tool = ctx.Grabbable("Tool", PrimitiveType.Cube, ctx.OnTop(0.05f, 0.4f), new Vector3(0.04f, 0.04f, 0.14f), Warm, "tool");
                    tool.enableUse = true;
                    var spot = ctx.Place("Work spot", ctx.OnTop(0.45f, 0.45f, 0.15f), new Vector3(0.15f, 0.15f, 0.15f), "Hold the tool in here", new[] { "tool" });
                    if (spot != null)
                    {
                        spot.snapEnabled = false;
                        spot.reportWhileSnapOff = true;
                        ctx.Changed(spot);
                    }

                    var holdObject = ctx.Group("Hold", ctx.OnTop(0.45f, 0.45f, 0.4f));
                    var toolHold = ctx.Add<HoldAction>(holdObject.gameObject);
                    toolHold.source = HoldActionSource.Tool;
                    toolHold.tool = tool.gameObject;
                    toolHold.toolNeedsUse = true;
                    toolHold.workZone = spot;
                    toolHold.requiredSeconds = 5f;
                    toolHold.whenInterrupted = HoldActionInterruption.KeepProgress;
                    var toolDisplay = ctx.Add<TimerDisplay>(holdObject.gameObject);
                    toolDisplay.format = TimerDisplayFormat.SecondsTenths;
                    Wire.Call(toolHold.OnRemainingChanged, toolDisplay.SetSeconds);
                    Wire.Text(toolDisplay.OnTextChanged, ctx.Text("Seconds", Vector3.zero, "5.0", 0.009f, holdObject));

                    var done = ctx.Light("Done light", ctx.OnTop(0.75f, 0.45f, 0.15f), Green, size: 0.07f);
                    Wire.SetActive(toolHold.OnDone, done, true);
                    Wire.SetActive(toolHold.OnNotDone, done, false);
                    ctx.Caption(done.transform, "Done");
                },
            };
            hold.Check("letting go early clears nothing, holding clears for everyone")
                .Do(Who.A, "press", "Add").Do(Who.B, "press", "Add").Expect(Who.Everyone, "Points", "value:2")
                // Down (with its step time) and up at once: about 0.7 s, well under the 1.5 s
                .Do(Who.A, "down", "Clear", seconds: 0.2f).Do(Who.A, "up")
                .Expect(Who.Everyone, "Points", "value:2")
                .Do(Who.A, "down", "Clear").Do(Who.A, "wait", null, "2")
                .Expect(Who.Everyone, "Points", "value:0")
                .Do(Who.A, "up");
            hold.Check("tool in the spot and in use: counts, keeps progress, done")
                .Do(Who.A, "grab", "Tool").Do(Who.A, "use", "Tool").Do(Who.A, "wait", null, "1")
                .Expect(Who.Everyone, "Hold/Seconds", "text:5.0")
                // Short first stretch in the spot: every step costs about a second of editor round trip on top of its wait
                .Do(Who.A, "move", "Tool", "Work spot").Do(Who.A, "wait", null, "0.8")
                .Do(Who.A, "move", "Tool", "Hold").Do(Who.A, "wait", null, "1")
                .Expect(Who.Everyone, "Done light", "off")
                .Do(Who.A, "move", "Tool", "Work spot").Do(Who.A, "wait", null, "2.4").Do(Who.A, "wait", null, "2")
                .Expect(Who.Everyone, "Done light", "on", 2.5f)
                .Do(Who.A, "unuse", "Tool").Do(Who.A, "release", "Tool");
            yield return hold;
        }

        // The poll wall (poll-wall and poll-wall-b): the Group Value sits on "Poll", every other object is a direct
        // child of the exhibit root (the check targets resolve as root.Find(name))
        private static void _pollWall(ExhibitBuilder ctx)
        {
            var poll = ctx.Add<GroupValue>(ctx.Group("Poll", ctx.OnTop(0f, 0.45f)).gameObject);
            poll.startValue = 1f;
            poll.min = 1f;
            poll.max = 5f;
            poll.step = 1f;
            poll.integer = true;
            poll.whoCounts = GroupValueWhoCounts.WhoSetAValue;
            poll.keepWhenLeft = false;
            poll.countThreshold = 4f;
            poll.saveWithSession = false;

            for (var n = 1; n <= 5; n++)
            {
                var vote = ctx.Button("Vote " + n, ctx.OnTop(-0.5f + (n - 1) * 0.13f, 0.1f), InteractiveButtonMode.Button, Green, n.ToString());
                vote.networked = true;
                Wire.Call(vote.OnClicked, poll.SetMine, (float)n);
            }

            var withdraw = ctx.Button("Withdraw", ctx.OnTop(0.2f, 0.1f), InteractiveButtonMode.Button, Warm, "Withdraw");
            withdraw.networked = true;
            Wire.Call(withdraw.OnClicked, poll.ResetMine);

            var average = ctx.Text("Average text", ctx.OnTop(-0.35f, 0.4f, 0.2f), "Average 1.0");
            var averageDisplay = ctx.Add<ValueDisplay>(average.gameObject);
            averageDisplay.prefix = "Average ";
            averageDisplay.format = "0.0";
            Wire.Text(averageDisplay.OnTextChanged, average);
            Wire.Call<float>(poll.OnAverageChanged, averageDisplay.SetNumber);

            var votes = ctx.Text("Votes text", ctx.OnTop(-0.05f, 0.4f, 0.2f), "Votes 0");
            var votesDisplay = ctx.Add<ValueDisplay>(votes.gameObject);
            votesDisplay.prefix = "Votes ";
            Wire.Text(votesDisplay.OnTextChanged, votes);
            Wire.Call<int>(poll.OnCountChanged, votesDisplay.SetNumber);

            var mine = ctx.Text("Mine text", ctx.OnTop(0.25f, 0.4f, 0.2f), "Mine 1");
            var mineDisplay = ctx.Add<ValueDisplay>(mine.gameObject);
            mineDisplay.prefix = "Mine ";
            Wire.Text(mineDisplay.OnTextChanged, mine);
            Wire.Call<float>(poll.OnMineChanged, mineDisplay.SetNumber);

            var good = ctx.Light("Good light", ctx.OnTop(0.42f, 0.4f, 0.2f), Green, size: 0.07f);
            ctx.Caption(good.transform, "Average 4+");
            var goodGate = ctx.Add<EventGate>(ctx.Group("Good gate", ctx.OnTop(0.42f, 0.5f)).gameObject);
            goodGate.inputs = new[] { "Average 4" };
            goodGate.sources = new[] { new EventGateSource { component = poll, state = EventGateSourceState.GroupAverageAtLeast, number = 4f } };
            goodGate.mode = EventGateMode.AllOf;
            Wire.SetActive(goodGate.OnSatisfied, good, true);
            Wire.SetActive(goodGate.OnUnsatisfied, good, false);

            var voted = ctx.Light("Voted light", ctx.OnTop(0.54f, 0.4f, 0.2f), Warm, size: 0.07f);
            ctx.Caption(voted.transform, "Voted");
            var votedGate = ctx.Add<EventGate>(ctx.Group("Voted gate", ctx.OnTop(0.54f, 0.5f)).gameObject);
            votedGate.inputs = new[] { "I voted" };
            votedGate.sources = new[] { new EventGateSource { component = poll, state = EventGateSourceState.GroupMineCounted } };
            votedGate.mode = EventGateMode.AllOf;
            Wire.SetActive(votedGate.OnSatisfied, voted, true);
            Wire.SetActive(votedGate.OnUnsatisfied, voted, false);
        }

        // The vote and the quiz (vote-and-quiz, SDK-178): the Votes sit on "Poll" and "Quiz", every other object is a
        // direct child of the exhibit root (the check targets resolve as root.Find(name))
        private static void _voteAndQuiz(ExhibitBuilder ctx)
        {
            InteractiveButton NetworkedButton(string name, float x, Color color, string caption)
            {
                var button = ctx.Button(name, ctx.OnTop(x, 0.1f), InteractiveButtonMode.Button, color, caption);
                button.networked = true;
                return button;
            }

            TextMesh CountText(string name, float x, string prefix, UnityEngine.Events.UnityEvent<int> evt)
            {
                var text = ctx.Text(name, ctx.OnTop(x, 0.45f, 0.3f), prefix + "0");
                var display = ctx.Add<ValueDisplay>(text.gameObject);
                display.prefix = prefix;
                Wire.Text(display.OnTextChanged, text);
                Wire.Call<int>(evt, display.SetNumber);
                return text;
            }

            // Left: the poll
            var poll = ctx.Add<Vote>(ctx.Group("Poll", ctx.OnTop(-0.6f, 0.45f)).gameObject);
            poll.options = new[] { new VoteOption { name = "Yes" }, new VoteOption { name = "No" } };
            poll.changeVote = true;
            poll.closeWhen = VoteCloseWhen.Manual;
            poll.keepWhenLeft = true;
            poll.saveWithSession = false;

            Wire.Call(NetworkedButton("Yes", -0.95f, Green, "Yes").OnClicked, poll.VoteFor, 0);
            Wire.Call(NetworkedButton("No", -0.75f, Red, "No").OnClicked, poll.VoteFor, 1);
            Wire.Call(NetworkedButton("Withdraw", -0.55f, Warm, "Withdraw").OnClicked, poll.WithdrawMyVote);
            Wire.Call(NetworkedButton("Close", -0.35f, Blue, "Close").OnClicked, poll.Close);

            CountText("Total text", -0.95f, "Votes ", poll.OnTotalVotesChanged);
            CountText("Yes text", -0.75f, "Yes ", poll.options[0].OnCountChanged);
            CountText("No text", -0.55f, "No ", poll.options[1].OnCountChanged);

            var yesLeads = ctx.Light("Yes leads", ctx.OnTop(-0.95f, 0.3f, 0.2f), Green, size: 0.05f);
            ctx.Caption(yesLeads.transform, "Yes leads");
            Wire.SetActive(poll.options[0].OnLeading, yesLeads, true);
            Wire.SetActive(poll.options[0].OnNotLeading, yesLeads, false);
            var noLeads = ctx.Light("No leads", ctx.OnTop(-0.75f, 0.3f, 0.2f), Red, size: 0.05f);
            ctx.Caption(noLeads.transform, "No leads");
            Wire.SetActive(poll.options[1].OnLeading, noLeads, true);
            Wire.SetActive(poll.options[1].OnNotLeading, noLeads, false);
            var closedLight = ctx.Light("Closed light", ctx.OnTop(-0.35f, 0.3f, 0.2f), Blue, size: 0.05f);
            ctx.Caption(closedLight.transform, "Closed");
            Wire.SetActive(poll.OnVoteClosed, closedLight, true);
            Wire.SetActive(poll.OnVoteOpen, closedLight, false);

            // This person has voted: an Event Gate source, a lamp on this device only
            var voted = ctx.Light("Voted light", ctx.OnTop(-0.55f, 0.3f, 0.2f), Warm, size: 0.05f);
            ctx.Caption(voted.transform, "I voted");
            var votedGate = ctx.Add<EventGate>(ctx.Group("Voted gate", ctx.OnTop(-0.55f, 0.4f)).gameObject);
            votedGate.inputs = new[] { "I voted" };
            votedGate.sources = new[] { new EventGateSource { component = poll, state = EventGateSourceState.VoteMineCast } };
            votedGate.mode = EventGateMode.AllOf;
            Wire.SetActive(votedGate.OnSatisfied, voted, true);
            Wire.SetActive(votedGate.OnUnsatisfied, voted, false);

            // The leader as a Value Formula source: option number + 1 (0 = nobody / a tie, 1 = Yes, 2 = No)
            var leaderText = ctx.Text("Leader text", ctx.OnTop(-0.35f, 0.45f, 0.3f), "Leader 0");
            var leaderDisplay = ctx.Add<ValueDisplay>(leaderText.gameObject);
            leaderDisplay.prefix = "Leader ";
            Wire.Text(leaderDisplay.OnTextChanged, leaderText);
            var formula = ctx.Add<ValueFormula>(ctx.Group("Leader formula", ctx.OnTop(-0.35f, 0.5f)).gameObject);
            formula.expression = "leader + 1";
            formula.variables = new[] { new FormulaVariable { name = "leader", source = poll, member = FormulaSourceMember.VoteLeader } };
            formula.mode = ValueFormulaMode.Continuous;
            formula.roundDigits = 0;
            Wire.Call<float>(formula.OnValueChanged, leaderDisplay.SetNumber);
            ctx.Caption(leaderText.transform, "0 = nobody or a tie, 1 = Yes, 2 = No");

            // Right: the quiz — secret until two have answered, then judged per person
            var quiz = ctx.Add<Vote>(ctx.Group("Quiz", ctx.OnTop(0.6f, 0.45f)).gameObject);
            quiz.options = new[] { new VoteOption { name = "A" }, new VoteOption { name = "B" }, new VoteOption { name = "C" } };
            quiz.secret = true;
            quiz.correctOption = 2;
            quiz.closeWhen = VoteCloseWhen.RequiredVotes;
            quiz.requiredVotes = 2;
            quiz.changeVote = false;
            quiz.saveWithSession = false;

            Wire.Call(NetworkedButton("Answer A", 0.35f, Blue, "A").OnClicked, quiz.VoteFor, 0);
            Wire.Call(NetworkedButton("Answer B", 0.55f, Blue, "B").OnClicked, quiz.VoteFor, 1);
            Wire.Call(NetworkedButton("Answer C", 0.75f, Blue, "C").OnClicked, quiz.VoteFor, 2);
            ctx.Caption(ctx.Group("Question", ctx.OnTop(0.55f, 0.45f, 0.42f)), "Which letter comes third?");

            CountText("Answers text", 0.35f, "Answers ", quiz.OnTotalVotesChanged);
            CountText("A text", 0.55f, "A ", quiz.options[0].OnCountChanged);
            CountText("C text", 0.75f, "C ", quiz.options[2].OnCountChanged);
            var quizClosed = ctx.Light("Quiz closed", ctx.OnTop(0.95f, 0.3f, 0.2f), Blue, size: 0.05f);
            ctx.Caption(quizClosed.transform, "Closed");
            Wire.SetActive(quiz.OnVoteClosed, quizClosed, true);
            Wire.SetActive(quiz.OnVoteOpen, quizClosed, false);
            var right = ctx.Light("Right light", ctx.OnTop(0.55f, 0.3f, 0.2f), Green, size: 0.05f);
            ctx.Caption(right.transform, "Right");
            var wrong = ctx.Light("Wrong light", ctx.OnTop(0.75f, 0.3f, 0.2f), Red, size: 0.05f);
            ctx.Caption(wrong.transform, "Wrong");
            Wire.SetActive(quiz.OnMyVoteCorrect, right, true);
            Wire.SetActive(quiz.OnMyVoteWrong, wrong, true);
            Wire.SetActive(quiz.OnMyVoteUndecided, right, false);
            Wire.SetActive(quiz.OnMyVoteUndecided, wrong, false);
        }
    }
}
