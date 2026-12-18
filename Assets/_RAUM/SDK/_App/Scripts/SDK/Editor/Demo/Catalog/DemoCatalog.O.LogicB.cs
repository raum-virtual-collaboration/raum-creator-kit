using System;
using System.Collections.Generic;
using Raum.Sdk;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;

namespace RaumSdkTest.Demo
{
    public static partial class DemoCatalog
    {
        // Chunk C4 owns this file (O-20 … O-25). Shared helpers (Lv…) are in DemoCatalog.O.LogicA.cs.
        [DemoGroup(DemoArea.Object, "Logic & Values", 2)]
        private static IEnumerable<DemoSpec> LogicB()
        {
            // --- O-20 Event Gate
            var gateSpec = new DemoSpec
            {
                Id = "o-event-gate",
                Feature = "Event Gate",
                WhatItDoes = "An Event Gate combines conditions. It watches other things by itself: switches, doors, places, people in a zone. It says yes when all of them are true, any of them, or at least a number of them.",
                Try = "1. Switch A on. 2. Switch B on. 3. Switch C on. 4. Switch A off. 5. Press Reset.",
                Expect = "Any one lights with the first switch. Two of three lights with the second. All three lights with the third. Fired once stays on until Reset, even when you switch off again.",
                BuiltWith = "Event Gate ×5, inputs with Source = the switch, State *On* — All Of / Any Of / At Least (Required Count 2) / All Of with Invert on A / All Of with Fire Once · On Satisfied / On Unsatisfied → the lights (set calls only: step calls never go on a state event) · In a placed model: on any part that stays active",
                Needed = "Interactive Button ×3 (Toggle)",
                AlsoIn = Everywhere,
                Footprint = Footprint.Large,
                SyncedBudget = 3,
                HasReset = false,
                Build = ctx =>
                {
                    var letters = new[] { "A", "B", "C" };
                    var switches = new InteractiveButton[3];
                    for (var i = 0; i < switches.Length; i++)
                        switches[i] = ctx.Button("Switch " + letters[i], ctx.OnTop(-0.9f + i * 0.17f, 0.1f), InteractiveButtonMode.Toggle, DriverGrey, letters[i]);

                    EventGateSource Source(int index, bool invert = false) =>
                        new EventGateSource { component = switches[index], state = EventGateSourceState.ButtonOn, invert = invert };

                    GameObject MakeGate(string title, float x, Color color, EventGateMode mode, EventGateSource[] sources, int required = 1, bool fireOnce = false)
                    {
                        var gateObject = ctx.Group(title + " gate", ctx.OnTop(x, 0.5f));
                        var lamp = ctx.Lamp(title + " light", ctx.OnTop(x, 0.5f, 0.1f), color, size: 0.08f);
                        var gate = ctx.Add<EventGate>(gateObject.gameObject);
                        var inputs = new string[sources.Length];
                        for (var i = 0; i < inputs.Length; i++) inputs[i] = "Switch " + letters[Array.IndexOf(switches, sources[i].component)];
                        gate.inputs = inputs;
                        gate.sources = sources;
                        gate.mode = mode;
                        gate.requiredCount = required;
                        gate.fireOnce = fireOnce;
                        gate.saveWithSession = false;
                        Wire.SetActive(gate.OnSatisfied, lamp, true);
                        Wire.SetActive(gate.OnUnsatisfied, lamp, false);
                        return lamp;
                    }

                    MakeGate("All three", -0.6f, Green, EventGateMode.AllOf, new[] { Source(0), Source(1), Source(2) });
                    MakeGate("Any one", -0.3f, Green, EventGateMode.AnyOf, new[] { Source(0), Source(1), Source(2) });
                    MakeGate("Two of three", 0f, Green, EventGateMode.AtLeast, new[] { Source(0), Source(1), Source(2) }, required: 2);
                    MakeGate("A off and B on", 0.3f, Blue, EventGateMode.AllOf, new[] { Source(0, invert: true), Source(1) });
                    var firedLamp = MakeGate("Fired once", 0.6f, Amber, EventGateMode.AllOf, new[] { Source(0), Source(1), Source(2) }, fireOnce: true);

                    // Fire Once clears its latch on Reset without calling On Unsatisfied: the Reset Area switches the light off
                    var reset = ctx.Add<ResetArea>(ctx.Root.gameObject);
                    var resetButton = ctx.Button("Reset", ctx.OnTop(ctx.Width * 0.5f - 0.07f, 0.08f), InteractiveButtonMode.Button, new Color(0.55f, 0.55f, 0.6f), "Reset");
                    Wire.Call(resetButton.OnClicked, reset.ResetAll);
                    Wire.SetActive(reset.OnReset, firedLamp, false);
                },
            };
            gateSpec.Check("one, two, three switches")
                .Do(Who.A, "press", "Switch A").Expect(Who.Everyone, "Any one light", "on").Expect(Who.Everyone, "Two of three light", "off")
                .Do(Who.B, "press", "Switch B").Expect(Who.Everyone, "Two of three light", "on").Expect(Who.Everyone, "All three light", "off")
                .Do(Who.A, "press", "Switch C").Expect(Who.Everyone, "All three light", "on").Expect(Who.Everyone, "Fired once light", "on");
            gateSpec.Check("Reset clears the gates, A off and B on follows the inverted input")
                .Do(Who.A, "press", "Reset").Expect(Who.Everyone, "Fired once light", "off", 5f).Expect(Who.Everyone, "All three light", "off")
                .Do(Who.A, "wait", null, "1.2")
                .Do(Who.A, "press", "Switch B").Expect(Who.Everyone, "A off and B on light", "on")
                .Do(Who.A, "press", "Switch A").Expect(Who.Everyone, "A off and B on light", "off");
            // Left standing for the late-join run: lamps match
            gateSpec.Check("Fired once stays on when a switch goes off again")
                .Do(Who.A, "press", "Switch C").Expect(Who.Everyone, "All three light", "on").Expect(Who.Everyone, "Fired once light", "on")
                .Do(Who.A, "press", "Switch A").Expect(Who.Everyone, "All three light", "off").Expect(Who.Everyone, "Fired once light", "on");
            yield return gateSpec;

            // --- O-21 Step Sequence
            var sequenceSpec = new DemoSpec
            {
                Id = "o-step-sequence",
                Feature = "Step Sequence",
                WhatItDoes = "A Step Sequence checks that things happen in a set order. It counts a step out of order as an error. Undo a done step and it goes back. After the last step it is complete.",
                Try = "1. Switch 1, 2 and 3 on in order. 2. Press Reset. 3. Switch 2 on first. 4. Press the keys 1 2 3. 5. Press key 2 again.",
                Expect = "In order, Done turns on. Out of order, the red plate flashes and Errors goes up. The keypad opens only with 1 2 3 and stays open.",
                BuiltWith = "Step Sequence \"In order\" (3 steps, Source = switch, State On; On Wrong Step Count Only; Regression) · Step Sequence \"Keypad\" (Ids 1, 2, 3; keys → `Step(id)` from On Clicked only; On Wrong Step Reset All; Fire Once) · On Step Reached / On Error Count Changed → Value Display; On Wrong Step → Animator trigger; On Completed → the lights · In a placed model: on any part that stays active",
                Needed = "Interactive Button ×6, Value Display ×2",
                AlsoIn = Everywhere,
                Footprint = Footprint.Large,
                SyncedBudget = 8,
                Build = ctx =>
                {
                    // In order: three switches are the steps' sources
                    var switches = new InteractiveButton[3];
                    for (var i = 0; i < switches.Length; i++)
                        switches[i] = ctx.Button("Switch " + (i + 1), ctx.OnTop(-0.9f + i * 0.15f, 0.1f), InteractiveButtonMode.Toggle, DriverGrey, (i + 1).ToString());

                    var orderObject = ctx.Group("In order sequence", ctx.OnTop(-0.75f, 0.5f));
                    var inOrder = ctx.Add<StepSequence>(orderObject.gameObject);
                    inOrder.steps = new SequenceStep[3];
                    for (var i = 0; i < 3; i++)
                    {
                        inOrder.steps[i] = new SequenceStep
                        {
                            name = "Switch " + (i + 1),
                            id = i + 1,
                            source = new EventGateSource { component = switches[i], state = EventGateSourceState.ButtonOn },
                        };
                    }

                    inOrder.onWrongStep = WrongStepAction.CountOnly;
                    inOrder.regression = true;
                    inOrder.fireOnce = false;
                    inOrder.saveWithSession = false;

                    var step = ctx.Readout("Step", ctx.OnTop(-0.82f, 0.45f, 0.2f), "Step: ");
                    Wire.Call<int>(inOrder.OnStepReached, step.SetNumber);
                    var errors = ctx.Readout("Errors", ctx.OnTop(-0.5f, 0.45f, 0.2f), "Errors: ");
                    Wire.Call<int>(inOrder.OnErrorCountChanged, errors.SetNumber);

                    var done = ctx.Lamp("Done light", ctx.OnTop(-0.3f, 0.3f, 0.05f), Green);
                    Wire.SetActive(inOrder.OnCompleted, done, true);
                    Wire.SetActive(inOrder.OnUncompleted, done, false);

                    // The red plate flashes on a wrong step (a plain Unity Animator with a trigger)
                    var plate = ctx.Group("Wrong plate", ctx.OnTop(-0.15f, 0.45f, 0.1f));
                    ctx.Shape("Visual", PrimitiveType.Cube, Vector3.zero, new Vector3(0.1f, 0.1f, 0.02f), Red, plate);
                    var animator = plate.gameObject.AddComponent<Animator>();
                    var flash = DemoAnimators.Clip("Flash", false, clip =>
                    {
                        foreach (var axis in new[] { "x", "y" })
                            clip.SetCurve("Visual", typeof(Transform), "m_LocalScale." + axis,
                                new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.15f, 1.6f), new Keyframe(0.4f, 1f)));
                    });
                    animator.runtimeAnimatorController = DemoAnimators.Controller("StepWrong",
                        new[] { ("wrong", AnimatorControllerParameterType.Trigger) },
                        new[] { ("Idle", (AnimationClip)null), ("Flash", flash) },
                        DemoAnimators.Transition.When("Idle", "Flash", "wrong"),
                        DemoAnimators.Transition.After("Flash", "Idle"));
                    UnityEventTools.AddStringPersistentListener(inOrder.OnWrongStep, animator.SetTrigger, "wrong");
                    ctx.Caption(plate, "Wrong!");

                    // Keypad: Step(id) from the keys, no sources; a wrong key starts again; opens once
                    var keypadObject = ctx.Group("Keypad sequence", ctx.OnTop(0.5f, 0.5f));
                    var keypad = ctx.Add<StepSequence>(keypadObject.gameObject);
                    keypad.steps = new[]
                    {
                        new SequenceStep { name = "1", id = 1 },
                        new SequenceStep { name = "2", id = 2 },
                        new SequenceStep { name = "3", id = 3 },
                    };
                    keypad.onWrongStep = WrongStepAction.ResetAll;
                    keypad.fireOnce = true;
                    keypad.saveWithSession = false;
                    for (var n = 1; n <= 3; n++)
                    {
                        var key = ctx.Button("Key " + n, ctx.OnTop(0.3f + (n - 1) * 0.15f, 0.1f), InteractiveButtonMode.Button, DriverGrey, n.ToString());
                        Wire.Call(key.OnClicked, keypad.Step, n);
                    }

                    var open = ctx.Lamp("Open light", ctx.OnTop(0.45f, 0.3f, 0.05f), Green);
                    Wire.SetActive(keypad.OnCompleted, open, true);
                },
            };
            sequenceSpec.Check("in order: Done, no errors")
                .Do(Who.A, "press", "Switch 1").Do(Who.B, "press", "Switch 2").Do(Who.A, "press", "Switch 3")
                .Expect(Who.Everyone, "Done light", "on").Expect(Who.Everyone, "Errors", "text:Errors: 0");
            sequenceSpec.Check("out of order: an error, no progress")
                .Do(Who.A, "press", "Reset").Expect(Who.Everyone, "Done light", "off", 5f)
                .Do(Who.A, "wait", null, "1.2")
                .Do(Who.A, "press", "Switch 2").Expect(Who.Everyone, "Errors", "text:Errors: 1").Expect(Who.Everyone, "Step", "text:Step: 0");
            sequenceSpec.Check("undoing a step goes back")
                .Do(Who.A, "press", "Switch 1").Do(Who.A, "press", "Switch 1")
                .Expect(Who.Everyone, "Step", "text:Step: 0");
            sequenceSpec.Check("the keypad opens with 1 2 3 and stays open")
                .Do(Who.A, "press", "Key 1").Do(Who.A, "press", "Key 2").Do(Who.A, "press", "Key 3")
                .Expect(Who.Everyone, "Open light", "on")
                .Do(Who.A, "press", "Key 2").Expect(Who.Everyone, "Open light", "on");
            yield return sequenceSpec;

            // --- O-22 Snap Zone Group
            var groupSpec = new DemoSpec
            {
                Id = "o-snap-zone-group",
                Feature = "Snap Zone Group",
                WhatItDoes = "A Snap Zone Group counts how many places hold a part. It says \"all placed\" or \"enough placed\" by itself. You do not count the parts yourself.",
                Try = "1. Put one part on a marked place. 2. Put a second part on another place. 3. Put the third part on the last place. 4. Take one part out.",
                Expect = "Placed counts 1, 2, 3 for everyone. 2 of 3 lights with the second part. All lights with the third. Taking a part out switches All off.",
                BuiltWith = "Snap Zone Group (Zones empty = all three below; Required Count 2) · On Count Changed → Value Display, On Required Reached / Lost → the 2 of 3 light, On All Occupied / On Not All Occupied → the All light · Partner: Spawner_SnapDropZone ×3 (Allowed Tags `demo-part`) · In a placed model: on any part that stays active",
                Needed = "Grabbable Spawner ×3, Tag Component ×3, Value Display",
                AlsoIn = Everywhere,
                Footprint = Footprint.Large,
                SyncedBudget = 6,
                Build = ctx =>
                {
                    // The zones are children of the group object: Zones stays empty (= every zone below)
                    var groupObject = ctx.Group("Snap Zone Group", Vector3.zero);
                    for (var i = 0; i < 3; i++)
                    {
                        ctx.Grabbable("Part " + (i + 1), PrimitiveType.Cylinder, ctx.OnTop(-0.85f + i * 0.13f, 0.55f), new Vector3(0.05f, 0.02f, 0.05f), ObjectAccent, "demo-part");
                        var zone = ctx.Place("Place " + (i + 1), ctx.OnTop(-0.3f + i * 0.22f, 0.5f), LvPlaceSize, "Place " + (i + 1), new[] { "demo-part" });
                        if (zone != null) zone.transform.SetParent(groupObject, true);
                    }

                    var group = ctx.Add<SnapZoneGroup>(groupObject.gameObject);
                    group.requiredCount = 2;

                    var placed = ctx.Readout("Placed", ctx.OnTop(-0.08f, 0.5f, 0.22f), "Placed: ");
                    Wire.Call<int>(group.OnCountChanged, placed.SetNumber);
                    var two = ctx.Lamp("2 of 3 light", ctx.OnTop(0.4f, 0.5f, 0.1f), Amber);
                    Wire.SetActive(group.OnRequiredReached, two, true);
                    Wire.SetActive(group.OnRequiredLost, two, false);
                    var all = ctx.Lamp("All light", ctx.OnTop(0.6f, 0.5f, 0.1f), Green);
                    Wire.SetActive(group.OnAllOccupied, all, true);
                    Wire.SetActive(group.OnNotAllOccupied, all, false);
                },
            };
            groupSpec.Check("one, two, three parts")
                .Do(Who.A, "snap", "Snap Zone Group/Place 1", "Part 1", 0.6f).Expect(Who.Everyone, "Placed", "text:Placed: 1")
                .Do(Who.B, "snap", "Snap Zone Group/Place 2", "Part 2", 0.6f).Expect(Who.Everyone, "2 of 3 light", "on").Expect(Who.Everyone, "All light", "off")
                .Do(Who.A, "snap", "Snap Zone Group/Place 3", "Part 3", 0.6f).Expect(Who.Everyone, "All light", "on");
            // Left standing for the late-join run: two parts in, the count is right
            groupSpec.Check("taking a part out switches All off")
                .Do(Who.A, "unsnap", "Snap Zone Group/Place 3", null, 0.6f).Expect(Who.Everyone, "All light", "off").Expect(Who.Everyone, "2 of 3 light", "on")
                .Expect(Who.Everyone, "Placed", "text:Placed: 2");
            yield return groupSpec;

            // --- O-23 Group Value
            var groupValueSpec = new DemoSpec
            {
                Id = "o-group-value",
                Feature = "Group Value",
                WhatItDoes = "A Group Value is one number per person. Each person changes only their own number. Everyone sees the sum, the average, the lowest, the highest and how many people took part.",
                Try = "1. Press a number from 1 to 5. 2. Ask another person to press a number. 3. Press a different number. 4. Press Withdraw. 5. Press Everyone over.",
                Expect = "Average and Votes are the same for everyone. You shows your own number only to you. Withdraw takes your vote out. Everyone over clears all votes.",
                BuiltWith = "Group Value (Integer, Min 1, Max 5, Who Counts Who Set A Value, Keep When Left) · 1 … 5 → `SetMine(n)` from On Clicked (the presser's own value), Withdraw → `ResetMine()`, Everyone over → `ResetAll()` (never from a state event) · On Average Changed / On Count Changed → Value Display; On Mine Changed → the You display (this device) · In a placed model: each copy has its own value",
                Needed = "Interactive Button ×7, Value Display ×3",
                AlsoIn = Everywhere,
                Footprint = Footprint.Medium,
                SyncedBudget = 8,
                Build = ctx =>
                {
                    var vote = ctx.Add<GroupValue>(ctx.Group("Vote", ctx.OnTop(0f, 0.3f)).gameObject);
                    vote.startValue = 1f;
                    vote.min = 1f;
                    vote.max = 5f;
                    vote.step = 1f;
                    vote.integer = true;
                    vote.whoCounts = GroupValueWhoCounts.WhoSetAValue;
                    vote.keepWhenLeft = true;
                    vote.saveWithSession = false;

                    // Networked: the click is attributed to the person who pressed
                    for (var n = 1; n <= 5; n++)
                    {
                        var number = ctx.Button("Vote " + n, ctx.OnTop(-0.52f + (n - 1) * 0.12f, 0.1f), InteractiveButtonMode.Button, DriverGrey, n.ToString());
                        number.networked = true;
                        Wire.Call(number.OnClicked, vote.SetMine, (float)n);
                    }

                    var withdraw = ctx.Button("Withdraw", ctx.OnTop(0.14f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Withdraw");
                    withdraw.networked = true;
                    Wire.Call(withdraw.OnClicked, vote.ResetMine);
                    var over = ctx.Button("Everyone over", ctx.OnTop(0.34f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Everyone over");
                    over.networked = true;
                    Wire.Call(over.OnClicked, vote.ResetAll);

                    var average = ctx.Readout("Average", ctx.OnTop(-0.35f, 0.4f, 0.2f), "Average: ", "0.0");
                    LvInitial(average, "Average", "Average: 1.0");
                    Wire.Call<float>(vote.OnAverageChanged, average.SetNumber);
                    var votes = ctx.Readout("Votes", ctx.OnTop(0f, 0.4f, 0.2f), "Votes: ");
                    Wire.Call<int>(vote.OnCountChanged, votes.SetNumber);
                    var you = ctx.Readout("You", ctx.OnTop(0.35f, 0.4f, 0.2f), "You: ");
                    LvInitial(you, "You", "You: 1");
                    Wire.Call<float>(vote.OnMineChanged, you.SetNumber);
                },
            };
            groupValueSpec.LocalIndicators.Add("You");
            groupValueSpec.Check("two people, two numbers").OnlyWithTwo()
                .Do(Who.A, "press", "Vote 4").Do(Who.B, "press", "Vote 2")
                .Expect(Who.Everyone, "Average", "text:Average: 3.0").Expect(Who.Everyone, "Votes", "text:Votes: 2")
                .Expect(Who.A, "You", "text:You: 4").Expect(Who.B, "You", "text:You: 2");
            groupValueSpec.Check("Withdraw takes only your vote out").OnlyWithTwo()
                .Do(Who.B, "press", "Withdraw").Expect(Who.Everyone, "Votes", "text:Votes: 1");
            groupValueSpec.Check("Everyone over clears all votes").OnlyWithTwo()
                .Do(Who.A, "press", "Everyone over").Expect(Who.Everyone, "Votes", "text:Votes: 0", 4f);
            // Left standing for the late-join run
            groupValueSpec.Check("one vote")
                .Do(Who.A, "wait", null, "1")
                .Do(Who.A, "press", "Vote 5").Expect(Who.Everyone, "Average", "text:Average: 5.0").Expect(Who.Everyone, "Votes", "text:Votes: 1");
            yield return groupValueSpec;

            // --- O-24 Group Ranking
            var rankingSpec = new DemoSpec
            {
                Id = "o-group-ranking",
                Feature = "Group Ranking",
                WhatItDoes = "A Group Ranking compares the numbers of all people in a Group Value. It shows who leads, a tie, and a top list. Everyone sees the same board. Your own row says \"You\".",
                Try = "1. Press +1 two times. 2. Ask another person to press +1 once. 3. Let them press +1 again. 4. Press Start over.",
                Expect = "The board shows places 1 and 2. Your own row says You, the other rows show a dash. With equal points the Tie light turns on. Start over clears the board.",
                BuiltWith = "Group Ranking (Group Value Points; Rows Persons; Person You Only; Hide Zero; Max Rows 5; No Rows Text) · On Text Changed → the board, On Tie / On No Tie → the Tie light, On Top Value Changed → Value Display · Partner: Group Value (+1 → `AddMine(1)` from On Clicked) · Teams: Demos / Team race (phase 2)",
                Needed = "Group Value (\"Points\"), Interactive Button ×2, Value Display",
                AlsoIn = Everywhere,
                Footprint = Footprint.Medium,
                SyncedBudget = 3,
                Build = ctx =>
                {
                    var points = ctx.Add<GroupValue>(ctx.Group("Points", ctx.OnTop(0f, 0.3f)).gameObject);
                    points.startValue = 0f;
                    points.min = 0f;
                    points.max = 100f;
                    points.step = 1f;
                    points.integer = true;
                    points.whoCounts = GroupValueWhoCounts.WhoSetAValue;
                    points.saveWithSession = false;

                    var plus = ctx.Button("Plus one", ctx.OnTop(-0.3f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "+1");
                    plus.networked = true;
                    Wire.Call(plus.OnClicked, points.AddMine, 1f);
                    var startOver = ctx.Button("Start over", ctx.OnTop(-0.05f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Start over");
                    startOver.networked = true;
                    Wire.Call(startOver.OnClicked, points.ResetAll);

                    var boardText = ctx.Text("Board", ctx.OnTop(-0.15f, 0.4f, 0.22f), "No points yet", 0.008f);
                    var board = ctx.Add<GroupRanking>(boardText.gameObject);
                    board.groupValue = points;
                    board.rows = GroupRankingRows.Persons;
                    board.person = RecordTablePerson.YouOnly;
                    board.hideZero = true;
                    board.maxRows = 5;
                    board.noRowsText = "No points yet";
                    Wire.Text(board.OnTextChanged, boardText);

                    var top = ctx.Readout("Top", ctx.OnTop(0.3f, 0.4f, 0.22f), "Top: ");
                    Wire.Call<float>(board.OnTopValueChanged, top.SetNumber);
                    var tie = ctx.Lamp("Tie light", ctx.OnTop(0.45f, 0.3f, 0.05f), Amber);
                    Wire.SetActive(board.OnTie, tie, true);
                    Wire.SetActive(board.OnNoTie, tie, false);
                },
            };
            rankingSpec.LocalIndicators.Add("Board");
            rankingSpec.Check("your own row")
                .Expect(Who.Everyone, "Board", "text:No points yet")
                .Do(Who.A, "press", "Plus one").Expect(Who.A, "Board", "text:1. You");
            rankingSpec.Check("two people, two rows").OnlyWithTwo()
                .Do(Who.A, "press", "Plus one").Do(Who.B, "press", "Plus one")
                .Expect(Who.A, "Board", "text:1. You").Expect(Who.B, "Board", "text:2. You").Expect(Who.Everyone, "Top", "text:Top: 2");
            rankingSpec.Check("equal points: Tie").OnlyWithTwo()
                .Do(Who.B, "press", "Plus one").Expect(Who.Everyone, "Tie light", "on");
            yield return rankingSpec;

            // --- O-25 Value Formula
            var formulaSpec = new DemoSpec
            {
                Id = "o-value-formula",
                Feature = "Value Formula",
                WhatItDoes = "A Value Formula calculates a number from other numbers. You type the calculation, like `(a + b + c) / 3 * 100`. Each letter stands for a value of another part. The result drives texts and lights.",
                Try = "1. Switch a on. 2. Switch b on. 3. Switch c on. 4. Press Calculate. 5. Switch a and b off.",
                Expect = "Done shows 33 %, 67 %, 100 % at once, for everyone. Code changes only when you press Calculate. The error board says \"division by zero\" while a and b are off.",
                BuiltWith = "Value Formula ×4 — Done (Continuous; rows a / b / c → Interactive Button *On*; Round Digits 0; Format `0`; Suffix ` %`), Over half (Continuous; On Integer Changed → Value Display), Code (On Call; `Evaluate()` from On Clicked), Error (Continuous; On Error → the board)",
                Needed = "Interactive Button ×4, Value Display",
                AlsoIn = Everywhere,
                Footprint = Footprint.Large,
                SyncedBudget = 4,
                Build = ctx =>
                {
                    var letters = new[] { "a", "b", "c" };
                    var switches = new InteractiveButton[3];
                    for (var i = 0; i < switches.Length; i++)
                        switches[i] = ctx.Button("Switch " + letters[i], ctx.OnTop(-0.9f + i * 0.15f, 0.1f), InteractiveButtonMode.Toggle, DriverGrey, letters[i]);

                    (string, Component, FormulaSourceMember)[] Rows() => new (string, Component, FormulaSourceMember)[]
                    {
                        ("a", switches[0], FormulaSourceMember.ButtonOn),
                        ("b", switches[1], FormulaSourceMember.ButtonOn),
                        ("c", switches[2], FormulaSourceMember.ButtonOn),
                    };

                    // Done: continuous percent
                    var done = ctx.Formula("Done", ctx.OnTop(-0.7f, 0.5f), "(a + b + c) / 3 * 100", Rows());
                    done.roundDigits = 0;
                    done.format = "0";
                    done.suffix = " %";
                    var doneText = ctx.Text("Done text", ctx.OnTop(-0.7f, 0.5f, 0.22f), "0 %", 0.012f);
                    Wire.Text(done.OnTextChanged, doneText);
                    ctx.Caption(doneText.transform, "Done");

                    // Over half: a whole number 0 / 1
                    var half = ctx.Formula("Over half formula", ctx.OnTop(-0.2f, 0.5f), "if((a + b + c) >= 2, 1, 0)", Rows());
                    half.roundDigits = 0;
                    var halfDisplay = ctx.Readout("Over half", ctx.OnTop(-0.2f, 0.5f, 0.22f), "Over half: ", "0", null, 0.008f);
                    Wire.Call<int>(half.OnIntegerChanged, halfDisplay.SetNumber);

                    // Code: only when called
                    var code = ctx.Formula("Code", ctx.OnTop(0.3f, 0.5f), "a * 4 + b * 2 + c", Rows());
                    code.mode = ValueFormulaMode.OnCall;
                    code.roundDigits = 0;
                    code.format = "0";
                    var codeText = ctx.Text("Code text", ctx.OnTop(0.3f, 0.5f, 0.22f), "-", 0.012f);
                    Wire.Text(code.OnTextChanged, codeText);
                    ctx.Caption(codeText.transform, "Code");
                    Wire.Call(ctx.Button("Calculate", ctx.OnTop(-0.3f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Calculate").OnClicked, code.Evaluate);

                    // Error: c / (a + b) divides by zero while a and b are off
                    var error = ctx.Formula("Error", ctx.OnTop(0.75f, 0.5f), "c / (a + b)", Rows());
                    var errorText = ctx.Text("Error text", ctx.OnTop(0.75f, 0.5f, 0.22f), "division by zero", 0.007f);
                    Wire.Text(error.OnError, errorText);
                    UnityEventTools.AddStringPersistentListener(error.OnErrorCleared,
                        (UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), errorText, "set_text"), "no error");
                    ctx.Caption(errorText.transform, "Error");
                },
            };
            formulaSpec.Check("Done and Over half follow the switches")
                .Do(Who.A, "press", "Switch a").Expect(Who.Everyone, "Done text", "text:33 %")
                .Do(Who.B, "press", "Switch b").Expect(Who.Everyone, "Done text", "text:67 %").Expect(Who.Everyone, "Over half", "text:Over half: 1");
            formulaSpec.Check("Code changes only on Calculate")
                .Do(Who.A, "press", "Switch c").Expect(Who.Everyone, "Done text", "text:100 %").Expect(Who.Everyone, "Code text", "notext:7")
                .Do(Who.A, "press", "Calculate").Expect(Who.Everyone, "Code text", "text:7");
            // Left standing for the late-join run: a is on
            formulaSpec.Check("the error board says division by zero")
                .Do(Who.A, "press", "Reset").Expect(Who.Everyone, "Error text", "text:division by zero", 5f)
                .Do(Who.A, "wait", null, "1.2")
                .Do(Who.A, "press", "Switch a").Expect(Who.Everyone, "Error text", "notext:division");
            yield return formulaSpec;
        }
    }
}
