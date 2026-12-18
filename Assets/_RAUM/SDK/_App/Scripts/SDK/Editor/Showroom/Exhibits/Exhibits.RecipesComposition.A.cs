using System.Collections.Generic;
using Raum.Sdk;
using UnityEngine;

namespace RaumSdkTest.Showroom
{
    /// <summary>Composed stations: a quiz per person with a team score, a timed tournament in rounds.</summary>
    public static partial class ShowroomCatalog
    {
        [ShowroomZone(ShowroomZone.PeopleAndRoles)]
        private static IEnumerable<ExhibitSpec> RecipesQuizTeams()
        {
            // --- 7.21 A quiz each person answers alone, a team score and a ranking
            var quiz = new ExhibitSpec
            {
                Id = "quiz-teams",
                Title = "A quiz everyone answers alone, with a team score",
                Try = "Join red or blue. Press Start, answer the three questions, press Done.",
                Expect = "Only you see your answers. Done shows \"You: 2 of 3\"; the board adds up each team's correct answers. Next group empties the board.",
                BuiltWith = "Player Badges red / blue (Group quiz-team: the Showroom shares a group across exhibits) + join / leave buttons as in the team race · Record Store 'Quiz' (One Per Person, Max Records 40) · Synced Selectors A1-A3 (Networked off, Save With Session off, Start Selection -1, Button-mode options with Networked off, Active When Selected = the mark) · Group Value 'Correct' (0-3, Integer, Who Set A Value, no badge) · Value Formula 'Score' (On Call, Target Correct, Round 0: (a1 = 2) + (a2 = 0) + (a3 = 1)) · Start (Networked off) → Begin; On Local Attempt Started → A1-A3 Deselect · Done (Networked off) → Score Evaluate, Quiz RecordValue(Correct), Quiz Complete · Interaction Scope on the answers and Done: Event Gate 'MyQuizOpen' (This person's attempt is running), Reach This Person; its On Satisfied / On Unsatisfied → the Your quiz light · Value Display You ← Correct On Mine Changed · Group Ranking 'Board' (Teams, Sum, Best First) · Group Ranking 'Top' (Persons, You Only, Hide Zero, Max Rows 5) · Role Visibility 'Trainer': Record Table (All, Names, Rounds Current: Person, Correct, Status) + Next group (Networked) → Correct ResetAll, Quiz StartNewRound",
                ManualCheck = "the trainer's table shows the players' names (the check reads only the numbers); a guest does not see the trainer's table and button",
                Footprint = ExhibitFootprint.Wide,
                LocalIndicators = { "Join", "Leave", "Answers", "You", "Top", "Your quiz light" },
                Build = ctx =>
                {
                    // 1 Teams: two badges of one group, join / leave as in 7.20
                    var red = ctx.Badge("Red badge", "red", 0, "quiz-team");
                    var blue = ctx.Badge("Blue badge", "blue", 0, "quiz-team");
                    var join = ctx.Group("Join", Vector3.zero);
                    var joinVisibility = ctx.Add<BadgeVisibility>(join.gameObject);
                    joinVisibility.badges = new[] { red, blue };
                    joinVisibility.visibleFor = BadgeAudience.EveryoneElse;
                    joinVisibility.whenNotAllowed = HideMode.DeactivateChildren;
                    Wire.Call(ctx.Button("Join red", ctx.OnTop(-1.45f, 0.12f), InteractiveButtonMode.Button, Red, "Join red", join).OnClicked, red.GiveToMe);
                    Wire.Call(ctx.Button("Join blue", ctx.OnTop(-1.28f, 0.12f), InteractiveButtonMode.Button, Blue, "Join blue", join).OnClicked, blue.GiveToMe);
                    var leave = ctx.Group("Leave", Vector3.zero);
                    var leaveVisibility = ctx.Add<BadgeVisibility>(leave.gameObject);
                    leaveVisibility.badges = new[] { red, blue };
                    leaveVisibility.visibleFor = BadgeAudience.Holders;
                    leaveVisibility.whenNotAllowed = HideMode.DeactivateChildren;
                    var leaveButton = ctx.Button("Leave team", ctx.OnTop(-1.1f, 0.12f), InteractiveButtonMode.Button, White, "Leave team", leave);
                    Wire.Call(leaveButton.OnClicked, red.TakeFromMe);
                    Wire.Call(leaveButton.OnClicked, blue.TakeFromMe);

                    // 2 The store: one attempt per person
                    var store = _trainingStore(ctx, "Quiz", 40);
                    store.concurrentAttempts = RecordStoreConcurrency.OnePerPerson;

                    // 6 Answer only during the own quiz: a "this person" gate behind a scope (Start stays outside)
                    var openObject = ctx.Group("MyQuizOpen", ctx.OnTop(-0.85f, 0.85f));
                    var open = ctx.Add<EventGate>(openObject.gameObject);
                    open.inputs = new[] { "My attempt running" };
                    open.sources = new[] { new EventGateSource { component = store, state = EventGateSourceState.MyAttemptRunning } };
                    open.mode = EventGateMode.AllOf;
                    var openLight = ctx.Light("Your quiz light", ctx.OnTop(-0.85f, 0.32f, 0.08f), Green, size: 0.05f);
                    ctx.Caption(openLight.transform, "Your quiz");
                    Wire.SetActive(open.OnSatisfied, openLight, true);
                    Wire.SetActive(open.OnUnsatisfied, openLight, false);

                    var answers = ctx.Group("Answers", Vector3.zero);
                    var scope = ctx.Add<InteractionScope>(answers.gameObject);
                    scope.conditions = new[]
                    {
                        new ScopeCondition { kind = ScopeConditionKind.EventGateSatisfied, eventGate = open, reach = ScopeConditionReach.ThisPerson },
                    };

                    // 3 Answers per person: a selector per question, Networked off, nothing chosen at start
                    SyncedSelector Question(string name, float x, string text, Color color)
                    {
                        var holder = ctx.Group(name, Vector3.zero, answers);
                        var selector = ctx.Add<SyncedSelector>(holder.gameObject);
                        var options = new List<SelectorOption>();
                        for (var i = 0; i < 3; i++)
                        {
                            var letter = "ABC"[i].ToString();
                            var button = ctx.Button(name + " " + letter, ctx.OnTop(x + i * 0.12f, 0.12f), InteractiveButtonMode.Button, color, letter, holder);
                            button.networked = false;
                            var mark = ctx.Light(name + " " + letter + " mark", ctx.OnTop(x + i * 0.12f, 0.3f, 0.06f), color, size: 0.04f, parent: holder);
                            var option = new SelectorOption { label = letter, button = button, activeWhenSelected = new[] { mark } };
                            ShowroomKit.InitEvents(option);
                            options.Add(option);
                        }

                        selector.options = options.ToArray();
                        selector.networked = false;
                        selector.saveWithSession = false;
                        selector.startSelection = -1;
                        // Readable from the visitor spot (was 0.0035: unreadable), one colour per question so the nine buttons group
                        ctx.Text(name + " question", ctx.OnTop(x + 0.12f, 0.42f, 0.2f), text, 0.0055f);
                        return selector;
                    }

                    var a1 = Question("A1", -0.6f, "1: 3 x 3 = ?\nA 6   B 8   C 9", new Color(0.2f, 0.7f, 0.75f));
                    var a2 = Question("A2", -0.15f, "2: Capital of Italy?\nA Rome  B Paris  C Oslo", new Color(0.65f, 0.4f, 0.95f));
                    var a3 = Question("A3", 0.3f, "3: Sky colour?\nA green  B blue  C red", new Color(0.95f, 0.6f, 0.2f));

                    // 4 The count: a Group Value per person, written by an On Call formula
                    var correctObject = ctx.Group("Correct", ctx.OnTop(-0.4f, 0.85f));
                    var correct = ctx.Add<GroupValue>(correctObject.gameObject);
                    correct.startValue = 0f;
                    correct.min = 0f;
                    correct.max = 3f;
                    correct.step = 1f;
                    correct.integer = true;
                    correct.whoCounts = GroupValueWhoCounts.WhoSetAValue;
                    correct.keepWhenLeft = false;
                    correct.saveWithSession = false;

                    var score = ctx.Formula("Score", ctx.OnTop(-0.2f, 0.85f), "(a1 = 2) + (a2 = 0) + (a3 = 1)",
                        ("a1", a1, FormulaSourceMember.SelectorIndex),
                        ("a2", a2, FormulaSourceMember.SelectorIndex),
                        ("a3", a3, FormulaSourceMember.SelectorIndex));
                    score.mode = ValueFormulaMode.OnCall;
                    score.target = correct;
                    score.roundDigits = 0;

                    // 5 Start and Done, both Networked off: each press acts on the presser's device only
                    var start = ctx.Button("Start", ctx.OnTop(-0.85f, 0.12f), InteractiveButtonMode.Button, Green, "Start");
                    start.networked = false;
                    Wire.Call(start.OnClicked, store.Begin);
                    Wire.Call(store.OnLocalAttemptStarted, a1.Deselect);
                    Wire.Call(store.OnLocalAttemptStarted, a2.Deselect);
                    Wire.Call(store.OnLocalAttemptStarted, a3.Deselect);
                    var done = ctx.Button("Done", ctx.OnTop(0.78f, 0.12f), InteractiveButtonMode.Button, Warm, "Done", answers);
                    done.networked = false;
                    Wire.Call(done.OnClicked, score.Evaluate);
                    Wire.Call(done.OnClicked, store.RecordValue, correct);
                    Wire.Call(done.OnClicked, store.Complete);

                    // 7 My result: on each device for its own person
                    var you = ctx.Text("You", ctx.OnTop(-1.2f, 0.45f, 0.15f), "You: 0 of 3", 0.008f);
                    var youDisplay = ctx.Add<ValueDisplay>(you.gameObject);
                    youDisplay.prefix = "You: ";
                    youDisplay.suffix = " of 3";
                    Wire.Text(youDisplay.OnTextChanged, you);
                    Wire.Call<float>(correct.OnMineChanged, youDisplay.SetNumber);

                    // 8 The team board and the top players
                    var boardText = ctx.Text("Board", ctx.OnTop(-1.2f, 0.8f, 0.15f), "", 0.01f);
                    var board = ctx.Add<GroupRanking>(boardText.gameObject);
                    board.groupValue = correct;
                    board.rows = GroupRankingRows.Teams;
                    board.teams = new[]
                    {
                        new GroupRankingTeam { badge = red, label = "Red" },
                        new GroupRankingTeam { badge = blue, label = "Blue" },
                    };
                    board.teamValue = GroupRankingMeasure.Sum;
                    board.order = GroupRankingOrder.BestFirst;
                    board.noRowsText = "No answers yet";
                    Wire.Text(board.OnTextChanged, boardText);
                    ctx.Text("Board label", ctx.OnTop(-1.2f, 0.8f, 0.3f), "Teams", 0.005f);

                    var topText = ctx.Text("Top", ctx.OnTop(0.15f, 0.8f, 0.15f), "", 0.008f);
                    var top = ctx.Add<GroupRanking>(topText.gameObject);
                    top.groupValue = correct;
                    top.rows = GroupRankingRows.Persons;
                    top.person = RecordTablePerson.YouOnly;
                    top.hideZero = true;
                    top.maxRows = 5;
                    top.noRowsText = "-";
                    Wire.Text(top.OnTextChanged, topText);
                    ctx.Text("Top label", ctx.OnTop(0.15f, 0.8f, 0.3f), "Top players", 0.005f);

                    // 9 The trainer: the table and the next-group button below a Role Visibility
                    var trainer = ctx.Group("Trainer", Vector3.zero);
                    var roles = ctx.Add<RoleVisibility>(trainer.gameObject);
                    roles.visibleForRoles = Presenters;
                    var table = _trainingTable(ctx, store, ctx.OnTop(1.05f, 0.8f, 0.25f), new[]
                    {
                        new RecordTableColumn { show = RecordTableColumnKind.Person, header = "Who" },
                        new RecordTableColumn { show = RecordTableColumnKind.Value, key = "Correct", header = "Correct" },
                        new RecordTableColumn { show = RecordTableColumnKind.Status, header = "Status" },
                    });
                    table.transform.SetParent(trainer, true);
                    table.rows = RecordTableRows.All;
                    table.person = RecordTablePerson.Names;
                    table.rounds = RecordTableRounds.Current;
                    var nextGroup = ctx.Button("Next group", ctx.OnTop(1.2f, 0.12f), InteractiveButtonMode.Button, Red, "Next group", trainer);
                    Wire.Call(nextGroup.OnClicked, correct.ResetAll);
                    Wire.Call(nextGroup.OnClicked, store.StartNewRound);
                },
            };
            // The Reset runs once per exhibit, so the checks build on each other
            quiz.Check("two of three right")
                .Do(Who.A, "press", "Join/Join red")
                .Do(Who.A, "press", "Start")
                .Expect(Who.A, "Your quiz light", "on", 3f)
                .Do(Who.A, "press", "Answers/A1/A1 C")
                .Do(Who.A, "press", "Answers/A2/A2 A")
                .Do(Who.A, "press", "Answers/A3/A3 A")
                .Expect(Who.A, "Answers/A1/A1 C mark", "on")
                .Expect(Who.A, "Answers/A3/A3 A mark", "on")
                .Do(Who.A, "press", "Answers/Done")
                .Expect(Who.A, "You", "text:You: 2 of 3", 3f)
                .Expect(Who.Everyone, "Board", "text:1. Red  2", 3f)
                .Expect(Who.Everyone, "Trainer/Results/Table", "text:2   done", 3f)
                .Expect(Who.A, "Top", "text:1. You  2", 3f);
            quiz.Check("answers locked without an open quiz")
                .Expect(Who.A, "Your quiz light", "off", 3f)
                .Do(Who.A, "press", "Answers/A2/A2 B")
                .Do(Who.A, "wait", null, "0.5")
                .Expect(Who.A, "Answers/A2/A2 B mark", "off")
                .Expect(Who.A, "Answers/A2/A2 A mark", "on");
            quiz.Check("start again clears the answers, the board counts the latest Done")
                .Do(Who.A, "press", "Start")
                .Expect(Who.A, "Your quiz light", "on", 3f)
                .Expect(Who.A, "Answers/A1/A1 C mark", "off", 3f)
                .Expect(Who.A, "Answers/A2/A2 A mark", "off")
                .Do(Who.A, "press", "Answers/A1/A1 C")
                .Do(Who.A, "press", "Answers/A2/A2 A")
                .Do(Who.A, "press", "Answers/A3/A3 B")
                .Do(Who.A, "press", "Answers/Done")
                .Expect(Who.A, "You", "text:You: 3 of 3", 3f)
                .Expect(Who.Everyone, "Board", "text:1. Red  3", 3f)
                .Expect(Who.Everyone, "Trainer/Results/Table", "text:3   done", 3f)
                .Expect(Who.Everyone, "Trainer/Results/Table", "text:2   done");
            quiz.Check("each person answers alone, the teams are ranked").OnlyWithTwo()
                .Do(Who.B, "press", "Join/Join blue")
                .Do(Who.B, "press", "Start")
                .Expect(Who.B, "Your quiz light", "on", 3f)
                .Do(Who.B, "press", "Answers/A1/A1 C")
                .Do(Who.B, "press", "Answers/A2/A2 B")
                .Expect(Who.B, "Answers/A2/A2 B mark", "on")
                .Expect(Who.A, "Answers/A2/A2 B mark", "off")
                .Expect(Who.A, "Answers/A2/A2 A mark", "on")
                .Do(Who.B, "press", "Answers/Done")
                .Expect(Who.B, "You", "text:You: 1 of 3", 3f)
                .Expect(Who.A, "You", "text:You: 3 of 3")
                .Expect(Who.Everyone, "Board", "text:1. Red  3", 3f)
                .Expect(Who.Everyone, "Board", "text:2. Blue  1", 3f)
                .Expect(Who.A, "Top", "text:1. You  3", 3f)
                .Expect(Who.B, "Top", "text:2. You  1", 3f)
                .Expect(Who.Everyone, "Trainer/Results/Table", "text:1   done", 3f);
            quiz.Check("next group empties the board and the table")
                .Do(Who.A, "press", "Trainer/Next group")
                .Expect(Who.Everyone, "Board", "text:No answers yet", 3f)
                .Expect(Who.Everyone, "Trainer/Results/Table", "text:No results yet", 3f)
                .Expect(Who.A, "You", "text:You: 0 of 3", 3f);
            // Left standing for the late-join run: one finished quiz in the new group, red 1
            quiz.Check("the next group plays")
                .Do(Who.A, "press", "Start")
                .Expect(Who.A, "Your quiz light", "on", 3f)
                .Do(Who.A, "press", "Answers/A1/A1 C")
                .Do(Who.A, "press", "Answers/Done")
                .Expect(Who.A, "You", "text:You: 1 of 3", 3f)
                .Expect(Who.Everyone, "Board", "text:1. Red  1", 3f)
                .Expect(Who.Everyone, "Trainer/Results/Table", "text:1   done", 3f)
                .Expect(Who.Everyone, "Trainer/Results/Table", "notext:3   done");
            yield return quiz;
        }

        [ShowroomZone(ShowroomZone.TrainingAndResults)]
        private static IEnumerable<ExhibitSpec> RecipesTournamentRounds()
        {
            // --- 7.22 A timed tournament in rounds
            var tournament = new ExhibitSpec
            {
                Id = "tournament-rounds",
                Title = "A timed tournament in rounds",
                Try = "Press New round, Join, then Go. Press +1 as often as you can until the time is up.",
                Expect = "+1 counts only after Go and only for players who joined. At 0 the points are stored: This round and Best rank the players; the sign shows the round number.",
                BuiltWith = "Record Store 'Tournament' (One Per Person, Max Records 60) · Group Value 'Points' (0-999, Integer, Who Set A Value) ← +1 (Networked off) AddMine(1) · Synced Timer 'RoundClock' (Countdown 8 s instead of 90, Save With Session off) + Timer Display · Role Visibility 'Trainer': New round → StartNewRound, Points ResetAll, RoundClock ResetTimer; Go → StartTimer; End round → AbortAll · Join (Networked off) → Begin, below an Interaction Scope: gate 'ClockRunning' (RoundClock Running), condition inverted · +1 below an Interaction Scope: gate 'MyRoundLive' (All Of: This person's attempt is running, RoundClock Running), Reach This Person · RoundClock On Completed → RecordValue(Points), Complete · Value Display Round ← On Round Changed · Record Tables This round (Rounds Current) and Best (Best Per Person, Show My Row When Cut), both Highest Value First by Points, Completed Only · Group Ranking 'Live' (Persons, Hide Zero, Max Rows 5) · On Local Attempt Started / Completed / Aborted → the In the round light",
                ManualCheck = "a player whose headset sleeps at the time-out keeps a running round: End round ends it; many players at once fill the tables a second or two after 0",
                Footprint = ExhibitFootprint.Wide,
                LocalIndicators = { "In the round light", "Live", "This round", "Best" },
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

                    // 3 The clock (shortened for the Showroom)
                    var clockObject = ctx.Group("Round clock", ctx.OnTop(-0.6f, 0.5f, 0.2f));
                    ctx.Shape("Frame", PrimitiveType.Cube, new Vector3(0f, 0f, 0.012f), new Vector3(0.3f, 0.14f, 0.02f), new Color(0.1f, 0.1f, 0.12f), clockObject);
                    var clock = ctx.Add<SyncedTimer>(clockObject.gameObject);
                    clock.mode = SyncedTimerMode.Countdown;
                    clock.duration = 8f;
                    clock.saveWithSession = false;
                    var clockDisplay = ctx.Add<TimerDisplay>(clockObject.gameObject);
                    clockDisplay.timer = clock;
                    clockDisplay.show = TimerDisplayValue.Remaining;
                    clockDisplay.format = TimerDisplayFormat.Seconds;
                    Wire.Text(clockDisplay.OnTextChanged, ctx.Text("Seconds", Vector3.zero, "8", 0.012f, clockObject));

                    // 4 The trainer's buttons (Networked) below a Role Visibility
                    var trainer = ctx.Group("Trainer", Vector3.zero);
                    var roles = ctx.Add<RoleVisibility>(trainer.gameObject);
                    roles.visibleForRoles = Presenters;
                    var newRound = ctx.Button("New round", ctx.OnTop(0.2f, 0.12f), InteractiveButtonMode.Button, Red, "New round", trainer);
                    Wire.Call(newRound.OnClicked, store.StartNewRound);
                    Wire.Call(newRound.OnClicked, points.ResetAll);
                    Wire.Call(newRound.OnClicked, clock.ResetTimer);
                    var go = ctx.Button("Go", ctx.OnTop(0.45f, 0.12f), InteractiveButtonMode.Button, Green, "Go", trainer);
                    Wire.Call(go.OnClicked, clock.StartTimer);
                    var endRound = ctx.Button("End round", ctx.OnTop(0.7f, 0.12f), InteractiveButtonMode.Button, White, "End round", trainer);
                    Wire.Call(endRound.OnClicked, store.AbortAll);
                    ctx.Text("Trainer label", ctx.OnTop(0.45f, 0.3f, 0.1f), "Trainer", 0.005f);

                    // 5 Joining: Networked off, locked while the clock runs
                    var runningObject = ctx.Group("ClockRunning", ctx.OnTop(-1.0f, 0.85f));
                    var running = ctx.Add<EventGate>(runningObject.gameObject);
                    running.inputs = new[] { "Clock running" };
                    running.sources = new[] { new EventGateSource { component = clock, state = EventGateSourceState.TimerRunning } };
                    running.mode = EventGateMode.AllOf;
                    var joining = ctx.Group("Joining", Vector3.zero);
                    var joinScope = ctx.Add<InteractionScope>(joining.gameObject);
                    joinScope.conditions = new[]
                    {
                        new ScopeCondition { kind = ScopeConditionKind.EventGateSatisfied, eventGate = running, invert = true },
                    };
                    var join = ctx.Button("Join", ctx.OnTop(-1.45f, 0.12f), InteractiveButtonMode.Button, Blue, "Join", joining);
                    join.networked = false;
                    Wire.Call(join.OnClicked, store.Begin);

                    // 6 Play only in the own round while the clock runs
                    var liveObject = ctx.Group("MyRoundLive", ctx.OnTop(-0.8f, 0.85f));
                    var live = ctx.Add<EventGate>(liveObject.gameObject);
                    live.inputs = new[] { "My attempt running", "Clock running" };
                    live.sources = new[]
                    {
                        new EventGateSource { component = store, state = EventGateSourceState.MyAttemptRunning },
                        new EventGateSource { component = clock, state = EventGateSourceState.TimerRunning },
                    };
                    live.mode = EventGateMode.AllOf;
                    var play = ctx.Group("Play", Vector3.zero);
                    var playScope = ctx.Add<InteractionScope>(play.gameObject);
                    playScope.conditions = new[]
                    {
                        new ScopeCondition { kind = ScopeConditionKind.EventGateSatisfied, eventGate = live, reach = ScopeConditionReach.ThisPerson },
                    };
                    var plus = ctx.Button("+1", ctx.OnTop(-1.15f, 0.12f), InteractiveButtonMode.Button, Warm, "+1", play);
                    plus.networked = false;
                    Wire.Call(plus.OnClicked, points.AddMine, 1f);

                    // This person's round (a helper for the visitor, not part of the recipe)
                    var inRound = ctx.Light("In the round light", ctx.OnTop(-1.45f, 0.35f, 0.1f), Green, size: 0.05f);
                    ctx.Caption(inRound.transform, "You are in");
                    Wire.SetActive(store.OnLocalAttemptStarted, inRound, true);
                    Wire.SetActive(store.OnLocalAttemptCompleted, inRound, false);
                    Wire.SetActive(store.OnLocalAttemptAborted, inRound, false);

                    // 7 Time's up: every device stores and completes its own person's attempt
                    Wire.Call(clock.OnCompleted, store.RecordValue, points);
                    Wire.Call(clock.OnCompleted, store.Complete);

                    // 8 "Round N"
                    var roundObject = ctx.Group("Round display", ctx.OnTop(-0.6f, 0.5f, 0.38f));
                    var roundDisplay = ctx.Add<ValueDisplay>(roundObject.gameObject);
                    roundDisplay.prefix = "Round ";
                    Wire.Call(store.OnRoundChanged, roundDisplay.SetNumber);
                    Wire.Text(roundDisplay.OnTextChanged, ctx.Text("Round", Vector3.zero, "Round 0", 0.008f, roundObject));

                    // 9 The tables, and the live order during the round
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
            // The Reset runs once per exhibit (round 0, no records), so the checks build on each other. The clock runs
            // 8 s: the presses after Go take about 2 s, the waits leave the rest (one wait step stays below the 5 s eval limit)
            tournament.Check("round 1: join, go, score, time is up")
                .Do(Who.A, "press", "Trainer/New round")
                .Expect(Who.Everyone, "Round display/Round", "text:Round 1", 3f)
                .Do(Who.A, "press", "Joining/Join")
                .Expect(Who.A, "In the round light", "on", 3f)
                .Do(Who.A, "press", "Play/+1")
                .Do(Who.A, "wait", null, "0.5")
                .Expect(Who.Everyone, "Live", "text:No points yet")
                .Do(Who.A, "press", "Trainer/Go")
                .Do(Who.A, "wait", null, "0.5")
                .Do(Who.A, "press", "Play/+1").Do(Who.A, "press", "Play/+1").Do(Who.A, "press", "Play/+1")
                .Expect(Who.A, "Live", "text:1. You  3", 3f)
                .Do(Who.A, "wait", null, "3.5").Do(Who.A, "wait", null, "3.5")
                .Expect(Who.Everyone, "Round clock/Seconds", "text:0", 3f)
                .Expect(Who.A, "This round/Table", "text:1   You   3", 4f)
                .Expect(Who.A, "Best/Table", "text:1   You   3", 3f)
                .Expect(Who.A, "In the round light", "off", 3f)
                .Expect(Who.B, "This round/Table", "text:1   -   3", 3f);
            tournament.Check("a new round starts empty, the best stays")
                .Do(Who.A, "press", "Trainer/New round")
                .Expect(Who.Everyone, "Round display/Round", "text:Round 2", 3f)
                .Expect(Who.Everyone, "This round/Table", "text:No results yet", 3f)
                .Expect(Who.Everyone, "Live", "text:No points yet", 3f)
                .Expect(Who.Everyone, "Round clock/Seconds", "text:8", 3f)
                .Expect(Who.A, "Best/Table", "text:1   You   3");
            tournament.Check("end round ends a joined round without points")
                .Do(Who.A, "press", "Joining/Join")
                .Expect(Who.A, "In the round light", "on", 3f)
                .Do(Who.A, "press", "Trainer/End round")
                .Expect(Who.A, "In the round light", "off", 3f)
                .Expect(Who.Everyone, "This round/Table", "text:No results yet");
            tournament.Check("join locks while the clock runs, a lower score keeps the best")
                .Do(Who.A, "press", "Joining/Join")
                .Expect(Who.A, "In the round light", "on", 3f)
                .Do(Who.A, "press", "Trainer/Go")
                .Do(Who.A, "wait", null, "0.5")
                .Do(Who.B, "press", "Joining/Join")
                .Do(Who.A, "press", "Play/+1")
                .Do(Who.A, "wait", null, "3.5").Do(Who.A, "wait", null, "3.5").Do(Who.A, "wait", null, "1")
                .Expect(Who.A, "This round/Table", "text:1   You   1", 4f)
                .Expect(Who.A, "Best/Table", "text:1   You   3", 3f)
                .Expect(Who.A, "Best/Table", "notext:You   1")
                .Expect(Who.B, "This round/Table", "notext:You")
                .Expect(Who.B, "In the round light", "off");
            // Left standing for the late-join run: round 3 with two players (alone: round 2 with one)
            tournament.Check("two players in one round").OnlyWithTwo()
                .Do(Who.A, "press", "Trainer/New round")
                .Expect(Who.Everyone, "Round display/Round", "text:Round 3", 3f)
                .Do(Who.A, "press", "Joining/Join")
                .Do(Who.B, "press", "Joining/Join")
                .Expect(Who.A, "In the round light", "on", 3f)
                .Expect(Who.B, "In the round light", "on", 3f)
                .Do(Who.A, "press", "Trainer/Go")
                .Do(Who.A, "wait", null, "0.5")
                .Do(Who.A, "press", "Play/+1")
                .Do(Who.B, "press", "Play/+1").Do(Who.B, "press", "Play/+1")
                .Expect(Who.B, "Live", "text:1. You  2", 3f)
                .Expect(Who.A, "Live", "text:2. You  1", 3f)
                .Do(Who.A, "wait", null, "3").Do(Who.A, "wait", null, "3")
                .Expect(Who.A, "This round/Table", "text:2   You   1", 4f)
                .Expect(Who.B, "This round/Table", "text:1   You   2", 4f)
                .Expect(Who.A, "Best/Table", "text:1   You   3", 3f)
                .Expect(Who.B, "Best/Table", "text:2   You   2", 3f)
                .Expect(Who.Everyone, "In the round light", "off", 3f);
            yield return tournament;
        }
    }
}
