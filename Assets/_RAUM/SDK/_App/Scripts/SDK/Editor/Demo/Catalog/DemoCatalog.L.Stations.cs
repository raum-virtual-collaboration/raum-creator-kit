using System.Collections.Generic;
using Raum.Sdk;
using UnityEditor.Animations;
using UnityEngine;

namespace RaumSdkTest.Demo
{
    public static partial class DemoCatalog
    {
        // Chunk C7 owns this file (L-11 … L-16): Record Store, Record Table, Motion Recorder, Motion Path Display,
        // Reset Area, Keep On Reset. Platforms (L-17) is DemoCatalog.L.Platforms.cs.
        [DemoGroup(DemoArea.Location, "Stations", 2)]
        private static IEnumerable<DemoSpec> Stations()
        {
            // --- L-11 Record Store
            var store = new DemoSpec
            {
                Id = "l-record-store",
                Feature = "Record Store",
                WhatItDoes = "A Record Store keeps the attempts made at a station: who, when, how long, finished or stopped, with marks. One attempt runs at a time, or one per person. Everyone sees the same records.",
                Try = "1. Press Begin. 2. Press Lap. 3. Press Complete. 4. Press Begin, then Abort. 5. Fill the store to 3 and press Begin again.",
                Expect = "Running is on while an attempt runs. Runs and Last are the same for everyone. With 3 records the store is Full and refuses Begin. Begin denied shows only to you.",
                BuiltWith = "Record Store (One At A Time, Max Records 3) · `Begin()`, `Mark(\"lap\")`, `Complete()`, `Abort()`, `ClearAll()` from On Clicked · On Attempt Running / On No Attempt Running → the Running light, On Record Count Changed → Value Display, On Last Duration Changed → Timer Display `SetSeconds`, On Full / On Not Full → the Full light, On Begin Denied → the light of this device",
                Needed = "Interactive Button ×5, Value Display, Timer Display",
                AlsoIn = "add-on, placed model, display scene",
                ManualCheck = "One Per Person, Required Badge, computed scores, rounds: Demos / Training, Games",
                Footprint = Footprint.Large,
                SyncedBudget = 6,
                Build = ctx =>
                {
                    var recordStore = _lStore(ctx, "Store", 3);

                    Wire.Call(ctx.Button("Begin", ctx.OnTop(-0.8f, 0.1f), InteractiveButtonMode.Button, Green, "Begin").OnClicked, recordStore.Begin);
                    Wire.Call(ctx.Button("Lap", ctx.OnTop(-0.55f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Lap").OnClicked, recordStore.Mark, "lap");
                    Wire.Call(ctx.Button("Complete", ctx.OnTop(-0.3f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Complete").OnClicked, recordStore.Complete);
                    Wire.Call(ctx.Button("Abort", ctx.OnTop(-0.05f, 0.1f), InteractiveButtonMode.Button, Red, "Abort").OnClicked, recordStore.Abort);
                    Wire.Call(ctx.Button("Clear all", ctx.OnTop(0.2f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Clear all").OnClicked, recordStore.ClearAll);

                    var running = ctx.Light("Running light", ctx.OnTop(-0.8f, 0.3f, 0.05f), Green);
                    Wire.SetActive(recordStore.OnAttemptRunning, running, true);
                    Wire.SetActive(recordStore.OnNoAttemptRunning, running, false);
                    var full = ctx.Light("Full light", ctx.OnTop(-0.55f, 0.3f, 0.05f), Amber);
                    Wire.SetActive(recordStore.OnFull, full, true);
                    Wire.SetActive(recordStore.OnNotFull, full, false);
                    // On Begin Denied reaches only the person who pressed; the next attempt of this person clears it
                    var denied = ctx.Light("Begin denied light", ctx.OnTop(-0.3f, 0.3f, 0.05f), Red);
                    Wire.SetActive(recordStore.OnBeginDenied, denied, true);
                    Wire.SetActive(recordStore.OnLocalAttemptStarted, denied, false);
                    var marked = ctx.Light("Marked light", ctx.OnTop(-0.05f, 0.3f, 0.05f), Blue);
                    Wire.SetActive<string>(recordStore.OnMarked, marked, true);
                    Wire.SetActive(recordStore.OnAttemptStarted, marked, false);

                    var runs = ctx.Readout("Runs", ctx.OnTop(0.55f, 0.5f, 0.14f), "Runs: ");
                    Wire.Call<int>(recordStore.OnRecordCountChanged, runs.SetNumber);
                    var last = ctx.TimerReadout("Last", ctx.OnTop(0.55f, 0.5f, 0.06f), null, "Last: ");
                    Wire.Call<float>(recordStore.OnLastDurationChanged, last.SetSeconds);
                },
            };
            store.LocalIndicators.Add("Begin denied light");
            store.Check("one attempt with a lap: Running, then Runs and Last for everyone")
                .Do(Who.A, "press", "Clear all")
                .Do(Who.A, "press", "Begin")
                .Expect(Who.Everyone, "Running light", "on", 3f)
                .Do(Who.A, "wait", null, "1", 0f)
                .Do(Who.A, "press", "Lap")
                .Do(Who.A, "press", "Complete")
                .Expect(Who.Everyone, "Running light", "off", 3f)
                .Expect(Who.Everyone, "Runs", "text:Runs: 1", 3f)
                .Expect(Who.Everyone, "Last", "text:Last: 00:0", 3f);
            store.Check("a second person cannot begin while an attempt runs").OnlyWithTwo()
                .Do(Who.A, "press", "Clear all")
                .Do(Who.A, "press", "Begin")
                .Do(Who.B, "press", "Begin")
                .Expect(Who.B, "Begin denied light", "on", 3f)
                .Do(Who.A, "press", "Abort")
                .Do(Who.A, "press", "Clear all");
            store.Check("a full store (3 records) is Full and refuses Begin")
                .Do(Who.A, "press", "Clear all")
                .Do(Who.A, "press", "Begin").Do(Who.A, "press", "Complete")
                .Do(Who.A, "press", "Begin").Do(Who.A, "press", "Complete")
                .Do(Who.A, "press", "Begin").Do(Who.A, "press", "Complete")
                .Expect(Who.Everyone, "Full light", "on", 3f)
                .Do(Who.A, "press", "Begin")
                .Expect(Who.A, "Begin denied light", "on", 3f)
                .Do(Who.A, "press", "Clear all")
                .Expect(Who.Everyone, "Full light", "off", 3f);
            yield return store;

            // --- L-12 Record Table
            var table = new DemoSpec
            {
                Id = "l-record-table",
                Feature = "Record Table",
                WhatItDoes = "A Record Table shows the finished attempts of a Record Store as a table on a sign. You choose the columns, the order, and whose rows: all, only yours, or the best per person. Your own row can say \"You\".",
                Try = "1. Press Begin. 2. Press Hit two times. 3. Press Complete. 4. Press Begin, then Abort. 5. Ask another person to make an attempt.",
                Expect = "History lists every attempt with its time, hits and done or aborted. Best lists only finished attempts, fastest first. Mine marks your own rows with \">\".",
                BuiltWith = "Record Table ×3 on one Record Store — History (Newest First; Attempt, Duration, Mark Count \"hit\", Status), Best (Fastest First, Completed Only; Place, Person You Only, Duration), Mine (Rows Mine, Mine Row Prefix) · On Text Changed → the boards",
                Needed = "Record Store (partner: Begin / `Mark(\"hit\")` / Complete / Abort) with Interactive Button ×4",
                AlsoIn = "add-on, placed model, display scene",
                Footprint = Footprint.Large,
                SyncedBudget = 5,
                Build = ctx =>
                {
                    var recordStore = _lStore(ctx, "Store", 10);
                    Wire.Call(ctx.Button("Begin", ctx.OnTop(-0.8f, 0.1f), InteractiveButtonMode.Button, Green, "Begin").OnClicked, recordStore.Begin);
                    Wire.Call(ctx.Button("Hit", ctx.OnTop(-0.55f, 0.1f), InteractiveButtonMode.Button, Blue, "Hit").OnClicked, recordStore.Mark, "hit");
                    Wire.Call(ctx.Button("Complete", ctx.OnTop(-0.3f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Complete").OnClicked, recordStore.Complete);
                    Wire.Call(ctx.Button("Abort", ctx.OnTop(-0.05f, 0.1f), InteractiveButtonMode.Button, Red, "Abort").OnClicked, recordStore.Abort);

                    var history = _lBoard(ctx, "History", ctx.OnTop(-0.65f, 0.6f, 0.17f), recordStore, new[]
                    {
                        new RecordTableColumn { show = RecordTableColumnKind.Attempt, header = "#" },
                        new RecordTableColumn { show = RecordTableColumnKind.Duration, header = "Time" },
                        new RecordTableColumn { show = RecordTableColumnKind.MarkCount, key = "hit", header = "Hits" },
                        new RecordTableColumn { show = RecordTableColumnKind.Status, header = "Status" },
                    });
                    history.sort = RecordTableSort.NewestFirst;
                    history.maxRows = 5;

                    var best = _lBoard(ctx, "Best", ctx.OnTop(0.05f, 0.6f, 0.17f), recordStore, new[]
                    {
                        new RecordTableColumn { show = RecordTableColumnKind.Place, header = "Place" },
                        new RecordTableColumn { show = RecordTableColumnKind.Person, header = "Who" },
                        new RecordTableColumn { show = RecordTableColumnKind.Duration, header = "Time" },
                    });
                    best.sort = RecordTableSort.FastestFirst;
                    best.completedOnly = true;
                    best.person = RecordTablePerson.YouOnly;
                    best.maxRows = 5;

                    var mine = _lBoard(ctx, "Mine", ctx.OnTop(0.75f, 0.6f, 0.17f), recordStore, new[]
                    {
                        new RecordTableColumn { show = RecordTableColumnKind.Attempt, header = "#" },
                        new RecordTableColumn { show = RecordTableColumnKind.Duration, header = "Time" },
                        new RecordTableColumn { show = RecordTableColumnKind.Status, header = "Status" },
                    });
                    mine.rows = RecordTableRows.Mine;
                    mine.mineRowPrefix = "> ";
                    mine.maxRows = 5;
                },
            };
            table.Check("a finished attempt: History, Best and Mine show it")
                .Do(Who.A, "press", "Reset", seconds: 1.5f)
                .Do(Who.A, "press", "Begin")
                .Do(Who.A, "press", "Hit")
                .Do(Who.A, "press", "Hit")
                .Do(Who.A, "press", "Complete")
                .Expect(Who.Everyone, "History/Table", "text:done", 3f)
                .Expect(Who.A, "Best/Table", "text:You", 3f)
                .Expect(Who.A, "Mine/Table", "text:>", 3f);
            table.Check("an aborted attempt shows in History, not in Best")
                .Do(Who.A, "press", "Reset", seconds: 1.5f)
                .Do(Who.A, "press", "Begin")
                .Do(Who.A, "press", "Abort")
                .Expect(Who.Everyone, "History/Table", "text:aborted", 3f)
                .Expect(Who.Everyone, "Best/Table", "notext:aborted", 3f);
            table.Check("a second person's finished attempt is in Best as You for them").OnlyWithTwo()
                .Do(Who.A, "press", "Reset", seconds: 1.5f)
                .Do(Who.B, "press", "Begin")
                .Do(Who.B, "press", "Complete")
                .Expect(Who.B, "Best/Table", "text:You", 3f);
            yield return table;

            // --- L-13 Motion Recorder
            var recorderSpec = new DemoSpec
            {
                Id = "l-motion-recorder",
                Feature = "Motion Recorder",
                WhatItDoes = "A Motion Recorder records the paths of your head and hands while your attempt runs. The path stays on your own device only. Nobody else sees it and RAUM keeps nothing of it. This is personal data: you are told here.",
                Try = "1. Press Begin. 2. Move around for a moment. 3. Press Complete. 4. Press Clear paths.",
                Expect = "Recording is on while your attempt runs — only on your device. Paths counts your recorded attempts. Other people see no recording and no paths.",
                BuiltWith = "Motion Recorder (Record Store; Head, Left Hand, Right Hand; Sample Rate 20; Simplify 5 mm; Keep Paths 5) · On Recording Started / Stopped → the Recording light, On Path Count Changed → Value Display, `ClearPaths()`",
                Needed = "Record Store (partner) with Interactive Button ×2 (Begin, Complete), Value Display, Interactive Button (Clear paths)",
                AlsoIn = "add-on, placed model, display scene",
                Footprint = Footprint.Medium,
                SyncedBudget = 5,
                Build = ctx =>
                {
                    var recordStore = _lStore(ctx, "Store", 5);
                    var recorder = ctx.Add<MotionRecorder>(recordStore.gameObject);
                    recorder.recordStore = recordStore;
                    recorder.head = true;
                    recorder.leftHand = true;
                    recorder.rightHand = true;
                    recorder.sampleRate = 20;
                    recorder.simplifyMm = 5f;
                    recorder.keepPaths = 5;

                    Wire.Call(ctx.Button("Begin", ctx.OnTop(-0.45f, 0.1f), InteractiveButtonMode.Button, Green, "Begin").OnClicked, recordStore.Begin);
                    Wire.Call(ctx.Button("Complete", ctx.OnTop(-0.25f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Complete").OnClicked, recordStore.Complete);
                    Wire.Call(ctx.Button("Clear paths", ctx.OnTop(-0.05f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Clear paths").OnClicked, recorder.ClearPaths);

                    var recording = ctx.Light("Recording light", ctx.OnTop(-0.45f, 0.3f, 0.05f), Red);
                    Wire.SetActive(recorder.OnRecordingStarted, recording, true);
                    Wire.SetActive(recorder.OnRecordingStopped, recording, false);
                    var paths = ctx.Readout("Paths", ctx.OnTop(0.2f, 0.4f, 0.12f), "Paths: ");
                    Wire.Call<int>(recorder.OnPathCountChanged, paths.SetNumber);
                    ctx.Text("Personal data caption", ctx.OnTop(0.2f, 0.25f, 0.04f), "Personal data:\nstays on your device", 0.0035f);
                },
            };
            recorderSpec.LocalIndicators.Add("Recording light");
            recorderSpec.LocalIndicators.Add("Paths");
            recorderSpec.Check("a recorded attempt: Recording on this device, then one path")
                .Do(Who.A, "press", "Clear paths")
                .Do(Who.A, "press", "Begin")
                .Expect(Who.A, "Recording light", "on", 3f)
                .Do(Who.A, "wait", null, "1", 0f)
                .Do(Who.A, "press", "Complete")
                .Expect(Who.A, "Recording light", "off", 3f)
                .Expect(Who.A, "Paths", "text:Paths: 1", 3f)
                .Do(Who.A, "press", "Clear paths")
                .Expect(Who.A, "Paths", "text:Paths: 0", 3f);
            recorderSpec.Check("the other person sees no recording and no path").OnlyWithTwo()
                .Do(Who.A, "press", "Begin")
                .Do(Who.A, "wait", null, "1", 0f)
                .Expect(Who.B, "Recording light", "off")
                .Do(Who.A, "press", "Complete")
                .Expect(Who.B, "Paths", "text:Paths: 0", 3f)
                .Do(Who.A, "press", "Clear paths");
            yield return recorderSpec;

            // --- L-14 Motion Path Display
            var pathDisplay = new DemoSpec
            {
                Id = "l-motion-path-display",
                Feature = "Motion Path Display",
                WhatItDoes = "A Motion Path Display draws recorded motion paths as lines. Life size where you moved, or small on a model of the station. Only the person who was recorded sees them.",
                Try = "1. Press Begin. 2. Walk a small circle and wave your hands. 3. Press Complete. 4. Look at the floor and at the tray.",
                Expect = "Your head and hand paths appear as lines around you and small on the tray. The tray shows your last attempts, older ones fainter. Other people see nothing.",
                BuiltWith = "Motion Path Display ×2 — Life size (Show Last), Miniature (Show All, Anchor = a tray scaled 0.2)",
                Needed = "Motion Recorder + Record Store (partners) with Interactive Button ×2 (Begin, Complete)",
                AlsoIn = "add-on, placed model, display scene",
                ManualCheck = "lines for you only",
                Footprint = Footprint.Large,
                SyncedBudget = 6,
                Build = ctx =>
                {
                    var recordStore = _lStore(ctx, "Store", 5);
                    var recorder = ctx.Add<MotionRecorder>(recordStore.gameObject);
                    recorder.recordStore = recordStore;
                    recorder.keepPaths = 5;

                    Wire.Call(ctx.Button("Begin", ctx.OnTop(-0.8f, 0.1f), InteractiveButtonMode.Button, Green, "Begin").OnClicked, recordStore.Begin);
                    Wire.Call(ctx.Button("Complete", ctx.OnTop(-0.55f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Complete").OnClicked, recordStore.Complete);

                    // Life size: no anchor, the lines are drawn where the motion happened
                    var lifeSize = ctx.Group("Life size", Vector3.zero);
                    var lifeDisplay = ctx.Add<MotionPathDisplay>(lifeSize.gameObject);
                    lifeDisplay.recorder = recorder;
                    lifeDisplay.show = MotionPathShow.Last;

                    // Miniature: a tray scaled 0.2 is the anchor
                    var tray = ctx.Group("Tray", ctx.OnTop(0.45f, 0.4f));
                    tray.localScale = Vector3.one * 0.2f;
                    ctx.Shape("Tray base", PrimitiveType.Cube, new Vector3(0f, 0.025f, 0f), new Vector3(3.5f, 0.05f, 2.5f), LPanelColor, tray);
                    var miniature = ctx.Group("Miniature", Vector3.zero);
                    var miniatureDisplay = ctx.Add<MotionPathDisplay>(miniature.gameObject);
                    miniatureDisplay.recorder = recorder;
                    miniatureDisplay.show = MotionPathShow.All;
                    miniatureDisplay.anchor = tray;
                    miniatureDisplay.lineWidth = 0.03f;
                },
            };
            pathDisplay.Check("Begin and Complete run without error")
                .Do(Who.A, "press", "Begin")
                .Do(Who.A, "wait", null, "1", 0f)
                .Do(Who.A, "press", "Complete")
                .Expect(Who.Everyone, "Tray", "on");
            yield return pathDisplay;

            // --- L-15 Reset Area
            var resetArea = new DemoSpec
            {
                Id = "l-reset-area",
                Feature = "Reset Area",
                WhatItDoes = "A Reset Area puts everything below it back to its start: switches, parts, timers, places, values. One call does it. Every station in this hall has one.",
                Try = "1. Switch both switches on. 2. Pick up the part and put it somewhere else. 3. Press Reset.",
                Expect = "Both switches go off, the lamp goes off and the part is back on the plinth, for everyone. The plate flashes once. For one second after the reset nothing reacts: the reset settles first.",
                BuiltWith = "Reset Area on the station root (Ordered Reset, Settle Seconds 1); Reset → `ResetAll()` from On Clicked; On Reset → Animator trigger · Keep Record Stores / Keep Player Badges: Demos / Training station",
                Needed = "Interactive Button ×3, Grabbable Spawner",
                AlsoIn = "add-on, placed model, display scene",
                ManualCheck = "the part flies back to the plinth after the reset",
                Footprint = Footprint.Medium,
                HasReset = false,
                SyncedBudget = 5,
                Build = ctx =>
                {
                    var area = ctx.Add<ResetArea>(ctx.Root.gameObject);
                    area.orderedReset = true;
                    area.settleSeconds = 1f;

                    var firstSwitch = ctx.Button("Switch", ctx.OnTop(-0.45f, 0.1f), InteractiveButtonMode.Toggle, DriverGrey, "Switch");
                    var lamp = ctx.Lamp("Switch lamp", ctx.OnTop(-0.45f, 0.3f, 0.05f), Green);
                    firstSwitch.activeWhenOn = new[] { lamp };
                    ctx.Button("Second switch", ctx.OnTop(-0.2f, 0.1f), InteractiveButtonMode.Toggle, DriverGrey, "Second switch");
                    ctx.Grabbable("Part", PrimitiveType.Cube, ctx.OnTop(0.1f, 0.3f), Vector3.one * 0.08f, Amber);
                    var reset = ctx.Button("Reset", ctx.OnTop(0.5f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Reset");
                    Wire.Call(reset.OnClicked, area.ResetAll);

                    // "Reset!" flashes for a moment on every reset (plain Unity Animator, started by On Reset)
                    var flashPlate = ctx.Group("Flash plate", ctx.OnTop(0.4f, 0.4f, 0.12f));
                    var flash = ctx.Shape("Flash", PrimitiveType.Cube, Vector3.zero, new Vector3(0.2f, 0.08f, 0.01f), Amber, flashPlate, emissive: true);
                    ctx.Text("Flash text", new Vector3(0f, 0f, -0.01f), "Reset!", 0.006f, flash.transform).color = Color.black;
                    flash.SetActive(false);
                    var animator = flashPlate.gameObject.AddComponent<Animator>();
                    animator.runtimeAnimatorController = DemoAnimators.Controller("DemoResetFlash",
                        new[] { ("flash", AnimatorControllerParameterType.Trigger) },
                        new[]
                        {
                            ("Idle", DemoAnimators.Clip("Idle", false, c => c.SetCurve("Flash", typeof(GameObject), "m_IsActive", AnimationCurve.Constant(0f, 0.1f, 0f)))),
                            ("Flash", DemoAnimators.Clip("Flash", false, c => c.SetCurve("Flash", typeof(GameObject), "m_IsActive", AnimationCurve.Constant(0f, 0.8f, 1f)))),
                        },
                        DemoAnimators.Transition.When(null, "Flash", "flash"),
                        DemoAnimators.Transition.After("Flash", "Idle"));
                    Wire.Call(area.OnReset, animator.SetTrigger, "flash");
                },
            };
            resetArea.Check("Reset puts both switches back")
                .Do(Who.A, "press", "Switch")
                .Do(Who.B, "press", "Second switch")
                .Expect(Who.Everyone, "Switch lamp", "on", 2f)
                .Expect(Who.Everyone, "Second switch state", "on", 2f)
                .Do(Who.A, "press", "Reset", seconds: 1.5f)
                .Expect(Who.Everyone, "Switch lamp", "off", 3f)
                .Expect(Who.Everyone, "Second switch state", "off", 3f);
            yield return resetArea;

            // --- L-16 Keep On Reset
            var keep = new DemoSpec
            {
                Id = "l-keep-on-reset",
                Feature = "Keep On Reset",
                WhatItDoes = "A Keep On Reset protects something inside a station from the station's Reset. A language choice, a score that counts on, the operator's badge. Everything else below the Reset Area still resets.",
                Try = "1. Switch Kept on. 2. Switch Not kept on. 3. Press Reset.",
                Expect = "Not kept goes off. Kept stays on, for everyone.",
                BuiltWith = "Keep On Reset on the Kept switch's parent, below the station's Reset Area",
                Needed = "Reset Area (partner, the station's own) with its Reset button; Interactive Button ×2 (Toggle Kept, Toggle Not kept)",
                AlsoIn = "add-on, placed model, display scene",
                Footprint = Footprint.Small,
                SyncedBudget = 3,
                Build = ctx =>
                {
                    var kept = ctx.Group("Kept group", Vector3.zero);
                    ctx.Add<KeepOnReset>(kept.gameObject);
                    ctx.Button("Kept", ctx.OnTop(-0.2f, 0.1f), InteractiveButtonMode.Toggle, DriverGrey, "Kept", kept);
                    ctx.Button("Not kept", ctx.OnTop(0.02f, 0.1f), InteractiveButtonMode.Toggle, DriverGrey, "Not kept");
                },
            };
            keep.Check("Reset takes Not kept off and keeps Kept on")
                .Do(Who.A, "press", "Kept group/Kept")
                .Do(Who.A, "press", "Not kept")
                .Expect(Who.Everyone, "Kept group/Kept state", "on", 2f)
                .Expect(Who.Everyone, "Not kept state", "on", 2f)
                .Do(Who.A, "press", "Reset", seconds: 1.5f)
                .Expect(Who.Everyone, "Not kept state", "off", 3f)
                .Expect(Who.Everyone, "Kept group/Kept state", "on", 2f)
                .Do(Who.A, "press", "Kept group/Kept");
            yield return keep;
        }

        /// <summary>A Record Store on its own object at the back left of the plinth (Save With Session off: the demo starts empty).</summary>
        private static RecordStore _lStore(DemoStationBuilder ctx, string name, int maxRecords)
        {
            var go = ctx.Group(name, ctx.OnTop(-ctx.Width * 0.5f + 0.1f, ctx.Depth - 0.1f));
            var recordStore = ctx.Add<RecordStore>(go.gameObject);
            recordStore.maxRecords = maxRecords;
            recordStore.saveWithSession = false;
            return recordStore;
        }

        /// <summary>A small upright board with a title and a Record Table text: "&lt;name&gt;/Table" shows the table.</summary>
        private static RecordTable _lBoard(DemoStationBuilder ctx, string name, Vector3 position, RecordStore recordStore, RecordTableColumn[] columns)
        {
            var board = ctx.Group(name, position);
            ctx.Shape("Board", PrimitiveType.Cube, new Vector3(0f, 0f, 0.012f), new Vector3(0.6f, 0.3f, 0.02f), LPlateColor, board);
            ctx.Text(name + " caption", new Vector3(0f, 0.125f, -0.002f), "<b>" + name + "</b>", 0.0045f, board);
            var recordTable = ctx.Add<RecordTable>(board.gameObject);
            recordTable.recordStore = recordStore;
            recordTable.columns = columns;
            recordTable.noRowsText = "No results yet";
            var text = ctx.Text("Table", new Vector3(-0.28f, 0.095f, -0.002f), "No results yet", 0.0033f, board, TextAnchor.UpperLeft);
            Wire.Text(recordTable.OnTextChanged, text);
            return recordTable;
        }
    }
}
