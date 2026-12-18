using System.Collections.Generic;
using _App.Scripts.VR.Interaction;
using Raum.Sdk;
using UnityEngine;

namespace RaumSdkTest.Demo
{
    public static partial class DemoCatalog
    {
        // Chunk C6 owns this file (L-01 … L-10). L-01 is C0's sample station (kept as it was): a Floor station with its
        // control post, a Readout, lamps, an AudioTone, single + dual checks.
        private const UserRoleFlags LPresenters = UserRoleFlags.host | UserRoleFlags.admin | UserRoleFlags.owner | UserRoleFlags.support | UserRoleFlags.superadmin;
        private const UserRoleFlags LGuests = UserRoleFlags.guest | UserRoleFlags.support | UserRoleFlags.superadmin;
        private static readonly Color LWallColor = new Color(0.55f, 0.56f, 0.6f);
        private static readonly Color LPanelColor = new Color(0.3f, 0.32f, 0.38f);
        private static readonly Color LPlateColor = new Color(0.13f, 0.16f, 0.22f);

        [DemoGroup(DemoArea.Location, "People & Zones", 1)]
        private static IEnumerable<DemoSpec> PeopleAndZones()
        {
            // --- L-01 Presence Zone
            var presence = new DemoSpec
            {
                Id = "l-presence-zone",
                Feature = "Presence Zone",
                WhatItDoes = "A Presence Zone counts how many people stand in an area. It counts by the head. Everyone sees the same count, also people who come in later. It can tell only you that you entered.",
                Try = "1. Walk onto the pad and stay for 1 second. 2. Ask another person to come onto the pad. 3. Step off the pad.",
                Expect = "People shows 1, then 2, for everyone. Two here lights with the second person. You are here lights only on your own device. A chime plays when the first person enters.",
                BuiltWith = "Presence Zone (Box Collider, Is Trigger; Min Dwell Seconds 1; Required Count 2) · On Count Changed → Value Display, On Count Reached / Dropped → the Two here light, On Local Entered / Exited → the You are here light (this device), On First Entered → Audio Source `Play()` · the floor mark is a child, so people can teleport onto the zone",
                Needed = "Value Display",
                AlsoIn = "add-on, placed model, display scene",
                ManualCheck = "the chime plays when the first person enters",
                Footprint = Footprint.Floor,
                FloorWidth = 3f,
                FloorDepth = 3f,
                SyncedBudget = 1,
                Build = ctx =>
                {
                    // The zone: a trigger box on an empty object, its floor mark a child (people teleport onto it)
                    var pad = ctx.Group("Pad", new Vector3(0.3f, 0f, 1.4f));
                    var box = pad.gameObject.AddComponent<BoxCollider>();
                    box.isTrigger = true;
                    box.size = new Vector3(2f, 2.4f, 2f);
                    box.center = new Vector3(0f, 1.2f, 0f);
                    ctx.Shape("Pad mark", PrimitiveType.Cube, new Vector3(0f, 0.006f, 0f), new Vector3(2f, 0.01f, 2f), ZoneGreen * 0.7f, pad);
                    var zone = ctx.Add<PresenceZone>(pad.gameObject);
                    zone.minDwellSeconds = 1f;
                    zone.requiredCount = 2;

                    var people = ctx.Readout("People", ctx.OnPost(0.02f) + new Vector3(0f, 0.3f, 0f), "People: ");
                    Wire.Call<int>(zone.OnCountChanged, people.SetNumber);

                    var two = ctx.Lamp("Two here light", ctx.OnPost(-0.32f) + new Vector3(0f, 0.04f, 0f), Green);
                    Wire.SetActive(zone.OnCountReached, two, true);
                    Wire.SetActive(zone.OnCountDropped, two, false);
                    var here = ctx.Lamp("You are here light", ctx.OnPost(-0.12f) + new Vector3(0f, 0.04f, 0f), Blue);
                    Wire.SetActive(zone.OnLocalEntered, here, true);
                    Wire.SetActive(zone.OnLocalExited, here, false);

                    var chime = ctx.AudioTone("Chime", ctx.OnPost(0.15f), 880, 0.5f);
                    Wire.Call(zone.OnFirstEntered, chime.Play);
                },
            };
            // Per device: only the person on the pad sees it
            presence.LocalIndicators.Add("You are here light");
            presence.Check("one person on the pad: the count for everyone, You are here for that person")
                .Do(Who.A, "enter", "Pad", seconds: 0.2f)
                .Expect(Who.Everyone, "People", "text:People: 1", 5f)
                .Expect(Who.A, "You are here light", "on")
                .Expect(Who.Everyone, "Two here light", "off")
                .Do(Who.A, "leave", seconds: 0.2f)
                .Expect(Who.Everyone, "People", "text:People: 0", 3f)
                .Expect(Who.A, "You are here light", "off");
            presence.Check("two on the pad: Two here for everyone").OnlyWithTwo()
                .Do(Who.A, "enter", "Pad", seconds: 0.2f)
                .Do(Who.B, "enter", "Pad", seconds: 0.2f)
                .Expect(Who.Everyone, "Two here light", "on", 5f)
                .Expect(Who.Everyone, "People", "text:People: 2")
                .Do(Who.A, "leave", seconds: 0.2f)
                .Expect(Who.Everyone, "Two here light", "off", 3f)
                .Expect(Who.Everyone, "People", "text:People: 1")
                .Do(Who.B, "leave", seconds: 0.2f);
            yield return presence;

            // --- L-02 Voice Zone
            var voice = new DemoSpec
            {
                Id = "l-voice-zone",
                Feature = "Voice Zone",
                WhatItDoes = "A Voice Zone decides who hears whom. The whole hall has one zone, so you hear everyone. A smaller zone with a higher priority makes a room. Inside it you hear the room first.",
                Try = "1. Go into the booth with another person. 2. Ask a third person to talk outside. 3. Switch Booth on off. 4. Talk again.",
                Expect = "Inside the booth you hear each other first. While someone in the booth speaks, voices from outside go quiet for you. With Booth on off, the booth is like the rest of the hall.",
                BuiltWith = "Voice Zone \"Booth\" (Size 2 × 3 × 2, Priority Medium, Start Active) · the location-wide Voice Zone (Priority Low, Voice Group `sdkdemo-location`) covers the hall · Booth on: On Toggle On / Off → `SetZoneActive` — acts for the calling person, so it is driven from the shared Toggle state: every device sets its own person",
                Needed = "Interactive Button (Toggle)",
                AlsoIn = "add-on, placed model (Voice Group), display scene",
                ManualCheck = "voices with three people; doors that switch zones: Demos / Meetings",
                Footprint = Footprint.Floor,
                FloorWidth = 4f,
                FloorDepth = 3f,
                SignTop = 2.4f,
                SyncedBudget = 2,
                Build = ctx =>
                {
                    // The booth: 2 x 2 m, three walls 1.6 m high (solid), the front open
                    var booth = ctx.Group("Booth", new Vector3(0.5f, 0f, 1.5f));
                    var zone = ctx.Add<VoiceZone>(booth.gameObject);
                    zone.size = new Vector3(2f, 3f, 2f);
                    zone.center = new Vector3(0f, 1.5f, 0f);
                    zone.voiceGroup = "sdkdemo-booth";
                    zone.priority = VoicePriority.Medium;
                    zone.startActive = true;
                    ctx.Decor("Booth floor", PrimitiveType.Cube, new Vector3(0.5f, 0.006f, 1.5f), new Vector3(2f, 0.01f, 2f), ZoneGreen * 0.7f);
                    ctx.Decor("Booth wall left", PrimitiveType.Cube, new Vector3(-0.5f, 0.8f, 1.5f), new Vector3(0.06f, 1.6f, 2f), LWallColor, solid: true);
                    ctx.Decor("Booth wall right", PrimitiveType.Cube, new Vector3(1.5f, 0.8f, 1.5f), new Vector3(0.06f, 1.6f, 2f), LWallColor, solid: true);
                    ctx.Decor("Booth wall back", PrimitiveType.Cube, new Vector3(0.5f, 0.8f, 2.5f), new Vector3(2f, 1.6f, 0.06f), LWallColor, solid: true);

                    // Booth on: the shared state of the zone (SetZoneActive acts for the person whose device runs it)
                    var boothOn = ctx.Button("Booth on", ctx.OnPost(-0.2f), InteractiveButtonMode.Toggle, DriverGrey, "Booth on");
                    boothOn.startOn = true;
                    Wire.Call(boothOn.OnToggleOn, zone.SetZoneActive, true);
                    Wire.Call(boothOn.OnToggleOff, zone.SetZoneActive, false);
                },
            };
            voice.Check("Booth on switches off and on (its pilot lamp follows)")
                .Do(Who.A, "press", "Booth on")
                .Expect(Who.Everyone, "Booth on state", "off", 2f)
                .Do(Who.A, "press", "Booth on")
                .Expect(Who.Everyone, "Booth on state", "on", 2f);
            yield return voice;

            // --- L-02b Voice Levels: one lower floor, stairs, an upper deck 1.2 m up; the zones of each level as bars
            var levels = new DemoSpec
            {
                Id = "l-voice-levels",
                Feature = "Voice Zone: Voice Levels",
                WhatItDoes = "A big location splits voices in three levels: the whole location, each floor, or small sectors. The workspace uses one. People hear each other when they share a zone.",
                Try = "1. Read the bars on the floor. 2. Stand at the foot of the stairs. 3. Ask a person on the deck near the stairs to talk.",
                Expect = "Each bar is one zone. Overlapping bars join people: the stairs join the floors. Here the hall zone also joins everyone.",
                BuiltWith = "7 Voice Zones, Priority Low · Whole (Voice Levels: Whole Location) · Lower floor, Upper floor (Floors Or Areas) · Sector A, Sector B overlapping 1.2 m, Sector C (Sectors) · Stairs (Floors Or Areas + Sectors): the stairs, 0.8 m of the lower floor and 0.8 m of the deck · offline: RAUM/Voice Check",
                AlsoIn = "location only (the workspace setting is for the location)",
                ManualCheck = "RAUM/Voice Check offline; with headsets only in a location without an always-on zone",
                Footprint = Footprint.Floor,
                FloorWidth = 7f,
                FloorDepth = 4.2f,
                SignTop = 2.6f,
                SyncedBudget = 7,
                Build = ctx =>
                {
                    // Walkable part z 2 … 4.2: the lower floor (x −3.5 … 0.5), three steps (x 0.5 … 1.7), the deck (x 1.7 … 3.5, 1 m up)
                    const float deck = 1f;
                    ctx.Decor("Deck", PrimitiveType.Cube, new Vector3(2.6f, deck * 0.5f, 3.1f), new Vector3(1.8f, deck, 2.2f), LPanelColor, solid: true);
                    for (var i = 0; i < 3; i++)
                    {
                        var h = deck * (i + 1) / 4f;
                        ctx.Decor("Step " + (i + 1), PrimitiveType.Cube, new Vector3(0.7f + i * 0.4f, h * 0.5f, 3.1f), new Vector3(0.4f, h, 2.2f), LWallColor, solid: true);
                    }

                    // The zones: left edge, right edge, bottom, top (station metres), each with its levels
                    var zones = ctx.Group("Zones", Vector3.zero);
                    void Zone(string name, string group, VoiceLevels inLevels, float x0, float x1, float y0, float y1)
                    {
                        var go = ctx.Group(name, new Vector3((x0 + x1) * 0.5f, y0, 3.1f), zones);
                        var zone = ctx.Add<VoiceZone>(go.gameObject);
                        zone.size = new Vector3(x1 - x0, y1 - y0, 2.2f);
                        zone.center = new Vector3(0f, (y1 - y0) * 0.5f, 0f);
                        zone.voiceGroup = group;
                        zone.priority = VoicePriority.Low;
                        zone.voiceLevels = inLevels;
                    }
                    Zone("Whole", "sdkdemo-lv-whole", VoiceLevels.WholeLocation, -3.5f, 3.5f, 0f, 4.4f);
                    Zone("Lower floor", "sdkdemo-lv-lower", VoiceLevels.FloorsOrAreas, -3.5f, 0.5f, 0f, 2.4f);
                    Zone("Upper floor", "sdkdemo-lv-upper", VoiceLevels.FloorsOrAreas, 1.7f, 3.5f, deck, deck + 2.4f);
                    Zone("Stairs", "sdkdemo-lv-stairs", VoiceLevels.FloorsOrAreas | VoiceLevels.Sectors, -0.3f, 2.5f, 0f, deck + 2.4f);
                    Zone("Sector A", "sdkdemo-lv-sector-a", VoiceLevels.Sectors, -3.5f, -0.8f, 0f, 2.4f);
                    Zone("Sector B", "sdkdemo-lv-sector-b", VoiceLevels.Sectors, -2f, 0.5f, 0f, 2.4f);
                    Zone("Sector C", "sdkdemo-lv-sector-c", VoiceLevels.Sectors, 1.7f, 3.5f, deck, deck + 2.4f);

                    // The bars: one lane per level in front of the floors, a bar per zone over its x range; the second
                    // of two overlapping bars lies a little higher and narrower, so the overlap shows
                    void Bar(string name, float x0, float x1, float z, Color color, bool upper = false)
                    {
                        ctx.Decor(name + " bar", PrimitiveType.Cube, new Vector3((x0 + x1) * 0.5f, upper ? 0.02f : 0.012f, z),
                            new Vector3(x1 - x0 - 0.04f, 0.01f, upper ? 0.14f : 0.24f), color);
                    }
                    var legend = ctx.Text("Legend", new Vector3(-3.45f, 0.03f, 0.45f), "Bars, front to back: Sectors · Floors Or Areas · Whole Location", 0.0045f, null, TextAnchor.MiddleLeft);
                    legend.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Bar("Sector A", -3.5f, -0.8f, 0.85f, Green);
                    Bar("Sector B", -2f, 0.5f, 0.85f, ZoneGreen, upper: true);
                    Bar("Sector C", 1.7f, 3.5f, 0.85f, Green);
                    Bar("Stairs (sectors)", -0.3f, 2.5f, 0.85f, Amber, upper: true);
                    Bar("Lower floor", -3.5f, 0.5f, 1.25f, Blue);
                    Bar("Upper floor", 1.7f, 3.5f, 1.25f, Blue);
                    Bar("Stairs (floors)", -0.3f, 2.5f, 1.25f, Amber, upper: true);
                    Bar("Whole", -3.5f, 3.5f, 1.65f, DriverGrey);

                    // Where the checks stand (the runner's head is 1.6 m above a spot)
                    var spots = ctx.Group("Spots", Vector3.zero);
                    ctx.Group("Spot left", new Vector3(-3.1f, 0f, 3.1f), spots);
                    ctx.Group("Spot overlap", new Vector3(-1.4f, 0f, 3.1f), spots);
                    ctx.Group("Spot stairs foot", new Vector3(0.2f, 0f, 3.1f), spots);
                    ctx.Group("Spot deck edge", new Vector3(2.1f, deck, 3.1f), spots);
                    ctx.Group("Spot deck back", new Vector3(3.2f, deck, 3.1f), spots);
                },
            };
            levels.Check("Sectors: the cells overlap, the stairs join the floors")
                .Do(Who.A, "voice-level", null, "Sectors", seconds: 0.1f)
                .Do(Who.A, "enter", "Spots/Spot left", seconds: 0.1f)
                .Expect(Who.A, "Zones", "voice-zones:sdkdemo-lv-sector-a")
                .Do(Who.A, "enter", "Spots/Spot overlap", seconds: 0.1f)
                .Expect(Who.A, "Zones", "voice-zones:sdkdemo-lv-sector-a,sdkdemo-lv-sector-b")
                .Do(Who.A, "enter", "Spots/Spot stairs foot", seconds: 0.1f)
                .Expect(Who.A, "Zones", "voice-zones:sdkdemo-lv-sector-b,sdkdemo-lv-stairs")
                .Do(Who.A, "enter", "Spots/Spot deck edge", seconds: 0.1f)
                .Expect(Who.A, "Zones", "voice-zones:sdkdemo-lv-sector-c,sdkdemo-lv-stairs")
                .Do(Who.A, "enter", "Spots/Spot deck back", seconds: 0.1f)
                .Expect(Who.A, "Zones", "voice-zones:sdkdemo-lv-sector-c")
                .Do(Who.A, "leave", seconds: 0.1f)
                .Do(Who.A, "voice-level", null, "default", seconds: 0.1f);
            levels.Check("Floors Or Areas: one zone per floor, the stairs in both")
                .Do(Who.A, "voice-level", null, "Levels", seconds: 0.1f)
                .Do(Who.A, "enter", "Spots/Spot overlap", seconds: 0.1f)
                .Expect(Who.A, "Zones", "voice-zones:sdkdemo-lv-lower")
                .Do(Who.A, "enter", "Spots/Spot stairs foot", seconds: 0.1f)
                .Expect(Who.A, "Zones", "voice-zones:sdkdemo-lv-lower,sdkdemo-lv-stairs")
                .Do(Who.A, "enter", "Spots/Spot deck edge", seconds: 0.1f)
                .Expect(Who.A, "Zones", "voice-zones:sdkdemo-lv-stairs,sdkdemo-lv-upper")
                .Do(Who.A, "enter", "Spots/Spot deck back", seconds: 0.1f)
                .Expect(Who.A, "Zones", "voice-zones:sdkdemo-lv-upper")
                .Do(Who.A, "leave", seconds: 0.1f)
                .Do(Who.A, "voice-level", null, "default", seconds: 0.1f);
            levels.Check("Whole Location: one zone everywhere")
                .Do(Who.A, "voice-level", null, "Global", seconds: 0.1f)
                .Do(Who.A, "enter", "Spots/Spot left", seconds: 0.1f)
                .Expect(Who.A, "Zones", "voice-zones:sdkdemo-lv-whole")
                .Do(Who.A, "enter", "Spots/Spot deck back", seconds: 0.1f)
                .Expect(Who.A, "Zones", "voice-zones:sdkdemo-lv-whole")
                .Do(Who.A, "leave", seconds: 0.1f)
                .Do(Who.A, "voice-level", null, "default", seconds: 0.1f);
            yield return levels;

            // --- L-03 Speak Aloud Zone
            var speak = new DemoSpec
            {
                Id = "l-speak-aloud-zone",
                Feature = "Speak Aloud Zone",
                WhatItDoes = "A Speak Aloud Zone is a stage. A person on it is heard across the whole location, not only nearby. It can switch your microphone on when you step onto the stage.",
                Try = "1. Ask another person to stand at the 15 m mark. 2. Stand on the stage and talk. 3. Step off the stage and talk again.",
                Expect = "From the stage the other person hears you clearly from far away. Off the stage your voice fades with distance, like in a real room.",
                BuiltWith = "Speak Aloud Zone (empty object, Box Collider Is Trigger; Hearing Distance 500; Unmute On Enter; Mute On Exit off because the stage is on a path) · it only changes how far a voice carries; who hears whom stays with the Voice Zones",
                AlsoIn = "add-on, placed model, display scene",
                ManualCheck = "with two people",
                Footprint = Footprint.Floor,
                FloorWidth = 3f,
                FloorDepth = 3f,
                Build = ctx =>
                {
                    // The stage: 2 x 2 x 0.2 m, solid; the zone is a trigger box over it on its own empty object
                    ctx.Decor("Stage", PrimitiveType.Cube, new Vector3(0.3f, 0.1f, 1.5f), new Vector3(2f, 0.2f, 2f), new Color(0.5f, 0.42f, 0.3f), solid: true);
                    var area = ctx.Area("Stage area", new Vector3(0.3f, 0.2f, 1.5f), new Vector3(1.8f, 2.4f, 1.8f), Amber);
                    var zone = ctx.Add<SpeakAloudZone>(area);
                    zone.hearingDistance = 500f;
                    zone.unmuteOnEnter = true;
                    zone.muteOnExit = false;

                    // The 15 m mark lies on the floor in front of the stage (the real mark would stand outside this station's floor, PR-8)
                    var mark = ctx.Text("Mark caption", new Vector3(0.3f, 0.01f, 0.25f), "15 m mark: walk 15 m away along the aisle", 0.0045f);
                    mark.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                },
            };

            // --- L-04 Room Label
            var label = new DemoSpec
            {
                Id = "l-room-label",
                Feature = "Room Label",
                WhatItDoes = "A Room Label shows the name of a room. The name comes from the room list of this location in RAUM. An admin can change it later without a new upload.",
                Try = "1. Read the sign. 2. Ask an admin to rename the room `sdkdemo-room` in RAUM Manage.",
                Expect = "The sign shows Meeting Room until the location has the room. After a rename everyone sees the new name. Without a rename the sign stays Meeting Room.",
                BuiltWith = "Room Label (Room Id, Fallback Name) · On Label Text Changed → the sign's text; On Has Name Changed → the backplate",
                AlsoIn = "add-on only",
                ManualCheck = "the rename reaches the sign",
                Footprint = Footprint.Small,
                Build = ctx =>
                {
                    var plate = ctx.Group("Plate", ctx.OnTop(0f, 0.3f, 0.25f));
                    ctx.Shape("Backplate", PrimitiveType.Cube, new Vector3(0f, 0f, 0.012f), new Vector3(0.42f, 0.14f, 0.02f), new Color(0.15f, 0.2f, 0.3f), plate);
                    // Shows while the location has the room (the name comes from the room list)
                    var named = ctx.Shape("Named bar", PrimitiveType.Cube, new Vector3(0f, -0.075f, 0f), new Vector3(0.42f, 0.012f, 0.02f), Green, plate, emissive: true);
                    named.SetActive(false);
                    var roomLabel = ctx.Add<RoomLabel>(plate.gameObject);
                    roomLabel.roomId = "sdkdemo-room";
                    roomLabel.fallbackName = "Meeting Room";
                    var text = ctx.Text("Name", Vector3.zero, "", 0.006f, plate);
                    Wire.Text(roomLabel.OnLabelTextChanged, text);
                    Wire.SetActive(roomLabel.OnHasNameChanged, named);
                },
            };
            label.Check("shows the name")
                .Expect(Who.Everyone, "Plate/Name", "text:Meeting Room");
            yield return label;

            // --- L-05 Role Visibility
            var roles = new DemoSpec
            {
                Id = "l-role-visibility",
                Feature = "Role Visibility",
                WhatItDoes = "A Role Visibility shows an area only to people with certain roles. Roles come from the workspace: guest, user, host, admin, owner. One component on the parent is enough for everything inside.",
                Try = "1. Look at both panels. 2. Join once as a guest and look again. 3. Ask a host to press the switch on the presenter panel.",
                Expect = "A host sees the presenter panel, a guest sees the guest panel. When a host presses the hidden switch, the lamp still changes for everyone who can see it.",
                BuiltWith = "Role Visibility ×2 — Presenter panel (Visible For Roles host, admin, owner, support, superadmin; Hide And Disable Colliders), Guest panel (guest; Deactivate Children) · On Allowed / On Not Allowed → the You may light (this device) · restricted lists always include support and superadmin",
                Needed = "Interactive Button ×2",
                AlsoIn = "add-on, placed model, display scene",
                ManualCheck = "two roles: join once as a guest",
                Footprint = Footprint.Large,
                SyncedBudget = 2,
                Build = ctx =>
                {
                    var presenter = ctx.Group("Presenter panel", ctx.OnTop(-0.5f, 0.3f));
                    var presenterRoles = ctx.Add<RoleVisibility>(presenter.gameObject);
                    presenterRoles.visibleForRoles = LPresenters;
                    presenterRoles.whenNotAllowed = HideMode.HideAndDisableColliders;
                    ctx.Shape("Plate", PrimitiveType.Cube, new Vector3(0f, 0.005f, 0f), new Vector3(0.7f, 0.01f, 0.4f), LPanelColor, presenter);
                    var presenterSwitch = ctx.Button("Presenter switch", new Vector3(-0.15f, 0f, -0.05f), InteractiveButtonMode.Toggle, DriverGrey, "Switch", presenter);
                    var presenterLamp = ctx.Lamp("Presenter lamp", new Vector3(0.08f, 0.05f, -0.05f), Blue, parent: presenter);
                    presenterSwitch.activeWhenOn = new[] { presenterLamp };

                    var guest = ctx.Group("Guest panel", ctx.OnTop(0.5f, 0.3f));
                    var guestRoles = ctx.Add<RoleVisibility>(guest.gameObject);
                    guestRoles.visibleForRoles = LGuests;
                    guestRoles.whenNotAllowed = HideMode.DeactivateChildren;
                    ctx.Shape("Plate", PrimitiveType.Cube, new Vector3(0f, 0.005f, 0f), new Vector3(0.7f, 0.01f, 0.4f), LPanelColor, guest);
                    var guestSwitch = ctx.Button("Guest switch", new Vector3(-0.15f, 0f, -0.05f), InteractiveButtonMode.Toggle, DriverGrey, "Switch", guest);
                    var guestLamp = ctx.Lamp("Guest lamp", new Vector3(0.08f, 0.05f, -0.05f), Green, parent: guest);
                    guestSwitch.activeWhenOn = new[] { guestLamp };

                    // Outside the panels: they would hide with them
                    var presenterMay = ctx.Light("You may (presenter) light", ctx.OnTop(-0.5f, 0.68f, 0.05f), White);
                    Wire.SetActive(presenterRoles.OnAllowed, presenterMay, true);
                    Wire.SetActive(presenterRoles.OnNotAllowed, presenterMay, false);
                    var guestMay = ctx.Light("You may (guest) light", ctx.OnTop(0.5f, 0.68f, 0.05f), White);
                    Wire.SetActive(guestRoles.OnAllowed, guestMay, true);
                    Wire.SetActive(guestRoles.OnNotAllowed, guestMay, false);
                },
            };
            roles.LocalIndicators.Add("You may (presenter) light");
            roles.LocalIndicators.Add("You may (guest) light");
            // The test editor has no session: every role counts as allowed
            roles.Check("in the editor both panels show; both switches work for everyone")
                .Expect(Who.Everyone, "Presenter panel", "on")
                .Expect(Who.Everyone, "Guest panel", "on")
                .Do(Who.A, "press", "Presenter panel/Presenter switch")
                .Expect(Who.Everyone, "Presenter panel/Presenter lamp", "on")
                .Do(Who.A, "press", "Guest panel/Guest switch")
                .Expect(Who.Everyone, "Guest panel/Guest lamp", "on")
                .Do(Who.A, "press", "Presenter panel/Presenter switch")
                .Do(Who.A, "press", "Guest panel/Guest switch")
                .Expect(Who.Everyone, "Presenter panel/Presenter lamp", "off")
                .Expect(Who.Everyone, "Guest panel/Guest lamp", "off");
            yield return roles;

            // --- L-06 Debug Visibility
            var debug = new DemoSpec
            {
                Id = "l-debug-visibility",
                Feature = "Debug Visibility",
                WhatItDoes = "A Debug Visibility shows test buttons and state lamps only while the workspace's Debug setting is on. Visitors never see them in normal use. Everyone in the location sees the same.",
                Try = "1. Press Test on the diagnosis bar. 2. Ask an admin to switch the workspace's Debug setting off. 3. Look again.",
                Expect = "The lamp turns on for everyone. With Debug off, the whole bar disappears for everyone within a second. The light outside the bar shows the setting. This demo workspace has Debug on.",
                BuiltWith = "Debug Visibility on the Diagnosis bar (When Hidden Hide And Disable Colliders) · On Debug On / Off → the light outside the bar · RAUM web backend: workspace configuration → Developer Mode → Debug",
                Needed = "Interactive Button",
                AlsoIn = "add-on, placed model, display scene",
                ManualCheck = "the setting off and on during a session",
                Footprint = Footprint.Medium,
                SyncedBudget = 1,
                Build = ctx =>
                {
                    var bar = ctx.Group("Diagnosis bar", ctx.OnTop(-0.2f, 0.3f));
                    var visibility = ctx.Add<DebugVisibility>(bar.gameObject);
                    visibility.whenHidden = HideMode.HideAndDisableColliders;
                    ctx.Shape("Plate", PrimitiveType.Cube, new Vector3(0f, 0.005f, 0f), new Vector3(0.6f, 0.01f, 0.4f), LPanelColor, bar);
                    var test = ctx.Button("Test", new Vector3(-0.15f, 0f, -0.05f), InteractiveButtonMode.Toggle, DriverGrey, "Test", bar);
                    var lamp = ctx.Lamp("Test lamp", new Vector3(0.08f, 0.05f, -0.05f), Red, parent: bar);
                    test.activeWhenOn = new[] { lamp };

                    // Outside the bar: it must stay visible when the bar is hidden
                    var debugOn = ctx.Light("Debug is on light", ctx.OnTop(0.35f, 0.3f, 0.05f), Amber);
                    Wire.SetActive(visibility.OnDebugOn, debugOn, true);
                    Wire.SetActive(visibility.OnDebugOff, debugOn, false);
                },
            };
            debug.Check("in the editor the bar shows; Test lights the lamp for everyone")
                .Expect(Who.Everyone, "Diagnosis bar", "on")
                .Do(Who.A, "press", "Diagnosis bar/Test")
                .Expect(Who.Everyone, "Diagnosis bar/Test lamp", "on")
                .Do(Who.A, "press", "Diagnosis bar/Test")
                .Expect(Who.Everyone, "Diagnosis bar/Test lamp", "off");
            yield return debug;

            // --- L-07 Player Badge
            var badge = new DemoSpec
            {
                Id = "l-player-badge",
                Feature = "Player Badge",
                WhatItDoes = "A Player Badge makes a person \"someone\": a player, a team member, the operator. Everyone sees who holds which badge. A badge can have a limited number of places. A badge lasts for this session only.",
                Try = "1. Press Take. 2. Ask two more people to press Take. 3. Press Give back. 4. Press Red. 5. Press Blue.",
                Expect = "Holders counts for everyone. The third person gets Denied: Full is on. I hold it shows only on your own device. Blue replaces Red: you are in one team at a time.",
                BuiltWith = "Player Badge \"player\" (Max Holders 2); \"red\" and \"blue\" (Group `team`) · `GiveToMe()` from On Clicked (only the presser gets it), `TakeFromMe()`, `TakeFromEveryone()` · On Holder Count Changed → Value Display, On Full / On Not Full → the Full light, On Local Gained / Lost / Denied → the lights of this device",
                Needed = "Interactive Button ×5, Value Display",
                AlsoIn = "add-on, placed model, display scene",
                Footprint = Footprint.Large,
                SyncedBudget = 9,
                Build = ctx =>
                {
                    // Two places
                    var player = ctx.Badge("Player badge", "player", 2);
                    Wire.Call(ctx.Button("Take", ctx.OnTop(-0.85f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Take").OnClicked, player.GiveToMe);
                    Wire.Call(ctx.Button("Give back", ctx.OnTop(-0.65f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Give back").OnClicked, player.TakeFromMe);
                    Wire.Call(ctx.Button("Clear all", ctx.OnTop(-0.45f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Clear all").OnClicked, player.TakeFromEveryone);

                    var mine = ctx.Light("I hold it light", ctx.OnTop(-0.85f, 0.3f, 0.05f), Green);
                    Wire.SetActive(player.OnLocalGained, mine, true);
                    Wire.SetActive(player.OnLocalLost, mine, false);
                    var full = ctx.Light("Full light", ctx.OnTop(-0.65f, 0.3f, 0.05f), Amber);
                    Wire.SetActive(player.OnFull, full, true);
                    Wire.SetActive(player.OnNotFull, full, false);
                    // Stays on after a refusal until the person holds a place, gives it back or a place is free
                    var denied = ctx.Light("Denied light", ctx.OnTop(-0.45f, 0.3f, 0.05f), Red);
                    Wire.SetActive(player.OnLocalDenied, denied, true);
                    Wire.SetActive(player.OnLocalGained, denied, false);
                    Wire.SetActive(player.OnLocalLost, denied, false);
                    Wire.SetActive(player.OnNotFull, denied, false);

                    var holders = ctx.Readout("Holders", ctx.OnTop(-0.65f, 0.6f, 0.12f), "Holders: ");
                    Wire.Call<int>(player.OnHolderCountChanged, holders.SetNumber);

                    // Teams: one at a time
                    var red = ctx.Badge("Red badge", "red", 0, "team");
                    var blue = ctx.Badge("Blue badge", "blue", 0, "team");
                    Wire.Call(ctx.Button("Red", ctx.OnTop(0.45f, 0.1f), InteractiveButtonMode.Button, Red, "Red").OnClicked, red.GiveToMe);
                    Wire.Call(ctx.Button("Blue", ctx.OnTop(0.65f, 0.1f), InteractiveButtonMode.Button, Blue, "Blue").OnClicked, blue.GiveToMe);
                    var youRed = ctx.Light("You are red light", ctx.OnTop(0.45f, 0.3f, 0.05f), Red);
                    Wire.SetActive(red.OnLocalGained, youRed, true);
                    Wire.SetActive(red.OnLocalLost, youRed, false);
                    var youBlue = ctx.Light("You are blue light", ctx.OnTop(0.65f, 0.3f, 0.05f), Blue);
                    Wire.SetActive(blue.OnLocalGained, youBlue, true);
                    Wire.SetActive(blue.OnLocalLost, youBlue, false);
                },
            };
            badge.LocalIndicators.Add("I hold it light");
            badge.LocalIndicators.Add("Denied light");
            badge.LocalIndicators.Add("You are red light");
            badge.LocalIndicators.Add("You are blue light");
            badge.Check("Take and Give back: one holder, then none")
                .Do(Who.A, "press", "Clear all")
                .Do(Who.A, "press", "Take")
                .Expect(Who.Everyone, "Holders", "text:Holders: 1", 3f)
                .Expect(Who.A, "I hold it light", "on")
                .Do(Who.A, "press", "Give back")
                .Expect(Who.Everyone, "Holders", "text:Holders: 0", 3f)
                .Expect(Who.A, "I hold it light", "off");
            badge.Check("two people hold it: Full, then Give back frees a place").OnlyWithTwo()
                .Do(Who.A, "press", "Clear all")
                .Do(Who.A, "press", "Take")
                .Do(Who.B, "press", "Take")
                .Expect(Who.Everyone, "Holders", "text:Holders: 2", 3f)
                .Expect(Who.Everyone, "Full light", "on", 3f)
                .Expect(Who.A, "I hold it light", "on")
                .Expect(Who.B, "I hold it light", "on")
                .Do(Who.A, "press", "Give back")
                .Expect(Who.Everyone, "Holders", "text:Holders: 1", 3f)
                .Expect(Who.Everyone, "Full light", "off", 3f)
                .Expect(Who.A, "I hold it light", "off")
                .Do(Who.A, "press", "Clear all");
            badge.Check("Blue replaces Red")
                .Do(Who.A, "press", "Red")
                .Expect(Who.A, "You are red light", "on")
                .Do(Who.A, "press", "Blue")
                .Expect(Who.A, "You are red light", "off")
                .Expect(Who.A, "You are blue light", "on");
            yield return badge;

            // --- L-08 Badge Visibility
            var badgeVisibility = new DemoSpec
            {
                Id = "l-badge-visibility",
                Feature = "Badge Visibility",
                WhatItDoes = "A Badge Visibility shows an area only to people who hold a Player Badge. Or only to people who do not hold it. Your content gives the badge to a person. Then the area shows for that person.",
                Try = "1. Press Become operator. 2. Ask another person to look at the station. 3. Press Stop.",
                Expect = "You see the operator panel; the others see the waiting sign. The Become operator button disappears for you while you hold the badge. Stop gives the panel to the next person.",
                BuiltWith = "Badge Visibility ×3 — Operator panel (Badges operator, Visible For Holders), Waiting sign and the Become operator button (Everyone Else); Deactivate Children · the badge and its buttons stay outside the panels",
                Needed = "Player Badge \"operator\" (partner, Max Holders 1) with Interactive Button ×2",
                AlsoIn = "add-on, placed model, display scene",
                Footprint = Footprint.Medium,
                SyncedBudget = 3,
                Build = ctx =>
                {
                    var op = ctx.Badge("Operator badge", "operator", 1);

                    // Under a Badge Visibility of its own: it goes away while you hold the badge
                    var becomeGroup = ctx.Group("Become group", Vector3.zero);
                    var becomeVisibility = ctx.Add<BadgeVisibility>(becomeGroup.gameObject);
                    becomeVisibility.badges = new[] { op };
                    becomeVisibility.visibleFor = BadgeAudience.EveryoneElse;
                    becomeVisibility.whenNotAllowed = HideMode.DeactivateChildren;
                    var become = ctx.Button("Become operator", ctx.OnTop(-0.4f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Become operator", becomeGroup);
                    Wire.Call(become.OnClicked, op.GiveToMe);
                    var stop = ctx.Button("Stop", ctx.OnTop(-0.15f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Stop");
                    Wire.Call(stop.OnClicked, op.TakeFromMe);

                    var panel = ctx.Group("Operator panel", ctx.OnTop(0.3f, 0.3f));
                    var panelVisibility = ctx.Add<BadgeVisibility>(panel.gameObject);
                    panelVisibility.badges = new[] { op };
                    panelVisibility.visibleFor = BadgeAudience.Holders;
                    panelVisibility.whenNotAllowed = HideMode.DeactivateChildren;
                    ctx.Shape("Plate", PrimitiveType.Cube, new Vector3(0f, 0.005f, 0f), new Vector3(0.45f, 0.01f, 0.3f), Green * 0.8f, panel);
                    ctx.Text("Panel text", new Vector3(0f, 0.08f, 0f), "Operator panel", 0.0055f, panel);

                    var waiting = ctx.Group("Waiting sign", ctx.OnTop(0.3f, 0.3f));
                    var waitingVisibility = ctx.Add<BadgeVisibility>(waiting.gameObject);
                    waitingVisibility.badges = new[] { op };
                    waitingVisibility.visibleFor = BadgeAudience.EveryoneElse;
                    waitingVisibility.whenNotAllowed = HideMode.DeactivateChildren;
                    ctx.Shape("Plate", PrimitiveType.Cube, new Vector3(0f, 0.005f, 0f), new Vector3(0.45f, 0.01f, 0.3f), LPanelColor, waiting);
                    ctx.Text("Sign text", new Vector3(0f, 0.08f, 0f), "Press\nBecome operator", 0.0045f, waiting);
                },
            };
            badgeVisibility.LocalIndicators.Add("Operator panel");
            badgeVisibility.LocalIndicators.Add("Waiting sign");
            badgeVisibility.LocalIndicators.Add("Become group");
            badgeVisibility.Check("the operator sees the panel, the others the waiting sign")
                .Do(Who.A, "press", "Stop")
                .Expect(Who.A, "Waiting sign/Plate", "on")
                .Do(Who.A, "press", "Become group/Become operator")
                .Expect(Who.A, "Operator panel/Plate", "on", 3f)
                .Expect(Who.A, "Waiting sign/Plate", "off", 3f)
                .Expect(Who.B, "Operator panel/Plate", "off", 3f)
                .Expect(Who.B, "Waiting sign/Plate", "on", 3f)
                .Do(Who.A, "press", "Stop")
                .Expect(Who.A, "Waiting sign/Plate", "on", 3f)
                .Expect(Who.A, "Operator panel/Plate", "off", 3f);
            yield return badgeVisibility;

            // --- L-09 Attach To Player
            var attach = new DemoSpec
            {
                Id = "l-attach-to-player",
                Feature = "Attach To Player",
                WhatItDoes = "An Attach To Player puts your object on a person. A hat on the head, a sign over the head, a torch in the hand. Each person who qualifies gets a copy that follows their body.",
                Try = "1. Switch Wear hat on. 2. Switch Wear ring on. 3. Switch Wear laser on. 4. Look at the other people. 5. Switch everything off.",
                Expect = "The others see your hat; you do not see your own. You see your ring and your laser. The torch shows only on a tracked hand.",
                BuiltWith = "Attach To Player ×6 — Hat (Head), Name sign (Head, Offset Position y 0.35, Apply To Others Only), Torch (Hand Right, Offset z 0.05) + Torch L (Hand Left, Mirror For Left Hand), Laser (Gaze, Apply To Only Me), Ring (Root) — each with *Badge* = its try-on badge, so nobody is dressed elsewhere in the hall · the Wear switches (Networked off) → the badge's `GiveToMe()` / `TakeFromMe()` · copies have no colliders",
                Needed = "Player Badge ×5 (partners by Badge: try-hat, try-sign, try-torch, try-laser, try-ring), Interactive Button ×5 (Toggle, Networked off)",
                AlsoIn = "add-on only (refused in a placed model and a display scene)",
                ManualCheck = "hand tracking: the torch shows only on a tracked hand; seated mode (Root 0.4 m lower)",
                Footprint = Footprint.Large,
                SyncedBudget = 10,
                Build = ctx =>
                {
                    ctx.Group("Stand", new Vector3(0f, 0f, -0.9f));
                    var attachments = ctx.Group("Attachments", ctx.OnTop(0f, 0.5f));

                    // Name, anchor, x on the plinth, shape, size, colour
                    var hatBadge = ctx.Badge("try-hat badge", "try-hat");
                    var signBadge = ctx.Badge("try-sign badge", "try-sign");
                    var torchBadge = ctx.Badge("try-torch badge", "try-torch");
                    var laserBadge = ctx.Badge("try-laser badge", "try-laser");
                    var ringBadge = ctx.Badge("try-ring badge", "try-ring");

                    var hatColor = new Color(0.55f, 0.2f, 0.25f);
                    var hat = ctx.Group("Hat", new Vector3(-0.75f, 0f, 0f), attachments);
                    var hatShape = ctx.Shape("Hat shape", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.14f, 0.015f, 0.14f), hatColor, hat);
                    // A collider on purpose: copies must switch it off (Check: attach-colliders-off)
                    ctx.Add<BoxCollider>(hatShape);
                    _lAttach(ctx, hat, PlayerAnchor.Head, new Vector3(0f, 0.12f, -0.02f), AttachApplyTo.Everyone, hatBadge);

                    var sign = ctx.Group("Name sign", new Vector3(-0.4f, 0f, 0f), attachments);
                    ctx.Shape("Name sign shape", PrimitiveType.Cube, Vector3.zero, new Vector3(0.2f, 0.06f, 0.01f), Blue, sign);
                    _lAttach(ctx, sign, PlayerAnchor.Head, new Vector3(0f, 0.35f, 0f), AttachApplyTo.OthersOnly, signBadge);

                    var laser = ctx.Group("Laser", new Vector3(-0.05f, 0f, 0f), attachments);
                    var beam = ctx.Shape("Laser beam", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.5f), new Vector3(0.01f, 0.5f, 0.01f), Red, laser, emissive: true);
                    beam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    _lAttach(ctx, laser, PlayerAnchor.Gaze, new Vector3(0f, -0.05f, 0.15f), AttachApplyTo.OnlyMe, laserBadge);

                    var ring = ctx.Group("Ring", new Vector3(0.3f, 0f, 0f), attachments);
                    ctx.Shape("Ring shape", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.6f, 0.005f, 0.6f), Green, ring);
                    _lAttach(ctx, ring, PlayerAnchor.Root, new Vector3(0f, 0.01f, 0f), AttachApplyTo.Everyone, ringBadge);

                    var torch = ctx.Group("Torch", new Vector3(0.65f, 0f, 0f), attachments);
                    ctx.Shape("Torch shape", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.04f, 0.06f, 0.04f), Amber, torch);
                    _lAttach(ctx, torch, PlayerAnchor.HandRight, new Vector3(0f, 0f, 0.05f), AttachApplyTo.Everyone, torchBadge);
                    var torchLeft = ctx.Group("Torch L", new Vector3(0.8f, 0f, 0f), attachments);
                    ctx.Shape("Torch L shape", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.04f, 0.06f, 0.04f), Amber, torchLeft);
                    var torchLeftAttach = _lAttach(ctx, torchLeft, PlayerAnchor.HandLeft, new Vector3(0f, 0f, 0.05f), AttachApplyTo.Everyone, torchBadge);
                    torchLeftAttach.mirrorForLeftHand = true;

                    // What there is to wear, shown for good: the templates themselves are hidden at runtime
                    var previewY = DemoStationBuilder.TopHeight + 0.5f;
                    ctx.Decor("Hat preview", PrimitiveType.Cylinder, new Vector3(-0.75f, previewY + 0.015f, 0.5f), new Vector3(0.14f, 0.015f, 0.14f), hatColor);
                    ctx.Decor("Name sign preview", PrimitiveType.Cube, new Vector3(-0.4f, previewY + 0.04f, 0.5f), new Vector3(0.12f, 0.05f, 0.01f), Blue);
                    ctx.Decor("Laser preview", PrimitiveType.Cylinder, new Vector3(-0.05f, previewY + 0.02f, 0.5f), new Vector3(0.015f, 0.08f, 0.015f), Red)
                        .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    ctx.Decor("Ring preview", PrimitiveType.Cylinder, new Vector3(0.3f, previewY + 0.005f, 0.5f), new Vector3(0.2f, 0.005f, 0.2f), Green);
                    ctx.Decor("Torch preview", PrimitiveType.Cylinder, new Vector3(0.65f, previewY + 0.06f, 0.5f), new Vector3(0.04f, 0.06f, 0.04f), Amber);

                    // The Wear switches act for the person who presses them (Networked off); a local lamp shows the state
                    var switches = new[]
                    {
                        ("Wear hat", -0.75f, hatBadge), ("Wear name sign", -0.4f, signBadge), ("Wear laser", -0.05f, laserBadge),
                        ("Wear ring", 0.3f, ringBadge), ("Wear torch", 0.65f, torchBadge),
                    };
                    foreach (var (name, x, wearBadge) in switches)
                    {
                        var wear = ctx.Button(name, ctx.OnTop(x, 0.1f), InteractiveButtonMode.Toggle, DriverGrey, name);
                        wear.networked = false;
                        Wire.Call(wear.OnToggleOn, wearBadge.GiveToMe);
                        Wire.Call(wear.OnToggleOff, wearBadge.TakeFromMe);
                        var state = ctx.Light(name + " state", ctx.OnTop(x, 0.1f, 0.05f) + new Vector3(0f, 0f, 0.09f), Green, size: 0.045f);
                        wear.activeWhenOn = new[] { state };
                    }
                },
            };
            foreach (var wearName in new[] { "Wear hat", "Wear name sign", "Wear laser", "Wear ring", "Wear torch" }) attach.LocalIndicators.Add(wearName + " state");
            // Holders and per-device copies live below Attachments and differ per device
            attach.LocalIndicators.Add("Attachments");
            attach.Check("the ring and the laser are on me and follow my body")
                .Do(Who.A, "press", "Wear ring")
                .Do(Who.A, "press", "Wear laser")
                .Expect(Who.A, "Attachments/Ring", "onme")
                .Expect(Who.A, "Attachments/Laser", "onme")
                .Expect(Who.A, "Attachments/Name sign", "notonme")
                .Do(Who.A, "enter", "Stand")
                .Expect(Who.A, "Attachments/Ring", "follows:root")
                .Expect(Who.A, "Attachments/Laser", "follows:gaze")
                .Do(Who.A, "leave")
                .Do(Who.A, "press", "Wear ring")
                .Do(Who.A, "press", "Wear laser")
                .Expect(Who.A, "Attachments/Ring", "notonme")
                .Expect(Who.A, "Attachments/Laser", "notonme");
            attach.Check("the hat sits on my head and nothing worn can be touched")
                .Do(Who.A, "press", "Wear hat")
                .Expect(Who.A, "Attachments/Hat", "onme")
                .Expect(Who.A, "Attachments/Hat", "colliders-off")
                .Do(Who.A, "enter", "Stand")
                .Expect(Who.A, "Attachments/Hat", "follows:head")
                .Do(Who.A, "leave")
                .Do(Who.A, "press", "Wear hat")
                .Expect(Who.A, "Attachments/Hat", "notonme");
            attach.Check("the other person sees my hat, I do not see my own").OnlyWithTwo()
                .Do(Who.A, "press", "Wear hat")
                .Expect(Who.B, "Attachments/Hat", "attached:1", 3f)
                .Expect(Who.A, "Attachments/Hat", "onme")
                .Expect(Who.B, "Attachments/Hat", "notonme")
                .Do(Who.A, "press", "Wear hat")
                .Expect(Who.B, "Attachments/Hat", "attached:0", 3f);
            yield return attach;

            // --- L-10 Position Value
            var position = new DemoSpec
            {
                Id = "l-position-value",
                Feature = "Position Value",
                WhatItDoes = "A Position Value turns where a hand, a head or an object is into a number. It is not a trigger. A box or a distance around your object gives the number.",
                Try = "1. Hold your right hand inside the glowing box. 2. Move the hand up and down. 3. Move it left and right. 4. Take the hand out. 5. Slide the puck over its pad.",
                Expect = "Height and Left-right follow your hand from 0 to 100, for everyone. Out of the box the numbers glide back to 0. Puck follows the puck.",
                BuiltWith = "Position Value ×3 — Hand box Y and X (Box, Person, Hand Right, Whoever Is Inside, Value At Start 0 / At End 100, Round Digits 0, On Exit Go To Rest), Puck (Box, Object = the model below the Grabbable Spawner, X −100 → 100) · On Y / X Changed → Value Display (Dynamic float), On Entered / On Exited → the Hand inside light · Only Me and sound outputs: Demos / Theremin",
                Needed = "Grabbable Spawner (the puck, partner by Target), Value Display ×3",
                AlsoIn = "add-on, placed model, display scene (Object source)",
                ManualCheck = "a tracked hand",
                Footprint = Footprint.Large,
                SyncedBudget = 1,
                Build = ctx =>
                {
                    // The hand box: 0.8 x 0.6 x 0.6 m over the plinth, a glowing frame
                    var origin = ctx.OnTop(-0.45f, 0.35f);
                    var handBox = ctx.Group("Hand box", origin);
                    var size = new Vector3(0.8f, 0.6f, 0.6f);
                    var heightValue = _lPositionBox(ctx, handBox, size, new Vector3(0f, 0.3f, 0f));
                    heightValue.y = new PositionAxis { valueAtStart = 0f, valueAtEnd = 100f, onExit = PositionExit.GoToRest, restValue = 0f };
                    var boxX = ctx.Group("Hand box X", origin);
                    var sideValue = _lPositionBox(ctx, boxX, size, new Vector3(0f, 0.3f, 0f));
                    sideValue.x = new PositionAxis { valueAtStart = 0f, valueAtEnd = 100f, onExit = PositionExit.GoToRest, restValue = 0f };
                    ctx.Group("Top point", new Vector3(0f, size.y - 0.01f, 0f), handBox);

                    foreach (var y in new[] { 0f, size.y })
                    foreach (var z in new[] { -size.z * 0.5f, size.z * 0.5f })
                        _lFrameBar(ctx, origin + new Vector3(0f, y, z), new Vector3(size.x, 0.008f, 0.008f));
                    foreach (var x in new[] { -size.x * 0.5f, size.x * 0.5f })
                    foreach (var z in new[] { -size.z * 0.5f, size.z * 0.5f })
                        _lFrameBar(ctx, origin + new Vector3(x, size.y * 0.5f, z), new Vector3(0.008f, size.y, 0.008f));
                    foreach (var x in new[] { -size.x * 0.5f, size.x * 0.5f })
                    foreach (var y in new[] { 0f, size.y })
                        _lFrameBar(ctx, origin + new Vector3(x, y, 0f), new Vector3(0.008f, 0.008f, size.z));

                    var height = ctx.Readout("Height", ctx.OnTop(-0.65f, 0.72f, 0.12f), "Height: ");
                    Wire.Call<float>(heightValue.OnYChanged, height.SetNumber);
                    var side = ctx.Readout("Left-right", ctx.OnTop(-0.25f, 0.72f, 0.12f), "Left-right: ");
                    Wire.Call<float>(sideValue.OnXChanged, side.SetNumber);
                    var inside = ctx.Light("Hand inside light", ctx.OnTop(-0.45f, 0.04f, 0.05f), Green);
                    Wire.SetActive(heightValue.OnEntered, inside, true);
                    Wire.SetActive(heightValue.OnExited, inside, false);

                    // The puck pad: the puck's model over the pad sets the third number
                    var pad = ctx.Group("Puck pad", ctx.OnTop(0.45f, 0.35f));
                    ctx.Shape("Pad plate", PrimitiveType.Cube, new Vector3(0f, 0.005f, 0f), new Vector3(0.4f, 0.01f, 0.4f), Blue, pad);
                    var puck = ctx.Grabbable("Puck", PrimitiveType.Cylinder, ctx.OnTop(0.8f, 0.35f), new Vector3(0.08f, 0.015f, 0.08f), Amber);
                    var puckModel = puck.transform.GetChild(0);
                    var puckValue = _lPositionBox(ctx, pad, new Vector3(0.4f, 0.2f, 0.4f), new Vector3(0f, 0.1f, 0f));
                    puckValue.source = PositionSource.Object;
                    puckValue.target = puckModel;
                    puckValue.x = new PositionAxis { valueAtStart = -100f, valueAtEnd = 100f, onExit = PositionExit.GoToRest, restValue = 0f };
                    ctx.Group("Right point", new Vector3(0.1f, 0.05f, 0f), pad);
                    ctx.Group("Away point", ctx.OnTop(0.8f, 0.35f, 0.05f));
                    var puckText = ctx.Readout("Puck", ctx.OnTop(0.45f, 0.72f, 0.12f), "Puck: ");
                    Wire.Call<float>(puckValue.OnXChanged, puckText.SetNumber);
                },
            };
            position.Check("a hand at the top of the box: Height 98 on this device, 0 again when the hand is out")
                .Do(Who.A, "test-hand", "Hand box/Top point", "right")
                .Expect(Who.A, "Hand box", "pv-inside", 3f)
                .Expect(Who.A, "Hand box", "pv-y:98", 3f)
                .Expect(Who.A, "Hand inside light", "on")
                .Do(Who.A, "test-hand", null, "right-off")
                .Expect(Who.A, "Hand box", "pv-outside", 3f)
                .Expect(Who.A, "Height", "text:Height: 0", 3f);
            position.Check("another player's hand sets the same numbers for everyone").OnlyWithTwo()
                .Do(Who.A, "test-hand", "Hand box/Top point", "right")
                .Do(Who.B, "test-hand", "Hand box/Top point", "right")
                .Expect(Who.Everyone, "Hand box", "pv-inside", 3f)
                .Expect(Who.Everyone, "Hand box", "pv-y:98", 3f)
                .Do(Who.A, "test-hand", null, "right-off")
                .Do(Who.B, "test-hand", null, "right-off")
                .Expect(Who.Everyone, "Hand box", "pv-outside", 3f);
            position.Check("the puck on the pad: Puck follows it for everyone")
                .Expect(Who.Everyone, "Puck pad", "pv-outside")
                .Do(Who.A, "move", "Puck", "Puck pad/Right point", seconds: 0.6f)
                .Expect(Who.Everyone, "Puck pad", "pv-inside", 3f)
                .Expect(Who.Everyone, "Puck pad", "pv-x:50", 3f)
                .Do(Who.A, "move", "Puck", "Away point", seconds: 0.6f)
                .Expect(Who.Everyone, "Puck pad", "pv-outside", 3f)
                .Expect(Who.Everyone, "Puck pad", "pv-x:0", 3f);
            yield return position;

            // L-03 comes last: the stage stands in the outermost place of the group, away from the voice rooms (DESIGN 6.1)
            yield return speak;
        }

        /// <summary>An Attach To Player on a template group: anchor, offset, who gets a copy and the try-on badge that decides who is dressed.</summary>
        private static AttachToPlayer _lAttach(DemoStationBuilder ctx, Transform template, PlayerAnchor anchor, Vector3 offset, AttachApplyTo applyTo, PlayerBadge badge)
        {
            var attach = ctx.Add<AttachToPlayer>(template.gameObject);
            attach.anchor = anchor;
            attach.offsetPosition = offset;
            attach.applyTo = applyTo;
            attach.badge = badge;
            return attach;
        }

        /// <summary>A Position Value on a Box around the given centre, hand-right Person source (the caller sets axes, source and target).</summary>
        private static PositionValue _lPositionBox(DemoStationBuilder ctx, Transform owner, Vector3 size, Vector3 center)
        {
            var value = ctx.Add<PositionValue>(owner.gameObject);
            value.shape = PositionShape.Box;
            value.center = center;
            value.size = size;
            value.source = PositionSource.Person;
            value.anchor = PlayerAnchor.HandRight;
            value.who = PositionWho.WhoeverIsInside;
            value.smoothSeconds = 0.05f;
            value.roundDigits = 0;
            return value;
        }

        /// <summary>One bar of a glowing frame (static, in the dressing).</summary>
        private static void _lFrameBar(DemoStationBuilder ctx, Vector3 localPosition, Vector3 scale)
        {
            var bar = ctx.Shape("Frame light", PrimitiveType.Cube, localPosition, scale, ZoneGreen, ctx.Dressing, emissive: true);
            DemoKit.MarkStatic(bar);
        }
    }
}
