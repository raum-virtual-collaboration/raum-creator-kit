using System.Collections.Generic;
using Raum.Sdk;
using UnityEngine;
using UnityEngine.Events;

namespace RaumSdkTest.Showroom
{
    public static partial class ShowroomCatalog
    {
        /// <summary>A Unity property setter (set_pitch, set_volume, set_fillAmount) as a Dynamic float call.</summary>
        private static UnityAction<float> _setter(Object target, string setter) =>
            (UnityAction<float>)System.Delegate.CreateDelegate(typeof(UnityAction<float>), target, setter);

        [ShowroomZone(ShowroomZone.PeopleAndRoles)]
        private static IEnumerable<ExhibitSpec> PositionValueExhibits()
        {
            // --- Theremin: the right hand near a rod sets the pitch, the left hand over a ring the loudness
            var theremin = new ExhibitSpec
            {
                Id = "theremin",
                Title = "Play a tone with your hands",
                Try = "Hold your right hand near the rod: closer is higher. Raise your left hand above the ring: higher is louder. Take the left hand away to stop.",
                Expect = "The tone follows your hands at once; others hear the same, from the same player. With two people at it, the one who has been here longer plays.",
                BuiltWith = "Two Position Values, one Audio Source, no script · Rod: Distance to a Line, Hand Right, Whoever Is Inside, 0.05–0.6 m, 2 → 0.5 Exponential → Audio Source pitch (Dynamic float) · Ring: Box, Hand Left, Y 0 → 1, Go To Rest 0 → Audio Source volume; On Entered / On Exited → Playing light",
                ManualCheck = "play it with both hands; a second person hears the same",
                Footprint = ExhibitFootprint.Large,
                Build = ctx =>
                {
                    var rod = ctx.Group("Antenna", ctx.OnTop(0.4f, 0.4f));
                    ctx.Shape("Rod", PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0f), new Vector3(0.015f, 0.25f, 0.015f), RecipeStone, rod);
                    var pitch = ctx.Add<PositionValue>(rod.gameObject);
                    pitch.shape = PositionShape.Distance;
                    pitch.distanceTo = PositionDistanceTo.Line;
                    pitch.lineLength = 0.5f;
                    pitch.minDistance = 0.05f;
                    pitch.maxDistance = 0.6f;
                    pitch.source = PositionSource.Person;
                    pitch.anchor = PlayerAnchor.HandRight;
                    pitch.who = PositionWho.WhoeverIsInside;
                    pitch.distance = new PositionAxis { valueAtStart = 2f, valueAtEnd = 0.5f, curve = PositionCurve.Exponential, onExit = PositionExit.Hold, restValue = 1f };
                    pitch.smoothSeconds = 0.05f;
                    pitch.roundDigits = -1;
                    ctx.Group("Near point", new Vector3(0.10f, 0.25f, 0f), rod);
                    ctx.Group("Far point", new Vector3(0.55f, 0.25f, 0f), rod);

                    var ring = ctx.Group("Loop volume", ctx.OnTop(-0.4f, 0.4f));
                    ctx.Shape("Ring N", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.15f), new Vector3(0.3f, 0.02f, 0.02f), Warm, ring);
                    ctx.Shape("Ring S", PrimitiveType.Cube, new Vector3(0f, 0.02f, -0.15f), new Vector3(0.3f, 0.02f, 0.02f), Warm, ring);
                    ctx.Shape("Ring E", PrimitiveType.Cube, new Vector3(0.15f, 0.02f, 0f), new Vector3(0.02f, 0.02f, 0.3f), Warm, ring);
                    ctx.Shape("Ring W", PrimitiveType.Cube, new Vector3(-0.15f, 0.02f, 0f), new Vector3(0.02f, 0.02f, 0.3f), Warm, ring);
                    var volume = ctx.Add<PositionValue>(ring.gameObject);
                    volume.shape = PositionShape.Box;
                    volume.center = new Vector3(0f, 0.2f, 0f);
                    volume.size = new Vector3(0.3f, 0.25f, 0.3f);
                    volume.source = PositionSource.Person;
                    volume.anchor = PlayerAnchor.HandLeft;
                    volume.who = PositionWho.WhoeverIsInside;
                    volume.y = new PositionAxis { valueAtStart = 0f, valueAtEnd = 1f, onExit = PositionExit.GoToRest, restValue = 0f };
                    volume.smoothSeconds = 0.05f;
                    volume.roundDigits = -1;
                    ctx.Group("Top point", new Vector3(0f, 0.32f, 0f), ring);
                    ctx.Group("Mid point", new Vector3(0f, 0.2f, 0f), ring);

                    var speaker = ctx.Group("Speaker", ctx.OnTop(0f, 0.6f, 0.1f));
                    ctx.Shape("Box", PrimitiveType.Cube, Vector3.zero, new Vector3(0.16f, 0.2f, 0.12f), RecipeStone, speaker);
                    var audio = speaker.gameObject.AddComponent<AudioSource>();
                    audio.clip = _toneClip();
                    audio.loop = true;
                    audio.playOnAwake = true;
                    audio.volume = 0f;
                    audio.pitch = 1f;
                    audio.spatialBlend = 1f;
                    audio.spatialize = true;
                    audio.minDistance = 1f;
                    audio.maxDistance = 10f;
                    speaker.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 3000f; // untested in a bundle: drop this line if it sounds worse

                    Wire.Call<float>(pitch.OnDistanceChanged, _setter(audio, "set_pitch"));
                    Wire.Call<float>(volume.OnYChanged, _setter(audio, "set_volume"));

                    var playing = ctx.Light("Playing light", ctx.OnTop(-0.4f, 0.1f, 0.05f), Green);
                    Wire.SetActive(volume.OnEntered, playing, true);
                    Wire.SetActive(volume.OnExited, playing, false);
                    ctx.Caption(playing.transform, "Playing");
                },
            };
            theremin.Check("silent at start")
                .Expect(Who.Everyone, "Loop volume", "pv-outside").Expect(Who.Everyone, "Loop volume", "pv-y:0")
                .Expect(Who.Everyone, "Antenna", "pv-outside").Expect(Who.Everyone, "Playing light", "off");
            theremin.Check("another player's hands play it").OnlyWithTwo()
                .Do(Who.A, "test-hand", "Antenna/Near point", "right").Do(Who.B, "test-hand", "Antenna/Near point", "right")
                .Expect(Who.Everyone, "Antenna", "pv-inside").Expect(Who.Everyone, "Antenna", "pv-notmine").Expect(Who.Everyone, "Antenna", "pv-dist:1.763", 3f)
                .Do(Who.A, "test-hand", "Antenna/Far point", "right").Do(Who.B, "test-hand", "Antenna/Far point", "right")
                .Expect(Who.Everyone, "Antenna", "pv-dist:0.567", 3f)
                .Do(Who.A, "test-hand", "Loop volume/Top point", "left").Do(Who.B, "test-hand", "Loop volume/Top point", "left")
                .Expect(Who.Everyone, "Loop volume", "pv-y:0.98", 3f).Expect(Who.Everyone, "Playing light", "on")
                .Do(Who.A, "test-hand", null, "left-off").Do(Who.B, "test-hand", null, "left-off")
                .Expect(Who.Everyone, "Loop volume", "pv-y:0", 3f).Expect(Who.Everyone, "Playing light", "off")
                .Do(Who.A, "test-hand", null, "right-off").Do(Who.B, "test-hand", null, "right-off")
                .Expect(Who.Everyone, "Antenna", "pv-outside").Expect(Who.Everyone, "Antenna", "pv-dist:0.567"); // Hold
            yield return theremin;

            // --- Puck pad: an object (the puck's model) over a pad sets two bars
            var puckPad = new ExhibitSpec
            {
                Id = "puck-pad",
                Title = "A puck that sets two bars",
                Try = "Slide the puck over the pad: left-right fills the first bar, front-back the second. Lift it off the pad.",
                Expect = "The bars follow the puck for everyone (the puck is synced); off the pad they empty.",
                BuiltWith = "Position Value: Box over the pad, Source Object = the puck's model (below its Grabbable Spawner), X → bar 1 fillAmount, Z → bar 2 fillAmount (Dynamic float), Go To Rest 0",
                Footprint = ExhibitFootprint.Medium,
                Build = ctx =>
                {
                    var pad = ctx.Group("Pad", ctx.OnTop(0.2f, 0.3f));
                    ctx.Shape("Pad plate", PrimitiveType.Cube, new Vector3(0f, 0.005f, 0f), new Vector3(0.4f, 0.01f, 0.4f), Blue, pad);
                    var puck = ctx.Grabbable("Puck", PrimitiveType.Cylinder, ctx.OnTop(-0.45f, 0.3f), new Vector3(0.08f, 0.015f, 0.08f), Warm);
                    var puckModel = puck.transform.GetChild(0); // the model: ctx.Grabbable's only child

                    var pv = ctx.Add<PositionValue>(pad.gameObject);
                    pv.shape = PositionShape.Box;
                    pv.center = new Vector3(0f, 0.1f, 0f);
                    pv.size = new Vector3(0.4f, 0.2f, 0.4f);
                    pv.source = PositionSource.Object;
                    pv.target = puckModel;
                    pv.x = new PositionAxis { onExit = PositionExit.GoToRest, restValue = 0f };
                    pv.z = new PositionAxis { onExit = PositionExit.GoToRest, restValue = 0f };
                    pv.smoothSeconds = 0.05f;
                    pv.roundDigits = 2;
                    ctx.Group("Point A", new Vector3(-0.1f, 0.05f, 0.1f), pad);
                    ctx.Group("Away point", ctx.OnTop(-0.45f, 0.3f, 0.05f));

                    var barX = _fillBar(ctx, "X bar", ctx.OnTop(0.2f, 0.58f, 0.3f));
                    var barZ = _fillBar(ctx, "Z bar", ctx.OnTop(0.2f, 0.58f, 0.36f));
                    barX.fillAmount = 0f;
                    barZ.fillAmount = 0f;
                    Wire.Call<float>(pv.OnXChanged, _setter(barX, "set_fillAmount"));
                    Wire.Call<float>(pv.OnZChanged, _setter(barZ, "set_fillAmount"));
                },
            };
            puckPad.Check("the puck on the pad sets X and Z for everyone")
                .Expect(Who.Everyone, "Pad", "pv-outside")
                .Do(Who.A, "move", "Puck", "Pad/Point A", seconds: 0.6f)
                .Expect(Who.Everyone, "Pad", "pv-inside", 3f).Expect(Who.Everyone, "Pad", "pv-x:0.25", 3f).Expect(Who.Everyone, "Pad", "pv-z:0.75", 3f)
                .Do(Who.A, "move", "Puck", "Away point", seconds: 0.6f)
                .Expect(Who.Everyone, "Pad", "pv-outside", 3f).Expect(Who.Everyone, "Pad", "pv-x:0", 3f);
            yield return puckPad;

            // --- Raise hand: each person measures themselves (Only Me)
            var raiseHand = new ExhibitSpec
            {
                Id = "raise-hand",
                Title = "Raise your hand — or duck",
                Try = "Stand on the field. Raise your right hand high: the Hand up light turns on. Duck down: the Ducked light turns on.",
                Expect = "Only you see your own lights: each person measures themselves (Only Me).",
                BuiltWith = "Two Position Values (Box over the field, Only Me): Hand Right Y and Head Y → Value Formula (hand > 0.7 / head < 0.3) → Event Gate (Value Formula at least 1) → light",
                ManualCheck = "raise your right hand: Hand up turns on, only for you",
                Footprint = ExhibitFootprint.Floor,
                FloorWidth = 2.0f,
                FloorDepth = 2.0f,
                Build = ctx =>
                {
                    ctx.Shape("Field", PrimitiveType.Cube, new Vector3(0f, 0.005f, 1.0f), new Vector3(1.2f, 0.01f, 1.2f), PeopleZoneGreen);
                    var zones = new[]
                    {
                        (name: "Hand zone", anchor: PlayerAnchor.HandRight, expression: "hand > 0.7", variable: "hand", lamp: "Hand up light", lampY: 1.9f),
                        (name: "Head zone", anchor: PlayerAnchor.Head, expression: "head < 0.3", variable: "head", lamp: "Ducked light", lampY: 1.6f),
                    };
                    foreach (var zone in zones)
                    {
                        var hand = zone.name == "Hand zone";
                        var zoneGo = ctx.Group(zone.name, new Vector3(0f, 0f, 1.0f));
                        var pv = ctx.Add<PositionValue>(zoneGo.gameObject);
                        pv.shape = PositionShape.Box;
                        pv.center = new Vector3(0f, 1.3f, 0f);
                        pv.size = new Vector3(1.2f, 1.4f, 1.2f);
                        pv.source = PositionSource.Person;
                        pv.anchor = zone.anchor;
                        pv.who = PositionWho.OnlyMe;
                        pv.y = new PositionAxis { valueAtStart = 0f, valueAtEnd = 1f, onExit = PositionExit.GoToRest, restValue = hand ? 0f : 1f }; // rest = standing: "head < 0.3" is off with nobody there
                        pv.smoothSeconds = 0f;
                        pv.roundDigits = 2;

                        var formula = ctx.Formula(zone.name + " formula", new Vector3(0f, 0f, 1.0f), zone.expression, (zone.variable, pv, FormulaSourceMember.PositionY));
                        var gate = ctx.Add<EventGate>(formula.gameObject);
                        gate.inputs = new[] { zone.name };
                        gate.sources = new[] { new EventGateSource { component = formula, state = EventGateSourceState.FormulaAtLeast, number = 1f } };
                        gate.mode = EventGateMode.AllOf;

                        var light = ctx.Light(zone.lamp, new Vector3(hand ? -0.3f : 0.3f, zone.lampY, 1.9f), hand ? Green : Blue);
                        Wire.SetActive(gate.OnSatisfied, light, true);
                        Wire.SetActive(gate.OnUnsatisfied, light, false);
                        ctx.Caption(light.transform, hand ? "Hand up" : "Ducked");
                    }

                    ctx.Group("Stand point", new Vector3(0f, 0f, 1.0f));
                    ctx.Group("Duck point", new Vector3(0f, -0.8f, 1.0f));
                    ctx.Group("High point", new Vector3(0f, 1.95f, 1.0f));
                },
            };
            raiseHand.LocalIndicators.Add("Hand up light");
            raiseHand.LocalIndicators.Add("Ducked light");
            raiseHand.Check("ducking lights Ducked, only on this device")
                .Do(Who.A, "enter", "Stand point").Expect(Who.A, "Head zone", "pv-inside").Expect(Who.A, "Head zone", "pv-mine").Expect(Who.A, "Ducked light", "off")
                .Do(Who.A, "enter", "Duck point").Expect(Who.A, "Ducked light", "on", 3f)
                .Do(Who.A, "leave").Expect(Who.A, "Head zone", "pv-outside").Expect(Who.A, "Ducked light", "off", 3f);
            yield return raiseHand;
        }
    }
}
