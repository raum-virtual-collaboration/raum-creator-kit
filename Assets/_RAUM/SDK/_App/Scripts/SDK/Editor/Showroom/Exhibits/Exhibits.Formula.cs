using System.Collections.Generic;
using Raum.Sdk;
using UnityEngine;

namespace RaumSdkTest.Showroom
{
    /// <summary>Value Formula exhibits (SDK-120): a price configurator, progress from gates, a formula on call.</summary>
    public static partial class ShowroomCatalog
    {
        private const string Euro = " €";

        [ShowroomZone(ShowroomZone.LogicAndValues)]
        private static IEnumerable<ExhibitSpec> LogicAndValuesFormula()
        {
            // --- A price configurator: a selector, a slide and a counter in one formula
            var configurator = new ExhibitSpec
            {
                Id = "price-configurator",
                Title = "A price configurator: motor, length and pieces make the price",
                Try = "Press a motor. Move the length slider. Press Plus, Plus five and Minus.",
                Expect = "The price and the price per piece follow every choice for everyone; the In budget light is on while the price is 13,500 or less.",
                BuiltWith = "Synced Selector (3 buttons) + Interactive Slide + Synced Value (Pieces, Min 1) → Value Formula 'Price' (9900 + pick(motor, 0, 1500, 3200) + round(length * 10) * 120 + if(pieces >= 10, -500, 0), Round 0, Format #,##0, Suffix €) → On Text Changed → text · Value Formula 'Per piece' (price / pieces, a formula as a source) · Event Gate (Value Formula At most 13500) → In budget light",
                Footprint = ExhibitFootprint.Large,
                ManualCheck = "Inspector preview shows 9,900 € without play mode; typing 1,5 shows the decimal-comma warning and the button.",
                Build = ctx =>
                {
                    // Selector Motor: three options, each selected by its own button (start 0)
                    var motorObject = ctx.Group("Motor", ctx.OnTop(-0.68f, 0.3f));
                    var motor = ctx.Add<SyncedSelector>(motorObject.gameObject);
                    var options = new List<SelectorOption>();
                    var motorNames = new[] { "Motor Basic", "Motor Plus", "Motor Pro" };
                    var motorCaptions = new[] { "Basic", "Plus", "Pro" };
                    for (var i = 0; i < motorNames.Length; i++)
                    {
                        var motorButton = ctx.Button(motorNames[i], ctx.OnTop(-0.85f + i * 0.17f, 0.1f), InteractiveButtonMode.Button, Blue, motorCaptions[i]);
                        motorButton.networked = true;
                        var option = new SelectorOption { label = motorCaptions[i], button = motorButton };
                        ShowroomKit.InitEvents(option);
                        options.Add(option);
                    }

                    motor.options = options.ToArray();
                    motor.startSelection = 0;
                    motor.saveWithSession = false;
                    ctx.Text("Motor label", ctx.OnTop(-0.68f, 0.3f, 0.02f), "Motor", 0.005f);

                    // Slide Length: 0 .. 0.3 m, read as 0-1
                    ctx.Shape("Rail", PrimitiveType.Cube, ctx.OnTop(0.5f, 0.4f, 0.01f), new Vector3(0.34f, 0.02f, 0.05f), MovingMetal);
                    var guide = ctx.Group("Length", ctx.OnTop(0.35f, 0.4f, 0.025f));
                    var length = ctx.Add<InteractiveSlide>(guide.gameObject);
                    length.axis = SlideAxis.X;
                    length.minPosition = 0f;
                    length.maxPosition = 0.3f;
                    length.moveSpeed = 0.5f;
                    length.saveWithSession = false;
                    var knob = _movingSolid(ctx, "Knob", new Vector3(0f, 0.02f, 0f), new Vector3(0.04f, 0.04f, 0.07f), MovingHandle, guide);
                    length.grabColliders = new[] { knob.GetComponent<Collider>() };
                    ctx.Text("Length label", ctx.OnTop(0.5f, 0.4f, 0.1f), "Length", 0.005f);

                    // Counter Pieces: Min 1, start 1
                    var pieces = ctx.Counter("Pieces", ctx.OnTop(-0.1f, 0.4f, 0.1f), "Pieces ", 999f);
                    pieces.min = 1f;
                    pieces.startValue = 1f;
                    Wire.Call(ctx.Button("Plus", ctx.OnTop(-0.25f, 0.1f), InteractiveButtonMode.Button, Green, "+1").OnClicked, pieces.Increment);
                    Wire.Call(ctx.Button("Plus five", ctx.OnTop(-0.08f, 0.1f), InteractiveButtonMode.Button, Green, "+5").OnClicked, pieces.Add, 5f);
                    Wire.Call(ctx.Button("Minus", ctx.OnTop(0.09f, 0.1f), InteractiveButtonMode.Button, Red, "−1").OnClicked, pieces.Decrement);

                    var price = ctx.Formula("Price", ctx.OnTop(-0.6f, 0.6f),
                        "9900 + pick(motor, 0, 1500, 3200) + round(length * 10) * 120 + if(pieces >= 10, -500, 0)",
                        ("motor", motor, FormulaSourceMember.SelectorIndex),
                        ("length", length, FormulaSourceMember.SlideNormalized),
                        ("pieces", pieces, FormulaSourceMember.SyncedValueValue));
                    price.roundDigits = 0;
                    price.format = "#,##0";
                    price.suffix = Euro;
                    Wire.Text(price.OnTextChanged, ctx.Text("Price text", ctx.OnTop(-0.6f, 0.6f, 0.28f), "9,900" + Euro, 0.012f));

                    var perPiece = ctx.Formula("Per piece", ctx.OnTop(-0.2f, 0.6f), "price / pieces",
                        ("price", price, FormulaSourceMember.FormulaValue),
                        ("pieces", pieces, FormulaSourceMember.SyncedValueValue));
                    perPiece.roundDigits = 2;
                    perPiece.format = "#,##0.00";
                    Wire.Text(perPiece.OnTextChanged, ctx.Text("Per piece text", ctx.OnTop(-0.2f, 0.6f, 0.16f), "9,900.00", 0.008f));

                    var gateObject = ctx.Group("In budget gate", ctx.OnTop(0.8f, 0.6f));
                    var inBudget = ctx.Light("In budget", ctx.OnTop(0.8f, 0.6f, 0.25f), Green, size: 0.1f);
                    ctx.Caption(inBudget.transform, "In budget");
                    var gate = ctx.Add<EventGate>(gateObject.gameObject);
                    gate.inputs = new[] { "Price at most 13,500" };
                    gate.sources = new[] { new EventGateSource { component = price, state = EventGateSourceState.FormulaAtMost, number = 13500f } };
                    gate.mode = EventGateMode.AllOf;
                    Wire.SetActive(gate.OnSatisfied, inBudget, true);
                    Wire.SetActive(gate.OnUnsatisfied, inBudget, false);
                },
            };
            configurator.Check("start: the base price, in budget")
                .Expect(Who.Everyone, "Price text", "text:9,900" + Euro)
                .Expect(Who.Everyone, "In budget", "on");
            configurator.Check("a motor changes the price")
                .Do(Who.A, "press", "Motor Pro")
                .Expect(Who.Everyone, "Price text", "text:13,100" + Euro)
                .Expect(Who.Everyone, "In budget", "on");
            configurator.Check("a longer length leaves the budget")
                .Do(Who.A, "slide", "Length", "0.15", 0.6f)
                .Expect(Who.Everyone, "Price text", "text:13,700" + Euro)
                .Expect(Who.Everyone, "In budget", "off");
            configurator.Check("ten pieces get the discount, the price per piece follows")
                .Do(Who.A, "press", "Plus five").Do(Who.A, "press", "Plus five")
                .Expect(Who.Everyone, "Price text", "text:13,200" + Euro)
                .Expect(Who.Everyone, "In budget", "on")
                .Expect(Who.Everyone, "Per piece text", "text:1,200.00");
            // Left standing for the late-join run
            configurator.Check("the second person chooses too").OnlyWithTwo()
                .Do(Who.B, "press", "Motor Basic")
                .Expect(Who.Everyone, "Price text", "text:10,000" + Euro);
            yield return configurator;

            // --- Progress from gates: shared steps and a local one in the same formulas
            var progress = new ExhibitSpec
            {
                Id = "progress-from-gates",
                Title = "Progress from gates: four steps in percent, a bonus, a done light",
                Try = "Switch Step 1 to Step 4 on, in any order. Switch Mine on.",
                Expect = "Everyone sees the same progress in percent; the bonus shows 10 once steps 1 and 2 are both on; at 100 % the Done light is on. My progress counts the Mine switch only on this device.",
                BuiltWith = "Four toggles (Networked) → Value Formula 'Progress' ((s1 + s2 + s3 + s4) / 4 * 100, Format 0, Suffix %) · Event Gate 'Both first' (All Of: Step 1, Step 2 Button On) read by Value Formula 'Bonus' (if(both, 10, 0), Gate Satisfied) · Event Gate (Value Formula At least 100) → Done light · toggle 'Mine' (Networked OFF) with Value Formula 'My progress': the Check tab's formula-local-in-shared is intended here",
                Footprint = ExhibitFootprint.Large,
                Build = ctx =>
                {
                    var steps = new InteractiveButton[4];
                    for (var i = 0; i < steps.Length; i++)
                    {
                        steps[i] = ctx.Button("Step " + (i + 1), ctx.OnTop(-0.85f + i * 0.17f, 0.1f), InteractiveButtonMode.Toggle, Blue, "Step " + (i + 1));
                        steps[i].networked = true;
                    }

                    var mine = ctx.Button("Mine", ctx.OnTop(-0.1f, 0.1f), InteractiveButtonMode.Toggle, Warm, "Mine");
                    mine.networked = false;

                    var bothObject = ctx.Group("Both first", ctx.OnTop(0.4f, 0.1f));
                    var both = ctx.Add<EventGate>(bothObject.gameObject);
                    both.inputs = new[] { "Step 1", "Step 2" };
                    both.sources = new[]
                    {
                        new EventGateSource { component = steps[0], state = EventGateSourceState.ButtonOn },
                        new EventGateSource { component = steps[1], state = EventGateSourceState.ButtonOn },
                    };
                    both.mode = EventGateMode.AllOf;

                    var progressFormula = ctx.Formula("Progress", ctx.OnTop(-0.6f, 0.6f), "(s1 + s2 + s3 + s4) / 4 * 100",
                        ("s1", steps[0], FormulaSourceMember.ButtonOn),
                        ("s2", steps[1], FormulaSourceMember.ButtonOn),
                        ("s3", steps[2], FormulaSourceMember.ButtonOn),
                        ("s4", steps[3], FormulaSourceMember.ButtonOn));
                    progressFormula.roundDigits = 0;
                    progressFormula.format = "0";
                    progressFormula.suffix = " %";
                    Wire.Text(progressFormula.OnTextChanged, ctx.Text("Progress text", ctx.OnTop(-0.6f, 0.6f, 0.28f), "0 %", 0.012f));

                    var bonus = ctx.Formula("Bonus", ctx.OnTop(-0.2f, 0.6f), "if(both, 10, 0)",
                        ("both", both, FormulaSourceMember.GateSatisfied));
                    bonus.roundDigits = 0;
                    bonus.format = "0";
                    ctx.Text("Bonus label", ctx.OnTop(-0.2f, 0.6f, 0.2f), "Bonus", 0.005f);
                    Wire.Text(bonus.OnTextChanged, ctx.Text("Bonus text", ctx.OnTop(-0.2f, 0.6f, 0.14f), "0", 0.01f));

                    var myProgress = ctx.Formula("My progress", ctx.OnTop(0.2f, 0.6f), "(s1 + mine) / 2 * 100",
                        ("s1", steps[0], FormulaSourceMember.ButtonOn),
                        ("mine", mine, FormulaSourceMember.ButtonOn));
                    myProgress.roundDigits = 0;
                    myProgress.format = "0";
                    myProgress.suffix = " %";
                    ctx.Text("My progress label", ctx.OnTop(0.2f, 0.6f, 0.2f), "My progress", 0.005f);
                    Wire.Text(myProgress.OnTextChanged, ctx.Text("My progress text", ctx.OnTop(0.2f, 0.6f, 0.14f), "0 %", 0.01f));

                    var doneGateObject = ctx.Group("Done gate", ctx.OnTop(0.7f, 0.6f));
                    var done = ctx.Light("Done", ctx.OnTop(0.7f, 0.6f, 0.25f), Green, size: 0.1f);
                    ctx.Caption(done.transform, "Done");
                    var doneGate = ctx.Add<EventGate>(doneGateObject.gameObject);
                    doneGate.inputs = new[] { "Progress is 100" };
                    doneGate.sources = new[] { new EventGateSource { component = progressFormula, state = EventGateSourceState.FormulaAtLeast, number = 100f } };
                    doneGate.mode = EventGateMode.AllOf;
                    Wire.SetActive(doneGate.OnSatisfied, done, true);
                    Wire.SetActive(doneGate.OnUnsatisfied, done, false);
                },
            };
            progress.LocalIndicators.Add("My progress text");
            progress.Check("two steps, half way")
                .Do(Who.A, "press", "Step 1").Do(Who.A, "press", "Step 3")
                .Expect(Who.Everyone, "Progress text", "text:50 %")
                .Expect(Who.Everyone, "Bonus text", "text:0")
                .Expect(Who.Everyone, "Done", "off");
            progress.Check("both first steps on: the bonus")
                .Do(Who.A, "press", "Step 2")
                .Expect(Who.Everyone, "Bonus text", "text:10")
                .Expect(Who.Everyone, "Progress text", "text:75 %");
            progress.Check("all four steps: done")
                .Do(Who.A, "press", "Step 4")
                .Expect(Who.Everyone, "Progress text", "text:100 %")
                .Expect(Who.Everyone, "Done", "on");
            // Mine is not networked: each person's own switch, so A's press never reaches B
            progress.Check("a local step counts only on this device").OnlyWithTwo()
                .Do(Who.A, "press", "Mine")
                .Expect(Who.A, "My progress text", "text:100 %")
                .Expect(Who.B, "My progress text", "text:50 %");
            yield return progress;

            // --- A formula on call: a shared value grown by a click, a damage per person
            var onCall = new ExhibitSpec
            {
                Id = "formula-on-call",
                Title = "A formula on call: grow a shared value, hit points per person",
                Try = "Press Add 10 % twice. Press Hit. Press Reset.",
                Expect = "Add 10 % computes total * 1.1 + 1 once (not once per person) and writes it into the shared Total, the same for everyone. Hit takes 15 hit points of the person who pressed. The Error light is on while Total is 0 (100 / 0).",
                BuiltWith = "Value Formula 'Grow' (On Call, Target Total, total * 1.1 + 1, Round 0) ← Add 10 % On Clicked → Evaluate() · Group Value 'HP' (Everyone Present, 100, Integer) + Value Formula 'Damage' (On Call, Target HP, clamp(hp - 15, 0, 100)) ← Hit → Evaluate() · Value Formula 'Ratio' (100 / total) → On Error / On Error Cleared → Error light. Damage reads This person's value: formula-local-in-shared is intended",
                Footprint = ExhibitFootprint.Large,
                Build = ctx =>
                {
                    var total = ctx.Counter("Total", ctx.OnTop(-0.5f, 0.4f, 0.2f), "Total ", 1000f);
                    total.integer = true;
                    var add = ctx.Button("Add 10 %", ctx.OnTop(-0.8f, 0.1f), InteractiveButtonMode.Button, Green, "Add 10 %");
                    add.networked = true;

                    var grow = ctx.Formula("Grow", ctx.OnTop(-0.8f, 0.4f), "total * 1.1 + 1",
                        ("total", total, FormulaSourceMember.SyncedValueValue));
                    grow.mode = ValueFormulaMode.OnCall;
                    grow.target = total;
                    grow.roundDigits = 0;
                    Wire.Call(add.OnClicked, grow.Evaluate);

                    var hpObject = ctx.Group("HP", ctx.OnTop(0.1f, 0.4f));
                    var hp = ctx.Add<GroupValue>(hpObject.gameObject);
                    hp.startValue = 100f;
                    hp.min = 0f;
                    hp.max = 100f;
                    hp.step = 1f;
                    hp.integer = true;
                    hp.whoCounts = GroupValueWhoCounts.EveryonePresent;
                    hp.saveWithSession = false;

                    var hit = ctx.Button("Hit", ctx.OnTop(-0.45f, 0.1f), InteractiveButtonMode.Button, Red, "Hit");
                    hit.networked = true;
                    var damage = ctx.Formula("Damage", ctx.OnTop(0.1f, 0.5f), "clamp(hp - 15, 0, 100)",
                        ("hp", hp, FormulaSourceMember.GroupMine));
                    damage.mode = ValueFormulaMode.OnCall;
                    damage.target = hp;
                    damage.roundDigits = 0;
                    Wire.Call(hit.OnClicked, damage.Evaluate);

                    var hpText = ctx.Text("HP mine text", ctx.OnTop(0.1f, 0.4f, 0.2f), "HP 100");
                    var hpDisplay = ctx.Add<ValueDisplay>(hpText.gameObject);
                    hpDisplay.prefix = "HP ";
                    Wire.Text(hpDisplay.OnTextChanged, hpText);
                    Wire.Call<float>(hp.OnMineChanged, hpDisplay.SetNumber);

                    var ratio = ctx.Formula("Ratio", ctx.OnTop(0.6f, 0.5f), "100 / total",
                        ("total", total, FormulaSourceMember.SyncedValueValue));
                    ratio.roundDigits = 2;
                    var error = ctx.Light("Error", ctx.OnTop(0.6f, 0.45f, 0.25f), Red, size: 0.1f);
                    ctx.Caption(error.transform, "100 / Total fails");
                    Wire.SetActive<string>(ratio.OnError, error, true);
                    Wire.SetActive(ratio.OnErrorCleared, error, false);
                },
            };
            onCall.LocalIndicators.Add("HP mine text");
            onCall.Check("two clicks grow the total once each, the error clears")
                .Expect(Who.Everyone, "Error", "on")
                .Do(Who.A, "press", "Add 10 %", seconds: 0.05f)
                .Do(Who.A, "press", "Add 10 %")
                .Expect(Who.Everyone, "Total", "value:2")
                .Expect(Who.Everyone, "Error", "off");
            onCall.Check("the second person adds too").OnlyWithTwo()
                .Do(Who.B, "press", "Add 10 %")
                .Expect(Who.Everyone, "Total", "value:3");
            onCall.Check("a hit takes hit points of the person who pressed").OnlyWithTwo()
                .Do(Who.A, "press", "Hit")
                .Expect(Who.A, "HP mine text", "text:85")
                .Expect(Who.B, "HP mine text", "text:100");
            onCall.Check("reset: the total is 0 again, the error returns")
                .Do(Who.A, "press", "Reset")
                .Expect(Who.Everyone, "Total", "value:0", 4f)
                .Expect(Who.Everyone, "Error", "on", 4f);
            yield return onCall;
        }
    }
}
