using System.Collections.Generic;
using Raum.Sdk;
using UnityEngine;

namespace RaumSdkTest.Demo
{
    public static partial class DemoCatalog
    {
        private static readonly Color LRideFloor = new Color(0.45f, 0.4f, 0.3f);
        private static readonly Color LRideRail = new Color(0.5f, 0.52f, 0.56f);

        // Chunk C7 owns this file (L-17): Ride Area.
        [DemoGroup(DemoArea.Location, "Platforms", 3)]
        private static IEnumerable<DemoSpec> Platforms()
        {
            // --- L-17 Ride Area
            var ride = new DemoSpec
            {
                Id = "l-ride-area",
                Feature = "Ride Area",
                WhatItDoes = "A Ride Area is a floor that moves and takes the people on it along. A lift, a shuttle, a flying platform. Everyone sees it at the same place, also people who come in later.",
                Try = "1. Step onto the platform. 2. Press Go to B. 3. Press Next. 4. Press Go to A while it still moves.",
                Expect = "The platform carries you to the other stop in about 8 seconds. Stop shows where it is. It keeps a call made while it moves. On board shows only to you.",
                BuiltWith = "Ride Area (Motion Stops A, B; Start Stop 0; Speed 1 m/s; Acceleration 0.5; Departure Delay 1; Wait At Stop 3; Remember Calls; Wrap Around) · `GoToStop(0 / 1)`, `Next()` from On Clicked (a step call: from On Clicked, never from a state event) · On Stop Reached → Value Display, On Arrived / On Started → the Arrived light, On Ride Finished → chime, On Local Boarded / Left → the On board light · stop markers are siblings of the Ride Area",
                Needed = "Interactive Button ×3 on board (Go to A, Go to B, Next), Value Display",
                AlsoIn = "add-on, placed model (not in a display scene)",
                ManualCheck = "ride it; speed ≤ 1.5 m/s; a clip ride with seats: Demos / Rides",
                Footprint = Footprint.Floor,
                FloorWidth = 12f,
                FloorDepth = 5f,
                SyncedBudget = 4,
                Build = ctx =>
                {
                    // The two stops 6 m apart, same rotation: markers beside the Ride Area (not below it)
                    var stops = ctx.Group("Stops", Vector3.zero);
                    var stopA = ctx.Group("Stop A", new Vector3(-3f, 0f, 2.5f), stops);
                    var stopB = ctx.Group("Stop B", new Vector3(3f, 0f, 2.5f), stops);
                    ctx.Decor("Stop A plate", PrimitiveType.Cube, new Vector3(-3f, 0.01f, 2.5f), new Vector3(3.2f, 0.02f, 3.2f), ZoneGreen * 0.6f);
                    ctx.Decor("Stop B plate", PrimitiveType.Cube, new Vector3(3f, 0.01f, 2.5f), new Vector3(3.2f, 0.02f, 3.2f), ZoneGreen * 0.6f);
                    ctx.Text("Stop A caption", new Vector3(-3f, 0.02f, 0.65f), "A", 0.012f).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    ctx.Text("Stop B caption", new Vector3(3f, 0.02f, 0.65f), "B", 0.012f).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                    // The platform: a solid floor 3 x 3 m (people stand on it) with two railings
                    var platform = ctx.Group("Platform", stopA.localPosition);
                    var floor = ctx.Shape("Floor", PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), new Vector3(3f, 0.1f, 3f), LRideFloor, platform);
                    floor.AddComponent<BoxCollider>();
                    foreach (var side in new[] { -1f, 1f })
                        ctx.Shape(side < 0 ? "Railing left" : "Railing right", PrimitiveType.Cube, new Vector3(side * 1.48f, 0.6f, 0f), new Vector3(0.04f, 1f, 3f), LRideRail, platform);

                    var area = ctx.Add<RideArea>(platform.gameObject);
                    area.motion = RideMotion.Stops;
                    var first = new RideStop { marker = stopA };
                    var second = new RideStop { marker = stopB };
                    DemoKit.InitEvents(first);
                    DemoKit.InitEvents(second);
                    area.stops = new[] { first, second };
                    area.startStop = 0;
                    area.speed = 1f;
                    area.acceleration = 0.5f;
                    area.departureDelay = 1f;
                    area.waitAtStop = 3f;
                    area.rememberCalls = true;
                    area.wrapAround = true;

                    // On board, at the front edge of the platform: the three calls, the stop number, two lights
                    var console = ctx.Group("Console", new Vector3(0f, 0f, -1.3f), platform);
                    var stand = ctx.Shape("Stand", PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), new Vector3(0.8f, 0.9f, 0.2f), LRideRail, console);
                    stand.AddComponent<BoxCollider>();
                    var goA = ctx.Button("Go to A", new Vector3(-0.25f, 1.0f, 0f), InteractiveButtonMode.Button, DriverGrey, null, console);
                    Wire.Call(goA.OnClicked, area.GoToStop, 0);
                    var goB = ctx.Button("Go to B", new Vector3(0f, 1.0f, 0f), InteractiveButtonMode.Button, DriverGrey, null, console);
                    Wire.Call(goB.OnClicked, area.GoToStop, 1);
                    var next = ctx.Button("Next", new Vector3(0.25f, 1.0f, 0f), InteractiveButtonMode.Button, DriverGrey, null, console);
                    Wire.Call(next.OnClicked, area.Next);
                    ctx.Text("Go to A caption", new Vector3(-0.25f, 0.92f, -0.106f), "Go to A", 0.0042f, console);
                    ctx.Text("Go to B caption", new Vector3(0f, 0.92f, -0.106f), "Go to B", 0.0042f, console);
                    ctx.Text("Next caption", new Vector3(0.25f, 0.92f, -0.106f), "Next", 0.0042f, console);

                    var stopText = ctx.Readout("Stop", new Vector3(0f, 1.45f, -0.05f), "Stop: ", "0", console);
                    Wire.Call<int>(area.OnStopReached, stopText.SetNumber);
                    var arrived = ctx.Light("Arrived light", new Vector3(-0.3f, 1.2f, 0f), Green, parent: console);
                    Wire.SetActive(area.OnArrived, arrived, true);
                    Wire.SetActive(area.OnStarted, arrived, false);
                    var onBoard = ctx.Light("On board light", new Vector3(0.3f, 1.2f, 0f), White, parent: console);
                    Wire.SetActive(area.OnLocalBoarded, onBoard, true);
                    Wire.SetActive(area.OnLocalLeft, onBoard, false);

                    var chime = ctx.AudioTone("Chime", new Vector3(0f, 1.1f, 0f), 660, 0.5f, console);
                    Wire.Call(area.OnRideFinished, chime.Play);
                },
            };
            ride.LocalIndicators.Add("Platform/Console/On board light");
            ride.Check("to B and back with Next: Stop and Arrived follow, for everyone")
                .Do(Who.A, "press", "Platform/Console/Go to B")
                .LWait(Who.A, 9f)
                .Expect(Who.Everyone, "Platform/Console/Stop", "text:Stop: 1", 5f)
                .Expect(Who.Everyone, "Platform/Console/Arrived light", "on", 2f)
                .Do(Who.A, "press", "Platform/Console/Next")
                .LWait(Who.A, 9f)
                .Expect(Who.Everyone, "Platform/Console/Stop", "text:Stop: 0", 5f);
            ride.Check("a call made while it moves is kept")
                .Do(Who.A, "press", "Platform/Console/Go to B")
                .Do(Who.A, "press", "Platform/Console/Go to A")
                .LWait(Who.A, 22f)
                .Expect(Who.Everyone, "Platform/Console/Stop", "text:Stop: 0", 6f);
            yield return ride;
        }
    }
}

namespace RaumSdkTest.Demo
{
    internal static class LCheckExtensions
    {
        /// <summary>A long wait as steps of 2.5 s: the runner evaluates each step on the main thread, which times out after 5 s.</summary>
        public static DemoCheck LWait(this DemoCheck check, Who who, float seconds)
        {
            for (var left = seconds; left > 0f; left -= 2.5f) check.Do(who, "wait", null, Mathf.Min(2.5f, left).ToString(System.Globalization.CultureInfo.InvariantCulture), 0f);
            return check;
        }
    }
}
