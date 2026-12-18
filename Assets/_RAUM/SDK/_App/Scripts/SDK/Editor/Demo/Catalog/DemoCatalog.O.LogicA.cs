using System;
using System.Collections.Generic;
using Raum.Sdk;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;

namespace RaumSdkTest.Demo
{
    public static partial class DemoCatalog
    {
        // Chunk C3 owns this file (O-14 … O-19); the helpers named Lv… are shared with DemoCatalog.O.LogicB.cs,
        // DemoCatalog.O.Helpers.cs and DemoCatalog.O.Places.cs (all chunk C3-C5).
        private static readonly Vector3 LvPlaceSize = new Vector3(0.14f, 0.1f, 0.14f);

        /// <summary>Dynamic float → an Image's fill amount (a UI fill bar, README: verified on Quest).</summary>
        private static void LvFillAmount(UnityEvent<float> evt, UnityEngine.UI.Image image) =>
            UnityEventTools.AddPersistentListener(evt, (UnityAction<float>)Delegate.CreateDelegate(typeof(UnityAction<float>), image, "set_fillAmount"));

        /// <summary>Sets the text a readout shows before its first event (the baked sign preview).</summary>
        private static void LvInitial(Component readout, string name, string text)
        {
            var mesh = readout.transform.Find(name + " text");
            if (mesh != null) mesh.GetComponent<TextMesh>().text = text;
        }

        /// <summary>A Value Display board on an existing Synced Value (or a free one when value is null).</summary>
        private static ValueDisplay LvBoard(DemoStationBuilder ctx, string name, Vector3 position, string prefix, string suffix, string format,
            bool normalized, SyncedValue value, string initial, float size = 0.006f)
        {
            var display = ctx.Readout(name, position, prefix, format, null, size);
            display.suffix = suffix;
            display.normalized = normalized;
            display.value = value;
            LvInitial(display, name, initial);
            return display;
        }

        [DemoGroup(DemoArea.Object, "Logic & Values", 2)]
        private static IEnumerable<DemoSpec> LogicA()
        {
            // --- O-14 Synced Selector
            var selectorSpec = new DemoSpec
            {
                Id = "o-synced-selector",
                Feature = "Synced Selector",
                WhatItDoes = "A Synced Selector chooses one of several options. Exactly one option is chosen, or none. Everyone sees the same choice, also people who come in later.",
                Try = "1. Press Round, Square or Tall. 2. Press Next. 3. Press Random. 4. Press the chosen button once more.",
                Expect = "Only the chosen shape is shown, for everyone. Next goes to the following shape. Pressing the chosen button again shows nothing.",
                BuiltWith = "Synced Selector (3 options: Button + Active When Selected; Start Selection 0; Press Again To Deselect) · Next → `SelectNext()`, Random → `SelectRandom()` from On Clicked (step calls: from On Clicked, never from a state event) · On Selection Changed → Value Display `SetNumber` · In a placed model: on any part that stays active",
                Needed = "Interactive Button ×5, Value Display",
                AlsoIn = Everywhere,
                Footprint = Footprint.Medium,
                SyncedBudget = 6,
                Build = ctx =>
                {
                    var product = ctx.Group("Product", ctx.OnTop(0.3f, 0.33f));
                    var selector = ctx.Add<SyncedSelector>(product.gameObject);
                    var options = new List<SelectorOption>();
                    var x = -0.48f;
                    foreach (var (name, shape, color) in new[] { ("Round", PrimitiveType.Sphere, Red), ("Square", PrimitiveType.Cube, Green), ("Tall", PrimitiveType.Capsule, Blue) })
                    {
                        var variant = ctx.Shape("Variant " + name, shape, new Vector3(0f, 0.1f, 0f),
                            shape == PrimitiveType.Capsule ? new Vector3(0.1f, 0.1f, 0.1f) : Vector3.one * 0.16f, color, product);
                        var button = ctx.Button(name, ctx.OnTop(x, 0.1f), InteractiveButtonMode.Button, color, name);
                        x += 0.18f;
                        var option = new SelectorOption { label = name, button = button, activeWhenSelected = new[] { variant } };
                        DemoKit.InitEvents(option);
                        options.Add(option);
                    }

                    selector.options = options.ToArray();
                    selector.startSelection = 0;
                    selector.pressAgainToDeselect = true;
                    selector.saveWithSession = false;

                    // Step calls run once, on the presser's device: the selector shares the result
                    var next = ctx.Button("Next", ctx.OnTop(0.06f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Next");
                    next.networked = false;
                    Wire.Call(next.OnClicked, selector.SelectNext);
                    var random = ctx.Button("Random", ctx.OnTop(0.24f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Random");
                    random.networked = false;
                    Wire.Call(random.OnClicked, selector.SelectRandom);

                    var option0 = ctx.Readout("Option", ctx.OnTop(-0.2f, 0.4f, 0.2f), "Option: ");
                    Wire.Call<int>(selector.OnSelectionChanged, option0.SetNumber);
                },
            };
            selectorSpec.Check("one choice for everyone")
                .Do(Who.A, "press", "Square").Expect(Who.Everyone, "Product/Variant Square", "on").Expect(Who.Everyone, "Product/Variant Round", "off")
                .Do(Who.B, "press", "Tall").Expect(Who.Everyone, "Product/Variant Tall", "on").Expect(Who.Everyone, "Product/Variant Square", "off");
            selectorSpec.Check("Next goes on, pressing the chosen button again chooses nothing")
                .Do(Who.A, "press", "Next").Expect(Who.Everyone, "Product/Variant Round", "on")
                .Do(Who.A, "press", "Round").Expect(Who.Everyone, "Product/Variant Round", "off").Expect(Who.Everyone, "Product/Variant Square", "off")
                .Expect(Who.Everyone, "Product/Variant Tall", "off").Expect(Who.Everyone, "Option", "text:Option: -1");
            // Left standing for the late-join run
            selectorSpec.Check("a choice left for people who come in later")
                .Do(Who.A, "press", "Square").Expect(Who.Everyone, "Product/Variant Square", "on").Expect(Who.Everyone, "Option", "text:Option: 1");
            yield return selectorSpec;

            // --- O-15 Synced Value
            var valueSpec = new DemoSpec
            {
                Id = "o-synced-value",
                Feature = "Synced Value",
                WhatItDoes = "A Synced Value is one number that is the same for everyone. Buttons change it. It stays for people who come in later. With Networked off, each person has their own number.",
                Try = "1. Press Plus three times. 2. Press Minus. 3. Press Plus until the number stops. 4. Press 1 on the dimmer. 5. Press Mine +.",
                Expect = "Count is the same for everyone. At 5 the At max light turns on. The dimmer glides to its value in one second. My count changes only on your device.",
                BuiltWith = "Synced Value ×3 — Counter (Integer, Min 0, Max 5, Step 1; Plus / Minus → `Increment()` / `Decrement()` from On Clicked, Zero → `ResetValue()`; On Reached Max / On Left Max → the light), Dimmer (0–1, Smooth Seconds 1; `SetNormalized`), My count (Integer, *Networked* off — \"a number only this person has\") · In a placed model: each placed copy has its own value",
                Needed = "Interactive Button ×7, Value Display ×3",
                AlsoIn = Everywhere,
                Footprint = Footprint.Large,
                SyncedBudget = 10,
                Build = ctx =>
                {
                    // Counter: Integer 0 … 5
                    var counter = ctx.Counter("Counter", ctx.OnTop(-0.8f, 0.45f, 0.2f), "Count: ", 5f);
                    var atMax = ctx.Lamp("At max light", ctx.OnTop(-0.52f, 0.3f, 0.05f), Amber);
                    Wire.SetActive(counter.OnReachedMax, atMax, true);
                    Wire.SetActive(counter.OnLeftMax, atMax, false);
                    var atMin = ctx.Lamp("At min light", ctx.OnTop(-0.36f, 0.3f, 0.05f), Blue, on: true);
                    Wire.SetActive(counter.OnReachedMin, atMin, true);
                    Wire.SetActive(counter.OnLeftMin, atMin, false);
                    Wire.Call(ctx.Button("Plus", ctx.OnTop(-0.9f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Plus").OnClicked, counter.Increment);
                    Wire.Call(ctx.Button("Minus", ctx.OnTop(-0.75f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Minus").OnClicked, counter.Decrement);
                    Wire.Call(ctx.Button("Zero", ctx.OnTop(-0.6f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Zero").OnClicked, counter.ResetValue);

                    // Dimmer: 0 … 1, glides in one second
                    var dimmer = ctx.Counter("Dimmer", ctx.OnTop(-0.05f, 0.45f, 0.2f), "Dimmer: ", 1f);
                    dimmer.integer = false;
                    dimmer.step = 0.1f;
                    dimmer.smoothSeconds = 1f;
                    var dimmerDisplay = dimmer.GetComponent<ValueDisplay>();
                    dimmerDisplay.normalized = true;
                    dimmerDisplay.format = "0%";
                    ctx.Root.Find("Dimmer text").GetComponent<TextMesh>().text = "Dimmer: 0%";
                    Wire.Call(ctx.Button("Dimmer 0", ctx.OnTop(-0.25f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "0").OnClicked, dimmer.SetNormalized, 0f);
                    Wire.Call(ctx.Button("Dimmer half", ctx.OnTop(-0.1f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "1/2").OnClicked, dimmer.SetNormalized, 0.5f);
                    Wire.Call(ctx.Button("Dimmer 1", ctx.OnTop(0.05f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "1").OnClicked, dimmer.SetNormalized, 1f);

                    // My count: Networked off, a number only this person has (its button is local too)
                    var mine = ctx.Counter("My count", ctx.OnTop(0.55f, 0.45f, 0.2f), "My count: ", 999f);
                    mine.networked = false;
                    var mineButton = ctx.Button("Mine plus", ctx.OnTop(0.5f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Mine +");
                    mineButton.networked = false;
                    Wire.Call(mineButton.OnClicked, mine.Increment);
                },
            };
            valueSpec.LocalIndicators.Add("My count text");
            valueSpec.Check("Plus and Minus change the number for everyone")
                .Do(Who.A, "press", "Plus").Do(Who.A, "press", "Plus")
                .Expect(Who.Everyone, "Counter", "value:2").Expect(Who.Everyone, "Counter text", "text:Count: 2")
                .Do(Who.B, "press", "Minus").Expect(Who.Everyone, "Counter", "value:1");
            valueSpec.Check("at the maximum the light turns on")
                .Do(Who.A, "press", "Plus").Do(Who.A, "press", "Plus").Do(Who.A, "press", "Plus").Do(Who.A, "press", "Plus").Do(Who.A, "press", "Plus")
                .Expect(Who.Everyone, "Counter text", "text:Count: 5").Expect(Who.Everyone, "At max light", "on");
            valueSpec.Check("the dimmer glides to its value")
                .Do(Who.A, "press", "Dimmer 1").Expect(Who.Everyone, "Dimmer text", "text:100%", 4f);
            valueSpec.Check("My count changes only on the device that pressed")
                .Do(Who.A, "press", "Mine plus")
                .Expect(Who.A, "My count text", "text:My count: 1").Expect(Who.B, "My count text", "text:My count: 0");
            yield return valueSpec;

            // --- O-16 Value Display
            var displaySpec = new DemoSpec
            {
                Id = "o-value-display",
                Feature = "Value Display",
                WhatItDoes = "A Value Display shows a Synced Value as text. You choose how the number is written, and a text before and after it. Several displays can show one value.",
                Try = "1. Read the four boards. 2. Press Plus. 3. Press Minus. 4. Press Show 125.",
                Expect = "All four boards show the same number in a different way, for everyone. Show 125 changes board D only on your own device, until the number changes next.",
                BuiltWith = "Value Display ×4 on one Synced Value — Format `0` + Prefix; `0.0` + Suffix; Normalized + `0%`; the fourth with an empty Value and `SetNumber(125)` from a button (this device only) · On Text Changed → the board's text · Partner: Synced Value",
                Needed = "Synced Value (0–100, Start 42, Step 10), Interactive Button ×3",
                AlsoIn = Everywhere,
                Footprint = Footprint.Medium,
                SyncedBudget = 4,
                Build = ctx =>
                {
                    var valueObject = ctx.Group("Value", ctx.OnTop(0f, 0.3f));
                    var value = ctx.Add<SyncedValue>(valueObject.gameObject);
                    value.integer = true;
                    value.min = 0f;
                    value.max = 100f;
                    value.step = 10f;
                    value.startValue = 42f;
                    value.saveWithSession = false;

                    LvBoard(ctx, "Board A", ctx.OnTop(-0.45f, 0.4f, 0.2f), "Score: ", "", "0", false, value, "Score: 42");
                    LvBoard(ctx, "Board B", ctx.OnTop(-0.15f, 0.4f, 0.2f), "", " kg", "0.0", false, value, "42.0 kg");
                    LvBoard(ctx, "Board C", ctx.OnTop(0.15f, 0.4f, 0.2f), "", " full", "0%", true, value, "42% full");
                    var boardD = LvBoard(ctx, "Board D", ctx.OnTop(0.45f, 0.4f, 0.2f), "", "", "0", false, null, "0");

                    Wire.Call(ctx.Button("Plus", ctx.OnTop(-0.45f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Plus").OnClicked, value.Increment);
                    Wire.Call(ctx.Button("Minus", ctx.OnTop(-0.3f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Minus").OnClicked, value.Decrement);
                    // This device only: board D has no Value, the number comes from the call
                    var show = ctx.Button("Show 125", ctx.OnTop(-0.1f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Show 125");
                    show.networked = false;
                    Wire.Call(show.OnClicked, boardD.SetNumber, 125);
                },
            };
            displaySpec.LocalIndicators.Add("Board D");
            displaySpec.Check("four boards, four ways to write one number")
                .Expect(Who.Everyone, "Board A", "text:Score: 42").Expect(Who.Everyone, "Board B", "text:42.0 kg").Expect(Who.Everyone, "Board C", "text:42% full")
                .Do(Who.A, "press", "Plus").Expect(Who.Everyone, "Board A", "text:Score: 52").Expect(Who.Everyone, "Board B", "text:52.0 kg")
                .Do(Who.A, "press", "Minus").Expect(Who.Everyone, "Board A", "text:Score: 42");
            displaySpec.Check("Show 125 changes board D on the device that pressed")
                .Do(Who.A, "press", "Show 125")
                .Expect(Who.A, "Board D", "text:125").Expect(Who.B, "Board D", "notext:125");
            yield return displaySpec;

            // --- O-17 Synced Timer
            var timerSpec = new DemoSpec
            {
                Id = "o-synced-timer",
                Feature = "Synced Timer",
                WhatItDoes = "A Synced Timer counts time the same for everyone. It counts down, counts up like a stopwatch, or repeats forever. People who come in later see the same time.",
                Try = "1. Press Start under the countdown. 2. Press Pause. 3. Press Pause again. 4. Wait for 0. 5. Press Start under the stopwatch.",
                Expect = "All three clocks show the same time for everyone. The Paused light is on while the countdown waits. At 0 the Done light turns on.",
                BuiltWith = "Synced Timer ×3 — Countdown (Duration 10), Stopwatch, Loop (Duration 3, Auto Start) · `StartTimer()`, `TogglePause()` (from On Clicked only, never from a state event), `ResetTimer()` · On Paused Changed → the Paused light, On Completed / On Started → the Done light · In a placed model: each copy has its own timer",
                Needed = "Interactive Button ×5, Timer Display ×3",
                AlsoIn = Everywhere,
                Footprint = Footprint.Large,
                SyncedBudget = 8,
                Build = ctx =>
                {
                    SyncedTimer MakeTimer(string name, Vector3 position, SyncedTimerMode mode, float duration)
                    {
                        var timer = ctx.Add<SyncedTimer>(ctx.Group(name, position).gameObject);
                        timer.mode = mode;
                        timer.duration = duration;
                        timer.saveWithSession = false;
                        return timer;
                    }

                    var countdown = MakeTimer("Countdown timer", ctx.OnTop(-0.75f, 0.3f), SyncedTimerMode.Countdown, 10f);
                    var stopwatch = MakeTimer("Stopwatch timer", ctx.OnTop(0.1f, 0.3f), SyncedTimerMode.Stopwatch, 60f);
                    var loop = MakeTimer("Loop timer", ctx.OnTop(0.75f, 0.3f), SyncedTimerMode.Loop, 3f);
                    loop.autoStart = true;

                    var countdownText = ctx.TimerReadout("Countdown", ctx.OnTop(-0.75f, 0.5f, 0.22f), countdown, "", null, 0.012f);
                    countdownText.show = TimerDisplayValue.Remaining;
                    LvInitial(countdownText, "Countdown", "00:10");
                    ctx.Caption(countdownText.transform, "Countdown");
                    var stopwatchText = ctx.TimerReadout("Stopwatch", ctx.OnTop(0.1f, 0.5f, 0.22f), stopwatch, "", null, 0.012f);
                    ctx.Caption(stopwatchText.transform, "Stopwatch");
                    var loopText = ctx.TimerReadout("Loop", ctx.OnTop(0.75f, 0.5f, 0.22f), loop, "", null, 0.012f);
                    loopText.show = TimerDisplayValue.Remaining;
                    ctx.Caption(loopText.transform, "Loop 3 s");

                    var paused = ctx.Lamp("Paused light", ctx.OnTop(-0.95f, 0.3f, 0.04f), Amber);
                    Wire.SetActive(countdown.OnPausedChanged, paused);
                    var done = ctx.Lamp("Done light", ctx.OnTop(-0.55f, 0.3f, 0.04f), Green);
                    Wire.SetActive(countdown.OnCompleted, done, true);
                    Wire.SetActive(countdown.OnStarted, done, false);

                    Wire.Call(ctx.Button("Countdown Start", ctx.OnTop(-0.9f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Start").OnClicked, countdown.StartTimer);
                    Wire.Call(ctx.Button("Countdown Pause", ctx.OnTop(-0.75f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Pause").OnClicked, countdown.TogglePause);
                    Wire.Call(ctx.Button("Countdown Reset", ctx.OnTop(-0.6f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Reset 0").OnClicked, countdown.ResetTimer);
                    Wire.Call(ctx.Button("Stopwatch Start", ctx.OnTop(0.0f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Start").OnClicked, stopwatch.StartTimer);
                    Wire.Call(ctx.Button("Stopwatch Pause", ctx.OnTop(0.15f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Pause").OnClicked, stopwatch.TogglePause);
                },
            };
            // The loop runs on its own: its time differs between the check and the late joiner's first frame
            timerSpec.LocalIndicators.Add("Loop");
            timerSpec.Check("Start, Pause and Pause again, at 0 the Done light")
                .Do(Who.A, "press", "Countdown Start").Expect(Who.Everyone, "Countdown", "text:00:0", 6f)
                .Do(Who.B, "press", "Countdown Pause").Expect(Who.Everyone, "Paused light", "on")
                .Do(Who.A, "press", "Countdown Pause").Expect(Who.Everyone, "Paused light", "off")
                .Expect(Who.Everyone, "Done light", "on", 14f);
            timerSpec.Check("the stopwatch counts up")
                .Do(Who.A, "press", "Stopwatch Start").Expect(Who.Everyone, "Stopwatch", "notext:00:00", 5f)
                .Do(Who.A, "press", "Stopwatch Pause");
            yield return timerSpec;

            // --- O-18 Timer Display
            var timerDisplaySpec = new DemoSpec
            {
                Id = "o-timer-display",
                Feature = "Timer Display",
                WhatItDoes = "A Timer Display shows the time of a Synced Timer as text. You choose how the time is written: minutes and seconds, tenths, or only seconds. Several displays can show one timer.",
                Try = "1. Read the five boards. 2. Press Start. 3. Press Pause. 4. Press Show 125 s.",
                Expect = "The boards show the same time in different ways, for everyone. Board 5 shows 02:05 only on your own device.",
                BuiltWith = "Timer Display ×5 — Time Format Minutes Seconds / Minutes Seconds Tenths / Seconds / Hours Minutes Seconds; the fifth with `SetSeconds(125)` (this device only) · Partner: Synced Timer",
                Needed = "Synced Timer (Countdown 90 s), Interactive Button ×3",
                AlsoIn = Everywhere,
                Footprint = Footprint.Medium,
                SyncedBudget = 4,
                Build = ctx =>
                {
                    var timerObject = ctx.Group("Timer", ctx.OnTop(0f, 0.3f));
                    var timer = ctx.Add<SyncedTimer>(timerObject.gameObject);
                    timer.mode = SyncedTimerMode.Countdown;
                    timer.duration = 90f;
                    timer.saveWithSession = false;

                    TimerDisplay Board(string name, float x, TimerDisplayFormat format, SyncedTimer source, string initial)
                    {
                        var board = ctx.TimerReadout(name, ctx.OnTop(x, 0.4f, 0.2f), source, "", null, 0.007f);
                        board.show = TimerDisplayValue.Remaining;
                        board.format = format;
                        LvInitial(board, name, initial);
                        return board;
                    }

                    Board("Board 1", -0.48f, TimerDisplayFormat.MinutesSeconds, timer, "01:30");
                    Board("Board 2", -0.24f, TimerDisplayFormat.MinutesSecondsTenths, timer, "01:30.0");
                    Board("Board 3", 0f, TimerDisplayFormat.Seconds, timer, "90");
                    Board("Board 4", 0.24f, TimerDisplayFormat.HoursMinutesSeconds, timer, "00:01:30");
                    var board5 = Board("Board 5", 0.48f, TimerDisplayFormat.MinutesSeconds, null, "00:00");

                    Wire.Call(ctx.Button("Start", ctx.OnTop(-0.45f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Start").OnClicked, timer.StartTimer);
                    Wire.Call(ctx.Button("Pause", ctx.OnTop(-0.3f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Pause").OnClicked, timer.TogglePause);
                    // This device only: board 5 has no timer, the seconds come from the call
                    var show = ctx.Button("Show 125 s", ctx.OnTop(-0.1f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Show 125 s");
                    show.networked = false;
                    Wire.Call(show.OnClicked, board5.SetSeconds, 125f);
                },
            };
            timerDisplaySpec.LocalIndicators.Add("Board 5");
            timerDisplaySpec.Check("five boards, one timer")
                .Expect(Who.Everyone, "Board 1", "text:01:30").Expect(Who.Everyone, "Board 3", "text:90")
                .Do(Who.A, "press", "Start").Expect(Who.Everyone, "Board 1", "text:01:2", 5f)
                .Do(Who.A, "press", "Pause");
            timerDisplaySpec.Check("Show 125 s changes board 5 on the device that pressed")
                .Do(Who.A, "press", "Show 125 s")
                .Expect(Who.A, "Board 5", "text:02:05").Expect(Who.B, "Board 5", "notext:02:05");
            yield return timerDisplaySpec;

            // --- O-19 Hold Action
            var holdSpec = new DemoSpec
            {
                Id = "o-hold-action",
                Feature = "Hold Action",
                WhatItDoes = "A Hold Action measures \"do it for some seconds\". Everyone sees the progress. One person at a time counts. The person who holds to the end gets the completion.",
                Try = "1. Hold the Hold button for 2 seconds. 2. Let go early. 3. Stand on the pad for 3 seconds. 4. Step off early. 5. Step on again.",
                Expect = "The ring fills while you hold. Letting go early starts the button over. The pad keeps its progress. At the end the Done light turns on for everyone.",
                BuiltWith = "Hold Action A (Source Button; Required Seconds 2; When Interrupted Start Over; Repeatable), Hold Action B (Source Presence Zone; Required Seconds 3; Keep Progress) · On Progress Changed → UI Image `fillAmount`, On Remaining Changed → Timer Display `SetSeconds`, On Done / On Not Done → the Done light, On Started / On Interrupted → the Running light · On Completed runs on one device — the place for a Record Store mark (Demos: Training station) · Partner: Presence Zone (selected by *Source*)",
                Needed = "Interactive Button (Hold), Timer Display",
                AlsoIn = Everywhere,
                Footprint = Footprint.Floor,
                FloorWidth = 3f,
                FloorDepth = 3f,
                SyncedBudget = 4,
                Build = ctx =>
                {
                    // Left: hold the button on the control post
                    var hold = ctx.Button("Hold", ctx.OnPost(-0.3f), InteractiveButtonMode.Hold, DriverGrey, "Hold");
                    var holdA = ctx.Add<HoldAction>(hold.gameObject);
                    holdA.source = HoldActionSource.Button;
                    holdA.button = hold;
                    holdA.requiredSeconds = 2f;
                    holdA.whenInterrupted = HoldActionInterruption.StartOver;
                    holdA.repeatable = true;
                    holdA.saveWithSession = false;

                    var ringA = ctx.FillRing("Ring A", new Vector3(-0.95f, 1.45f, -0.25f), 0.17f, Green);
                    LvFillAmount(holdA.OnProgressChanged, ringA);
                    var remaining = ctx.TimerReadout("Remaining A", new Vector3(-0.95f, 1.45f, -0.27f), null, "", null, 0.01f);
                    remaining.format = TimerDisplayFormat.SecondsTenths;
                    LvInitial(remaining, "Remaining A", "2.0");
                    Wire.Call<float>(holdA.OnRemainingChanged, remaining.SetSeconds);

                    var running = ctx.Lamp("Running light", ctx.OnPost(-0.05f) + new Vector3(0f, 0.04f, 0f), Amber);
                    Wire.SetActive(holdA.OnStarted, running, true);
                    Wire.SetActive(holdA.OnInterrupted, running, false);
                    Wire.SetActive(holdA.OnDone, running, false);
                    var doneA = ctx.Lamp("Done A light", ctx.OnPost(0.12f) + new Vector3(0f, 0.04f, 0f), Green);
                    Wire.SetActive(holdA.OnDone, doneA, true);
                    Wire.SetActive(holdA.OnNotDone, doneA, false);

                    // Right: stand on the pad (a Presence Zone selected by Source)
                    var pad = ctx.Area("Pad", new Vector3(0.6f, 0f, 1.5f), new Vector3(1.2f, 2.4f, 1.2f), ZoneGreen);
                    var zone = ctx.Add<PresenceZone>(pad);
                    var holdB = ctx.Add<HoldAction>(ctx.Group("Hold Action B", new Vector3(0.6f, 0f, 1.5f)).gameObject);
                    holdB.source = HoldActionSource.PresenceZone;
                    holdB.presenceZone = zone;
                    holdB.requiredSeconds = 3f;
                    holdB.whenInterrupted = HoldActionInterruption.KeepProgress;
                    holdB.saveWithSession = false;

                    // A post behind the pad carries the bar and the light
                    ctx.Decor("Pad post", PrimitiveType.Cube, new Vector3(0.6f, 0.75f, 2.35f), new Vector3(0.08f, 1.5f, 0.08f), new Color(0.42f, 0.43f, 0.46f));
                    var ringB = ctx.FillRing("Ring B", new Vector3(0.6f, 1.55f, 2.3f), 0.2f, Green);
                    LvFillAmount(holdB.OnProgressChanged, ringB);
                    var doneB = ctx.Lamp("Done B light", new Vector3(0.6f, 1.15f, 2.28f), Green, size: 0.1f);
                    Wire.SetActive(holdB.OnDone, doneB, true);
                    Wire.SetActive(holdB.OnNotDone, doneB, false);
                },
            };
            holdSpec.Check("holding the button to the end: Done for everyone")
                .Do(Who.A, "down", "Hold").Do(Who.A, "wait", null, "2.3").Do(Who.A, "up")
                .Expect(Who.Everyone, "Done A light", "on", 4f);
            holdSpec.Check("letting go early starts over")
                .Do(Who.A, "press", "Reset").Expect(Who.Everyone, "Done A light", "off", 5f)
                .Do(Who.A, "wait", null, "1.2")
                .Do(Who.A, "down", "Hold", seconds: 0.2f).Do(Who.A, "up")
                .Expect(Who.Everyone, "Done A light", "off");
            holdSpec.Check("standing on the pad to the end: Done B for everyone")
                .Do(Who.A, "enter", "Pad", seconds: 0.2f).Do(Who.A, "wait", null, "3.5")
                .Expect(Who.Everyone, "Done B light", "on", 8f)
                .Do(Who.A, "leave", seconds: 0.2f);
            holdSpec.Check("one person at a time counts").OnlyWithTwo()
                .Do(Who.A, "press", "Reset").Expect(Who.Everyone, "Done A light", "off", 5f)
                .Do(Who.A, "wait", null, "1.2")
                .Do(Who.A, "down", "Hold").Do(Who.B, "down", "Hold").Do(Who.A, "wait", null, "2.3")
                .Expect(Who.Everyone, "Done A light", "on", 4f)
                .Do(Who.A, "up").Do(Who.B, "up");
            yield return holdSpec;
        }
    }
}
