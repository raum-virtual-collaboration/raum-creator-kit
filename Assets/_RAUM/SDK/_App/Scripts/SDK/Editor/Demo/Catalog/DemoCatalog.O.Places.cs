using System.Collections.Generic;
using Raum.Sdk;
using UnityEngine;

namespace RaumSdkTest.Demo
{
    public static partial class DemoCatalog
    {
        // Chunk C5 owns this file (O-36). The shared Lv… helpers are in DemoCatalog.O.LogicA.cs.
        [DemoGroup(DemoArea.Object, "Places on an object", 4)]
        private static IEnumerable<DemoSpec> PlacesOnObject()
        {
            // --- O-36 Spawner_SnapDropZone
            var dropZone = new DemoSpec
            {
                Id = "o-snap-drop-zone",
                Feature = "Spawner_SnapDropZone",
                WhatItDoes = "A Spawner_SnapDropZone is a place where a grabbed object snaps in. It takes only parts with a tag. It can show a wrong part, lock it, or close. Everyone sees the same part in the place.",
                Try = "1. Put the round part on Only round. 2. Switch Lock on. 3. Switch Close on. 4. Put the square part on Right or wrong. 5. Hold the tool inside the small box.",
                Expect = "Only the round part fits. Locked, it stays in. Closed, nothing snaps. The square part shows red. Tool here lights only for you.",
                BuiltWith = "Spawner_SnapDropZone ×4 — Allowed Tags; Lock Snapped Object via `SetLocked` and Snap Enabled via `SetSnapEnabled` from the Toggles' state events; Accept Wrong Parts (On Snapped / On Snapped Wrong → the lights); Start Snapped; Report While Snap Off with Snap Enabled off (On Object Entered / Exited run on the holder's device) · Carry Snapped Object (a place on a drawer): Demos / Showroom cabinet (phase 2) · every place has a visible mark — the zone shows nothing by itself · In a placed model: always set Allowed Tags",
                Needed = "Grabbable Spawner ×3, Tag Component ×3, Interactive Button ×2 (Toggle Lock, Toggle Close)",
                ManualCheck = "the Tool here light lights only for you, not for the other person",
                AlsoIn = "location, add-on, placed model (with Allowed Tags)",
                Footprint = Footprint.Large,
                SyncedBudget = 9,
                Build = ctx =>
                {
                    ctx.Grabbable("Round", PrimitiveType.Cylinder, ctx.OnTop(-0.9f, 0.55f), new Vector3(0.06f, 0.02f, 0.06f), ObjectAccent, "demo-round");
                    var square = ctx.Grabbable("Square", PrimitiveType.Cube, ctx.OnTop(-0.77f, 0.55f), new Vector3(0.07f, 0.04f, 0.07f), Red, "demo-square");
                    ctx.Grabbable("Tool", PrimitiveType.Cube, ctx.OnTop(-0.62f, 0.55f), new Vector3(0.04f, 0.04f, 0.14f), Amber, "demo-tool");
                    ctx.Group("Tool park", ctx.OnTop(-0.62f, 0.55f, 0.1f));

                    // Only round: lock and close from two toggles
                    var onlyRound = ctx.Place("Only round", ctx.OnTop(-0.3f, 0.5f), LvPlaceSize, "Only round", new[] { "demo-round" });
                    var lockButton = ctx.Button("Lock", ctx.OnTop(-0.3f, 0.1f), InteractiveButtonMode.Toggle, DriverGrey, "Lock");
                    var closeButton = ctx.Button("Close", ctx.OnTop(-0.1f, 0.1f), InteractiveButtonMode.Toggle, DriverGrey, "Close");
                    if (onlyRound != null)
                    {
                        Wire.Call<bool>(lockButton.OnChanged, onlyRound.SetLocked);
                        Wire.Call(closeButton.OnToggleOn, onlyRound.SetSnapEnabled, false);
                        Wire.Call(closeButton.OnToggleOff, onlyRound.SetSnapEnabled, true);
                        ctx.Changed(onlyRound);
                    }

                    // Right or wrong: every part snaps, the lights say which
                    var rightOrWrong = ctx.Place("Right or wrong", ctx.OnTop(0.1f, 0.5f), LvPlaceSize, "Right or wrong", new[] { "demo-round" });
                    var right = ctx.Lamp("Right light", ctx.OnTop(0.02f, 0.5f, 0.2f), Green);
                    var wrong = ctx.Lamp("Wrong light", ctx.OnTop(0.18f, 0.5f, 0.2f), Red);
                    if (rightOrWrong != null)
                    {
                        rightOrWrong.acceptWrongParts = true;
                        Wire.SetActive(rightOrWrong.OnSnapped, right, true);
                        Wire.SetActive(rightOrWrong.OnSnappedWrong, wrong, true);
                        Wire.SetActive(rightOrWrong.OnUnsnapped, right, false);
                        Wire.SetActive(rightOrWrong.OnUnsnapped, wrong, false);
                        ctx.Changed(rightOrWrong);
                    }

                    // Starts filled: the square part is in at the start
                    var startsFilled = ctx.Place("Starts filled", ctx.OnTop(0.5f, 0.5f), LvPlaceSize, "Starts filled", new[] { "demo-square" });
                    if (startsFilled != null)
                    {
                        startsFilled.startSnapped = square;
                        ctx.Changed(startsFilled);
                    }

                    // Work area: nothing snaps, the holder's device reports the tool inside
                    var workArea = ctx.Place("Work area", ctx.OnTop(0.85f, 0.5f, 0.15f), Vector3.one * 0.08f, "Work area", new[] { "demo-tool" });
                    var toolHere = ctx.Lamp("Tool here light", ctx.OnTop(0.85f, 0.5f, 0.35f), Blue);
                    if (workArea != null)
                    {
                        workArea.snapEnabled = false;
                        workArea.reportWhileSnapOff = true;
                        Wire.SetActive(workArea.OnObjectEntered, toolHere, true);
                        Wire.SetActive(workArea.OnObjectExited, toolHere, false);
                        ctx.Changed(workArea);
                    }
                },
            };
            dropZone.LocalIndicators.Add("Tool here light");
            dropZone.Check("a place that starts filled")
                .Expect(Who.Everyone, "Starts filled", "snapped:Square");
            dropZone.Check("only the round part fits")
                .Do(Who.A, "offer", "Only round", "Round", 0.8f).Expect(Who.Everyone, "Only round", "snapped:Round")
                .Do(Who.A, "unsnap", "Only round", null, 0.6f).Expect(Who.Everyone, "Only round", "snapped:none")
                // The square starts in Starts filled: take it out first, as a hand grab does (the runner's offer does not unsnap)
                .Do(Who.A, "unsnap", "Starts filled", null, 0.6f)
                .Do(Who.A, "offer", "Only round", "Square", 0.8f).Expect(Who.Everyone, "Only round", "snapped:none");
            dropZone.Check("Lock keeps the part in, unlocked it can be taken")
                .Do(Who.A, "snap", "Only round", "Round", 0.6f)
                .Do(Who.A, "press", "Lock").Expect(Who.Everyone, "Round", "locked")
                .Do(Who.A, "press", "Lock").Expect(Who.Everyone, "Round", "grabbable");
            dropZone.Check("closed, nothing snaps")
                .Do(Who.A, "unsnap", "Only round", null, 0.6f)
                .Do(Who.A, "press", "Close")
                .Do(Who.A, "offer", "Only round", "Round", 0.8f).Expect(Who.Everyone, "Only round", "snapped:none")
                .Do(Who.A, "press", "Close");
            dropZone.Check("right or wrong: the lights say which")
                .Do(Who.A, "offer", "Right or wrong", "Square", 0.8f).Expect(Who.Everyone, "Right or wrong", "snapped:Square").Expect(Who.Everyone, "Wrong light", "on")
                .Do(Who.A, "unsnap", "Right or wrong", null, 0.6f).Expect(Who.Everyone, "Wrong light", "off")
                .Do(Who.A, "snap", "Right or wrong", "Round", 0.6f).Expect(Who.Everyone, "Right light", "on");
            dropZone.Check("the tool in the work area lights Tool here for the holder")
                .Do(Who.A, "grab", "Tool").Do(Who.A, "move", "Tool", "Work area")
                .Expect(Who.A, "Tool here light", "on")
                .Do(Who.A, "move", "Tool", "Tool park").Do(Who.A, "release", "Tool", null, 0.6f);
            yield return dropZone;
        }
    }
}
