using System.Collections.Generic;
using _App.AppAssets.Tools.ToolFactory;
using _App.Scripts.Animations.Animator;
using Raum.Sdk;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Events;
using static RaumSdkTest.Demo.DemoCatalog.TrainingGamesKit;

namespace RaumSdkTest.Demo
{
    public static partial class DemoCatalog
    {
        // Chunk C11 owns this file (D-T1 … D-T3, D-G1 … D-G4, shelves). The build code of the demos is copied from the
        // Showroom exhibits training-station, load-from-object, out-of-reach, shooting-top, tournament-rounds,
        // ready-check and trigger-tool (never referenced) and adapted to the DESIGN §7 texts; the Showroom's colours and
        // helpers live in TrainingGamesKit below. Shelf pads come last (they land at the court's back wall).
        [DemoGroup(DemoArea.Demos, "Training & Assembly", 3)]
        private static IEnumerable<DemoSpec> Training()
        {
            // --- D-T1 Training station (exhibit training-station): operator, drill step of 5 s, results
            var station = new DemoSpec
            {
                Id = "demo-training-station",
                Title = "Training station: operator, timed drill step, results",
                WhatItDoes = "A training station. One operator at a time. Drill 5 seconds at the marked spot. The time goes on the board.",
                Try = "1. Step into the station area and press Become operator. 2. Press Begin. 3. Drill at the marked spot until the bar is full. 4. Press Done.",
                Expect = "Only the operator can press the buttons; everyone sees them move. The drill buzzes in your hand while you drill. Your run appears on the board.",
                BuiltWith = "Player Badge `operator` (Max Holders 1) · Record Store (Required Badge) + Record Table · Hold Action (Source Tool, Work Zone, 5 s) · Spawner_SnapDropZone as the work zone (Snap Enabled off, Report While Snap Off) · Grabbable Spawner (drill, Enable Use) + Tag Component · Tool Vibration (Only While Running) · Interaction Scope (badge holders; on Work also the gate Attempt running; on Done also the gate Step done) · Event Gates · Reset Area (Ordered Reset, Keep Record Stores, Keep Player Badges) · Give up: hold 1.5 s",
                Needed = "Nobody else: one person is the operator",
                Source = "exhibit training-station, 7.1",
                ManualCheck = "the drill buzzes in the hand while the hold runs (headset)",
                SyncedBudget = 12,
                Footprint = Footprint.Wide,
                HasReset = false,
                Build = ctx =>
                {
                    // 1 Station root: ordered reset that keeps the records and the operator
                    var area = ctx.Add<ResetArea>(ctx.Root.gameObject);
                    area.orderedReset = true;
                    area.keepRecordStores = true;
                    area.keepPlayerBadges = true;

                    // 2 Kept: the operator badge and the results
                    var badge = ctx.Badge("Operator badge", "training-operator", 1);
                    var store = _trainingStore(ctx, "Results store", 5);
                    store.requiredBadge = badge;
                    _trainingTable(ctx, store, ctx.OnTop(1.15f, 0.8f, 0.25f), new[]
                    {
                        new RecordTableColumn { show = RecordTableColumnKind.Attempt, header = "#" },
                        new RecordTableColumn { show = RecordTableColumnKind.Duration, header = "Time" },
                        new RecordTableColumn { show = RecordTableColumnKind.MarkTime, key = "drilled", header = "Drilled at" },
                        new RecordTableColumn { show = RecordTableColumnKind.Status, header = "Status" },
                    });

                    var taken = ctx.Light("Operator light", ctx.OnTop(-1.45f, 0.35f, 0.1f), Warm, size: 0.06f);
                    Wire.SetActive(badge.OnFull, taken, true);
                    Wire.SetActive(badge.OnNotFull, taken, false);
                    ctx.Caption(taken.transform, "Operator present");
                    var mine = ctx.Light("You are operator light", ctx.OnTop(-1.2f, 0.35f, 0.1f), White, size: 0.04f);
                    Wire.SetActive(badge.OnLocalGained, mine, true);
                    Wire.SetActive(badge.OnLocalLost, mine, false);

                    // 3 Become operator, then Begin (only the operator can press it): the attempt starts, the ordered reset prepares the station
                    var become = ctx.Button("Become operator", ctx.OnTop(-1.45f, 0.12f), InteractiveButtonMode.Button, Green, "Become operator");
                    Wire.Call(become.OnClicked, badge.GiveToMe);
                    var beginObject = ctx.Group("Begin scope", Vector3.zero);
                    var beginScope = ctx.Add<InteractionScope>(beginObject.gameObject);
                    beginScope.badges = new[] { badge };
                    beginScope.usableFor = BadgeAudience.Holders;
                    var begin = ctx.Button("Begin", ctx.OnTop(-1.2f, 0.12f), InteractiveButtonMode.Button, Green, "Begin", beginObject);
                    Wire.Call(begin.OnClicked, store.Begin);
                    Wire.Call(store.OnAttemptStarted, area.ResetAll);

                    // 4 Only the operator operates, while an attempt is open
                    var openGateObject = ctx.Group("Attempt open gate", ctx.OnTop(-1.0f, 0.85f));
                    var openGate = ctx.Add<EventGate>(openGateObject.gameObject);
                    openGate.inputs = new[] { "Attempt running" };
                    openGate.sources = new[] { new EventGateSource { component = store, state = EventGateSourceState.AttemptRunning } };
                    openGate.mode = EventGateMode.AllOf;

                    var work = ctx.Group("Work", Vector3.zero);
                    var scope = ctx.Add<InteractionScope>(work.gameObject);
                    scope.badges = new[] { badge };
                    scope.usableFor = BadgeAudience.Holders;
                    scope.conditions = new[] { new ScopeCondition { kind = ScopeConditionKind.EventGateSatisfied, eventGate = openGate } };

                    var tool = ctx.Grabbable("Drill", PrimitiveType.Cube, ctx.OnTop(-0.3f, 0.3f), new Vector3(0.04f, 0.04f, 0.14f), Warm, "training-drill", work);
                    tool.enableUse = true;
                    var spot = ctx.Place("Work spot", ctx.OnTop(0.3f, 0.55f, 0.15f), new Vector3(0.15f, 0.15f, 0.15f), "Drill here", new[] { "training-drill" });
                    if (spot != null)
                    {
                        spot.transform.SetParent(work, true);
                        spot.snapEnabled = false;
                        spot.reportWhileSnapOff = true;
                        ctx.Changed(spot);
                    }

                    // 5 Timed step: 5 s with the drill in the work spot, progress for everyone, the drill buzzes while it runs
                    var stepObject = ctx.Group("Timed step", ctx.OnTop(0.3f, 0.55f, 0.4f));
                    var hold = ctx.Add<HoldAction>(stepObject.gameObject);
                    hold.source = HoldActionSource.Tool;
                    hold.tool = tool.gameObject;
                    hold.toolNeedsUse = true;
                    hold.workZone = spot;
                    hold.requiredSeconds = 5f;
                    hold.whenInterrupted = HoldActionInterruption.KeepProgress;
                    Wire.Call(hold.OnCompleted, store.MarkOnce, "drilled");
                    var display = ctx.Add<TimerDisplay>(stepObject.gameObject);
                    display.format = TimerDisplayFormat.SecondsTenths;
                    Wire.Call(hold.OnRemainingChanged, display.SetSeconds);
                    Wire.Text(display.OnTextChanged, ctx.Text("Seconds", Vector3.zero, "5.0", 0.008f, stepObject));
                    var ring = ctx.FillRing("Drill progress", new Vector3(0.22f, 0f, 0f), 0.05f, Blue, stepObject);
                    Wire.Call<float>(hold.OnProgressChanged, _setter(ring, "set_fillAmount"));
                    var vibration = ctx.Add<ToolVibration>(tool.gameObject);
                    vibration.tool = tool.gameObject;
                    vibration.onlyWhileRunning = hold;

                    // 6 Done: usable by the operator once the step is done (input 0 has no source: the Hold Action sets it)
                    var doneGateObject = ctx.Group("Done gate", ctx.OnTop(0.0f, 0.85f));
                    var doneGate = ctx.Add<EventGate>(doneGateObject.gameObject);
                    doneGate.inputs = new[] { "Step done" };
                    doneGate.sources = new[] { new EventGateSource() };
                    doneGate.mode = EventGateMode.AllOf;
                    Wire.Call(hold.OnDone, doneGate.SetInputOn, 0);
                    Wire.Call(hold.OnNotDone, doneGate.SetInputOff, 0);
                    var doneObject = ctx.Group("Done scope", Vector3.zero);
                    var doneScope = ctx.Add<InteractionScope>(doneObject.gameObject);
                    doneScope.badges = new[] { badge };
                    doneScope.usableFor = BadgeAudience.Holders;
                    doneScope.conditions = new[] { new ScopeCondition { kind = ScopeConditionKind.EventGateSatisfied, eventGate = doneGate } };
                    var doneButton = ctx.Button("Done", ctx.OnTop(-0.95f, 0.12f), InteractiveButtonMode.Button, Green, "Done", doneObject);
                    Wire.Call(doneButton.OnClicked, store.Complete); // Required Badge: only the operator's call counts
                    Wire.Call(store.OnAttemptCompleted, badge.TakeFromEveryone);

                    // 7 Give up: outside Work, hold 1.5 s
                    var giveUp = ctx.Button("Give up", ctx.OnTop(-0.7f, 0.12f), InteractiveButtonMode.Hold, Red, "Hold: give up");
                    var giveUpHold = ctx.Add<HoldAction>(giveUp.gameObject);
                    giveUpHold.source = HoldActionSource.Button;
                    giveUpHold.button = giveUp;
                    giveUpHold.requiredSeconds = 1.5f;
                    giveUpHold.whenInterrupted = HoldActionInterruption.StartOver;
                    giveUpHold.repeatable = true;
                    Wire.Call(giveUpHold.OnCompleted, store.Abort);
                    Wire.Call(giveUpHold.OnCompleted, badge.TakeFromEveryone);

                    // Reset (front right, like every station): the whole station except records and operator
                    var reset = ctx.Button("Reset", ctx.OnTop(ctx.Width * 0.5f - 0.07f, 0.08f), InteractiveButtonMode.Button, DriverGrey, "Reset");
                    Wire.Call(reset.OnClicked, area.ResetAll);
                },
            };
            station.LocalIndicators.Add("You are operator light");
            station.Check("A becomes operator and begins: only A can use the drill")
                .Do(Who.A, "press", "Become operator", null, 1f)
                .Expect(Who.Everyone, "Operator light", "on")
                .Do(Who.A, "press", "Begin scope/Begin", null, 1.5f)
                .Expect(Who.A, "Work/Drill", "grabbable", 3f).Expect(Who.B, "Work/Drill", "locked");
            station.Check("A drills 5 s and presses Done: a row for everyone, the station is free")
                .Do(Who.A, "grab", "Work/Drill").Do(Who.A, "use", "Work/Drill").Do(Who.A, "move", "Work/Drill", "Work/Work spot")
                .Do(Who.A, "wait", null, "3").Do(Who.A, "wait", null, "2.5")
                .Do(Who.A, "unuse", "Work/Drill").Do(Who.A, "release", "Work/Drill")
                .Do(Who.A, "press", "Done scope/Done", null, 1f)
                .Expect(Who.Everyone, "Results/Table", "text:done", 3f)
                .Expect(Who.Everyone, "Operator light", "off");
            station.Check("give up: hold 1.5 s aborts and frees the station")
                .Do(Who.B, "press", "Become operator", null, 1f).Do(Who.B, "press", "Begin scope/Begin", null, 1.5f)
                .Expect(Who.Everyone, "Operator light", "on")
                .Do(Who.A, "down", "Give up").Do(Who.A, "wait", null, "2").Do(Who.A, "up")
                .Expect(Who.Everyone, "Results/Table", "text:aborted").Expect(Who.Everyone, "Operator light", "off");
            yield return station;

            // --- D-T2 Refill the tool from the magazine (exhibit load-from-object): tool with charges, magazine, well
            var refill = new DemoSpec
            {
                Id = "demo-training-refill",
                Title = "Refill the tool from the magazine",
                WhatItDoes = "A tool that runs out and a magazine that refills it.",
                Try = "1. Pick up the tool. 2. Pull the trigger until Charges is 0. 3. Put the magazine into the well on the tool.",
                Expect = "Every shot counts down for everyone. The magazine snaps into the well and Charges goes back to 6.",
                BuiltWith = "Grabbable Spawners x2 (tool with Enable Use, magazine) + Tag Component · Spawner_SnapDropZone (the well) · Interactive Button `Load here` (sensor; Hands Press off, Trigger Tags `demo-full-magazine`) · the magazine's model has a trigger child FullKey with that tag, switched by the magazine level (On Reached Min / On Left Min → SetActive) · sensor On Press Started → Synced Timer `Transfer` (2 s) → On Completed: Charges `SetValue(6)`, magazine `SetValue(0)` · tool On Use Started → Charges `Decrement()` · two Synced Values + Value Displays",
                Needed = "Nobody else: one person can do it",
                Source = "exhibit load-from-object, 7.11",
                SyncedBudget = 9,
                Footprint = Footprint.Medium,
                Build = ctx =>
                {
                    var charges = ctx.Counter("Charges", ctx.OnTop(-0.45f, 0.45f, 0.2f), "Charges ", 6f);
                    charges.startValue = 6f;
                    var tool = ctx.Grabbable("Tool", PrimitiveType.Cube, ctx.OnTop(-0.45f, 0.35f), new Vector3(0.04f, 0.05f, 0.16f), RecipeGold);
                    tool.enableUse = true;
                    Wire.Call(tool.OnUseStarted, charges.Decrement);

                    var magazine = ctx.Grabbable("Magazine", PrimitiveType.Cylinder, ctx.OnTop(-0.05f, 0.35f), new Vector3(0.06f, 0.06f, 0.06f), Blue, "magazine");
                    var key = new GameObject("FullKey");
                    key.transform.SetParent(magazine.transform.GetChild(0), false);
                    key.transform.localPosition = new Vector3(0f, -0.9f, 0f);
                    key.transform.localScale = new Vector3(0.5f, 0.2f, 0.5f);
                    key.AddComponent<BoxCollider>().isTrigger = true;
                    DemoKit.SetTags(key, "demo-full-magazine");

                    var magazineLevel = ctx.Counter("Magazine level", ctx.OnTop(-0.05f, 0.45f, 0.2f), "Magazine ", 6f);
                    magazineLevel.startValue = 6f;
                    Wire.SetActive(magazineLevel.OnReachedMin, key, false);
                    Wire.SetActive(magazineLevel.OnLeftMin, key, true);

                    // The well: the sensor and the snap zone at one spot, so a snapped magazine's key touches the sensor
                    var sensor = ctx.Button("Load here", ctx.OnTop(0.3f, 0.3f), InteractiveButtonMode.Button, RecipeStone, "Load here");
                    sensor.transform.localScale = new Vector3(0.12f, 0.03f, 0.12f);
                    sensor.triggerTags = new[] { "demo-full-magazine" };
                    sensor.handsPress = false;                          // only the magazine loads, not a hand
                    sensor.triggerObjectNames = new[] { "FullKey" };    // fallback for apps before 2026-10-08
                    var well = ctx.Place("Well", ctx.OnTop(0.3f, 0.3f, 0.03f), new Vector3(0.12f, 0.1f, 0.12f), "Well", new[] { "magazine" });
                    if (well != null) ctx.Changed(well);

                    var transferObject = ctx.Group("Transfer", ctx.OnTop(0.3f, 0.45f, 0.3f));
                    var transfer = ctx.Add<SyncedTimer>(transferObject.gameObject);
                    transfer.mode = SyncedTimerMode.Countdown;
                    transfer.duration = 2f;
                    transfer.saveWithSession = false;
                    Wire.Call(sensor.OnPressStarted, transfer.StartTimer);
                    Wire.Call(transfer.OnCompleted, charges.SetValue, 6f);
                    Wire.Call(transfer.OnCompleted, magazineLevel.SetValue, 0f);
                    Wire.Call(transfer.OnCompleted, transfer.ResetTimer);

                    var fill = ctx.Button("Refill magazine", ctx.OnTop(-0.05f, 0.12f), InteractiveButtonMode.Button, Green, "Refill magazine");
                    Wire.Call(fill.OnClicked, magazineLevel.SetValue, 6f);
                },
            };
            refill.Check("pull the trigger until Charges is 0, it stays at 0")
                .Expect(Who.Everyone, "Charges", "value:6")
                .Do(Who.A, "grab", "Tool")
                .Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool").Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool")
                .Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool").Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool")
                .Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool").Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool")
                .Expect(Who.Everyone, "Charges", "value:0")
                .Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool")
                .Expect(Who.Everyone, "Charges", "value:0")
                .Do(Who.A, "release", "Tool");
            refill.Check("the full magazine in the well fills the tool once, the magazine is empty")
                .Do(Who.A, "snap", "Well", "Magazine", 0.6f).Do(Who.A, "wait", null, "2.6")
                .Expect(Who.Everyone, "Charges", "value:6").Expect(Who.Everyone, "Magazine level", "value:0")
                .Do(Who.A, "unsnap", "Well", null, 0.6f);
            refill.Check("an empty magazine fills nothing, a refilled one fills again")
                .Do(Who.A, "grab", "Tool")
                .Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool").Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool")
                .Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool").Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool")
                .Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool").Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool")
                .Do(Who.A, "release", "Tool")
                .Expect(Who.Everyone, "Charges", "value:0")
                .Do(Who.A, "snap", "Well", "Magazine", 0.6f).Do(Who.A, "wait", null, "2.6")
                .Expect(Who.Everyone, "Charges", "value:0")
                .Do(Who.A, "unsnap", "Well", null, 0.6f)
                .Do(Who.A, "press", "Refill magazine").Expect(Who.Everyone, "Magazine level", "value:6")
                .Do(Who.A, "snap", "Well", "Magazine", 0.6f).Do(Who.A, "wait", null, "2.6")
                .Expect(Who.Everyone, "Charges", "value:6");
            yield return refill;

            // --- D-T3 A part for a place out of reach (exhibit out-of-reach)
            var outOfReach = new DemoSpec
            {
                Id = "demo-training-out-of-reach",
                Title = "A part for a place out of reach",
                WhatItDoes = "A part for a funnel high up. You cannot reach the funnel. The place at hand height sends the part up.",
                Try = "1. Pick up the part. 2. Put it on the marked place at hand height. 3. Look up.",
                Expect = "The part snaps in. A copy of it rises into the funnel for everyone. Reset brings it back.",
                BuiltWith = "Spawner_SnapDropZone at hand height (Allowed Tags `part`; its snap point is inside its box: the whole zone moved, not its Trigger Offset) · Grabbable Spawner + Tag Component · On Snapped → Synced Timer `Arrive` (Countdown 3 s) `StartTimer()` → On Progress Changed → Animator Set Float (Motion Time of the copy's clip up top) · On Completed → Synced Selector `Arrived` `Select(1)` · Reset Area puts zone, timer, copy and selector back",
                Needed = "Nobody else: one person can do it",
                Source = "exhibit out-of-reach, 7.12",
                SyncedBudget = 5,
                Footprint = Footprint.Medium,
                Build = ctx =>
                {
                    // Up top (about 2.6 m above the floor): a shelf with a funnel and a cup nobody reaches
                    // At the right edge: in the middle, the pole and the zone stood in front of the sign text
                    ctx.Shape("Pole", PrimitiveType.Cylinder, ctx.OnTop(0.57f, 0.45f, 0.8f), new Vector3(0.04f, 0.8f, 0.04f), RecipeStone);
                    var top = ctx.Group("Up top", ctx.OnTop(0.3f, 0.45f, 1.6f));
                    ctx.Shape("Shelf", PrimitiveType.Cube, new Vector3(0.05f, 0f, 0f), new Vector3(0.45f, 0.02f, 0.16f), RecipeStone, top);
                    ctx.Shape("Funnel", PrimitiveType.Cylinder, new Vector3(-0.12f, 0.12f, 0f), new Vector3(0.12f, 0.06f, 0.12f), RecipeStone, top);
                    ctx.Shape("Cup", PrimitiveType.Cylinder, new Vector3(0.2f, 0.03f, 0f), new Vector3(0.1f, 0.02f, 0.1f), RecipeGold, top);
                    var copy = ctx.Shape("Part copy", PrimitiveType.Sphere, new Vector3(-0.12f, 0.2f, 0f), Vector3.zero, RecipeGold, top);
                    var copyCollider = copy.GetComponent<Collider>();
                    if (copyCollider != null) Object.DestroyImmediate(copyCollider);
                    var animator = top.gameObject.AddComponent<Animator>();
                    animator.runtimeAnimatorController = _arriveController(copy.name);
                    var setFloat = top.gameObject.AddComponent<AnimatorSetFloat>();
                    var so = new SerializedObject(setFloat);
                    so.FindProperty("parameterName").stringValue = "arrive";
                    so.FindProperty("animator").objectReferenceValue = animator;
                    so.FindProperty("animationDuration").floatValue = 0f;
                    so.ApplyModifiedPropertiesWithoutUndo();

                    // At hand height below the shelf: the zone. Its snap point is the zone itself, inside its box
                    ctx.Grabbable("Part", PrimitiveType.Sphere, ctx.OnTop(-0.45f, 0.35f), Vector3.one * 0.07f, RecipeGold, "part");
                    // Hand height below the sign (1.45 m): still above the plinth, out of the way of the text
                    var zone = ctx.Place("Zone", ctx.OnTop(0.2f, 0.45f, 0.5f), new Vector3(0.16f, 0.16f, 0.16f), "Put the part in here", new[] { "part" });

                    var arriveObject = ctx.Group("Arrive", ctx.OnTop(0.45f, 0.2f, 0.3f));
                    var arrive = ctx.Add<SyncedTimer>(arriveObject.gameObject);
                    arrive.mode = SyncedTimerMode.Countdown;
                    arrive.duration = 3f;
                    arrive.saveWithSession = false;
                    Wire.Call<float>(arrive.OnProgressChanged, setFloat.SetValue);
                    if (zone != null)
                    {
                        Wire.Call(zone.OnSnapped, arrive.StartTimer);
                        ctx.Changed(zone);
                    }

                    var arrived = ctx.Group("Arrived", ctx.OnTop(0.3f, 0.45f, 1.75f));
                    var selector = ctx.Add<SyncedSelector>(arrived.gameObject);
                    var light = ctx.Light("Light", Vector3.zero, Warm, parent: arrived);
                    var waiting = new SelectorOption { label = "Waiting" };
                    DemoKit.InitEvents(waiting);
                    var done = new SelectorOption { label = "Arrived", activeWhenSelected = new[] { light } };
                    DemoKit.InitEvents(done);
                    selector.options = new[] { waiting, done };
                    selector.startSelection = 0;
                    Wire.Call(arrive.OnCompleted, selector.Select, 1);
                },
            };
            outOfReach.Check("held up into the zone: it arrives up top for everyone; reset puts it back")
                .Expect(Who.Everyone, "Arrived/Light", "off")
                .Do(Who.A, "snap", "Zone", "Part", 0.6f).Expect(Who.Everyone, "Arrived/Light", "on", 5f)
                .Do(Who.A, "press", "Reset", seconds: 1.2f).Expect(Who.Everyone, "Arrived/Light", "off");
            yield return outOfReach;

            // --- Shelf pads (Model Book items): the Archive bundles of Assets/_Dev/ShowroomGames
            yield return _modelBookShelfPad("demo-training-shelf-fire-fighter", "Fire Fighter",
                "Put out fires with an extinguisher that has limited supply. Gasoline lights a fire where it lands. The course clock stops when every fire is out.",
                "Take Fire Fighter from the Archive — if this workspace has it.",
                "Four items: a fire spot, a canister, an extinguisher, a clock. Everyone sees the same fires.",
                "Model Book item: bundle showroom_firefighter · needs a RAUM app with API level 3");
            yield return _modelBookShelfPad("demo-training-shelf-hot-wire", "Hot Wire",
                "Guide a ring along a wire without touching it. Every touch counts. Your time and accuracy make a score; the best run per person is on the board.",
                "Take Hot Wire from the Archive — if this workspace has it.",
                "The wire segments, the ring and the score board.",
                "Model Book item: bundle showroom_hotwire · needs a RAUM app with API level 3");
        }

        [DemoGroup(DemoArea.Demos, "Games & Sports", 4)]
        private static IEnumerable<DemoSpec> Games()
        {
            // --- D-G1 Shooting gallery with the top shooters (exhibit shooting-top)
            var gallery = new DemoSpec
            {
                Id = "demo-games-shooting-top",
                Title = "Shooting gallery with the top shooters",
                WhatItDoes = "A shooting gallery. Hit the plates while the clock runs. The best five are on the wall.",
                Try = "1. Press Start. 2. Pick up the blaster. 3. Shoot the plates. 4. Read the board.",
                Expect = "Every hit is a point for you. Three hits knock a plate down. The board ranks everyone; your row says You.",
                BuiltWith = "Grabbable Spawners x3 (Enable Use) with Hit Source (Ray, Shoot On Use, Cooldown 0.3, Range 3) → On Shot: Group Value `Shots` `IncrementMine()`, On Scored: Tool Vibration `Pulse()` · plates: Hit Target (This Object) + Feedback, On Hit → Group Value `Hits` `IncrementMine()`, On Hit Effect → `PlaySuccess()` · one Event Gate per plate (Clock running, and not Hit at least 3 times) → the plate face `SetActive` · Synced Timer `Clock` (Countdown 60) + Timer Display · Start (Networked) → Hits / Shots `ResetAll()`, plates `ResetCount()`, Clock `Restart()` · Group Ranking `Board` (Persons, You Only, Hide Zero, Max Rows 5) · Value Formula `Accuracy` (Continuous, shots / hits of this person)",
                Needed = "Nobody else: the board also works for one person",
                Source = "exhibit shooting-top, 7.24",
                ManualCheck = "headset: vibration on a hit, the chime at the plate; two accounts shooting at once",
                SyncedBudget = 14,
                Footprint = Footprint.Floor,
                FloorWidth = 3.6f,
                FloorDepth = 3.2f,
                Build = _gamesShootingTop,
            };
            gallery.LocalIndicators.Add("Board");
            gallery.LocalIndicators.Add("Accuracy");
            gallery.LocalIndicators.Add("Clock");
            gallery.Check("the plates are down before the round")
                .Expect(Who.Everyone, "Plates/Plate 1/Face", "off")
                .Expect(Who.Everyone, "Board", "text:No hits yet");
            // Then: ResetAll needs about a second, and the plates' Feedback is quiet for a second after they come up
            gallery.Check("Start brings the plates up")
                .Do(Who.A, "press", "Start", null, 1.5f)
                .Expect(Who.Everyone, "Plates/Plate 1/Face", "on", 3f)
                .Do(Who.A, "wait", null, "1");
            gallery.Check("every hit counts for the shooter, the plate chimes for everyone")
                .Do(Who.A, "grab", "Blaster 1")
                .Do(Who.A, "use", "Blaster 1").Do(Who.A, "unuse", "Blaster 1")
                .Do(Who.A, "use", "Blaster 1").Do(Who.A, "unuse", "Blaster 1")
                .Do(Who.A, "release", "Blaster 1")
                .Expect(Who.A, "Board", "text:1. You  2", 3f)
                .Expect(Who.A, "Accuracy", "text:Accuracy 100 %", 3f)
                .Expect(Who.Everyone, "Plates/Plate 1", "feedback:2/0", 3f);
            gallery.Check("a miss is a shot, not a hit")
                .Do(Who.A, "grab", "Blaster 3")
                .Do(Who.A, "use", "Blaster 3").Do(Who.A, "unuse", "Blaster 3")
                .Do(Who.A, "release", "Blaster 3")
                .Expect(Who.A, "Accuracy", "text:Accuracy 67 %", 3f)
                .Expect(Who.A, "Board", "text:1. You  2");
            gallery.Check("the second shooter takes the top, each sees their own accuracy; a third hit knocks the plate down").OnlyWithTwo()
                .Do(Who.B, "grab", "Blaster 2")
                .Do(Who.B, "use", "Blaster 2").Do(Who.B, "unuse", "Blaster 2")
                .Do(Who.B, "use", "Blaster 2").Do(Who.B, "unuse", "Blaster 2")
                .Do(Who.B, "use", "Blaster 2").Do(Who.B, "unuse", "Blaster 2")
                .Do(Who.B, "release", "Blaster 2")
                .Expect(Who.B, "Board", "text:1. You  3", 3f)
                .Expect(Who.A, "Board", "text:1. -  3", 3f)
                .Expect(Who.A, "Board", "text:2. You  2")
                .Expect(Who.B, "Accuracy", "text:Accuracy 100 %", 3f)
                .Expect(Who.A, "Accuracy", "text:Accuracy 67 %")
                .Expect(Who.Everyone, "Plates/Plate 2", "feedback:3/0", 3f)
                .Expect(Who.Everyone, "Plates/Plate 2/Face", "off", 3f);
            gallery.Check("three hits knock a plate down")
                .Do(Who.A, "grab", "Blaster 1")
                .Do(Who.A, "use", "Blaster 1").Do(Who.A, "unuse", "Blaster 1")
                .Do(Who.A, "release", "Blaster 1")
                .Expect(Who.Everyone, "Plates/Plate 1/Face", "off", 3f);
            // Left standing for the late-join run: a round running, A with one hit
            gallery.Check("Start again: a new round from zero, the plates stand up again")
                .Do(Who.A, "press", "Start", null, 1.5f)
                .Expect(Who.Everyone, "Board", "text:No hits yet", 3f)
                .Expect(Who.A, "Accuracy", "text:Accuracy 0 %", 3f)
                .Expect(Who.Everyone, "Plates/Plate 1/Face", "on", 3f)
                .Expect(Who.Everyone, "Plates/Plate 2/Face", "on", 3f)
                .Do(Who.A, "wait", null, "1")
                .Do(Who.A, "grab", "Blaster 1")
                .Do(Who.A, "use", "Blaster 1").Do(Who.A, "unuse", "Blaster 1")
                .Do(Who.A, "release", "Blaster 1")
                .Expect(Who.A, "Board", "text:1. You  1", 3f);
            yield return gallery;

            // --- D-G2 Timed tournament in rounds (exhibit tournament-rounds): New round starts the 30 s clock, Point starts the own attempt
            var tournament = new DemoSpec
            {
                Id = "demo-games-tournament",
                Title = "Timed tournament in rounds",
                WhatItDoes = "A tournament in rounds. Collect points for 30 seconds.",
                Try = "1. Press New round. 2. Press Point as often as you can. 3. Wait for 0.",
                Expect = "The live board ranks everyone during the round. At 0 everyone's attempt is scored. One table shows this round, the other the best of all rounds.",
                BuiltWith = "Record Store `Tournament` (One Per Person, Max Records 60) · Group Value `Points` (0-999, Integer, Who Set A Value) ← Point (Networked off) → `Begin()` + `AddMine(1)` · Synced Timer `RoundClock` (Countdown 30 s) + Timer Display · New round → `StartNewRound()`, Points `ResetAll()`, Clock `Restart()`; End round → `AbortAll()`, Clock `ResetTimer()` · Interaction Scope on Point: gate `ClockRunning` (RoundClock Running) · Clock On Completed → `RecordValue(Points)`, `Complete()` · Value Display Round ← On Round Changed · Record Tables This round (Rounds Current) and Best (Best Per Person, Show My Row When Cut), both Highest Value First by Points, Completed Only · Group Ranking `Live` (Persons, Hide Zero, Max Rows 5)",
                Needed = "Other people to rank against; one person works too",
                Source = "exhibit tournament-rounds, 7.22",
                ManualCheck = "a player whose headset sleeps at the time-out keeps a running round: End round ends it; many players at once fill the tables a second or two after 0",
                SyncedBudget = 8,
                Footprint = Footprint.Wide,
                Build = ctx =>
                {
                    // 1 The store: one attempt per player, stamped with the round
                    var store = _trainingStore(ctx, "Tournament", 60);
                    store.concurrentAttempts = RecordStoreConcurrency.OnePerPerson;

                    // 2 The points: one number per player during the round
                    var pointsObject = ctx.Group("Points", ctx.OnTop(-0.2f, 0.85f));
                    var points = ctx.Add<GroupValue>(pointsObject.gameObject);
                    points.startValue = 0f;
                    points.min = 0f;
                    points.max = 999f;
                    points.step = 1f;
                    points.integer = true;
                    points.whoCounts = GroupValueWhoCounts.WhoSetAValue;
                    points.keepWhenLeft = false;
                    points.saveWithSession = false;

                    // 3 The clock: 30 s
                    var clockObject = ctx.Group("Round clock", ctx.OnTop(-0.6f, 0.5f, 0.2f));
                    ctx.Shape("Frame", PrimitiveType.Cube, new Vector3(0f, 0f, 0.012f), new Vector3(0.3f, 0.14f, 0.02f), new Color(0.1f, 0.1f, 0.12f), clockObject);
                    var clock = ctx.Add<SyncedTimer>(clockObject.gameObject);
                    clock.mode = SyncedTimerMode.Countdown;
                    clock.duration = 30f;
                    clock.saveWithSession = false;
                    var clockDisplay = ctx.Add<TimerDisplay>(clockObject.gameObject);
                    clockDisplay.timer = clock;
                    clockDisplay.show = TimerDisplayValue.Remaining;
                    clockDisplay.format = TimerDisplayFormat.Seconds;
                    Wire.Text(clockDisplay.OnTextChanged, ctx.Text("Seconds", Vector3.zero, "30", 0.012f, clockObject));

                    // 4 The buttons (Networked): a new round for everyone starts the clock; End round stops it
                    var newRound = ctx.Button("New round", ctx.OnTop(0.2f, 0.12f), InteractiveButtonMode.Button, Red, "New round");
                    Wire.Call(newRound.OnClicked, store.StartNewRound);
                    Wire.Call(newRound.OnClicked, points.ResetAll);
                    Wire.Call(newRound.OnClicked, clock.Restart);
                    var endRound = ctx.Button("End round", ctx.OnTop(0.7f, 0.12f), InteractiveButtonMode.Button, White, "End round");
                    Wire.Call(endRound.OnClicked, store.AbortAll);
                    Wire.Call(endRound.OnClicked, clock.ResetTimer);

                    // 5 Point only while the clock runs; the first press also begins the own attempt (Networked off: it acts for the presser)
                    var runningObject = ctx.Group("ClockRunning", ctx.OnTop(-0.8f, 0.85f));
                    var running = ctx.Add<EventGate>(runningObject.gameObject);
                    running.inputs = new[] { "Clock running" };
                    running.sources = new[] { new EventGateSource { component = clock, state = EventGateSourceState.TimerRunning } };
                    running.mode = EventGateMode.AllOf;
                    var play = ctx.Group("Play", Vector3.zero);
                    var playScope = ctx.Add<InteractionScope>(play.gameObject);
                    playScope.conditions = new[] { new ScopeCondition { kind = ScopeConditionKind.EventGateSatisfied, eventGate = running } };
                    var point = ctx.Button("Point", ctx.OnTop(-1.15f, 0.12f), InteractiveButtonMode.Button, Warm, "Point", play);
                    point.networked = false;
                    Wire.Call(point.OnClicked, store.Begin); // denied while the own attempt runs: only the first press begins
                    Wire.Call(point.OnClicked, points.AddMine, 1f);

                    // This person's round (a helper for the visitor, not part of the recipe)
                    var inRound = ctx.Light("In the round light", ctx.OnTop(-1.45f, 0.35f, 0.1f), Green, size: 0.05f);
                    ctx.Caption(inRound.transform, "You are in");
                    Wire.SetActive(store.OnLocalAttemptStarted, inRound, true);
                    Wire.SetActive(store.OnLocalAttemptCompleted, inRound, false);
                    Wire.SetActive(store.OnLocalAttemptAborted, inRound, false);

                    // 6 Time's up: every device stores and completes its own person's attempt
                    Wire.Call(clock.OnCompleted, store.RecordValue, points);
                    Wire.Call(clock.OnCompleted, store.Complete);

                    // 7 "Round N"
                    var roundObject = ctx.Group("Round display", ctx.OnTop(-0.6f, 0.5f, 0.38f));
                    var roundDisplay = ctx.Add<ValueDisplay>(roundObject.gameObject);
                    roundDisplay.prefix = "Round ";
                    Wire.Call(store.OnRoundChanged, roundDisplay.SetNumber);
                    Wire.Text(roundDisplay.OnTextChanged, ctx.Text("Round", Vector3.zero, "Round 0", 0.008f, roundObject));

                    // 8 The tables, and the live order during the round
                    var columns = new[]
                    {
                        new RecordTableColumn { show = RecordTableColumnKind.Place, header = "#" },
                        new RecordTableColumn { show = RecordTableColumnKind.Person, header = "Who" },
                        new RecordTableColumn { show = RecordTableColumnKind.Value, key = "Points", header = "Points" },
                    };
                    var thisRound = _trainingTable(ctx, store, ctx.OnTop(0.4f, 0.8f, 0.25f), columns, "This round");
                    thisRound.rows = RecordTableRows.All;
                    thisRound.rounds = RecordTableRounds.Current;
                    thisRound.sort = RecordTableSort.HighestValueFirst;
                    thisRound.sortKey = "Points";
                    thisRound.completedOnly = true;
                    var best = _trainingTable(ctx, store, ctx.OnTop(1.15f, 0.8f, 0.25f), new[]
                    {
                        new RecordTableColumn { show = RecordTableColumnKind.Place, header = "#" },
                        new RecordTableColumn { show = RecordTableColumnKind.Person, header = "Who" },
                        new RecordTableColumn { show = RecordTableColumnKind.Value, key = "Points", header = "Points" },
                    }, "Best");
                    best.rows = RecordTableRows.BestPerPerson;
                    best.rounds = RecordTableRounds.All;
                    best.sort = RecordTableSort.HighestValueFirst;
                    best.sortKey = "Points";
                    best.completedOnly = true;
                    best.showMyRowWhenCut = true;
                    ctx.Text("This round label", ctx.OnTop(0.4f, 0.8f, 0.42f), "This round", 0.005f);
                    ctx.Text("Best label", ctx.OnTop(1.15f, 0.8f, 0.42f), "Best of all rounds", 0.005f);

                    var liveText = ctx.Text("Live", ctx.OnTop(-1.2f, 0.75f, 0.15f), "", 0.008f);
                    var liveRanking = ctx.Add<GroupRanking>(liveText.gameObject);
                    liveRanking.groupValue = points;
                    liveRanking.rows = GroupRankingRows.Persons;
                    liveRanking.person = RecordTablePerson.YouOnly;
                    liveRanking.hideZero = true;
                    liveRanking.maxRows = 5;
                    liveRanking.noRowsText = "No points yet";
                    Wire.Text(liveRanking.OnTextChanged, liveText);
                    ctx.Text("Live label", ctx.OnTop(-1.2f, 0.75f, 0.3f), "Now", 0.005f);
                },
            };
            tournament.LocalIndicators.Add("In the round light");
            tournament.LocalIndicators.Add("Live");
            tournament.LocalIndicators.Add("This round");
            tournament.LocalIndicators.Add("Best");
            // The Reset runs once per station (round 0, no records), so the checks build on each other. The clock runs
            // 30 s from New round: the presses take about 2 s, the waits leave the rest (one wait step stays below the 5 s eval limit)
            tournament.Check("round 1: New round, Point, time is up")
                .Do(Who.A, "press", "New round")
                .Expect(Who.Everyone, "Round display/Round", "text:Round 1", 3f)
                .Expect(Who.Everyone, "Live", "text:No points yet")
                .Do(Who.A, "press", "Play/Point").Do(Who.A, "press", "Play/Point").Do(Who.A, "press", "Play/Point")
                .Expect(Who.A, "In the round light", "on", 3f)
                .Expect(Who.A, "Live", "text:1. You  3", 3f)
                .Do(Who.A, "wait", null, "3.5").Do(Who.A, "wait", null, "3.5").Do(Who.A, "wait", null, "3.5").Do(Who.A, "wait", null, "3.5")
                .Do(Who.A, "wait", null, "3.5").Do(Who.A, "wait", null, "3.5").Do(Who.A, "wait", null, "3.5").Do(Who.A, "wait", null, "3.5")
                .Expect(Who.Everyone, "Round clock/Seconds", "text:0", 6f)
                .Expect(Who.A, "This round/Table", "text:1   You   3", 4f)
                .Expect(Who.A, "Best/Table", "text:1   You   3", 3f)
                .Expect(Who.A, "In the round light", "off", 3f)
                .Expect(Who.B, "This round/Table", "text:1   -   3", 3f);
            tournament.Check("a new round starts empty, the best stays")
                .Do(Who.A, "press", "New round")
                .Expect(Who.Everyone, "Round display/Round", "text:Round 2", 3f)
                .Expect(Who.Everyone, "This round/Table", "text:No results yet", 3f)
                .Expect(Who.Everyone, "Live", "text:No points yet", 3f)
                .Expect(Who.A, "Best/Table", "text:1   You   3");
            tournament.Check("end round ends a joined round without points and stops the clock")
                .Do(Who.A, "press", "Play/Point")
                .Expect(Who.A, "In the round light", "on", 3f)
                .Do(Who.A, "press", "End round")
                .Expect(Who.A, "In the round light", "off", 3f)
                .Expect(Who.Everyone, "Round clock/Seconds", "text:30", 3f)
                .Expect(Who.Everyone, "This round/Table", "text:No results yet");
            // Left standing for the late-join run: round 3 with two players (alone: round 2 with one)
            tournament.Check("two players in one round").OnlyWithTwo()
                .Do(Who.A, "press", "New round")
                .Expect(Who.Everyone, "Round display/Round", "text:Round 3", 3f)
                .Do(Who.A, "press", "Play/Point")
                .Do(Who.B, "press", "Play/Point").Do(Who.B, "press", "Play/Point")
                .Expect(Who.A, "In the round light", "on", 3f)
                .Expect(Who.B, "In the round light", "on", 3f)
                .Expect(Who.B, "Live", "text:1. You  2", 3f)
                .Expect(Who.A, "Live", "text:2. You  1", 3f)
                .Do(Who.A, "wait", null, "3.5").Do(Who.A, "wait", null, "3.5").Do(Who.A, "wait", null, "3.5").Do(Who.A, "wait", null, "3.5")
                .Do(Who.A, "wait", null, "3.5").Do(Who.A, "wait", null, "3.5").Do(Who.A, "wait", null, "3.5").Do(Who.A, "wait", null, "3.5")
                .Expect(Who.A, "This round/Table", "text:2   You   1", 6f)
                .Expect(Who.B, "This round/Table", "text:1   You   2", 4f)
                .Expect(Who.A, "Best/Table", "text:1   You   3", 3f)
                .Expect(Who.B, "Best/Table", "text:2   You   2", 3f)
                .Expect(Who.Everyone, "In the round light", "off", 3f);
            yield return tournament;

            // --- D-G3 Everyone ready? (exhibit ready-check): Group Value without a badge, so everyone present counts
            var ready = new DemoSpec
            {
                Id = "demo-games-ready-check",
                Title = "Everyone ready?",
                WhatItDoes = "Everyone ready? The door opens when all players pressed Ready.",
                Try = "1. Press Join. 2. Press Ready. 3. Ask the other players to do the same.",
                Expect = "The sign counts \"2 of 3\". When the last person is ready, the door opens once and the clock starts.",
                BuiltWith = "Player Badge `player` ← Join (Networked) → `GiveToMe()` · Group Value `Ready` (0…1, Integer, Badge `player`, Who Counts Everyone Present, Count Threshold 1) ← Ready (Networked) → `SetMine(1)` · Value Display (Suffix ' of') ← On Count At Threshold Changed, Value Display (Suffix ' ready') ← On Count Changed · Event Gate `All ready` (source Ready: Everyone counted at the threshold, Fire Once) → Interactive Hinge `Open()`, Synced Timer (Countdown 8) `StartTimer()`, Feedback `PlaySuccess()` · Reset Area (Ordered Reset, Keep Player Badges) closes the door and starts again",
                Needed = "Other people to wait for; one person opens the door alone",
                Source = "exhibit ready-check, 7.25",
                ManualCheck = "the chime at the door sounds once when it opens",
                SyncedBudget = 8,
                Footprint = Footprint.Large,
                HasReset = false,
                Build = ctx =>
                {
                    // 5 (first: the station root) A reset that re-arms the Fire Once gate
                    var area = ctx.Add<ResetArea>(ctx.Root.gameObject);
                    area.orderedReset = true;
                    area.keepPlayerBadges = true;

                    // 1 The readiness: one value per person, everyone present counts
                    var readyObject = ctx.Group("Ready", ctx.OnTop(-0.1f, 0.5f));
                    var readiness = ctx.Add<GroupValue>(readyObject.gameObject);
                    readiness.startValue = 0f;
                    readiness.min = 0f;
                    readiness.max = 1f;
                    readiness.step = 1f;
                    readiness.integer = true;
                    readiness.whoCounts = GroupValueWhoCounts.EveryonePresent;
                    readiness.countThreshold = 1f;
                    readiness.keepWhenLeft = false;
                    readiness.saveWithSession = false;

                    // Only the players count, not everyone in the hall (spectators are not waited for)
                    var players = ctx.Add<PlayerBadge>(ctx.Group("Players", ctx.OnTop(-0.95f, 0.5f)).gameObject);
                    players.badgeName = "demo-ready-player";
                    players.maxHolders = 0;
                    readiness.badge = players;
                    var join = ctx.Button("Join button", ctx.OnTop(-0.95f, 0.12f), InteractiveButtonMode.Button, Blue, "Join");
                    join.networked = true;
                    Wire.Call(join.OnClicked, players.GiveToMe);

                    // 2 The button: the presser's own value
                    var readyButton = ctx.Button("Ready button", ctx.OnTop(-0.65f, 0.12f), InteractiveButtonMode.Button, Green, "Ready");
                    readyButton.networked = true;
                    Wire.Call(readyButton.OnClicked, readiness.SetMine, 1f);

                    // 3 The sign: "1 of" "2 ready"
                    var readyText = ctx.Text("Ready count", ctx.OnTop(-0.1f, 0.5f, 0.3f), "0 of", 0.012f, anchor: TextAnchor.MiddleRight);
                    var readyDisplay = ctx.Add<ValueDisplay>(readyText.gameObject);
                    readyDisplay.suffix = " of";
                    Wire.Text(readyDisplay.OnTextChanged, readyText);
                    Wire.Call<int>(readiness.OnCountAtThresholdChanged, readyDisplay.SetNumber);
                    var playersText = ctx.Text("Player count", ctx.OnTop(-0.06f, 0.5f, 0.3f), "0 ready", 0.012f, anchor: TextAnchor.MiddleLeft);
                    var playersDisplay = ctx.Add<ValueDisplay>(playersText.gameObject);
                    playersDisplay.suffix = " ready";
                    Wire.Text(playersDisplay.OnTextChanged, playersText);
                    Wire.Call<int>(readiness.OnCountChanged, playersDisplay.SetNumber);

                    // The countdown the gate starts
                    var countdownObject = ctx.Group("Countdown", ctx.OnTop(-0.65f, 0.5f, 0.3f));
                    ctx.Shape("Frame", PrimitiveType.Cube, new Vector3(0f, 0f, 0.012f), new Vector3(0.22f, 0.14f, 0.02f), new Color(0.1f, 0.1f, 0.12f), countdownObject);
                    var countdown = ctx.Add<SyncedTimer>(countdownObject.gameObject);
                    countdown.mode = SyncedTimerMode.Countdown;
                    countdown.duration = 8f;
                    countdown.saveWithSession = false;
                    var countdownDisplay = ctx.Add<TimerDisplay>(countdownObject.gameObject);
                    countdownDisplay.timer = countdown;
                    countdownDisplay.show = TimerDisplayValue.Remaining;
                    countdownDisplay.format = TimerDisplayFormat.Seconds;
                    Wire.Text(countdownDisplay.OnTextChanged, ctx.Text("Seconds", Vector3.zero, "8", 0.012f, countdownObject));
                    ctx.Text("Countdown label", ctx.OnTop(-0.65f, 0.5f, 0.42f), "Countdown", 0.005f);

                    // The door: a hinge only the gate opens, a light on its frame, the chime on the frame
                    var gateFrame = ctx.Group("Gate", ctx.OnTop(0.5f, 0.45f));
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
                    var openLight = ctx.Light("Door open light", new Vector3(0f, 0.48f, 0f), Warm, parent: gateFrame);
                    Wire.SetActive(hinge.OnOpenChanged, openLight);
                    var chime = ctx.Add<Feedback>(gateFrame.gameObject);

                    // 4 Go: everyone counted is ready → door, countdown, chime — once
                    var gateObject = ctx.Group("All ready gate", ctx.OnTop(0.1f, 0.7f));
                    var allReady = ctx.Add<EventGate>(gateObject.gameObject);
                    allReady.inputs = new[] { "Everyone ready" };
                    allReady.sources = new[] { new EventGateSource { component = readiness, state = EventGateSourceState.GroupAllAtThreshold } };
                    allReady.mode = EventGateMode.AllOf;
                    allReady.fireOnce = true;
                    Wire.Call(allReady.OnSatisfied, hinge.Open);
                    Wire.Call(allReady.OnSatisfied, countdown.StartTimer);
                    Wire.Call(allReady.OnSatisfied, chime.PlaySuccess);

                    var reset = ctx.Button("Reset", ctx.OnTop(ctx.Width * 0.5f - 0.07f, 0.08f), InteractiveButtonMode.Button, DriverGrey, "Reset");
                    Wire.Call(reset.OnClicked, area.ResetAll);
                },
            };
            // One Reset per station: the checks build on each other. Alone the only person present is A; with two, B is present as well
            ready.Check("nobody is ready yet")
                // The Ordered Reset's grace runs after the run's Reset press
                .Do(Who.A, "wait", null, "2")
                .Expect(Who.Everyone, "Ready count", "text:0 of")
                .Expect(Who.Everyone, "Gate/Door open light", "off")
                .Expect(Who.Everyone, "Countdown/Seconds", "text:8");
            ready.Check("the first person is ready: counted")
                .Do(Who.A, "press", "Join button")
                // Both players join first: with only A holding the badge, A alone would be "everyone" and the door would open
                .Do(Who.B, "press", "Join button")
                .Do(Who.A, "press", "Ready button")
                .Expect(Who.Everyone, "Ready count", "text:1 of");
            ready.Check("the door waits for the second person").OnlyWithTwo()
                .Do(Who.A, "wait", null, "0.5")
                .Expect(Who.Everyone, "Gate/Door open light", "off")
                .Expect(Who.Everyone, "Countdown/Seconds", "text:8")
                .Do(Who.B, "press", "Ready button")
                .Expect(Who.Everyone, "Ready count", "text:2 of");
            ready.Check("everyone ready: the door opens, the countdown runs, one chime")
                .Expect(Who.Everyone, "Gate/Door open light", "on", 3f)
                .Expect(Who.Everyone, "Countdown/Seconds", "notext:8", 3f)
                .Expect(Who.Everyone, "Gate", "feedback:1/0", 3f);
            ready.Check("reset: the door closes, nobody is ready")
                .Do(Who.A, "press", "Reset", seconds: 1.5f)
                .Expect(Who.Everyone, "Gate/Door open light", "off", 4f)
                .Expect(Who.Everyone, "Countdown/Seconds", "text:8", 4f)
                .Expect(Who.Everyone, "Ready count", "text:0 of")
                .Expect(Who.Everyone, "Gate", "feedback:0/0");
            // Left standing for the late-join run: the door open, the countdown run down to 0
            ready.Check("everyone ready again: the gate fires again")
                .Do(Who.A, "wait", null, "3")
                .Do(Who.A, "press", "Ready button")
                .Do(Who.B, "press", "Ready button")
                .Expect(Who.Everyone, "Gate/Door open light", "on", 3f)
                .Expect(Who.Everyone, "Gate", "feedback:1/0", 3f);
            yield return ready;

            // --- D-G4 A tool whose trigger shows its effect to everyone (exhibit trigger-tool)
            var triggerTool = new DemoSpec
            {
                Id = "demo-games-trigger-tool",
                Title = "A tool whose trigger shows its effect to everyone",
                WhatItDoes = "A spray tool with charges. Your trigger shows its effect to everyone.",
                Try = "1. Pick up the tool. 2. Pull the trigger. 3. Keep pulling until Charges is 0.",
                Expect = "Everyone sees the spray and the flash, not only you. Charges counts down for everyone.",
                BuiltWith = "Grabbable Spawner (Enable Use) · On Use Started → relay button `Fire` `Press()` / `Release()` (networked, inside the plinth, Hands Press off) · Fire On Clicked → Unity particle system `Emit(1)`, Synced Animator `SetTrigger(\"shot\")` (the flash), Synced Value `Charges` `Decrement()` · Charges On Reached Min / On Left Min → Fire `SetInteractable(false / true)` · Value Display",
                Needed = "Nobody else: one person can do it",
                Source = "exhibit trigger-tool, 7.10",
                ManualCheck = "the spray and the flash are seen on the second device, not only on the holder's",
                SyncedBudget = 6,
                Footprint = Footprint.Medium,
                Build = ctx =>
                {
                    var tool = ctx.Grabbable("Tool", PrimitiveType.Cube, ctx.OnTop(-0.45f, 0.35f), new Vector3(0.04f, 0.05f, 0.16f), RecipeGold);
                    tool.enableUse = true;
                    var charges = ctx.Counter("Charges", ctx.OnTop(0.15f, 0.45f, 0.22f), "Charges ", 6f);
                    charges.startValue = 6f;

                    // The flying ball: world-space particles at the tool's front, one per Emit(1) on every device
                    var muzzle = new GameObject("Muzzle");
                    muzzle.transform.SetParent(tool.transform.GetChild(0), false);
                    muzzle.transform.localPosition = new Vector3(0f, 0f, 0.55f);
                    var particles = muzzle.AddComponent<ParticleSystem>();
                    particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var main = particles.main;
                    main.playOnAwake = false;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    main.startSpeed = 3f;
                    main.startLifetime = 1.5f;
                    main.startSize = 0.03f;
                    main.gravityModifier = 1f;
                    var emission = particles.emission;
                    emission.rateOverTime = 0f;
                    var shape = particles.shape;
                    shape.enabled = false;
                    var particleRenderer = muzzle.GetComponent<ParticleSystemRenderer>();
                    particleRenderer.renderMode = ParticleSystemRenderMode.Mesh;
                    particleRenderer.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
                    particleRenderer.sharedMaterial = DemoKit.Material(DemoKit.ColorName("Part", RecipeGold), RecipeGold);

                    // The flash: a lamp on the station that pulses once per shot, the same on every device (Synced Animator trigger)
                    var flashRig = ctx.Group("Flash rig", ctx.OnTop(0.15f, 0.45f, 0.38f));
                    ctx.Shape("Visual", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.08f, White, flashRig, emissive: true);
                    var flashAnimator = flashRig.gameObject.AddComponent<Animator>();
                    flashAnimator.runtimeAnimatorController = DemoAnimators.Controller("DemoTriggerFlash",
                        new[] { ("shot", AnimatorControllerParameterType.Trigger) },
                        new[] { ("Idle", DemoAnimators.Scale("Visual", 0f, 0f, 0.1f)), ("Flash", DemoAnimators.Scale("Visual", 0.1f, 0f, 0.3f)) },
                        DemoAnimators.Transition.When("Idle", "Flash", "shot"),
                        DemoAnimators.Transition.After("Flash", "Idle"));
                    var flash = ctx.Add<SyncedAnimator>(flashRig.gameObject);
                    flash.animator = flashAnimator;
                    flash.parameters = new[] { "shot" };
                    flash.saveWithSession = false;

                    // The relay: pressed only by the events below, inside the plinth where no hand reaches
                    var fire = _relay(ctx, "Fire relay", ctx.OnTop(0.4f, 0.3f, -0.1f));
                    Wire.Call(tool.OnUseStarted, fire.Press);
                    Wire.Call(tool.OnUseStarted, fire.Release);
                    Wire.Call(charges.OnReachedMin, fire.SetInteractable, false);
                    Wire.Call(charges.OnLeftMin, fire.SetInteractable, true);
                    Wire.Call(fire.OnClicked, particles.Emit, 1);
                    Wire.Call(fire.OnClicked, flash.SetTrigger, "shot");
                    Wire.Call(fire.OnClicked, charges.Decrement);
                },
            };
            triggerTool.Check("every pull counts a charge down for everyone, at 0 nothing more")
                .Expect(Who.Everyone, "Charges", "value:6")
                .Do(Who.A, "grab", "Tool");
            var pull = triggerTool.Checks[triggerTool.Checks.Count - 1];
            for (var i = 0; i < 6; i++) pull.Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool");
            pull.Expect(Who.Everyone, "Charges", "value:0")
                .Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool").Expect(Who.Everyone, "Charges", "value:0")
                .Do(Who.A, "release", "Tool");
            triggerTool.Check("reset gives the charges back")
                .Do(Who.A, "press", "Reset", seconds: 1.2f).Expect(Who.Everyone, "Charges", "value:6", 3f);
            yield return triggerTool;

            // --- Shelf pads (Model Book items): the Archive bundles of Assets/_Dev/ShowroomGames
            yield return _modelBookShelfPad("demo-games-shelf-archery", "Archery",
                "Draw the bow, nock an arrow and shoot at the target. The target counts the rings itself. Five arrows in the quiver, a board per target.",
                "Take Archery from the Archive — if this workspace has it.",
                "Five items: bow, arrow, target, quiver, board.",
                "Model Book item: bundle showroom_archery · needs a RAUM app with API level 3 · Battle Shoot Out is a separate location, not an item");
            yield return _modelBookShelfPad("demo-games-shelf-basketball", "Basketball",
                "A hoop that counts, an own ball, a two-team board. Join a team and throw.",
                "Take Basketball from the Archive — if this workspace has it.",
                "Every hit counts for your team; everyone sees the board.",
                "Model Book item: bundle showroom_basketball · needs a RAUM app with API level 3");
            yield return _modelBookShelfPad("demo-games-shelf-wipeout", "Wipeout",
                "Race a glider on a rail. Board it, start, and your time goes on the board; the best run per person.",
                "Take Wipeout from the Archive — if this workspace has it.",
                "The deck with its rail, the glider, the board.",
                "Model Book item: bundle showroom_wipeout · needs a RAUM app with API level 3");
        }

        // Lanes along +Z: the blasters lie on a rack at the front, the plates stand at the back. Blaster 3's lane passes
        // beside the plates (a miss). Every checked object is a direct child of the root, the plates below 'Plates'.
        private static void _gamesShootingTop(DemoStationBuilder ctx)
        {
            const float blasterY = 1.1f, blasterZ = 0.4f, plateZ = 2.6f;
            // The model's centre: the spawner plus half the model's height; the muzzle shoots at that height
            const float laneY = blasterY + 0.04f;
            var steel = new Color(0.5f, 0.52f, 0.56f);

            // 4 The round: a 60 s countdown with its display
            var clockText = ctx.Text("Clock", new Vector3(0.3f, 2.9f, plateZ), "01:00", 0.012f);
            var clock = ctx.Add<SyncedTimer>(ctx.Group("Clock timer", new Vector3(0.3f, 2.9f, plateZ)).gameObject);
            clock.mode = SyncedTimerMode.Countdown;
            clock.duration = 60f;
            clock.saveWithSession = false;
            var clockDisplay = ctx.Add<TimerDisplay>(clock.gameObject);
            clockDisplay.timer = clock;
            clockDisplay.show = TimerDisplayValue.Remaining;
            clockDisplay.format = TimerDisplayFormat.MinutesSeconds;
            Wire.Text(clockDisplay.OnTextChanged, clockText);

            // 3 The score: hits and shots per person
            GroupValue Counter(string name, float z)
            {
                var value = ctx.Add<GroupValue>(ctx.Group(name, new Vector3(-1.2f, 0.5f, z)).gameObject);
                value.startValue = 0f;
                value.min = 0f;
                value.max = 999f;
                value.step = 1f;
                value.integer = true;
                value.whoCounts = GroupValueWhoCounts.WhoSetAValue;
                value.saveWithSession = false;
                return value;
            }

            var hits = Counter("Hits", 1.0f);
            var shots = Counter("Shots", 1.1f);

            // 2 The plates: a Hit Target and a Feedback on each plate, its face below it. One Event Gate per plate shows the
            // face only while the clock runs and the plate has taken fewer than 3 hits (a knocked-down plate is gone and cannot be hit)
            var plates = ctx.Group("Plates", Vector3.zero);
            var targets = new List<HitTarget>();
            foreach (var (name, x) in new[] { ("Plate 1", -0.4f), ("Plate 2", 0.3f), ("Plate 3", 1.0f) })
            {
                var plate = ctx.Group(name, new Vector3(x, laneY, plateZ), plates);
                var face = ctx.Shape("Face", PrimitiveType.Cube, Vector3.zero, new Vector3(0.4f, 0.4f, 0.03f), Warm, plate);
                ctx.Add<BoxCollider>(face);
                var target = ctx.Add<HitTarget>(plate.gameObject);
                target.targets = HitTargetKind.ThisObject;
                var feedback = ctx.Add<Feedback>(plate.gameObject);
                Wire.Call(target.OnHitEffect, feedback.PlaySuccess);
                Wire.Call(target.OnHit, hits.IncrementMine);
                targets.Add(target);

                var standing = ctx.Add<EventGate>(plate.gameObject);
                standing.inputs = new[] { "Clock running", "Fewer than 3 hits" };
                standing.sources = new[]
                {
                    new EventGateSource { component = clock, state = EventGateSourceState.TimerRunning },
                    new EventGateSource { component = target, state = EventGateSourceState.HitCountAtLeast, number = 3f, invert = true },
                };
                standing.mode = EventGateMode.AllOf;
                Wire.SetActive(standing.OnSatisfied, face, true);
                Wire.SetActive(standing.OnUnsatisfied, face, false);
            }

            ctx.Shape("Plate stand", PrimitiveType.Cube, new Vector3(0.3f, (laneY - 0.2f) * 0.5f, plateZ + 0.05f), new Vector3(1.8f, laneY - 0.2f, 0.05f), steel);

            // 1 The blasters: lying on the rack, aimed along +Z; each shot counts for whoever pulls the trigger
            ctx.Shape("Rack", PrimitiveType.Cube, new Vector3(0.5f, blasterY - 0.05f, blasterZ), new Vector3(2.2f, 0.1f, 0.3f), steel);
            ctx.Shape("Rack leg", PrimitiveType.Cube, new Vector3(0.5f, (blasterY - 0.1f) * 0.5f, blasterZ), new Vector3(0.1f, blasterY - 0.1f, 0.1f), steel);
            foreach (var (name, x) in new[] { ("Blaster 1", -0.4f), ("Blaster 2", 0.3f), ("Blaster 3", 1.4f) })
            {
                var blaster = ctx.Grabbable(name, PrimitiveType.Cube, new Vector3(x, blasterY, blasterZ), new Vector3(0.05f, 0.08f, 0.2f), Red);
                blaster.enableUse = true;
                var model = blaster.transform.GetChild(0);
                var source = ctx.Add<HitSource>(model.gameObject);
                source.mode = HitSourceMode.Ray;
                source.shootOnUse = true;
                source.automatic = false;
                source.cooldown = 0.3f;
                // Not in the recipe: keeps a miss from reaching the stations behind the sign
                source.range = 3f;
                source.muzzle = ctx.Group("Muzzle", new Vector3(0f, 0f, 0.55f), model);
                var vibration = ctx.Add<ToolVibration>(blaster.gameObject);
                vibration.tool = blaster.gameObject;
                Wire.Call(source.OnScored, vibration.Pulse);
                Wire.Call(source.OnShot, shots.IncrementMine);
            }

            // Start (networked): a new round for everyone, the plates stand up again
            var start = ctx.Button("Start", ctx.OnPost(-0.3f), InteractiveButtonMode.Button, Green, "Start");
            start.networked = true;
            Wire.Call(start.OnClicked, hits.ResetAll);
            Wire.Call(start.OnClicked, shots.ResetAll);
            foreach (var target in targets) Wire.Call(start.OnClicked, target.ResetCount);
            Wire.Call(start.OnClicked, clock.Restart);

            // 6 The top 5: no names, your own row says You
            var boardText = ctx.Text("Board", new Vector3(0.3f, 2.5f, plateZ), "", 0.01f);
            var board = ctx.Add<GroupRanking>(boardText.gameObject);
            board.groupValue = hits;
            board.rows = GroupRankingRows.Persons;
            board.person = RecordTablePerson.YouOnly;
            board.hideZero = true;
            board.maxRows = 5;
            board.noRowsText = "No hits yet";
            Wire.Text(board.OnTextChanged, boardText);

            // 7 My numbers: each device shows its own person's accuracy at the stand
            var accuracy = ctx.Formula("Accuracy formula", new Vector3(0.5f, 1.45f, blasterZ), "if(shots > 0, hits / shots * 100, 0)",
                ("hits", hits, FormulaSourceMember.GroupMine),
                ("shots", shots, FormulaSourceMember.GroupMine));
            accuracy.mode = ValueFormulaMode.Continuous;
            accuracy.roundDigits = 0;
            accuracy.format = "0";
            accuracy.prefix = "Accuracy ";
            accuracy.suffix = " %";
            Wire.Text(accuracy.OnTextChanged, ctx.Text("Accuracy", new Vector3(0.5f, 1.45f, blasterZ), "Accuracy 0 %", 0.008f));
        }

        /// <summary>The Showroom's colours and helpers that the copied demos use (copied, not referenced: the Showroom is frozen).</summary>
        internal static class TrainingGamesKit
        {
            public static readonly Color Warm = new Color(1f, 0.85f, 0.5f);
            public static readonly Color RecipeGold = new Color(1f, 0.8f, 0.2f);
            public static readonly Color RecipeStone = new Color(0.45f, 0.46f, 0.5f);
            public static readonly Color MovingWood = new Color(0.6f, 0.45f, 0.3f);

            /// <summary>A Unity property setter (set_fillAmount) as a Dynamic float call.</summary>
            public static UnityAction<float> _setter(Object target, string setter) =>
                (UnityAction<float>)System.Delegate.CreateDelegate(typeof(UnityAction<float>), target, setter);

            /// <summary>A shape that keeps a solid box collider (leaves).</summary>
            public static GameObject _movingSolid(DemoStationBuilder ctx, string name, Vector3 localPosition, Vector3 scale, Color color, Transform parent = null)
            {
                var go = ctx.Shape(name, PrimitiveType.Cube, localPosition, scale, color, parent);
                go.AddComponent<BoxCollider>();
                return go;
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

            /// <summary>
            /// The copy up top: one state whose clip is scrubbed by the float "arrive" (Motion Time, driven by the timer's
            /// progress): invisible at 0, appears at the funnel, rolls down into the cup. Progress 0 (a reset) hides it again.
            /// </summary>
            public static RuntimeAnimatorController _arriveController(string copyName)
            {
                var folder = DemoKit.AnimationDir;
                System.IO.Directory.CreateDirectory(folder);
                var path = folder + "/DemoOutOfReach.controller";
                AssetDatabase.DeleteAsset(path);
                var clipPath = folder + "/DemoOutOfReach_Arrive.anim";
                AssetDatabase.DeleteAsset(clipPath);

                var clip = new AnimationClip { name = "Arrive" };
                foreach (var axis in new[] { "x", "y", "z" })
                    clip.SetCurve(copyName, typeof(Transform), "m_LocalScale." + axis,
                        new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.05f, 0.07f), new Keyframe(1f, 0.07f)));
                clip.SetCurve(copyName, typeof(Transform), "m_LocalPosition.x", AnimationCurve.Linear(0f, -0.12f, 1f, 0.2f));
                clip.SetCurve(copyName, typeof(Transform), "m_LocalPosition.y",
                    new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(0.3f, 0.05f), new Keyframe(1f, 0.07f)));
                clip.SetCurve(copyName, typeof(Transform), "m_LocalPosition.z", AnimationCurve.Constant(0f, 1f, 0f));
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = false;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AssetDatabase.CreateAsset(clip, clipPath);

                var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
                controller.AddParameter("arrive", AnimatorControllerParameterType.Float);
                var state = controller.layers[0].stateMachine.AddState("Arrive");
                state.motion = clip;
                state.timeParameterActive = true;
                state.timeParameter = "arrive";
                state.speed = 0f;
                controller.layers[0].stateMachine.defaultState = state;
                AssetDatabase.SaveAssets();
                return controller;
            }

            /// <summary>A networked button that only events press (Press / Release): a small trigger inside the plinth, a trigger name no object has.</summary>
            public static InteractiveButton _relay(DemoStationBuilder ctx, string name, Vector3 localPosition)
            {
                var go = new GameObject(name);
                go.transform.SetParent(ctx.Root, false);
                go.transform.localPosition = localPosition;
                go.layer = 2;
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(0.02f, 0.02f, 0.02f);
                var button = ctx.Add<InteractiveButton>(go);
                button.mode = InteractiveButtonMode.Button;
                button.triggerObjectNames = new[] { "Relay - pressed by events only" };
                button.handsPress = false;   // a hand reaching into the plinth must not press it (apps from 2026-10-08)
                return button;
            }
        }
    }
}
