using System.Collections.Generic;
using _App.AppAssets.Tools.ToolFactory;
using _App.Scripts.Animations.Animator;
using Raum.Sdk;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RaumSdkTest.Showroom
{
    /// <summary>Everyone ready? and a progress bar for a station.</summary>
    public static partial class ShowroomCatalog
    {
        [ShowroomZone(ShowroomZone.PeopleAndRoles)]
        private static IEnumerable<ExhibitSpec> RecipesCompositionReadyCheck()
        {
            // --- 7.25 Everyone ready?
            var ready = new ExhibitSpec
            {
                Id = "ready-check",
                Title = "Everyone ready? The door opens when all players are ready",
                Try = "Press Join, then Ready. A second person does the same. Then press Reset.",
                Expect = "The sign counts \"1 of 2 ready\". When all who joined are ready, the door opens and a chime plays, once, for everyone. Reset closes the door and waits again.",
                BuiltWith = "Player Badge 'player' (Max Holders 0) ← Join (Networked) → GiveToMe() · Group Value 'Ready' (0…1, Integer, Badge player, Who Counts Everyone Present, Count Threshold 1) ← Ready / Not ready (Networked) → SetMine(1) / SetMine(0) · Value Display (Suffix ' of') ← On Count At Threshold Changed, Value Display (Suffix ' ready') ← On Count Changed · Event Gate 'All ready' (source Ready: Everyone counted at the threshold, Fire Once) → Interactive Hinge Open(), Synced Timer (Countdown 8) StartTimer(), Feedback PlaySuccess() · Reset Area (Ordered Reset, Keep Player Badges) · Showroom only: Everyone leaves (Networked) → TakeFromEveryone()",
                ManualCheck = "the chime at the door sounds once when it opens",
                Footprint = ExhibitFootprint.Large,
                HasReset = false,
                Build = ctx =>
                {
                    // 6 (first: the station root) A reset that keeps the players and re-arms the Fire Once gate
                    var area = ctx.Add<ResetArea>(ctx.Root.gameObject);
                    area.orderedReset = true;
                    area.keepPlayerBadges = true;

                    // 1 Players: only badge holders are waited for
                    var player = ctx.Badge("Player badge", "player", 0);
                    var join = ctx.Button("Join", ctx.OnTop(-0.85f, 0.12f), InteractiveButtonMode.Button, Blue, "Join");
                    join.networked = true;
                    Wire.Call(join.OnClicked, player.GiveToMe);
                    // Not part of the recipe: the Reset keeps the players, this empties the list (also before a test run)
                    var leave = ctx.Button("Everyone leaves", ctx.OnTop(-0.2f, 0.12f), InteractiveButtonMode.Button, new Color(0.55f, 0.55f, 0.6f), "Everyone leaves");
                    leave.networked = true;
                    Wire.Call(leave.OnClicked, player.TakeFromEveryone);

                    // 2 The readiness: one value per person, every holder counts
                    var readyObject = ctx.Group("Ready", ctx.OnTop(-0.1f, 0.5f));
                    var readiness = ctx.Add<GroupValue>(readyObject.gameObject);
                    readiness.startValue = 0f;
                    readiness.min = 0f;
                    readiness.max = 1f;
                    readiness.step = 1f;
                    readiness.integer = true;
                    readiness.badge = player;
                    readiness.whoCounts = GroupValueWhoCounts.EveryonePresent;
                    readiness.countThreshold = 1f;
                    readiness.keepWhenLeft = false;
                    readiness.saveWithSession = false;

                    // 3 The buttons: the presser's own value
                    var readyButton = ctx.Button("Ready button", ctx.OnTop(-0.65f, 0.12f), InteractiveButtonMode.Button, Green, "Ready");
                    readyButton.networked = true;
                    Wire.Call(readyButton.OnClicked, readiness.SetMine, 1f);
                    var notReadyButton = ctx.Button("Not ready button", ctx.OnTop(-0.45f, 0.12f), InteractiveButtonMode.Button, Red, "Not ready");
                    notReadyButton.networked = true;
                    Wire.Call(notReadyButton.OnClicked, readiness.SetMine, 0f);

                    // 4 The sign: "1 of" "2 ready"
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

                    // 5 Go: everyone counted is ready → door, countdown, chime — once
                    var gateObject = ctx.Group("All ready gate", ctx.OnTop(0.1f, 0.7f));
                    var allReady = ctx.Add<EventGate>(gateObject.gameObject);
                    allReady.inputs = new[] { "Everyone ready" };
                    allReady.sources = new[] { new EventGateSource { component = readiness, state = EventGateSourceState.GroupAllAtThreshold } };
                    allReady.mode = EventGateMode.AllOf;
                    allReady.fireOnce = true;
                    Wire.Call(allReady.OnSatisfied, hinge.Open);
                    Wire.Call(allReady.OnSatisfied, countdown.StartTimer);
                    Wire.Call(allReady.OnSatisfied, chime.PlaySuccess);

                    var reset = ctx.Button("Reset", ctx.OnTop(ctx.Width * 0.5f - 0.07f, 0.08f), InteractiveButtonMode.Button, new Color(0.55f, 0.55f, 0.6f), "Reset");
                    Wire.Call(reset.OnClicked, area.ResetAll);
                },
            };
            // One Reset per exhibit: the checks build on each other. Alone the only player is A; with two, B joins as well
            ready.Check("nobody has joined yet")
                // The Ordered Reset's grace runs after the run's Reset press
                .Do(Who.A, "wait", null, "2")
                // The Reset keeps the players of an earlier run
                .Do(Who.A, "press", "Everyone leaves", null, 1f)
                .Expect(Who.Everyone, "Ready count", "text:0 of")
                .Expect(Who.Everyone, "Player count", "text:0 ready")
                .Expect(Who.Everyone, "Gate/Door open light", "off")
                .Expect(Who.Everyone, "Countdown/Seconds", "text:8");
            ready.Check("join: a player who is not ready yet")
                .Do(Who.A, "press", "Join")
                .Expect(Who.Everyone, "Player count", "text:1 ready")
                .Expect(Who.Everyone, "Ready count", "text:0 of")
                .Expect(Who.Everyone, "Gate/Door open light", "off");
            ready.Check("a second player joins").OnlyWithTwo()
                .Do(Who.B, "press", "Join")
                .Expect(Who.Everyone, "Player count", "text:2 ready");
            ready.Check("ready is counted")
                .Do(Who.A, "press", "Ready button")
                .Expect(Who.Everyone, "Ready count", "text:1 of");
            ready.Check("the door waits for the second player").OnlyWithTwo()
                .Do(Who.A, "wait", null, "0.5")
                .Expect(Who.Everyone, "Gate/Door open light", "off")
                .Expect(Who.Everyone, "Countdown/Seconds", "text:8")
                .Do(Who.B, "press", "Ready button")
                .Expect(Who.Everyone, "Ready count", "text:2 of");
            ready.Check("everyone ready: the door opens, the countdown runs, one chime")
                .Expect(Who.Everyone, "Gate/Door open light", "on", 3f)
                .Expect(Who.Everyone, "Countdown/Seconds", "notext:8", 3f)
                .Expect(Who.Everyone, "Gate", "feedback:1/0", 3f);
            ready.Check("a player changes their mind: the door stays open").OnlyWithTwo()
                .Do(Who.B, "press", "Not ready button")
                .Expect(Who.Everyone, "Ready count", "text:1 of")
                .Expect(Who.Everyone, "Gate/Door open light", "on");
            ready.Check("not ready after the start: the door stays open, no second chime")
                .Do(Who.A, "press", "Not ready button")
                .Expect(Who.Everyone, "Ready count", "text:0 of")
                .Do(Who.A, "wait", null, "0.5")
                .Expect(Who.Everyone, "Gate/Door open light", "on")
                .Expect(Who.Everyone, "Gate", "feedback:1/0");
            ready.Check("reset: the door closes, the players stay, nobody is ready")
                .Do(Who.A, "press", "Reset", seconds: 1.5f)
                .Expect(Who.Everyone, "Gate/Door open light", "off", 4f)
                .Expect(Who.Everyone, "Countdown/Seconds", "text:8", 4f)
                .Expect(Who.Everyone, "Ready count", "text:0 of")
                .Expect(Who.Everyone, "Player count", "notext:0 ready")
                .Expect(Who.Everyone, "Gate", "feedback:0/0");
            ready.Check("ready again")
                .Do(Who.A, "wait", null, "3")
                .Do(Who.A, "press", "Ready button")
                .Expect(Who.Everyone, "Ready count", "text:1 of");
            ready.Check("the second player is ready again").OnlyWithTwo()
                .Do(Who.B, "press", "Ready button")
                .Expect(Who.Everyone, "Ready count", "text:2 of");
            // Left standing for the late-join run: the door open, the countdown run down to 0
            ready.Check("everyone ready again: the gate fires again")
                .Expect(Who.Everyone, "Gate/Door open light", "on", 3f)
                .Expect(Who.Everyone, "Gate", "feedback:1/0", 3f);
            yield return ready;
        }

        [ShowroomZone(ShowroomZone.LogicAndValues)]
        private static IEnumerable<ExhibitSpec> RecipesCompositionProgressBar()
        {
            // --- 7.26 A progress bar for a station
            var progressBar = new ExhibitSpec
            {
                Id = "progress-bar",
                Title = "A progress bar: four parts and three checks in percent",
                Try = "Put the four parts on their places. Then press Check 1, Check 2 and Check 3 in this order. Take a part out again. Press Reset.",
                Expect = "The bar and the percentage grow for everyone with every part and every check. At 50 % and at 100 % a chime plays and the bar flashes, each only once until Reset. Done lights up at 100 % and goes off while a part is out — also for people who join later.",
                BuiltWith = "4 Snap Drop Zones below Snap Zone Group 'Parts' · Step Sequence 'Checks' (three steps, sources: toggles Check 1-3 On) · Value Formula 'Progress' (Continuous, (parts + checks) / 7 * 100; parts ← Parts Occupied zones, checks ← Checks Current step; Round Digits 0, Format 0, Suffix ' %') → On Value Changed → Animator Set Float (a blend tree on 'fill', 0…100, scales the bar), On Text Changed → text · Event Gates 'At 50' / 'At 100' (Formula value is at least, Fire Once) → Feedback PlaySuccess() · Event Gate 'Done' (at least 100, Fire Once OFF) → Done light on / off · Reset Area (Ordered Reset)",
                ManualCheck = "the chimes sound at 50 % and at 100 %; the bar's length follows the percentage",
                Footprint = ExhibitFootprint.Wide,
                HasReset = false,
                Build = ctx =>
                {
                    // 6 (first: the station root) An ordered reset: the Fire Once gates and the sequence below it
                    var area = ctx.Add<ResetArea>(ctx.Root.gameObject);
                    area.orderedReset = true;

                    // 1 The parts: four places below a Snap Zone Group
                    var parts = ctx.Group("Parts", Vector3.zero);
                    var group = ctx.Add<SnapZoneGroup>(parts.gameObject);
                    var zones = new List<SnapDropZoneSpawner>();
                    for (var i = 0; i < 4; i++)
                    {
                        var x = -1.3f + i * 0.22f;
                        ctx.Grabbable("Part " + (i + 1), PrimitiveType.Cylinder, ctx.OnTop(x, 0.82f), new Vector3(0.05f, 0.02f, 0.05f), ObjectsPart);
                        var zone = ctx.Place("Slot " + (i + 1), ctx.OnTop(x, 0.5f, 0.02f), ObjectsPlaceSize, (i + 1).ToString());
                        if (zone == null) continue;
                        zone.transform.SetParent(parts, true);
                        zones.Add(zone);
                    }

                    group.zones = zones.ToArray();

                    // 2 The checks: three steps in a set order, each from its toggle
                    var checksObject = ctx.Group("Checks", ctx.OnTop(-0.45f, 0.3f));
                    var checks = ctx.Add<StepSequence>(checksObject.gameObject);
                    checks.steps = new SequenceStep[3];
                    for (var i = 0; i < 3; i++)
                    {
                        var toggle = ctx.Button("Check " + (i + 1), ctx.OnTop(-0.85f + i * 0.2f, 0.12f), InteractiveButtonMode.Toggle, Blue, "Check " + (i + 1));
                        toggle.networked = true;
                        checks.steps[i] = new SequenceStep
                        {
                            name = "Check " + (i + 1),
                            id = i,
                            source = new EventGateSource { component = toggle, state = EventGateSourceState.ButtonOn },
                        };
                    }

                    checks.onWrongStep = WrongStepAction.CountOnly;
                    checks.regression = true;
                    checks.fireOnce = false;
                    checks.saveWithSession = false;

                    // 3 The progress: both shared, so the same on every device
                    var progress = ctx.Formula("Progress", ctx.OnTop(0.4f, 0.55f), "(parts + checks) / 7 * 100",
                        ("parts", group, FormulaSourceMember.SnapGroupOccupiedCount),
                        ("checks", checks, FormulaSourceMember.SequenceStep));
                    progress.mode = ValueFormulaMode.Continuous;
                    progress.roundDigits = 0;
                    progress.format = "0";
                    progress.suffix = " %";

                    // 4 The bar: an Animator whose blend tree scales the fill by the float "fill" (0 … 100); the text
                    var bar = ctx.Group("Bar", ctx.OnTop(0.4f, 0.55f, 0.3f));
                    ctx.Shape("Frame", PrimitiveType.Cube, new Vector3(0f, 0f, 0.015f), new Vector3(0.84f, 0.1f, 0.02f), new Color(0.1f, 0.1f, 0.12f), bar);
                    var fill = ctx.Shape("Fill", PrimitiveType.Cube, new Vector3(-0.4f, 0f, -0.005f), new Vector3(0.001f, 0.06f, 0.02f), Green, bar, emissive: true);
                    var animator = bar.gameObject.AddComponent<Animator>();
                    animator.runtimeAnimatorController = _qcBarController(fill.name);
                    var setFloat = bar.gameObject.AddComponent<AnimatorSetFloat>();
                    var so = new SerializedObject(setFloat);
                    so.FindProperty("parameterName").stringValue = "fill";
                    so.FindProperty("animator").objectReferenceValue = animator;
                    so.FindProperty("animationDuration").floatValue = 0f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    Wire.Call<float>(progress.OnValueChanged, setFloat.SetValue);
                    Wire.Text(progress.OnTextChanged, ctx.Text("Percent", ctx.OnTop(0.4f, 0.55f, 0.45f), "0 %", 0.012f));
                    var chime = ctx.Add<Feedback>(bar.gameObject);

                    // 5 Milestones: a chime at 50 and at 100, once each until the reset
                    EventGate AtLeast(string name, float x, float limit, bool fireOnce)
                    {
                        var gateObject = ctx.Group(name, ctx.OnTop(x, 0.85f));
                        var gate = ctx.Add<EventGate>(gateObject.gameObject);
                        gate.inputs = new[] { "Progress at least " + limit };
                        gate.sources = new[] { new EventGateSource { component = progress, state = EventGateSourceState.FormulaAtLeast, number = limit } };
                        gate.mode = EventGateMode.AllOf;
                        gate.fireOnce = fireOnce;
                        return gate;
                    }

                    Wire.Call(AtLeast("At 50", 0.1f, 50f, true).OnSatisfied, chime.PlaySuccess);
                    Wire.Call(AtLeast("At 100", 0.4f, 100f, true).OnSatisfied, chime.PlaySuccess);

                    // The "done" light: a gate WITHOUT Fire Once, so it goes off again and late joiners see it
                    var done = ctx.Light("Done light", ctx.OnTop(1.1f, 0.55f, 0.3f), Green, size: 0.1f);
                    ctx.Caption(done.transform, "Done");
                    var doneGate = AtLeast("Done", 0.7f, 100f, false);
                    Wire.SetActive(doneGate.OnSatisfied, done, true);
                    Wire.SetActive(doneGate.OnUnsatisfied, done, false);

                    var reset = ctx.Button("Reset", ctx.OnTop(ctx.Width * 0.5f - 0.07f, 0.08f), InteractiveButtonMode.Button, new Color(0.55f, 0.55f, 0.6f), "Reset");
                    Wire.Call(reset.OnClicked, area.ResetAll);
                },
            };
            // One Reset per exhibit: the checks build on each other
            progressBar.Check("nothing placed: 0 %")
                // The Ordered Reset's grace runs after the run's Reset press
                .Do(Who.A, "wait", null, "2")
                .Expect(Who.Everyone, "Percent", "text:0 %")
                .Expect(Who.Everyone, "Done light", "off")
                .Expect(Who.Everyone, "Bar", "feedback:0/0");
            progressBar.Check("two parts placed")
                .Do(Who.A, "snap", "Parts/Slot 1", "Part 1", 0.6f)
                .Do(Who.B, "snap", "Parts/Slot 2", "Part 2", 0.6f)
                .Expect(Who.Everyone, "Percent", "text:29 %")
                .Expect(Who.Everyone, "Bar", "feedback:0/0");
            progressBar.Check("four parts: past half, one chime")
                .Do(Who.A, "snap", "Parts/Slot 3", "Part 3", 0.6f)
                .Do(Who.B, "snap", "Parts/Slot 4", "Part 4", 0.6f)
                .Expect(Who.Everyone, "Percent", "text:57 %")
                .Expect(Who.Everyone, "Bar", "feedback:1/0", 3f)
                .Expect(Who.Everyone, "Done light", "off");
            progressBar.Check("a part out lowers the bar, the chime does not repeat")
                .Do(Who.B, "unsnap", "Parts/Slot 4", null, 0.6f)
                .Expect(Who.Everyone, "Percent", "text:43 %")
                .Do(Who.A, "snap", "Parts/Slot 4", "Part 4", 0.6f)
                .Expect(Who.Everyone, "Percent", "text:57 %")
                .Do(Who.A, "wait", null, "0.5")
                .Expect(Who.Everyone, "Bar", "feedback:1/0");
            progressBar.Check("the checks in order: 100 %, a chime, done")
                .Do(Who.A, "press", "Check 1")
                .Expect(Who.Everyone, "Percent", "text:71 %")
                .Do(Who.B, "press", "Check 2")
                .Expect(Who.Everyone, "Percent", "text:86 %")
                .Do(Who.A, "press", "Check 3")
                .Expect(Who.Everyone, "Percent", "text:100 %")
                .Expect(Who.Everyone, "Done light", "on")
                .Expect(Who.Everyone, "Bar", "feedback:2/0", 3f);
            progressBar.Check("a part out: done goes off; back in: on again, no chime")
                .Do(Who.B, "unsnap", "Parts/Slot 1", null, 0.6f)
                .Expect(Who.Everyone, "Percent", "text:86 %")
                .Expect(Who.Everyone, "Done light", "off")
                .Do(Who.A, "snap", "Parts/Slot 1", "Part 1", 0.6f)
                .Expect(Who.Everyone, "Percent", "text:100 %")
                .Expect(Who.Everyone, "Done light", "on")
                .Do(Who.A, "wait", null, "0.5")
                .Expect(Who.Everyone, "Bar", "feedback:2/0");
            progressBar.Check("reset: 0 %, parts out, checks off")
                .Do(Who.A, "press", "Reset", seconds: 1.5f)
                .Expect(Who.Everyone, "Percent", "text:0 %", 4f)
                .Expect(Who.Everyone, "Done light", "off", 4f)
                .Expect(Who.Everyone, "Parts/Slot 1", "snapped:none")
                .Expect(Who.Everyone, "Bar", "feedback:0/0");
            // Left standing for the late-join run: 100 % and the Done light on (the Fire Once gates inherit "fired")
            progressBar.Check("after the reset both chimes play again")
                .Do(Who.A, "wait", null, "3")
                .Do(Who.A, "snap", "Parts/Slot 1", "Part 1", 0.6f)
                .Do(Who.B, "snap", "Parts/Slot 2", "Part 2", 0.6f)
                .Do(Who.A, "snap", "Parts/Slot 3", "Part 3", 0.6f)
                .Do(Who.B, "snap", "Parts/Slot 4", "Part 4", 0.6f)
                .Expect(Who.Everyone, "Percent", "text:57 %")
                .Expect(Who.Everyone, "Bar", "feedback:1/0", 3f)
                .Do(Who.A, "press", "Check 1")
                .Do(Who.B, "press", "Check 2")
                .Do(Who.A, "press", "Check 3")
                .Expect(Who.Everyone, "Percent", "text:100 %")
                .Expect(Who.Everyone, "Done light", "on")
                .Expect(Who.Everyone, "Bar", "feedback:2/0", 3f);
            yield return progressBar;
        }

        /// <summary>
        /// The progress bar's Animator: a 1D blend tree on the float "fill" between an empty bar (0) and a full one
        /// (100), so the formula's percentage drives it directly.
        /// </summary>
        private static RuntimeAnimatorController _qcBarController(string fillName)
        {
            var folder = ShowroomKit.GeneratedDir + "/Animation";
            System.IO.Directory.CreateDirectory(folder);
            var path = folder + "/ProgressBar.controller";
            AssetDatabase.DeleteAsset(path);

            // The fill grows from the frame's left edge: scale 0 → 0.8, centre -0.4 → 0
            AnimationClip Clip(string name, float scaleX, float positionX)
            {
                var clipPath = folder + "/ProgressBar_" + name + ".anim";
                AssetDatabase.DeleteAsset(clipPath);
                var clip = new AnimationClip { name = name };
                clip.SetCurve(fillName, typeof(Transform), "m_LocalScale.x", AnimationCurve.Constant(0f, 1f, scaleX));
                clip.SetCurve(fillName, typeof(Transform), "m_LocalScale.y", AnimationCurve.Constant(0f, 1f, 0.06f));
                clip.SetCurve(fillName, typeof(Transform), "m_LocalScale.z", AnimationCurve.Constant(0f, 1f, 0.02f));
                clip.SetCurve(fillName, typeof(Transform), "m_LocalPosition.x", AnimationCurve.Constant(0f, 1f, positionX));
                clip.SetCurve(fillName, typeof(Transform), "m_LocalPosition.y", AnimationCurve.Constant(0f, 1f, 0f));
                clip.SetCurve(fillName, typeof(Transform), "m_LocalPosition.z", AnimationCurve.Constant(0f, 1f, -0.005f));
                AssetDatabase.CreateAsset(clip, clipPath);
                return clip;
            }

            var empty = Clip("Empty", 0.001f, -0.4f);
            var full = Clip("Full", 0.8f, 0f);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("fill", AnimatorControllerParameterType.Float);
            var state = controller.CreateBlendTreeInController("Fill", out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "fill";
            tree.useAutomaticThresholds = false;
            tree.AddChild(empty, 0f);
            tree.AddChild(full, 100f);
            controller.layers[0].stateMachine.defaultState = state;
            EditorUtility.SetDirty(tree);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }
    }
}
