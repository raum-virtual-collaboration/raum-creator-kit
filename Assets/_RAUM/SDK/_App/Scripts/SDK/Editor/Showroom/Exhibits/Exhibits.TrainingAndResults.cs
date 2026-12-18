using System.Collections.Generic;
using Raum.Sdk;
using UnityEngine;

namespace RaumSdkTest.Showroom
{
    public static partial class ShowroomCatalog
    {
        [ShowroomZone(ShowroomZone.TrainingAndResults)]
        private static IEnumerable<ExhibitSpec> TrainingAndResults()
        {
            // --- Rounds with a results table: time, status, a step that counts once
            var results = new ExhibitSpec
            {
                Id = "results-table",
                Title = "Rounds with a results table: time, status, a step that counts once",
                Try = "Press Begin, then Step done a few times, then Complete. Begin again and press Abort.",
                Expect = "Step done lights the blue lamp and counts once per round, however often it is pressed. Each round becomes a row for everyone: time, step time, done / aborted.",
                BuiltWith = "Record Store (Max Records 10) + Record Table (Attempt, Duration, Mark Time and Mark Count of \"step\", Status; Newest First) → a text · buttons → Begin() / MarkOnce(\"step\") / Complete() / Abort() · On Attempt Running / On No Attempt Running → the light · On Marked → the Step counted light",
                Footprint = ExhibitFootprint.Large,
                Build = ctx =>
                {
                    var store = _trainingStore(ctx, "Rounds", 10);
                    var open = ctx.Light("Round open light", ctx.OnTop(-0.85f, 0.35f, 0.15f), Green, size: 0.05f);
                    ctx.Caption(open.transform, "Round open");
                    Wire.SetActive(store.OnAttemptRunning, open, true);
                    Wire.SetActive(store.OnNoAttemptRunning, open, false);

                    // Step done answers at once (before: nothing until Complete); Mark Once marks the first press only
                    var counted = ctx.Light("Step counted light", ctx.OnTop(-0.6f, 0.35f, 0.15f), Blue, size: 0.05f);
                    Wire.SetActive<string>(store.OnMarked, counted, true);
                    Wire.SetActive(store.OnAttemptStarted, counted, false);

                    Wire.Call(ctx.Button("Begin", ctx.OnTop(-0.85f, 0.1f), InteractiveButtonMode.Button, Green, "Begin").OnClicked, store.Begin);
                    Wire.Call(ctx.Button("Step done", ctx.OnTop(-0.6f, 0.1f), InteractiveButtonMode.Button, Blue, "Step done").OnClicked, store.MarkOnce, "step");
                    Wire.Call(ctx.Button("Complete", ctx.OnTop(-0.35f, 0.1f), InteractiveButtonMode.Button, White, "Complete").OnClicked, store.Complete);
                    Wire.Call(ctx.Button("Abort", ctx.OnTop(-0.15f, 0.1f), InteractiveButtonMode.Button, Red, "Abort").OnClicked, store.Abort);

                    _trainingTable(ctx, store, ctx.OnTop(0.45f, 0.5f, 0.25f), new[]
                    {
                        new RecordTableColumn { show = RecordTableColumnKind.Attempt, header = "#" },
                        new RecordTableColumn { show = RecordTableColumnKind.Duration, header = "Time" },
                        new RecordTableColumn { show = RecordTableColumnKind.MarkTime, key = "step", header = "Step at" },
                        new RecordTableColumn { show = RecordTableColumnKind.MarkCount, key = "step", header = "Step x" },
                        new RecordTableColumn { show = RecordTableColumnKind.Status, header = "Status" },
                    });
                },
            };
            results.Check("a round with the step pressed by two people: one row, counted once")
                .Do(Who.A, "press", "Begin").Expect(Who.Everyone, "Round open light", "on")
                .Do(Who.A, "press", "Step done").Expect(Who.Everyone, "Step counted light", "on", 3f)
                .Do(Who.B, "press", "Step done").Do(Who.A, "press", "Step done")
                .Do(Who.B, "press", "Complete").Expect(Who.Everyone, "Results/Table", "text:1   done").Expect(Who.Everyone, "Round open light", "off");
            results.Check("an aborted round for everyone")
                .Do(Who.B, "press", "Begin").Do(Who.B, "press", "Abort").Expect(Who.Everyone, "Results/Table", "text:aborted");
            yield return results;

            // --- A training station with motion paths
            var paths = new ExhibitSpec
            {
                Id = "motion-paths",
                Title = "See how you moved: motion paths of a round",
                Try = "Press Begin, move your hands over the plinth, press Complete. Press Show All and Previous.",
                Expect = "You see the paths of your head and hands of your last rounds. Others see nothing — paths stay on your device.",
                BuiltWith = "Record Store + Motion Recorder (head, hands) + Motion Path Display (Show: Last) · buttons → Show Last / Show All / Show Previous · On Recording Started/Stopped → a light",
                ManualCheck = "the paths appear for you only, older rounds fainter",
                Footprint = ExhibitFootprint.Large,
                LocalIndicators = { "Recording light" },
                Build = ctx =>
                {
                    var store = _trainingStore(ctx, "Rounds", 5);
                    var recorder = ctx.Add<MotionRecorder>(store.gameObject);
                    recorder.recordStore = store;
                    var displayObject = ctx.Group("Paths", ctx.OnTop(0f, 0f));
                    var display = ctx.Add<MotionPathDisplay>(displayObject.gameObject);
                    display.recorder = recorder;
                    display.show = MotionPathShow.Last;

                    var recording = ctx.Light("Recording light", ctx.OnTop(-0.85f, 0.3f, 0.08f), Red, size: 0.05f);
                    Wire.SetActive(recorder.OnRecordingStarted, recording, true);
                    Wire.SetActive(recorder.OnRecordingStopped, recording, false);
                    ctx.Caption(recording.transform, "Recording (you)");

                    Wire.Call(ctx.Button("Begin", ctx.OnTop(-0.85f, 0.12f), InteractiveButtonMode.Button, Green, "Begin").OnClicked, store.Begin);
                    Wire.Call(ctx.Button("Complete", ctx.OnTop(-0.65f, 0.12f), InteractiveButtonMode.Button, White, "Complete").OnClicked, store.Complete);
                    var showLast = ctx.Button("Show Last", ctx.OnTop(-0.35f, 0.12f), InteractiveButtonMode.Button, Blue, "Show Last");
                    showLast.networked = false;
                    Wire.Call(showLast.OnClicked, display.ShowLast);
                    var showAll = ctx.Button("Show All", ctx.OnTop(-0.15f, 0.12f), InteractiveButtonMode.Button, Blue, "Show All");
                    showAll.networked = false;
                    Wire.Call(showAll.OnClicked, display.ShowAll);
                    var previous = ctx.Button("Previous", ctx.OnTop(0.05f, 0.12f), InteractiveButtonMode.Button, White, "Previous");
                    previous.networked = false;
                    Wire.Call(previous.OnClicked, display.ShowPrevious);
                },
            };
            paths.Check("recording follows the round, for the person doing it")
                .Do(Who.A, "press", "Begin").Expect(Who.A, "Recording light", "on")
                .Do(Who.A, "wait", null, "1").Do(Who.A, "press", "Complete").Expect(Who.A, "Recording light", "off");
            yield return paths;

            // --- The full training station
            var station = new ExhibitSpec
            {
                Id = "training-station",
                Title = "A training station: operator, timed step, results",
                Try = "Press Start (you become the operator). Place the three parts, then hold the tool into the work spot with the trigger pulled for 3 s. Someone else tries to help.",
                Expect = "Only the operator can grab the parts and the tool; everyone sees the progress. All parts placed + the step done finishes the round: a row in the table, the station is free again. Hold Give up 1.5 s to abort.",
                BuiltWith = "Reset Area (Ordered Reset, Keep Record Stores, Keep Player Badges) · Player Badge operator (Max 1) · Record Store (Required Badge) + Record Table · Interaction Scope on Work (badge + gate Attempt open) · Snap Zone Group · Hold Action (Tool) · Event Gate Done · hold-to-confirm Give up",
                Footprint = ExhibitFootprint.Wide,
                HasReset = false,
                LocalIndicators = { "You are operator light" },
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
                    var mine = ctx.Light("You are operator light", ctx.OnTop(-1.25f, 0.35f, 0.1f), White, size: 0.04f);
                    Wire.SetActive(badge.OnLocalGained, mine, true);
                    Wire.SetActive(badge.OnLocalLost, mine, false);

                    // 3 Start: become operator → begin → ordered reset of the station
                    var start = ctx.Button("Start", ctx.OnTop(-1.45f, 0.12f), InteractiveButtonMode.Button, Green, "Start");
                    Wire.Call(start.OnClicked, badge.GiveToMe);
                    Wire.Call(badge.OnLocalGained, store.Begin);
                    Wire.Call(store.OnAttemptStarted, area.ResetAll);
                    Wire.Call(store.OnBeginDenied, badge.TakeFromMe);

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
                    var condition = new ScopeCondition { kind = ScopeConditionKind.EventGateSatisfied, eventGate = openGate };
                    scope.conditions = new[] { condition };

                    var slots = ctx.Group("Slots", Vector3.zero, work);
                    var group = ctx.Add<SnapZoneGroup>(slots.gameObject);
                    var zones = new List<_App.AppAssets.Tools.ToolFactory.SnapDropZoneSpawner>();
                    for (var i = 1; i <= 3; i++)
                    {
                        ctx.Grabbable("Part " + i, PrimitiveType.Cylinder, ctx.OnTop(-0.95f + i * 0.15f, 0.6f), new Vector3(0.05f, 0.03f, 0.05f), Blue, "training-part", work);
                        var zone = ctx.Place("Slot " + i, ctx.OnTop(-0.3f + i * 0.2f, 0.55f, 0.02f), new Vector3(0.1f, 0.08f, 0.1f), "Slot " + i, new[] { "training-part" });
                        if (zone == null) continue;
                        zone.transform.SetParent(slots, true);
                        zones.Add(zone);
                    }

                    group.zones = zones.ToArray();

                    var tool = ctx.Grabbable("Tool", PrimitiveType.Cube, ctx.OnTop(0.55f, 0.3f), new Vector3(0.04f, 0.04f, 0.14f), Warm, "training-tool", work);
                    tool.enableUse = true;
                    var spot = ctx.Place("Work spot", ctx.OnTop(0.9f, 0.55f, 0.15f), new Vector3(0.15f, 0.15f, 0.15f), "Hold the tool in here", new[] { "training-tool" });
                    if (spot != null)
                    {
                        spot.transform.SetParent(work, true);
                        spot.snapEnabled = false;
                        spot.reportWhileSnapOff = true;
                        ctx.Changed(spot);
                    }

                    // 5 Timed step: 3 s with the tool in the work spot, progress for everyone
                    var stepObject = ctx.Group("Timed step", ctx.OnTop(0.9f, 0.55f, 0.4f));
                    var hold = ctx.Add<HoldAction>(stepObject.gameObject);
                    hold.source = HoldActionSource.Tool;
                    hold.tool = tool.gameObject;
                    hold.toolNeedsUse = true;
                    hold.workZone = spot;
                    hold.requiredSeconds = 3f;
                    hold.whenInterrupted = HoldActionInterruption.KeepProgress;
                    Wire.Call(hold.OnCompleted, store.MarkOnce, "drilled");
                    var display = ctx.Add<TimerDisplay>(stepObject.gameObject);
                    display.format = TimerDisplayFormat.SecondsTenths;
                    Wire.Call(hold.OnRemainingChanged, display.SetSeconds);
                    Wire.Text(display.OnTextChanged, ctx.Text("Seconds", Vector3.zero, "3.0", 0.008f, stepObject));

                    // 6 Finish: all parts placed and the step done → complete (Required Badge: only the operator's call counts)
                    var doneObject = ctx.Group("Done gate", ctx.OnTop(0.3f, 0.85f));
                    var done = ctx.Add<EventGate>(doneObject.gameObject);
                    done.inputs = new[] { "All parts placed", "Step done" };
                    // Input 1 has no source: the Hold Action sets it (On Done / On Not Done are state events)
                    done.sources = new[] { new EventGateSource { component = group, state = EventGateSourceState.SnapGroupAllOccupied } };
                    done.mode = EventGateMode.AllOf;
                    Wire.Call(hold.OnDone, done.SetInputOn, 1);
                    Wire.Call(hold.OnNotDone, done.SetInputOff, 1);
                    Wire.Call(done.OnSatisfied, store.Complete);
                    Wire.Call(store.OnAttemptCompleted, badge.TakeFromEveryone);

                    // 8 Give up: outside Work, hold 1.5 s
                    var giveUp = ctx.Button("Give up", ctx.OnTop(-1.25f, 0.12f), InteractiveButtonMode.Hold, Red, "Hold: give up");
                    var giveUpHold = ctx.Add<HoldAction>(giveUp.gameObject);
                    giveUpHold.source = HoldActionSource.Button;
                    giveUpHold.button = giveUp;
                    giveUpHold.requiredSeconds = 1.5f;
                    giveUpHold.whenInterrupted = HoldActionInterruption.StartOver;
                    giveUpHold.repeatable = true;
                    Wire.Call(giveUpHold.OnCompleted, store.Abort);
                    Wire.Call(giveUpHold.OnCompleted, badge.TakeFromEveryone);

                    // Reset (front right, like every exhibit): the whole station except records and operator
                    var reset = ctx.Button("Reset", ctx.OnTop(ctx.Width * 0.5f - 0.07f, 0.08f), InteractiveButtonMode.Button, new Color(0.55f, 0.55f, 0.6f), "Reset");
                    Wire.Call(reset.OnClicked, area.ResetAll);
                },
            };
            station.Check("A starts: only A can use the parts and the tool")
                .Do(Who.A, "press", "Start", null, 1.5f)
                .Expect(Who.Everyone, "Operator light", "on")
                .Expect(Who.A, "Work/Part 1", "grabbable", 3f).Expect(Who.B, "Work/Part 1", "locked")
                .Expect(Who.B, "Work/Tool", "locked");
            station.Check("A finishes the round: a row for everyone, the station is free")
                .Do(Who.A, "snap", "Work/Slots/Slot 1", "Work/Part 1", 0.6f)
                .Do(Who.A, "snap", "Work/Slots/Slot 2", "Work/Part 2", 0.6f)
                .Do(Who.A, "snap", "Work/Slots/Slot 3", "Work/Part 3", 0.6f)
                .Do(Who.A, "grab", "Work/Tool").Do(Who.A, "use", "Work/Tool").Do(Who.A, "move", "Work/Tool", "Work/Work spot")
                .Do(Who.A, "wait", null, "3.2")
                .Expect(Who.Everyone, "Results/Table", "text:done", 3f)
                .Expect(Who.Everyone, "Operator light", "off")
                .Do(Who.A, "unuse", "Work/Tool").Do(Who.A, "release", "Work/Tool");
            station.Check("give up: hold 1.5 s aborts and frees the station")
                .Do(Who.B, "press", "Start", null, 1.5f).Expect(Who.Everyone, "Operator light", "on")
                .Do(Who.A, "down", "Give up").Do(Who.A, "wait", null, "2").Do(Who.A, "up")
                .Expect(Who.Everyone, "Results/Table", "text:aborted").Expect(Who.Everyone, "Operator light", "off");
            yield return station;

            // --- Several learners at once, each on their own round (Record Store: One Per Person)
            var perPerson = new ExhibitSpec
            {
                Id = "training-per-person",
                Title = "Several learners at once, each on their own round",
                Try = "Press Start. Pick a case with + / -. Press Step done, then Done. Someone else does the same at the same time. The trainer can press Abort all.",
                Expect = "Step done moves your step lamps at once (ready, step 1, done) — only yours. Done adds your row to All and Mine. Abort all ends everyone's round.",
                BuiltWith = "Record Store (Concurrent Attempts One Per Person, Max Records 10) · buttons with Networked off → Begin / MarkOnce(\"step\") + Step SelectNext / Record Value(Case) + Complete / Abort · Synced Selectors Case and Step with Networked off · On Local Attempt Started / Completed / Aborted → My round light · Record Tables All (Names) and Mine (Rows Mine) · Abort all → AbortAll",
                ManualCheck = "3+ learners finishing in the same second; a learner leaving mid-round turns only their row aborted; real network latency",
                Footprint = ExhibitFootprint.Wide,
                LocalIndicators = { "My round light", "Case", "Step", "Mine" },
                Build = ctx =>
                {
                    var store = _trainingStore(ctx, "Rounds", 10);
                    store.concurrentAttempts = RecordStoreConcurrency.OnePerPerson;

                    // Per-person inputs: selectors with Networked off, each lamp a child of its selector object
                    var caseObject = ctx.Group("Case", ctx.OnTop(-1.2f, 0.6f));
                    var caseSelector = ctx.Add<SyncedSelector>(caseObject.gameObject);
                    var caseOptions = new List<SelectorOption>();
                    var caseColors = new[] { Green, Blue, Warm };
                    for (var i = 0; i < 3; i++)
                    {
                        var lamp = ctx.Light("Case " + "ABC"[i] + " lamp", new Vector3(i * 0.12f, 0.08f, 0f), caseColors[i], size: 0.05f, parent: caseObject);
                        ctx.Caption(lamp.transform, "ABC"[i].ToString());
                        var option = new SelectorOption { label = "Case " + "ABC"[i], activeWhenSelected = new[] { lamp } };
                        ShowroomKit.InitEvents(option);
                        caseOptions.Add(option);
                    }

                    caseSelector.options = caseOptions.ToArray();
                    caseSelector.networked = false;
                    caseSelector.saveWithSession = false;
                    caseSelector.startSelection = 0;
                    // Above the lamp names: the group caption right at the group would sit on the first lamp
                    ctx.Text("Case caption", ctx.OnTop(-1.08f, 0.6f, 0.24f), "Case", 0.0055f);

                    var stepObject = ctx.Group("Step", ctx.OnTop(-0.6f, 0.6f));
                    var stepSelector = ctx.Add<SyncedSelector>(stepObject.gameObject);
                    var stepOptions = new List<SelectorOption>();
                    var stepLabels = new[] { "ready", "step 1", "done" };
                    for (var i = 0; i < 3; i++)
                    {
                        var lamp = ctx.Light("Step " + stepLabels[i] + " lamp", new Vector3(i * 0.12f, 0.08f, 0f), White, size: 0.05f, parent: stepObject);
                        ctx.Caption(lamp.transform, stepLabels[i]);
                        var option = new SelectorOption { label = stepLabels[i], activeWhenSelected = new[] { lamp } };
                        ShowroomKit.InitEvents(option);
                        stepOptions.Add(option);
                    }

                    stepSelector.options = stepOptions.ToArray();
                    stepSelector.networked = false;
                    stepSelector.saveWithSession = false;
                    stepSelector.startSelection = 0;
                    ctx.Text("Step caption", ctx.OnTop(-0.48f, 0.6f, 0.24f), "Step (yours)", 0.0055f);

                    // This person's buttons: all Networked off, so each press acts on the presser's device only
                    var start = ctx.Button("Start", ctx.OnTop(-1.45f, 0.12f), InteractiveButtonMode.Button, Green, "Start");
                    start.networked = false;
                    Wire.Call(start.OnClicked, store.Begin);
                    var stepDone = ctx.Button("Step done", ctx.OnTop(-1.15f, 0.12f), InteractiveButtonMode.Button, Blue, "Step done");
                    stepDone.networked = false;
                    Wire.Call(stepDone.OnClicked, store.MarkOnce, "step");
                    Wire.Call(stepDone.OnClicked, stepSelector.SelectNext);
                    var done = ctx.Button("Done", ctx.OnTop(-0.85f, 0.12f), InteractiveButtonMode.Button, Warm, "Done");
                    done.networked = false;
                    Wire.Call(done.OnClicked, store.RecordValue, caseSelector);
                    Wire.Call(done.OnClicked, store.Complete);
                    var giveUp = ctx.Button("Give up", ctx.OnTop(-0.55f, 0.12f), InteractiveButtonMode.Button, Red, "Give up");
                    giveUp.networked = false;
                    Wire.Call(giveUp.OnClicked, store.Abort);
                    var casePlus = ctx.Button("Case +", ctx.OnTop(-0.25f, 0.12f), InteractiveButtonMode.Button, White, "Case +");
                    casePlus.networked = false;
                    Wire.Call(casePlus.OnClicked, caseSelector.SelectNext);
                    var caseMinus = ctx.Button("Case -", ctx.OnTop(0.05f, 0.12f), InteractiveButtonMode.Button, White, "Case -");
                    caseMinus.networked = false;
                    Wire.Call(caseMinus.OnClicked, caseSelector.SelectPrevious);

                    // The trainer: the only networked button, ends everyone's round
                    var abortAll = ctx.Button("Abort all", ctx.OnTop(0.5f, 0.12f), InteractiveButtonMode.Button, Red, "Abort all");
                    Wire.Call(abortAll.OnClicked, store.AbortAll);

                    // This person's round: the light follows the local events, the step starts at "ready"
                    var mine = ctx.Light("My round light", ctx.OnTop(-1.45f, 0.35f, 0.1f), Green, size: 0.06f);
                    ctx.Caption(mine.transform, "My round");
                    Wire.SetActive(store.OnLocalAttemptStarted, mine, true);
                    Wire.SetActive(store.OnLocalAttemptCompleted, mine, false);
                    Wire.SetActive(store.OnLocalAttemptAborted, mine, false);
                    Wire.Call(store.OnLocalAttemptStarted, stepSelector.Select, 0);

                    // Finished rounds (shared): the record count through a Value Display
                    var counterObject = ctx.Group("Finished counter", ctx.OnTop(1.0f, 0.12f));
                    var display = ctx.Add<ValueDisplay>(counterObject.gameObject);
                    display.prefix = "Finished: ";
                    Wire.Call(store.OnRecordCountChanged, display.SetNumber);
                    Wire.Text(display.OnTextChanged, ctx.Text("Finished", Vector3.zero, "Finished: 0", 0.006f, counterObject));

                    _trainingTable(ctx, store, ctx.OnTop(0.4f, 0.8f, 0.25f), new[]
                    {
                        new RecordTableColumn { show = RecordTableColumnKind.Attempt, header = "#" },
                        new RecordTableColumn { show = RecordTableColumnKind.Status, header = "Status" },
                        new RecordTableColumn { show = RecordTableColumnKind.Person, header = "Who" },
                        new RecordTableColumn { show = RecordTableColumnKind.Value, key = "Case", header = "Case" },
                    }, "All").person = RecordTablePerson.Names;
                    _trainingTable(ctx, store, ctx.OnTop(1.15f, 0.8f, 0.25f), new[]
                    {
                        new RecordTableColumn { show = RecordTableColumnKind.Attempt, header = "#" },
                        new RecordTableColumn { show = RecordTableColumnKind.Status, header = "Status" },
                        new RecordTableColumn { show = RecordTableColumnKind.MarkCount, key = "step", header = "Steps" },
                        new RecordTableColumn { show = RecordTableColumnKind.Value, key = "Case", header = "Case" },
                    }, "Mine").rows = RecordTableRows.Mine;
                },
            };
            // Attempt numbers are global and the Reset runs once per exhibit, so the checks build on each other
            perPerson.Check("your own round")
                .Do(Who.A, "press", "Start").Expect(Who.A, "My round light", "on")
                .Do(Who.A, "press", "Step done").Do(Who.A, "press", "Step done")
                .Do(Who.A, "press", "Done")
                .Expect(Who.A, "Mine/Table", "text:1   done", 3f).Expect(Who.A, "My round light", "off")
                .Expect(Who.Everyone, "Finished", "text:1", 3f);
            perPerson.Check("give up ends only mine")
                .Do(Who.A, "press", "Start").Do(Who.A, "press", "Give up")
                .Expect(Who.A, "Mine/Table", "text:2   aborted", 3f).Expect(Who.A, "My round light", "off");
            perPerson.Check("two learners at once").OnlyWithTwo()
                .Do(Who.A, "press", "Start").Do(Who.B, "press", "Start")
                .Expect(Who.A, "My round light", "on", 3f).Expect(Who.B, "My round light", "on", 3f)
                .Do(Who.A, "press", "Step done")
                .Do(Who.B, "press", "Done")
                .Expect(Who.B, "Mine/Table", "text:4   done", 3f)
                .Expect(Who.A, "My round light", "on")
                .Do(Who.A, "press", "Done")
                .Expect(Who.B, "Mine/Table", "notext:3", 3f)
                .Expect(Who.Everyone, "Finished", "text:4", 3f);
            perPerson.Check("abort all ends both").OnlyWithTwo()
                .Do(Who.A, "press", "Start").Do(Who.B, "press", "Start")
                .Expect(Who.A, "My round light", "on", 3f).Expect(Who.B, "My round light", "on", 3f)
                .Do(Who.B, "press", "Abort all")
                .Expect(Who.A, "Mine/Table", "text:5   aborted", 3f).Expect(Who.B, "Mine/Table", "text:6   aborted", 3f)
                .Expect(Who.Everyone, "My round light", "off");
            yield return perPerson;
        }

        /// <summary>A Record Store on its own object (Save With Session off: the Showroom starts empty).</summary>
        private static RecordStore _trainingStore(ExhibitBuilder ctx, string name, int maxRecords)
        {
            var go = ctx.Group(name, ctx.OnTop(-ctx.Width * 0.5f + 0.1f, ctx.Depth - 0.1f));
            var store = ctx.Add<RecordStore>(go.gameObject);
            store.maxRecords = maxRecords;
            store.saveWithSession = false;
            return store;
        }

        /// <summary>A small results board standing on the plinth: "Results/Table" shows the Record Table's text.</summary>
        private static RecordTable _trainingTable(ExhibitBuilder ctx, RecordStore store, Vector3 position, RecordTableColumn[] columns, string boardName = "Results")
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
