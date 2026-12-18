using System.Collections.Generic;
using Raum.Sdk;
using UnityEditor;
using UnityEngine;

namespace RaumSdkTest.Showroom
{
    public static partial class ShowroomCatalog
    {
        private static readonly Color MovementFloor = new Color(0.45f, 0.4f, 0.3f);
        private static readonly Color MovementRail = new Color(0.5f, 0.52f, 0.56f);

        /// <summary>A ride platform: floor (solid, people stand on it) and two railings; the Ride Area goes on its root.</summary>
        private static Transform _movementPlatform(ExhibitBuilder ctx, string name, Vector3 localPosition, float size)
        {
            var platform = ctx.Group(name, localPosition);
            var floor = ctx.Shape("Floor", PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), new Vector3(size, 0.1f, size), MovementFloor, platform);
            floor.AddComponent<BoxCollider>();
            foreach (var side in new[] { -1f, 1f })
                ctx.Shape(side < 0 ? "Railing left" : "Railing right", PrimitiveType.Cube, new Vector3(side * (size * 0.5f - 0.02f), 0.6f, 0f), new Vector3(0.04f, 1f, size), MovementRail, platform);
            return platform;
        }

        private static RideStop _movementStop(Transform marker)
        {
            var stop = new RideStop { marker = marker };
            ShowroomKit.InitEvents(stop);
            return stop;
        }

        /// <summary>A Spawner_TeleportDestination below the platform: a stand point that rides along, facing -Z (the console and the visitors).</summary>
        private static void _movementStandPoint(Transform platform, Vector3 localPosition)
        {
            var prefab = ShowroomKit.SpawnerPrefab("Spawner_TeleportDestination");
            if (prefab == null) return;
            var seat = (GameObject)PrefabUtility.InstantiatePrefab(prefab, platform);
            seat.name = "Stand point (rides along)";
            seat.transform.localPosition = localPosition;
            seat.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }

        [ShowroomZone(ShowroomZone.Movement)]
        private static IEnumerable<ExhibitSpec> Movement()
        {
            // --- A lift between floors
            var lift = new ExhibitSpec
            {
                Id = "lift",
                Title = "A lift between floors (a shuttle works the same)",
                Try = "Teleport onto the platform. Call it with Ground / Upper at the post, or ride with Up / Down on board.",
                Expect = "Everyone on board rides along to the upper floor; the floor lights show where it stands; the gate up there opens on arrival.",
                BuiltWith = "Ride Area (Stops: one marker per floor, Wrap Around off) · call buttons → GoToStop(n) · Up/Down on board → Next / Previous · stop On Arrived / On Leaving → floor light, gate Open / Close · a shuttle or ferry A ↔ B: the stops side by side, Wrap Around on, one Go → Next()",
                ManualCheck = "ride it in the headset: the white light shows you are on board, you stay where you stand",
                Footprint = ExhibitFootprint.Floor,
                FloorWidth = 5f,
                FloorDepth = 2.6f,
                Build = ctx =>
                {
                    var start = new Vector3(-0.3f, 0f, 1.3f);

                    // Markers outside the Ride Area: one per floor
                    var stops = ctx.Group("Stops", Vector3.zero);
                    var ground = ctx.Group("Stop 0 (ground)", start, stops);
                    var upper = ctx.Group("Stop 1 (upper floor)", start + new Vector3(0f, 2.5f, 0f), stops);

                    // Upper landing with a gate that opens when the lift arrives there
                    var landing = ctx.Group("Upper landing", new Vector3(1.65f, 2.5f, 1.3f));
                    var deck = ctx.Shape("Deck", PrimitiveType.Cube, new Vector3(0f, -0.05f, 0f), new Vector3(1.5f, 0.1f, 2f), MovementFloor, landing);
                    deck.AddComponent<BoxCollider>();
                    ctx.Shape("Column", PrimitiveType.Cube, new Vector3(0.6f, -1.3f, 0.8f), new Vector3(0.1f, 2.5f, 0.1f), MovementRail, landing);
                    ctx.Shape("Column 2", PrimitiveType.Cube, new Vector3(0.6f, -1.3f, -0.8f), new Vector3(0.1f, 2.5f, 0.1f), MovementRail, landing);
                    var gateGo = ctx.Group("Gate", new Vector3(-0.73f, 0f, -0.95f), landing);
                    var gate = ctx.Add<InteractiveHinge>(gateGo.gameObject);
                    gate.axis = HingeAxis.Y;
                    gate.minAngle = 0f;
                    gate.maxAngle = 90f;
                    gate.operatedBy = HingeOperation.Button;
                    gate.swingSpeed = 120f;
                    ctx.Shape("Leaf", PrimitiveType.Cube, new Vector3(0f, 0.5f, 0.95f), new Vector3(0.04f, 1f, 1.9f), MovementRail, gateGo);
                    var gateLight = ctx.Light("Gate open light", new Vector3(0f, 1.2f, 0f), Green, parent: landing);
                    Wire.SetActive(gate.OnOpenChanged, gateLight);

                    var groundStop = _movementStop(ground);
                    var upperStop = _movementStop(upper);
                    var floorLights = ctx.Group("Floor lights", new Vector3(-1.75f, 1.6f, 1.3f));
                    var groundLight = ctx.Light("Ground floor light", Vector3.zero, Green, parent: floorLights);
                    var upperLight = ctx.Light("Upper floor light", new Vector3(0f, 0.15f, 0f), Green, parent: floorLights);
                    Wire.SetActive(groundStop.OnArrived, groundLight, true);
                    Wire.SetActive(groundStop.OnLeaving, groundLight, false);
                    Wire.SetActive(upperStop.OnArrived, upperLight, true);
                    Wire.SetActive(upperStop.OnLeaving, upperLight, false);
                    Wire.Call(upperStop.OnArrived, gate.Open);
                    Wire.Call(upperStop.OnLeaving, gate.Close);

                    var platform = _movementPlatform(ctx, "Lift", start, 2f);
                    var area = ctx.Add<RideArea>(platform.gameObject);
                    area.motion = RideMotion.Stops;
                    area.stops = new[] { groundStop, upperStop };
                    area.startStop = 0;
                    area.speed = 1.2f;
                    area.acceleration = 1.5f;
                    area.departureDelay = 0.6f;
                    area.rememberCalls = true;
                    area.waitAtStop = 1f;     // a Down pressed while it still slows into the upper stop is a remembered call: it left only Wait At Stop + Departure Delay (was 3 + 1 s) after the arrival (user 2026-10-13)
                    area.wrapAround = false;

                    // On board: Up / Down and a stand point; a light for "you are on board" (per person)
                    var console = ctx.Group("Console", new Vector3(-0.7f, 0f, -0.7f), platform);
                    ctx.Shape("Stand", PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(0.3f, 0.9f, 0.2f), MovementRail, console);
                    var upButton = ctx.Button("Up", new Vector3(0.07f, 0.95f, 0f), InteractiveButtonMode.Button, Green, parent: console);
                    Wire.Call(upButton.OnClicked, area.Next);
                    var downButton = ctx.Button("Down", new Vector3(-0.07f, 0.95f, 0f), InteractiveButtonMode.Button, Red, parent: console);
                    Wire.Call(downButton.OnClicked, area.Previous);
                    // The rider stands behind the console (+Z) looking toward -Z: the label faces them, Up on their left
                    ctx.Text("Console label", new Vector3(0f, 1.1f, 0f), "Up   Down", 0.0055f, console).transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    ctx.Text("Console front label", new Vector3(0f, 0.8f, -0.105f), "Down   Up\n(on board)", 0.005f, console);
                    var onBoard = ctx.Light("On board light", new Vector3(0f, 1.25f, 0f), White, parent: console);
                    Wire.SetActive(area.OnLocalBoarded, onBoard, true);
                    Wire.SetActive(area.OnLocalLeft, onBoard, false);
                    _movementStandPoint(platform, new Vector3(0.4f, 0.1f, 0.3f));

                    var callGround = ctx.Button("Call ground", ctx.OnPost(-0.3f), InteractiveButtonMode.Button, Warm, "Ground");
                    Wire.Call(callGround.OnClicked, area.GoToStop, 0);
                    var callUpper = ctx.Button("Call upper", ctx.OnPost(-0.12f), InteractiveButtonMode.Button, Warm, "Upper");
                    Wire.Call(callUpper.OnClicked, area.GoToStop, 1);
                },
            };
            lift.LocalIndicators.Add("Lift/Console/On board light");
            lift.Check("up and down for everyone, the gate opens on arrival")
                .Expect(Who.Everyone, "Floor lights/Ground floor light", "on")
                .Do(Who.A, "press", "Call upper").Do(Who.A, "wait", null, "3", 0f)
                .Expect(Who.Everyone, "Floor lights/Upper floor light", "on", 3.5f).Expect(Who.Everyone, "Floor lights/Ground floor light", "off")
                .Expect(Who.Everyone, "Upper landing/Gate open light", "on")
                .Do(Who.B, "press", "Call ground").Do(Who.B, "wait", null, "3", 0f)
                .Expect(Who.Everyone, "Floor lights/Ground floor light", "on", 3.5f).Expect(Who.Everyone, "Upper landing/Gate open light", "off");
            // Boarding needs a player rig (RideCarrier follows VRTK's play area / the XR rig); the test scene has none —
            // the "on board" light is checked by hand
            yield return lift;

            // --- A flight on demand
            var flight = new ExhibitSpec
            {
                Id = "flight-on-demand",
                Title = "A flight on demand",
                Try = "Teleport onto the platform (its marker). On the console in front of you: Fly, then Return to come back. Call back at the post brings an empty platform home.",
                Expect = "The platform flies its recorded path once and holds at the end; Return flies it back. Everyone sees the same flight.",
                BuiltWith = "Ride Area (Motion Clip, Playback Once, Play On Start off; the clip is made on the platform itself) · Fly on board → PlayClip, Return on board and Call back at the post → PlayClipBackward · On Started / On Arrived → the light",
                ManualCheck = "ride it in the headset: smooth start and stop, you stay level",
                Footprint = ExhibitFootprint.Floor,
                FloorWidth = 3.6f,
                FloorDepth = 2.6f,
                Build = ctx =>
                {
                    var start = new Vector3(0.4f, 0f, 1.1f);
                    var platform = _movementPlatform(ctx, "Flyer", start, 1.4f);
                    var area = ctx.Add<RideArea>(platform.gameObject);
                    area.motion = RideMotion.Clip;
                    area.playback = RideClipPlayback.Once;
                    area.playOnStart = false;
                    area.departureDelay = 1f;
                    area.clip = _movementFlightClip(start);
                    _movementStandPoint(platform, new Vector3(0.2f, 0.1f, 0f));

                    var flying = ctx.Light("Flying light", ctx.OnPost(0.1f) + new Vector3(0f, 0.2f, 0f), Warm);
                    ctx.Caption(flying.transform, "Flying");
                    Wire.SetActive(area.OnStarted, flying, true);
                    Wire.SetActive(area.OnArrived, flying, false);

                    // On board: a console with two big buttons within reach of the stand point (the post is out of
                    // reach from the platform), facing the rider
                    var console = ctx.Group("Console", new Vector3(-0.4f, 0f, -0.45f), platform);
                    ctx.Shape("Stand", PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(0.42f, 0.9f, 0.22f), MovementRail, console);
                    ctx.Shape("Top", PrimitiveType.Cube, new Vector3(0f, 0.955f, 0f), new Vector3(0.44f, 0.01f, 0.24f), new Color(0.15f, 0.17f, 0.2f), console);
                    var fly = ctx.Button("Fly", new Vector3(0.1f, 0.96f, 0f), InteractiveButtonMode.Button, Green, parent: console);
                    fly.transform.localScale = new Vector3(0.12f, 0.05f, 0.12f);
                    Wire.Call(fly.OnClicked, area.PlayClip);
                    var back = ctx.Button("Return", new Vector3(-0.1f, 0.96f, 0f), InteractiveButtonMode.Button, White, parent: console);
                    back.transform.localScale = new Vector3(0.12f, 0.05f, 0.12f);
                    Wire.Call(back.OnClicked, area.PlayClipBackward);
                    // The rider stands behind the console (+Z) looking toward -Z: the label faces them, Fly on their left
                    ctx.Text("Console label", new Vector3(0f, 1.12f, 0f), "Fly        Return", 0.0075f, console).transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    // And for the people outside, on the front of the stand (from there Fly is on the right)
                    ctx.Text("Console front label", new Vector3(0f, 0.8f, -0.115f), "Return     Fly\n(ride on the platform)", 0.006f, console);

                    // At the post: call an empty platform back
                    var recall = ctx.Button("Recall", ctx.OnPost(-0.3f), InteractiveButtonMode.Button, Warm, "Call back");
                    Wire.Call(recall.OnClicked, area.PlayClipBackward);
                },
            };
            flight.Check("out and back for everyone")
                .Expect(Who.Everyone, "Flying light", "off")
                .Do(Who.A, "press", "Fly").Expect(Who.Everyone, "Flying light", "on", 2.5f)
                .Do(Who.A, "wait", null, "3", 0f).Do(Who.A, "wait", null, "2", 0f).Expect(Who.Everyone, "Flying light", "off", 3.5f)
                .Do(Who.B, "press", "Return").Expect(Who.Everyone, "Flying light", "on", 2.5f)
                .Do(Who.B, "wait", null, "3", 0f).Do(Who.B, "wait", null, "2", 0f).Expect(Who.Everyone, "Flying light", "off", 3.5f);
            yield return flight;
        }

        /// <summary>Flight clip in the exhibit's space (local position of the platform): up, forward with a quarter turn, 4 s.</summary>
        private static AnimationClip _movementFlightClip(Vector3 start)
        {
            var folder = ShowroomKit.GeneratedDir + "/Animation";
            System.IO.Directory.CreateDirectory(folder);
            var path = folder + "/Flight.anim";

            var keys = new[]
            {
                (t: 0f, p: start, yaw: 0f),
                (t: 1.5f, p: start + new Vector3(0f, 1.2f, 0f), yaw: 0f),
                (t: 4f, p: start + new Vector3(-0.8f, 1.2f, 0.6f), yaw: 90f),
            };

            var clip = new AnimationClip { name = "Flight" };

            void Curve(string property, System.Func<(float t, Vector3 p, float yaw), float> value)
            {
                var curve = new AnimationCurve();
                foreach (var key in keys) curve.AddKey(new Keyframe(key.t, value(key)));
                for (var k = 0; k < curve.length; k++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, k, AnimationUtility.TangentMode.ClampedAuto);
                    AnimationUtility.SetKeyRightTangentMode(curve, k, AnimationUtility.TangentMode.ClampedAuto);
                }

                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), property), curve);
            }

            Curve("m_LocalPosition.x", k => k.p.x);
            Curve("m_LocalPosition.y", k => k.p.y);
            Curve("m_LocalPosition.z", k => k.p.z);
            Curve("localEulerAnglesRaw.y", k => k.yaw);

            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }
    }
}
