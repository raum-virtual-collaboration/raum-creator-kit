using System.Collections.Generic;
using _App.AppAssets.Tools.ToolFactory;
using Raum.Sdk;
using UnityEngine;

namespace RaumSdkTest.Demo
{
    public static partial class DemoCatalog
    {
        // Chunk C9 owns this file (L-27 … L-45): the specs of the RAUM placeholders. The prefabs themselves stand in the
        // placeholder street, the bays and at the pole (DemoSceneBuilder places them at their anchor heights); a slotted
        // spec adds only its sign. L-28 is a full station.
        [DemoGroup(DemoArea.Location, "Placeholders", 7)]
        private static IEnumerable<DemoSpec> Placeholders()
        {
            // --- L-27 Spawner_SpawnPoint (the spawn pad at the hub)
            yield return LPost("l-spawn-point", "Spawner_SpawnPoint", "Spawn",
                "A Spawner_SpawnPoint marks where people appear. Every location needs one.",
                "Look down: you arrived here.",
                "Everyone who enters this location starts on this pad.");

            // --- L-28 Spawner_TeleportDestination
            var teleport = new DemoSpec
            {
                Id = "l-teleport-destination",
                Feature = "Spawner_TeleportDestination",
                WhatItDoes = "A Spawner_TeleportDestination is a fixed place people teleport to by pointing at it. A stand point, a seat, or a teleporter that takes you elsewhere. People can teleport onto any floor; this adds exact places.",
                Try = "1. Point at the stand point and teleport. 2. Point at the seat. 3. Point at the pad in front of the podium. 4. Press Beam me.",
                Expect = "On the stand point you face the arrow. On the seat you sit at seated eye height. From the pad you arrive on the podium. Beam me takes only you there.",
                BuiltWith = "Spawner_TeleportDestination ×3 — stand point (default), seat (Adjust To Seated), teleporter (only `targetPosition` moved; `colliderPosition` and `defaultCursor` stay at the pad) · Beam me → `TeleportMe()` from On Clicked (per person; never from a state event) · destinations ≥ 1 m apart · the teleporter wall at the hub uses the same pattern",
                Needed = "Interactive Button (Beam me)",
                AlsoIn = "location, add-on, placed model (not in a display scene)",
                ManualCheck = "all three in the headset",
                Footprint = Footprint.Floor,
                FloorWidth = 6f,
                FloorDepth = 4f,
                SyncedBudget = 4,
                Build = ctx =>
                {
                    // Stand point: on the floor, an arrow shows the landing direction (+Z, away from the visitors' side)
                    var standObject = ctx.Spawner("Spawner_TeleportDestination", "Stand point", new Vector3(-1.5f, 0f, 1.5f), Quaternion.identity);
                    ctx.Decor("Arrow shaft", PrimitiveType.Cube, new Vector3(-1.5f, 0.012f, 2.0f), new Vector3(0.06f, 0.012f, 0.4f), Amber);
                    ctx.Decor("Arrow head left", PrimitiveType.Cube, new Vector3(-1.56f, 0.012f, 2.18f), new Vector3(0.05f, 0.012f, 0.18f), Amber)
                        .transform.localRotation = Quaternion.Euler(0f, -35f, 0f);
                    ctx.Decor("Arrow head right", PrimitiveType.Cube, new Vector3(-1.44f, 0.012f, 2.18f), new Vector3(0.05f, 0.012f, 0.18f), Amber)
                        .transform.localRotation = Quaternion.Euler(0f, 35f, 0f);

                    // Seat: a bench, Adjust To Seated
                    ctx.Decor("Bench", PrimitiveType.Cube, new Vector3(0f, 0.2f, 1.5f), new Vector3(0.8f, 0.4f, 0.4f), LWallColor, solid: true);
                    var seatObject = ctx.Spawner("Spawner_TeleportDestination", "Seat", new Vector3(0f, 0.4f, 1.5f), Quaternion.identity);
                    var seat = seatObject != null ? seatObject.GetComponent<TeleportDestinationSpawner>() : null;
                    if (seat != null)
                    {
                        seat.adjustToSeated = true;
                        ctx.Changed(seat);
                    }

                    // Teleporter: a pad whose targetPosition child is moved onto a 1 m podium 3 m away
                    ctx.Decor("Podium", PrimitiveType.Cube, new Vector3(1.8f, 0.15f, 3.4f), new Vector3(1f, 0.3f, 1f), ZoneGreen, solid: true);
                    DemoKit.Teleporter(ctx.Root, "Teleporter", ctx.Root.TransformPoint(new Vector3(1.8f, 0f, 0.4f)),
                        ctx.Root.TransformPoint(new Vector3(1.8f, 0.3f, 3.4f)), ctx.Root.eulerAngles.y);

                    var stand = standObject != null ? standObject.GetComponent<TeleportDestinationSpawner>() : null;
                    var beam = ctx.Button("Beam me", ctx.OnPost(-0.1f), InteractiveButtonMode.Button, DriverGrey, "Beam me");
                    if (stand != null) Wire.Call(beam.OnClicked, stand.TeleportMe);
                },
            };
            teleport.Check("Beam me runs")
                .Do(Who.A, "press", "Beam me")
                .Expect(Who.Everyone, "Beam me", "on");
            yield return teleport;

            // --- L-29 Spawner_ToolSpawner (Plus): one sign at each of the two bays
            yield return LPost("l-tool-spawner-wall", "Spawner_ToolSpawner · wall Plus", "BayWall",
                "The Plus: a panel where people pick the tool for this spot. The tool then stays here in every session.",
                "Press the Plus on the wall and pick a Canvas.",
                "The tool appears here for everyone. This Plus offers only wall tools.");
            yield return LPost("l-tool-spawner-floor", "Spawner_ToolSpawner · floor Plus", "BayFloor",
                "The Plus: a panel where people pick the tool for this spot. The tool then stays here in every session.",
                "Press the Plus on the floor and pick a table.",
                "The tool appears here for everyone. This Plus offers only floor tools.");

            // --- L-30 … L-45 compact posts, in the order of the placeholder street
            yield return LPost("l-tool-box", "Tool Box", "Spawner_ToolBox",
                "RAUM tools as objects to take out.",
                "Grab a tool out of the box.",
                "The tool is in your hand; hand it on or put it back. Needs the workspace setting.");
            yield return LPost("l-archive", "Archive", "Spawner_Archiv",
                "A cabinet with drawers of content.",
                "Open a drawer and take something out.",
                "Your uploads and team assets are in the drawers; place them in the room.");
            yield return LPost("l-workspace-poster", "Workspace Poster", "Spawner_WorkspacePoster",
                "The workspace's cover, title and description.",
                "Look at it.",
                "Everyone sees which workspace this is. Needs the workspace setting.");
            yield return LPost("l-branding-logo", "Branding Logo", "Spawner_BrandingLogo",
                "The workspace's logo.",
                "Look at the logo.",
                "The logo of this workspace shows here.");
            yield return LPost("l-billboard", "Billboard", "Spawner_Billboard",
                "An image or media panel with content set up in RAUM.",
                "Look at the panel.",
                "The content with this panel's Id shows for everyone.");
            yield return LPost("l-media-menu", "Media Menu", "Spawner_MediaMenu",
                "The menu for media.",
                "Open it and pick a media.",
                "The media appears for everyone.");
            yield return LPost("l-broadcast-panel", "Broadcast Panel", "Spawner_CameraPanel",
                "The camera operator's desk.",
                "On a PC, save a camera angle and switch to it.",
                "The active view can be recorded or streamed.");
            yield return LPost("l-music-box", "Music Box", "Spawner_MusicStation",
                "A shared record player.",
                "Start a track.",
                "Everyone hears the same music, each at their own volume. Needs the workspace setting.");
            yield return LPost("l-music-speaker", "Music Speaker", "Spawner_MusicSpeaker",
                "A speaker for the Music Box.",
                "Start music and walk away.",
                "The music fades with distance. Group speakers with a Music Speaker Group (blue area).");
            yield return LPost("l-chair", "Chair · Lounge Chair", "Spawner_Chair",
                "Seats.",
                "Point at a chair and teleport.",
                "You sit at seated eye height. Needs the workspace setting.");
            yield return LPost("l-bin", "Bin", "Spawner_Bin",
                "Drop objects in to remove them.",
                "Drop something into the bin.",
                "The object is gone for everyone. Needs the workspace setting.");
            yield return LPost("l-weather-station", "Weather Station", "Spawner_WeatherStation",
                "The outside weather and time, or a chosen sky.",
                "Open it and pick a weather.",
                "The sky changes for everyone. Needs the workspace setting.");
            yield return LPost("l-wool-ball", "Wool Ball", "Spawner_Woolknot",
                "A yarn ball to toss and pass.",
                "Pick it up and throw it.",
                "It flies for everyone. Needs the workspace setting.");
            yield return LPost("l-basketball-court", "Basket Ball Court", "Pole",
                "Shoot a few hoops.",
                "Take a ball and throw.",
                "Hits count for everyone. Needs the workspace setting.");
            yield return LPost("l-ladder", "Ladder", "Spawner_Ladder",
                "A ladder.",
                "Climb it.",
                "You stand higher. Needs the workspace setting.");
            yield return LPost("l-build-version", "Build Version", "Spawner_BuildVersion",
                "The app version, for testing.",
                "Read it.",
                "Everyone sees the same version text.");
        }

        /// <summary>A compact post for a placeholder: only the post sign (no plinth, no Reset), at a fixed slot of the placeholder street, a bay or the hub.</summary>
        private static DemoSpec LPost(string id, string title, string slot, string what, string todo, string see) => new DemoSpec
        {
            Id = id,
            Feature = title,
            Title = title,
            WhatItDoes = what,
            Try = todo,
            Expect = see,
            AlsoIn = "location, add-on",
            Footprint = Footprint.Post,
            HasReset = false,
            Slot = slot,
        };
    }
}
