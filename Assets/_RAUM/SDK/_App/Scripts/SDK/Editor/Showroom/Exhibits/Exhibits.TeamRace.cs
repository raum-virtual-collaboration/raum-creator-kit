using System.Collections.Generic;
using Raum.Sdk;
using UnityEngine;

namespace RaumSdkTest.Showroom
{
    /// <summary>The team race: per-person points, a Group Ranking of the teams, first team to 5 wins.</summary>
    public static partial class ShowroomCatalog
    {
        [ShowroomZone(ShowroomZone.PeopleAndRoles)]
        private static IEnumerable<ExhibitSpec> RecipesTeamRace()
        {
            // --- 7.20 A team race: your points, your team's score
            var race = new ExhibitSpec
            {
                Id = "team-race",
                Title = "A team race: your points, your team's score",
                Try = "Join red or blue, press +1. Switch teams. First team at 5 wins; Reset to start over.",
                Expect = "Your points count for the team you hold now; the board ranks the teams, the leader's light is on, a tie lights Tie; at 5 the winner shows and +1 locks.",
                BuiltWith = "Player Badges red / blue (Group team) · ONE +1 button (Networked) below an Interaction Scope (Badges red, blue; neither win gate) → Group Value 'Points' AddMine(1) · Group Ranking 'Board' (Teams, Sum, Best First) → text, per team On Leading → light, On Tie → light · per team Event Gate (Fire Once, All Of: Leader is team n + Top value at least 5) → Synced Selector 'Winner' · Group Ranking 'Players' (Persons, You Only, Hide Zero) · Reset Area (Ordered Reset, Keep Player Badges). The Red / Blue lights show who LEADS, not who holds a badge.",
                Footprint = ExhibitFootprint.Wide,
                HasReset = false,
                LocalIndicators = { "Join", "Leave", "Players" },
                Build = ctx =>
                {
                    // 1 Station root: a reset that keeps the teams and waits for the new epoch before the gates decide
                    var area = ctx.Add<ResetArea>(ctx.Root.gameObject);
                    area.keepPlayerBadges = true;
                    area.orderedReset = true;

                    // 2 Teams: two badges of one group
                    var red = ctx.Badge("Red badge", "red", 0, "team");
                    var blue = ctx.Badge("Blue badge", "blue", 0, "team");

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

                    // 3 The winner panel: option 1 red, option 2 blue
                    var winnerObject = ctx.Group("Winner", ctx.OnTop(0.0f, 0.7f, 0.35f));
                    ctx.Shape("Frame", PrimitiveType.Cube, new Vector3(0f, 0f, 0.012f), new Vector3(0.7f, 0.18f, 0.02f), new Color(0.1f, 0.1f, 0.12f), winnerObject);
                    var winner = ctx.Add<SyncedSelector>(winnerObject.gameObject);
                    var none = new SelectorOption { label = "Nobody yet" };
                    ShowroomKit.InitEvents(none);
                    var redWins = new SelectorOption { label = "Red wins", activeWhenSelected = new[] { ctx.Text("Red wins", new Vector3(0f, 0f, -0.015f), "RED WINS", 0.012f, winnerObject).gameObject } };
                    ShowroomKit.InitEvents(redWins);
                    var blueWins = new SelectorOption { label = "Blue wins", activeWhenSelected = new[] { ctx.Text("Blue wins", new Vector3(0f, 0f, -0.015f), "BLUE WINS", 0.012f, winnerObject).gameObject } };
                    ShowroomKit.InitEvents(blueWins);
                    winner.options = new[] { none, redWins, blueWins };
                    winner.startSelection = 0;

                    // 4 The points: one number per person
                    var pointsObject = ctx.Group("Points", ctx.OnTop(0f, 0.45f));
                    var points = ctx.Add<GroupValue>(pointsObject.gameObject);
                    points.startValue = 0f;
                    points.min = 0f;
                    points.max = 99f;
                    points.step = 1f;
                    points.integer = true;
                    points.whoCounts = GroupValueWhoCounts.WhoSetAValue;
                    points.keepWhenLeft = false;
                    points.countThreshold = 0f;
                    points.saveWithSession = false;

                    // 5 The board: the teams ranked, a light per team that leads, a light for a tie
                    var boardText = ctx.Text("Board", ctx.OnTop(-0.6f, 0.7f, 0.12f), "", 0.01f);
                    var board = ctx.Add<GroupRanking>(boardText.gameObject);
                    board.groupValue = points;
                    board.rows = GroupRankingRows.Teams;
                    board.teams = new[]
                    {
                        new GroupRankingTeam { badge = red, label = "Red" },
                        new GroupRankingTeam { badge = blue, label = "Blue" },
                    };
                    board.teamValue = GroupRankingMeasure.Sum;
                    board.order = GroupRankingOrder.BestFirst;
                    board.hideEmpty = true;
                    board.maxRows = 2;
                    board.noRowsText = "No points yet";
                    Wire.Text(board.OnTextChanged, boardText);

                    var redLight = ctx.Light("Red light", ctx.OnTop(-1.45f, 0.3f, 0.08f), Red, size: 0.05f);
                    Wire.SetActive(board.teams[0].OnLeading, redLight, true);
                    Wire.SetActive(board.teams[0].OnNotLeading, redLight, false);
                    var blueLight = ctx.Light("Blue light", ctx.OnTop(-1.28f, 0.3f, 0.08f), Blue, size: 0.05f);
                    Wire.SetActive(board.teams[1].OnLeading, blueLight, true);
                    Wire.SetActive(board.teams[1].OnNotLeading, blueLight, false);
                    var tieLight = ctx.Light("Tie light", ctx.OnTop(-1.11f, 0.3f, 0.08f), Warm, size: 0.05f);
                    Wire.SetActive(board.OnTie, tieLight, true);
                    Wire.SetActive(board.OnNoTie, tieLight, false);

                    // 6 The win gates: the leader is team n AND the top value is at least 5, once
                    EventGate WinGate(string name, int team, int winnerOption)
                    {
                        var gateObject = ctx.Group(name, ctx.OnTop(team == 1 ? -0.6f : 0.6f, 0.7f));
                        var gate = ctx.Add<EventGate>(gateObject.gameObject);
                        gate.inputs = new[] { "Leads", "At 5" };
                        gate.sources = new[]
                        {
                            new EventGateSource { component = board, state = EventGateSourceState.RankingLeaderIs, number = team },
                            new EventGateSource { component = board, state = EventGateSourceState.RankingTopAtLeast, number = 5f },
                        };
                        gate.mode = EventGateMode.AllOf;
                        gate.fireOnce = true;
                        Wire.Call(gate.OnSatisfied, winner.Select, winnerOption);
                        return gate;
                    }

                    var redGate = WinGate("Red wins gate", 1, 1);
                    var blueGate = WinGate("Blue wins gate", 2, 2);

                    // 7 ONE +1 button below a scope: team members only, while nobody has won
                    var score = ctx.Group("Score", Vector3.zero);
                    var scope = ctx.Add<InteractionScope>(score.gameObject);
                    scope.badges = new[] { red, blue };
                    scope.usableFor = BadgeAudience.Holders;
                    scope.conditions = new[]
                    {
                        new ScopeCondition { kind = ScopeConditionKind.EventGateSatisfied, eventGate = redGate, invert = true },
                        new ScopeCondition { kind = ScopeConditionKind.EventGateSatisfied, eventGate = blueGate, invert = true },
                    };
                    var plus = ctx.Button("+1", ctx.OnTop(0f, 0.12f), InteractiveButtonMode.Button, Green, "+1", score);
                    plus.networked = true;
                    Wire.Call(plus.OnClicked, points.AddMine, 1f);

                    // 8 Persons: your own place (You Only, no names)
                    var playersText = ctx.Text("Players", ctx.OnTop(0.6f, 0.45f, 0.12f), "", 0.01f);
                    var players = ctx.Add<GroupRanking>(playersText.gameObject);
                    players.groupValue = points;
                    players.rows = GroupRankingRows.Persons;
                    players.person = RecordTablePerson.YouOnly;
                    players.hideZero = true;
                    players.maxRows = 3;
                    players.noRowsText = "-";
                    Wire.Text(players.OnTextChanged, playersText);

                    var reset = ctx.Button("Reset", ctx.OnTop(ctx.Width * 0.5f - 0.07f, 0.08f), InteractiveButtonMode.Button, new Color(0.55f, 0.55f, 0.6f), "Reset");
                    Wire.Call(reset.OnClicked, area.ResetAll);
                    ctx.Caption(redLight.transform, "Red leads");
                    ctx.Caption(blueLight.transform, "Blue leads");
                    ctx.Caption(tieLight.transform, "Tie");
                },
            };
            race.Check("red scores")
                .Do(Who.A, "press", "Join/Join red")
                .Do(Who.A, "press", "Score/+1")
                .Expect(Who.Everyone, "Board", "text:1. Red  1")
                .Expect(Who.Everyone, "Board", "notext:Blue")
                .Expect(Who.Everyone, "Red light", "on")
                .Expect(Who.Everyone, "Blue light", "off");
            race.Check("your own row")
                .Expect(Who.A, "Players", "text:1. You  1");
            race.Check("blue overtakes").OnlyWithTwo()
                .Do(Who.B, "press", "Score/+1")
                .Expect(Who.Everyone, "Board", "text:1. Red  1")
                .Expect(Who.B, "Players", "notext:You")
                .Do(Who.B, "press", "Join/Join blue")
                .Do(Who.B, "press", "Score/+1")
                .Do(Who.B, "press", "Score/+1")
                .Expect(Who.Everyone, "Board", "text:1. Blue  2")
                .Expect(Who.Everyone, "Board", "text:2. Red  1")
                .Expect(Who.Everyone, "Blue light", "on")
                .Expect(Who.Everyone, "Red light", "off")
                .Expect(Who.B, "Players", "text:1. You  2")
                .Expect(Who.A, "Players", "text:2. You  1");
            race.Check("tie").OnlyWithTwo()
                .Do(Who.A, "press", "Score/+1")
                .Expect(Who.Everyone, "Board", "text:1. Red  2")
                .Expect(Who.Everyone, "Board", "text:1. Blue  2")
                .Expect(Who.Everyone, "Tie light", "on")
                .Expect(Who.Everyone, "Red light", "off")
                .Expect(Who.Everyone, "Blue light", "off");
            race.Check("points follow the person").OnlyWithTwo()
                .Do(Who.B, "press", "Leave/Leave team")
                .Do(Who.B, "press", "Join/Join red")
                .Expect(Who.Everyone, "Board", "text:1. Red  4")
                .Expect(Who.Everyone, "Board", "notext:Blue")
                .Expect(Who.Everyone, "Red light", "on")
                .Expect(Who.Everyone, "Tie light", "off");
            race.Check("first team at 5 wins, +1 locks")
                .Do(Who.A, "press", "Reset", seconds: 1.5f)
                .Expect(Who.Everyone, "Board", "text:No points yet")
                .Do(Who.A, "wait", null, "2")
                .Do(Who.A, "press", "Score/+1").Do(Who.A, "press", "Score/+1").Do(Who.A, "press", "Score/+1")
                .Do(Who.A, "press", "Score/+1").Do(Who.A, "press", "Score/+1")
                .Expect(Who.Everyone, "Board", "text:1. Red  5")
                .Expect(Who.Everyone, "Winner/Red wins", "on")
                .Do(Who.A, "press", "Score/+1")
                .Do(Who.A, "wait", null, "0.5")
                .Expect(Who.Everyone, "Board", "text:1. Red  5");
            race.Check("reset clears the board, keeps the teams, the winner stays gone")
                .Do(Who.A, "press", "Reset", seconds: 1.5f)
                .Expect(Who.Everyone, "Board", "text:No points yet")
                .Expect(Who.Everyone, "Winner/Red wins", "off")
                .Do(Who.A, "wait", null, "2.5")
                .Expect(Who.Everyone, "Winner/Red wins", "off")
                .Expect(Who.A, "Join/Join red", "off");
            race.Check("state for late").OnlyWithTwo()
                .Do(Who.B, "press", "Score/+1")
                .Expect(Who.Everyone, "Board", "text:1. Red  1");
            yield return race;
        }
    }
}
