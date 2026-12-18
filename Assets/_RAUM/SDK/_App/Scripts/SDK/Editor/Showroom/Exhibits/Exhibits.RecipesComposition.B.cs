using System.Collections.Generic;
using Raum.Sdk;
using UnityEngine;

namespace RaumSdkTest.Showroom
{
    /// <summary>A crown for the leader and a shooting gallery with the top shooters.</summary>
    public static partial class ShowroomCatalog
    {
        private static readonly Color _qbGold = new Color(1f, 0.78f, 0.2f);

        [ShowroomZone(ShowroomZone.PeopleAndRoles)]
        private static IEnumerable<ExhibitSpec> RecipesCompositionBPeople()
        {
            // --- 7.23 A crown for the leader
            var crown = new ExhibitSpec
            {
                Id = "leader-crown",
                Title = "A crown for the leader",
                Try = "Press +1. Someone else presses +1 once, then once more.",
                Expect = "Whoever has the most points wears the crown above their head, and everyone sees it. Nobody wears it while nobody has points or two people share the lead. It moves to the new leader at once. You do not see your own crown: You lead! shows instead.",
                BuiltWith = "Group Value 'Points' ← +1 button (Networked off) → AddMine(1) · Group Ranking 'Players' (Persons, You Only, Hide Zero) · Value Formula 'IAmFirst' (Continuous, Round Digits 0, myplace = 1; myplace ← Players · My place — this device only) · Event Gate 'CrownMe' (All Of: IAmFirst Formula value at least 1 + Players Leader is team 1) → On Satisfied crown.GiveToMe(), On Unsatisfied crown.TakeFromMe() · Player Badge 'crown' (Max Holders 0, no Group) · Attach To Player on the crown (Head, Offset y 0.3, Badge crown, Everyone) · crown On Local Gained / Lost → You lead! · Value Display ← On Holder Count Changed",
                ManualCheck = "headset: the crown sits above the leader's real head (others see it, the leader does not)",
                Footprint = ExhibitFootprint.Medium,
                LocalIndicators = { "Players", "You lead", "Crown stand" },
                Build = ctx =>
                {
                    // 1 The points: one number per person, +1 on the presser's device only
                    var pointsObject = ctx.Group("Points", ctx.OnTop(-0.45f, 0.4f));
                    var points = ctx.Add<GroupValue>(pointsObject.gameObject);
                    points.startValue = 0f;
                    points.min = 0f;
                    points.max = 99f;
                    points.step = 1f;
                    points.integer = true;
                    points.whoCounts = GroupValueWhoCounts.WhoSetAValue;
                    var plus = ctx.Button("Plus one", ctx.OnTop(-0.45f, 0.12f), InteractiveButtonMode.Button, Green, "+1");
                    plus.networked = false;
                    Wire.Call(plus.OnClicked, points.AddMine, 1f);

                    // 2 The ranking: persons, nobody leads with 0
                    var playersText = ctx.Text("Players", ctx.OnTop(-0.1f, 0.45f, 0.14f), "", 0.008f);
                    var players = ctx.Add<GroupRanking>(playersText.gameObject);
                    players.groupValue = points;
                    players.rows = GroupRankingRows.Persons;
                    players.person = RecordTablePerson.YouOnly;
                    players.hideZero = true;
                    players.maxRows = 3;
                    players.noRowsText = "Nobody has points";
                    Wire.Text(players.OnTextChanged, playersText);

                    // 3 "Is it me?": this device only on purpose, each device asks for its own person
                    var iAmFirst = ctx.Formula("IAmFirst", ctx.OnTop(-0.1f, 0.3f), "myplace = 1",
                        ("myplace", players, FormulaSourceMember.RankingMyPlace));
                    iAmFirst.mode = ValueFormulaMode.Continuous;
                    iAmFirst.roundDigits = 0;

                    // 5 The badge: no Group (it must not replace a team badge), no limit (a new leader's GiveToMe may come first)
                    var badge = ctx.Badge("Crown badge", "crown");

                    // 4 The decision: I am first AND one person leads alone (a tie gives no crown)
                    var gateObject = ctx.Group("CrownMe", ctx.OnTop(0.1f, 0.3f));
                    var gate = ctx.Add<EventGate>(gateObject.gameObject);
                    gate.inputs = new[] { "I am first", "One leader" };
                    gate.sources = new[]
                    {
                        new EventGateSource { component = iAmFirst, state = EventGateSourceState.FormulaAtLeast, number = 1f },
                        new EventGateSource { component = players, state = EventGateSourceState.RankingLeaderIs, number = 1f },
                    };
                    gate.mode = EventGateMode.AllOf;
                    Wire.Call(gate.OnSatisfied, badge.GiveToMe);
                    Wire.Call(gate.OnUnsatisfied, badge.TakeFromMe);

                    // 6 The crown: on the head of whoever holds the badge, for everyone
                    var stand = ctx.Group("Crown stand", ctx.OnTop(0.35f, 0.3f));
                    var crownObject = ctx.Group("Crown", new Vector3(0f, 0.05f, 0f), stand);
                    ctx.Shape("Crown band", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.16f, 0.03f, 0.16f), _qbGold, crownObject);
                    for (var i = 0; i < 5; i++)
                    {
                        var angle = i * Mathf.PI * 2f / 5f;
                        ctx.Shape("Crown point", PrimitiveType.Sphere, new Vector3(Mathf.Cos(angle) * 0.075f, 0.045f, Mathf.Sin(angle) * 0.075f),
                            Vector3.one * 0.03f, _qbGold, crownObject, emissive: true);
                    }

                    var attach = ctx.Add<AttachToPlayer>(crownObject.gameObject);
                    attach.anchor = PlayerAnchor.Head;
                    attach.offsetPosition = new Vector3(0f, 0.3f, 0f);
                    attach.badge = badge;
                    attach.applyTo = AttachApplyTo.Everyone;
                    ctx.Caption(crownObject, "Crown");

                    // You cannot see your own crown: tell the leader on a panel
                    var youLead = ctx.Text("You lead", ctx.OnTop(-0.1f, 0.45f, 0.36f), "You lead!", 0.01f);
                    youLead.color = _qbGold;
                    youLead.gameObject.SetActive(false);
                    Wire.SetActive(badge.OnLocalGained, youLead.gameObject, true);
                    Wire.SetActive(badge.OnLocalLost, youLead.gameObject, false);

                    // How many wear it: 1 or 0 for everyone
                    var crownsObject = ctx.Group("Crowns counter", ctx.OnTop(0.35f, 0.3f));
                    var crowns = ctx.Add<ValueDisplay>(crownsObject.gameObject);
                    crowns.prefix = "Crowns worn: ";
                    Wire.Text(crowns.OnTextChanged, ctx.Text("Crowns", ctx.OnTop(0.35f, 0.3f, 0.3f), "Crowns worn: 0", 0.006f));
                    Wire.Call<int>(badge.OnHolderCountChanged, crowns.SetNumber);
                },
            };
            crown.Check("nobody wears it with no points")
                .Expect(Who.Everyone, "Players", "text:Nobody has points")
                .Expect(Who.Everyone, "Crowns", "text:Crowns worn: 0")
                .Expect(Who.A, "Crown stand/Crown", "notonme")
                .Expect(Who.A, "You lead", "off");
            // Left standing for the late-join run when alone: A leads with 1 and wears the crown
            crown.Check("the only one with points wears it")
                .Do(Who.A, "press", "Plus one")
                .Expect(Who.A, "Players", "text:1. You  1", 3f)
                .Expect(Who.A, "Crown stand/Crown", "onme", 3f)
                .Expect(Who.A, "You lead", "on")
                .Expect(Who.Everyone, "Crowns", "text:Crowns worn: 1", 3f)
                .Expect(Who.Everyone, "Crown stand/Crown", "attached:1", 3f);
            crown.Check("a tie: nobody wears it").OnlyWithTwo()
                .Do(Who.B, "press", "Plus one")
                .Expect(Who.B, "Players", "text:1. You  1", 3f)
                .Expect(Who.Everyone, "Crowns", "text:Crowns worn: 0", 3f)
                .Expect(Who.Everyone, "Crown stand/Crown", "attached:0", 3f)
                .Expect(Who.A, "Crown stand/Crown", "notonme")
                .Expect(Who.B, "Crown stand/Crown", "notonme")
                .Expect(Who.A, "You lead", "off");
            // Left standing for the late-join run with two: B leads with 2 and wears the crown
            crown.Check("the crown moves to the new leader").OnlyWithTwo()
                .Do(Who.B, "press", "Plus one")
                .Expect(Who.B, "Players", "text:1. You  2", 3f)
                .Expect(Who.A, "Players", "text:2. You  1", 3f)
                .Expect(Who.B, "Crown stand/Crown", "onme", 3f)
                .Expect(Who.A, "Crown stand/Crown", "notonme")
                .Expect(Who.B, "You lead", "on")
                .Expect(Who.A, "You lead", "off")
                .Expect(Who.Everyone, "Crowns", "text:Crowns worn: 1", 3f)
                .Expect(Who.Everyone, "Crown stand/Crown", "attached:1", 3f);
            yield return crown;
        }

        [ShowroomZone(ShowroomZone.ObjectsAndPlaces)]
        private static IEnumerable<ExhibitSpec> RecipesCompositionBObjects()
        {
            // --- 7.24 Shooting gallery with the top shooters
            var gallery = new ExhibitSpec
            {
                Id = "shooting-top",
                Title = "A shooting gallery with the top shooters",
                Try = "Press Start first — the plates are down until then. Pick up a blaster and shoot the plates.",
                Expect = "The plates stand up for 60 seconds. Every hit counts for the shooter: the board shows the top 5, your row says You. Start again begins a new round.",
                BuiltWith = "Grabbable Spawners (Enable Use) with Hit Source (Ray, Shoot On Use, Cooldown 0.3, Range 3 instead of 50 in the Showroom) → On Shot → Group Value 'Shots' IncrementMine(), On Scored → Tool Vibration Pulse() · plates below 'Plates', each a Hit Target (This Object) + Feedback: On Hit → Group Value 'Hits' IncrementMine(), On Hit Effect → Feedback PlaySuccess() · Synced Timer 'Clock' (Countdown 60, Save With Session off) + Timer Display · Start (Networked) → Hits ResetAll(), Shots ResetAll(), Clock Restart() · Event Gate 'Live' (Clock Running) → Plates SetActive(true / false) · Group Ranking 'Board' (Persons, You Only, Hide Zero, Max Rows 5) · Value Formula 'Accuracy' (Continuous, if(shots > 0, hits / shots * 100, 0), This person's value of Hits and Shots, Round Digits 0, Format 0)",
                ManualCheck = "headset: vibration on a hit, the chime at the plate; two accounts shooting at once",
                Footprint = ExhibitFootprint.Floor,
                FloorWidth = 3.6f,
                FloorDepth = 3.2f,
                LocalIndicators = { "Board", "Accuracy", "Clock" },
                Build = _qbShootingTop,
            };
            gallery.Check("the plates are down before the round")
                .Expect(Who.Everyone, "Plates", "off")
                .Expect(Who.Everyone, "Board", "text:No hits yet");
            // Then: ResetAll needs about a second, and the plates' Feedback is quiet for a second after they come up
            gallery.Check("Start brings the plates up")
                .Do(Who.A, "press", "Start", null, 1.5f)
                .Expect(Who.Everyone, "Plates", "on", 3f)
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
            gallery.Check("the second shooter takes the top, each sees their own accuracy").OnlyWithTwo()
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
                .Expect(Who.Everyone, "Plates/Plate 2", "feedback:3/0", 3f);
            // Left standing for the late-join run: a round running, A with one hit
            gallery.Check("Start again: a new round from zero")
                .Do(Who.A, "press", "Start", null, 1.5f)
                .Expect(Who.Everyone, "Board", "text:No hits yet", 3f)
                .Expect(Who.A, "Accuracy", "text:Accuracy 0 %", 3f)
                .Expect(Who.Everyone, "Plates", "on")
                .Do(Who.A, "wait", null, "1")
                .Do(Who.A, "grab", "Blaster 1")
                .Do(Who.A, "use", "Blaster 1").Do(Who.A, "unuse", "Blaster 1")
                .Do(Who.A, "release", "Blaster 1")
                .Expect(Who.A, "Board", "text:1. You  1", 3f);
            yield return gallery;
        }

        // Lanes along +Z: the blasters lie on a rack at the front, the plates stand at the back. Blaster 3's lane passes
        // beside the plates (a miss). Every checked object is a direct child of the root, the plates below 'Plates'.
        private static void _qbShootingTop(ExhibitBuilder ctx)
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

            // 2 The plates: a Hit Target and a Feedback on each visible model
            var plates = ctx.Group("Plates", Vector3.zero);
            foreach (var (name, x) in new[] { ("Plate 1", -0.4f), ("Plate 2", 0.3f), ("Plate 3", 1.0f) })
            {
                var plate = ctx.Shape(name, PrimitiveType.Cube, new Vector3(x, laneY, plateZ), new Vector3(0.4f, 0.4f, 0.03f), Warm, plates);
                ctx.Add<BoxCollider>(plate);
                var target = ctx.Add<HitTarget>(plate);
                target.targets = HitTargetKind.ThisObject;
                var feedback = ctx.Add<Feedback>(plate);
                Wire.Call(target.OnHitEffect, feedback.PlaySuccess);
                Wire.Call(target.OnHit, hits.IncrementMine);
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
                // Not in the recipe: keeps a miss from reaching the exhibits behind the sign
                source.range = 3f;
                source.muzzle = ctx.Group("Muzzle", new Vector3(0f, 0f, 0.55f), model);
                var vibration = ctx.Add<ToolVibration>(blaster.gameObject);
                vibration.tool = blaster.gameObject;
                Wire.Call(source.OnScored, vibration.Pulse);
                Wire.Call(source.OnShot, shots.IncrementMine);
            }

            // Start (networked): a new round for everyone
            var start = ctx.Button("Start", ctx.OnPost(-0.3f), InteractiveButtonMode.Button, Green, "Start");
            start.networked = true;
            Wire.Call(start.OnClicked, hits.ResetAll);
            Wire.Call(start.OnClicked, shots.ResetAll);
            Wire.Call(start.OnClicked, clock.Restart);

            // 5 Plates up only while the clock runs
            var live = ctx.Add<EventGate>(ctx.Group("Live", new Vector3(0.3f, 0.5f, plateZ)).gameObject);
            live.inputs = new[] { "Clock running" };
            live.sources = new[] { new EventGateSource { component = clock, state = EventGateSourceState.TimerRunning } };
            live.mode = EventGateMode.AllOf;
            Wire.SetActive(live.OnSatisfied, plates.gameObject, true);
            Wire.SetActive(live.OnUnsatisfied, plates.gameObject, false);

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
    }
}
