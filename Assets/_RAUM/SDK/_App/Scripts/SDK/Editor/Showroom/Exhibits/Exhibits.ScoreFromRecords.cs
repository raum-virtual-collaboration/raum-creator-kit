using System.Collections.Generic;
using Raum.Sdk;
using UnityEngine;

namespace RaumSdkTest.Showroom
{
    /// <summary>Score evaluation from the Record Store (SDK-121): Computed At Complete, Best Per Person, rounds, a query in a Value Formula.</summary>
    public static partial class ShowroomCatalog
    {
        [ShowroomZone(ShowroomZone.TrainingAndResults)]
        private static IEnumerable<ExhibitSpec> TrainingScoreFromRecords()
        {
            var score = new ExhibitSpec
            {
                Id = "score-from-records",
                Title = "A score from the round: computed when done, best per person, new rounds",
                Try = "Press Start, then Hit and Miss a few times, then Done. Play again.",
                Expect = "Done turns hits and misses into a total (hit 10, miss -5, +5 under 2 minutes). Best ranks everyone's best total, your row marked >. After three rounds the light goes on.",
                BuiltWith = "Record Store (One Per Person, Max Records 20; Computed At Complete score / bonus / total) · buttons with Networked off → Begin / Mark(\"hit\") / Mark(\"miss\") / Complete · New round → StartNewRound() · Record Table Best (Rows Best Per Person, Highest Value First by total, Mine prefix >) and This round (Rounds Current) · Value Formula 'My best' (Record Store Query: Max of total, Mine) · Value Display ← On Round Changed · Value Formula 'Finished' (Query: Count of attempts, Mine) + Event Gate (Value Formula At least 3) → Three done light · This try: a Synced Value (Networked off) + Value Display, Hit → Add(10), Miss → Add(-5), On Local Attempt Started → ResetValue (Record Queries read finished attempts only)",
                ManualCheck = "a score with a missing value shows an empty cell (wire On Compute Failed to a text); 3+ people pressing Done together",
                Footprint = ExhibitFootprint.Wide,
                LocalIndicators = { "My best", "My best none", "Three done", "Best/Table", "This try", "This try text" },
                Build = ctx =>
                {
                    var store = _trainingStore(ctx, "Rounds", 20);
                    store.concurrentAttempts = RecordStoreConcurrency.OnePerPerson;
                    store.computedAtComplete = new[]
                    {
                        new RecordComputedValue { key = "score", expression = "marks(\"hit\") * 10 - marks(\"miss\") * 5" },
                        new RecordComputedValue { key = "bonus", expression = "if(duration < 120, 5, 0)" },
                        new RecordComputedValue { key = "total", expression = "score + bonus" },
                    };

                    // This person's buttons: Networked off, each press acts on the presser's device only
                    var start = ctx.Button("Start", ctx.OnTop(-1.45f, 0.12f), InteractiveButtonMode.Button, Green, "Start");
                    start.networked = false;
                    Wire.Call(start.OnClicked, store.Begin);
                    var hit = ctx.Button("Hit", ctx.OnTop(-1.15f, 0.12f), InteractiveButtonMode.Button, Blue, "Hit");
                    hit.networked = false;
                    Wire.Call(hit.OnClicked, store.Mark, "hit");
                    var miss = ctx.Button("Miss", ctx.OnTop(-0.85f, 0.12f), InteractiveButtonMode.Button, Warm, "Miss");
                    miss.networked = false;
                    Wire.Call(miss.OnClicked, store.Mark, "miss");
                    var done = ctx.Button("Done", ctx.OnTop(-0.55f, 0.12f), InteractiveButtonMode.Button, White, "Done");
                    done.networked = false;
                    Wire.Call(done.OnClicked, store.Complete);

                    // Right away: the points of this person's try (before, Hit / Miss showed nothing until Done). A local
                    // Synced Value next to the store — Record Queries read finished attempts only
                    var now = ctx.Counter("This try", ctx.OnTop(-1.0f, 0.35f, 0.12f), "This try: ");
                    now.networked = false;
                    now.min = -999f;
                    Wire.Call(hit.OnClicked, now.Add, 10f);
                    Wire.Call(miss.OnClicked, now.Add, -5f);
                    Wire.Call(store.OnLocalAttemptStarted, now.ResetValue);

                    // The trainer: the only networked button, a new round for everyone
                    var newRound = ctx.Button("New round", ctx.OnTop(0.5f, 0.12f), InteractiveButtonMode.Button, Red, "New round");
                    Wire.Call(newRound.OnClicked, store.StartNewRound);

                    var roundObject = ctx.Group("Round display", ctx.OnTop(0.9f, 0.12f));
                    var roundDisplay = ctx.Add<ValueDisplay>(roundObject.gameObject);
                    roundDisplay.prefix = "Round ";
                    Wire.Call(store.OnRoundChanged, roundDisplay.SetNumber);
                    Wire.Text(roundDisplay.OnTextChanged, ctx.Text("Round", Vector3.zero, "Round 0", 0.006f, roundObject));

                    // My best: a query in a Value Formula; nothing finished yet is an error, shown as a dash
                    var best = ctx.Formula("Best formula", ctx.OnTop(-1.2f, 0.6f), "best",
                        ("best", store, FormulaSourceMember.RecordQuery));
                    _setQuery(best, "best", new RecordQuery
                    {
                        aggregate = RecordAggregate.Max,
                        field = RecordField.Value,
                        key = "total",
                        who = RecordWho.Mine,
                        completedOnly = true,
                    });
                    best.roundDigits = 0;
                    best.format = "0";
                    Wire.Text(best.OnTextChanged, ctx.Text("My best", ctx.OnTop(-1.2f, 0.6f, 0.2f), "", 0.01f));
                    ctx.Text("My best label", ctx.OnTop(-1.2f, 0.6f, 0.34f), "My best", 0.005f);
                    var none = ctx.Text("My best none", ctx.OnTop(-1.2f, 0.6f, 0.2f), "–", 0.01f);
                    Wire.SetActive(best.OnError, none.gameObject, true);
                    Wire.SetActive(best.OnErrorCleared, none.gameObject, false);

                    // Three done: how many rounds this person finished, a gate on the formula
                    var finished = ctx.Formula("Finished formula", ctx.OnTop(-0.6f, 0.6f), "finished",
                        ("finished", store, FormulaSourceMember.RecordQuery));
                    _setQuery(finished, "finished", new RecordQuery
                    {
                        aggregate = RecordAggregate.Count,
                        field = RecordField.Record,
                        who = RecordWho.Mine,
                        completedOnly = true,
                    });
                    finished.roundDigits = 0;
                    finished.format = "0";
                    var gateObject = ctx.Group("Three done gate", ctx.OnTop(-0.6f, 0.6f));
                    var lamp = ctx.Light("Three done", ctx.OnTop(-0.6f, 0.6f, 0.25f), Green, size: 0.08f);
                    ctx.Caption(lamp.transform, "Three done");
                    var gate = ctx.Add<EventGate>(gateObject.gameObject);
                    gate.inputs = new[] { "Three rounds finished" };
                    gate.sources = new[] { new EventGateSource { component = finished, state = EventGateSourceState.FormulaAtLeast, number = 3f } };
                    gate.mode = EventGateMode.AllOf;
                    Wire.SetActive(gate.OnSatisfied, lamp, true);
                    Wire.SetActive(gate.OnUnsatisfied, lamp, false);

                    // Best: everyone's best total, one row per person, my row marked
                    var bestTable = _trainingTable(ctx, store, ctx.OnTop(0.4f, 0.8f, 0.25f), new[]
                    {
                        new RecordTableColumn { show = RecordTableColumnKind.Place, header = "#" },
                        new RecordTableColumn { show = RecordTableColumnKind.Person, header = "Who" },
                        new RecordTableColumn { show = RecordTableColumnKind.Value, key = "total", header = "Total" },
                    }, "Best");
                    bestTable.rows = RecordTableRows.BestPerPerson;
                    bestTable.sort = RecordTableSort.HighestValueFirst;
                    bestTable.sortKey = "total";
                    bestTable.completedOnly = true;
                    bestTable.mineRowPrefix = "> ";
                    bestTable.showMyRowWhenCut = true;

                    // This round: only the attempts begun since New round
                    var roundTable = _trainingTable(ctx, store, ctx.OnTop(1.15f, 0.8f, 0.25f), new[]
                    {
                        new RecordTableColumn { show = RecordTableColumnKind.Attempt, header = "#" },
                        new RecordTableColumn { show = RecordTableColumnKind.Value, key = "total", header = "Total" },
                    }, "This round");
                    roundTable.rounds = RecordTableRounds.Current;
                },
            };
            // Attempt numbers are global and the Reset runs once per exhibit, so the checks build on each other
            score.Check("computed when done")
                .Do(Who.A, "press", "Start").Do(Who.A, "press", "Hit").Do(Who.A, "press", "Hit").Do(Who.A, "press", "Miss")
                .Expect(Who.A, "This try text", "text:This try: 15", 3f)
                .Do(Who.A, "press", "Done")
                .Expect(Who.A, "Best/Table", "text:1   You   20", 3f)
                .Expect(Who.A, "My best", "text:20", 3f);
            score.Check("best stays")
                .Do(Who.A, "press", "Start").Do(Who.A, "press", "Hit").Do(Who.A, "press", "Done")
                .Expect(Who.A, "This round/Table", "text:15", 3f)
                .Expect(Who.A, "Best/Table", "text:20", 3f)
                .Expect(Who.A, "Best/Table", "notext:15");
            score.Check("new round")
                .Do(Who.A, "press", "New round")
                .Expect(Who.Everyone, "Round", "text:1", 3f)
                .Expect(Who.Everyone, "This round/Table", "text:No results yet", 3f)
                .Expect(Who.A, "Best/Table", "text:20");
            score.Check("two people ranked").OnlyWithTwo()
                .Do(Who.B, "press", "Start").Do(Who.B, "press", "Hit").Do(Who.B, "press", "Hit").Do(Who.B, "press", "Hit")
                .Do(Who.B, "press", "Done")
                .Expect(Who.Everyone, "Best/Table", "text:35", 3f)
                .Expect(Who.B, "Best/Table", "text:> 1", 3f)
                .Expect(Who.A, "Best/Table", "text:> 2", 3f);
            // Left standing for the late-join run: A finished three rounds, B (when there) one
            score.Check("three done lamp")
                .Do(Who.A, "press", "Start").Do(Who.A, "press", "Hit").Do(Who.A, "press", "Done")
                .Expect(Who.A, "Three done", "on", 3f);
            score.Check("the other person has fewer").OnlyWithTwo()
                .Expect(Who.B, "Three done", "off");
            yield return score;
        }

        /// <summary>The Record Store Query of a formula row (ExhibitBuilder.Formula binds the row but cannot fill its query).</summary>
        private static void _setQuery(ValueFormula formula, string variable, RecordQuery query)
        {
            foreach (var row in formula.variables)
                if (row != null && row.name == variable)
                    row.record = query;
        }
    }
}
