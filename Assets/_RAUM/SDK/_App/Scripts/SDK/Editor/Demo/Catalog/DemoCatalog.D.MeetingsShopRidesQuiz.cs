using System.Collections.Generic;
using _App.AppAssets.Tools.ToolFactory;
using _App.Scripts.Animations.Animator;
using _App.Scripts.VR.Interaction;
using Raum.Sdk;
using UnityEditor;
using UnityEngine;

namespace RaumSdkTest.Demo
{
    public static partial class DemoCatalog
    {
        // Chunk C12 owns this file (D-E1, D-E2, D-S1, D-S2, D-R1, D-R2, D-Q1, D-Q2). The builds are copies of the
        // Showroom exhibits voices / who-sees-what, one-person-at-a-time, price-configurator, variants + exploded-view +
        // product-demo-animation, lift, flight-on-demand, quiz, quiz-teams under the new ids, adapted to the DESIGN.

        /// <summary>Shared parts of this file's builds (a nested class: the other catalog files share the DemoCatalog namespace of names).</summary>
        private static class MrqKit
        {
            public static readonly Color Metal = new Color(0.5f, 0.52f, 0.56f);
            public static readonly Color Handle = new Color(0.15f, 0.6f, 0.9f);
            public static readonly Color Wood = new Color(0.6f, 0.45f, 0.3f);
            public static readonly Color Deck = new Color(0.45f, 0.4f, 0.3f);
            public static readonly Color Wall = new Color(0.55f, 0.56f, 0.6f);
            public static readonly Color Dark = new Color(0.1f, 0.1f, 0.12f);

            public const UserRoleFlags Presenters = UserRoleFlags.host | UserRoleFlags.admin | UserRoleFlags.owner | UserRoleFlags.support | UserRoleFlags.superadmin;

            /// <summary>A shape that keeps a solid box collider (handles, leaves, floors, walls).</summary>
            public static GameObject Solid(DemoStationBuilder ctx, string name, Vector3 localPosition, Vector3 scale, Color color, Transform parent = null)
            {
                var go = ctx.Shape(name, PrimitiveType.Cube, localPosition, scale, color, parent);
                go.AddComponent<BoxCollider>();
                return go;
            }

            /// <summary>A text that never changes (labels, questions): counted as a static text, not a live one.</summary>
            public static TextMesh Static(TextMesh text)
            {
                DemoKit.MarkStatic(text.gameObject, false);
                return text;
            }

            /// <summary>A ride platform: solid floor and railings (visual); the Ride Area goes on its root.</summary>
            public static Transform Platform(DemoStationBuilder ctx, string name, Vector3 localPosition, float size, bool rightRail = true)
            {
                var platform = ctx.Group(name, localPosition);
                Solid(ctx, "Floor", new Vector3(0f, 0.05f, 0f), new Vector3(size, 0.1f, size), Deck, platform);
                ctx.Shape("Railing left", PrimitiveType.Cube, new Vector3(-(size * 0.5f - 0.02f), 0.6f, 0f), new Vector3(0.04f, 1f, size), Metal, platform);
                if (rightRail)
                    ctx.Shape("Railing right", PrimitiveType.Cube, new Vector3(size * 0.5f - 0.02f, 0.6f, 0f), new Vector3(0.04f, 1f, size), Metal, platform);
                return platform;
            }

            public static RideStop Stop(Transform marker)
            {
                var stop = new RideStop { marker = marker };
                DemoKit.InitEvents(stop);
                return stop;
            }

            /// <summary>A Spawner_TeleportDestination below the platform (it rides along), facing -Z; null when the SDK prefab is missing.</summary>
            public static TeleportDestinationSpawner Seat(DemoStationBuilder ctx, Transform platform, string name, Vector3 localPosition, bool seated)
            {
                var seat = ctx.Spawner("Spawner_TeleportDestination", name, localPosition, Quaternion.Euler(0f, 180f, 0f), platform);
                if (seat == null) return null;
                var spawner = seat.GetComponent<TeleportDestinationSpawner>();
                if (spawner != null && seated)
                {
                    spawner.adjustToSeated = true;
                    ctx.Changed(spawner);
                }

                return spawner;
            }

            public static RecordStore Store(DemoStationBuilder ctx, string name, int maxRecords)
            {
                var go = ctx.Group(name, ctx.OnTop(-ctx.Width * 0.5f + 0.1f, ctx.Depth - 0.1f));
                var store = ctx.Add<RecordStore>(go.gameObject);
                store.maxRecords = maxRecords;
                store.saveWithSession = false;
                return store;
            }

            /// <summary>A small results board on the plinth: "Results/Table" shows the Record Table's text.</summary>
            public static RecordTable Table(DemoStationBuilder ctx, RecordStore store, Vector3 position, RecordTableColumn[] columns, string boardName = "Results")
            {
                var board = ctx.Group(boardName, position);
                ctx.Shape("Board", PrimitiveType.Cube, new Vector3(0f, 0f, 0.012f), new Vector3(0.6f, 0.24f, 0.02f), new Color(0.1f, 0.12f, 0.16f), board);
                var table = ctx.Add<RecordTable>(board.gameObject);
                table.recordStore = store;
                table.columns = columns;
                table.sort = RecordTableSort.NewestFirst;
                table.maxRows = 5;
                table.noRowsText = "No results yet";
                var text = ctx.Text("Table", new Vector3(-0.28f, 0.1f, 0f), "No results yet", 0.0035f, board, TextAnchor.UpperLeft);
                Wire.Text(table.OnTextChanged, text);
                return table;
            }
        }

        // ---------------------------------------------------------------------------------------------------------
        // Meetings & Presenting
        // ---------------------------------------------------------------------------------------------------------

        [DemoGroup(DemoArea.Demos, "Meetings & Presenting", 5)]
        private static IEnumerable<DemoSpec> Meetings()
        {
            // --- D-E1 Presenter stage: the location's breakout-room pattern plus a stage and a presenter desk
            var stage = new DemoSpec
            {
                Id = "demo-meetings-presenter-stage",
                Feature = "Presenter stage",
                Title = "Presenter stage: a private room and a stage everyone hears",
                WhatItDoes = "A meeting room with a door, and a stage.",
                Try = "1. Go into the room and close the door. 2. Talk. 3. Open the door. 4. Stand on the stage and talk.",
                Expect = "Closed door: only the room hears you. Open door: everyone nearby. On the stage everyone in the hall hears you. The presenter desk shows only for hosts.",
                BuiltWith = "Voice Zone 'room' (Medium, Private Room, exactly the room, floor to 4 m) · Voice Zone 'door open' (Low, same Voice Group, room + area in front of the door, Start Active off) · Interactive Hinge door (both ways) with Voice Zone When Closed = room zone, When Open = door zone · Closed sign ← On Closed / On Opened · Room Label → the room sign · Voice Zone (High) around the stage + Speak Aloud Zone on the stage · Role Visibility (Presenter, Deactivate Children) on the presenter desk with an Interactive Button (Allowed Roles = Presenter, When Role Not Allowed = Hide) → the stage light · the whole location has its own Low Voice Zone",
                Needed = "a Low Voice Zone over the whole location (here: the scene's)",
                AlsoIn = "location",
                Source = "exhibits voices + who-sees-what (Showroom)",
                ManualCheck = "voices: door closed = separated, open = together, from the stage heard everywhere; join once as a guest: the presenter desk is hidden",
                Footprint = Footprint.Floor,
                FloorWidth = 5.6f,
                FloorDepth = 3.2f,
                SignTop = 2.6f,
                SyncedBudget = 5,
                Build = ctx =>
                {
                    // The room, left. Set up like a breakout room in a RAUM location (Scaramanga "Zone - Paris"): the
                    // room zone (Medium) is exactly the room, floor to 4 m, active while the door is closed; a door
                    // zone (Low, same Voice Group) over the room and the area in front of the door, active while it
                    // is open — then the room is one with the people standing at its door
                    var room = ctx.Group("Room", new Vector3(-1.0f, 0f, 1.8f));
                    var roomZone = ctx.Add<VoiceZone>(room.gameObject);
                    roomZone.size = new Vector3(2.2f, 4f, 2.0f);
                    roomZone.center = new Vector3(0f, 2f, 0f);
                    roomZone.voiceGroup = "demo-meetings-room";
                    roomZone.priority = VoicePriority.Medium;
                    roomZone.privateRoom = true; // inside: out of every other zone (the location's RoomController token swap)
                    var doorZoneObject = ctx.Group("Voice Zone - door open", Vector3.zero, room);
                    var doorZone = ctx.Add<VoiceZone>(doorZoneObject.gameObject);
                    doorZone.size = new Vector3(3.0f, 4f, 3.6f);
                    doorZone.center = new Vector3(0f, 2f, -0.8f); // the room and 1.6 m in front of the door
                    doorZone.voiceGroup = "demo-meetings-room";
                    doorZone.priority = VoicePriority.Low;
                    doorZone.startActive = false;
                    MrqKit.Solid(ctx, "Back wall", new Vector3(0f, 1.1f, 1.0f), new Vector3(2.2f, 2.2f, 0.06f), MrqKit.Wall, room);
                    MrqKit.Solid(ctx, "Left wall", new Vector3(-1.1f, 1.1f, 0f), new Vector3(0.06f, 2.2f, 2.0f), MrqKit.Wall, room);
                    MrqKit.Solid(ctx, "Right wall", new Vector3(1.1f, 1.1f, 0f), new Vector3(0.06f, 2.2f, 2.0f), MrqKit.Wall, room);
                    MrqKit.Solid(ctx, "Front wall", new Vector3(0.45f, 1.1f, -1.0f), new Vector3(1.3f, 2.2f, 0.06f), MrqKit.Wall, room);

                    // The room's name from the location info (here the fallback name)
                    var labelObject = ctx.Group("Room label", new Vector3(0.45f, 2.0f, -1.04f), room);
                    var label = ctx.Add<RoomLabel>(labelObject.gameObject);
                    label.roomId = "demo-room-a";
                    label.fallbackName = "Meeting room";
                    Wire.Text(label.OnLabelTextChanged, ctx.Text("Room sign", Vector3.zero, "", 0.008f, labelObject));

                    // Door in the front wall: hinge at its left edge, grabbed by hand, swings both ways (like the
                    // location doors: Open Direction Both, about 110 degrees)
                    var door = ctx.Group("Door", new Vector3(-1.1f, 0f, -1.0f), room);
                    var hinge = ctx.Add<InteractiveHinge>(door.gameObject);
                    hinge.axis = HingeAxis.Y;
                    hinge.minAngle = -110f;
                    hinge.maxAngle = 110f;
                    hinge.voiceZoneWhenClosed = roomZone;
                    hinge.voiceZoneWhenOpen = doorZone;
                    MrqKit.Solid(ctx, "Leaf", new Vector3(0.4f, 1.0f, 0f), new Vector3(0.8f, 2.0f, 0.04f), MrqKit.Wood, door);
                    MrqKit.Solid(ctx, "Handle", new Vector3(0.7f, 1.0f, 0f), new Vector3(0.03f, 0.03f, 0.12f), MrqKit.Handle, door);
                    // "Closed" on the door while it separates the room (the location doors' Closed Sign)
                    var closedSign = ctx.Text("Closed sign", new Vector3(0.4f, 1.45f, -0.03f), "Closed", 0.006f, door);
                    Wire.SetActive(hinge.OnClosed, closedSign.gameObject, true);
                    Wire.SetActive(hinge.OnOpened, closedSign.gameObject, false);

                    var open = ctx.Light("Door open light", new Vector3(-0.6f, 2.35f, -1.0f), Amber, parent: room);
                    Wire.SetActive(hinge.OnOpened, open, true);
                    Wire.SetActive(hinge.OnClosed, open, false);

                    // The stage, right: heard everywhere (a High voice zone and a Speak Aloud Zone)
                    var stageArea = ctx.Area("Stage", new Vector3(1.6f, 0f, 1.5f), new Vector3(1.6f, 2.4f, 1.4f), new Color(1f, 0.85f, 0.3f));
                    ctx.Add<SpeakAloudZone>(stageArea);
                    ctx.Shape("Podium", PrimitiveType.Cube, new Vector3(1.6f, 0.06f, 1.5f), new Vector3(1.6f, 0.12f, 1.4f), new Color(0.5f, 0.42f, 0.3f));
                    MrqKit.Static(ctx.Text("Stage sign", new Vector3(1.6f, 2.0f, 2.3f), "Stage: heard everywhere", 0.008f));
                    var voice = ctx.Group("Voice Zone - stage", new Vector3(1.6f, 0f, 1.5f));
                    var stageZone = ctx.Add<VoiceZone>(voice.gameObject);
                    stageZone.size = new Vector3(2.0f, 3f, 1.8f);
                    stageZone.center = new Vector3(0f, 1.5f, 0f);
                    stageZone.voiceGroup = "demo-meetings-stage";
                    stageZone.priority = VoicePriority.High;

                    // The presenter desk behind the stage: only hosts see it; its switch is a host's too
                    var desk = ctx.Group("Presenter desk", new Vector3(1.6f, 0f, 2.6f));
                    var roles = ctx.Add<RoleVisibility>(desk.gameObject);
                    roles.visibleForRoles = MrqKit.Presenters;
                    roles.whenNotAllowed = HideMode.DeactivateChildren;
                    ctx.Shape("Desk", PrimitiveType.Cube, new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.9f, 0.4f), new Color(0.42f, 0.43f, 0.46f), desk);
                    var lights = ctx.Button("Stage light switch", new Vector3(0f, 0.9f, -0.05f), InteractiveButtonMode.Toggle, Amber, null, desk);
                    lights.allowedRoles = MrqKit.Presenters;
                    lights.whenRoleNotAllowed = RoleDeniedBehavior.Hide;
                    MrqKit.Static(ctx.Text("Desk label", new Vector3(0f, 0.55f, -0.21f), "Stage light", 0.0045f, desk));
                    var stageLight = ctx.Light("Stage light", new Vector3(1.6f, 2.3f, 2.1f), Amber, size: 0.12f);
                    lights.activeWhenOn = new[] { stageLight };
                },
            };
            stage.LocalIndicators.Add("Presenter desk");
            stage.Check("the door's state is the same for everyone")
                .Expect(Who.Everyone, "Room/Door open light", "off")
                .Do(Who.A, "call", "Room/Door", "Open", 1.5f)
                .Expect(Who.Everyone, "Room/Door open light", "on", 3f)
                .Expect(Who.Everyone, "Room/Door/Closed sign", "off")
                .Do(Who.B, "call", "Room/Door", "Close", 1.5f)
                .Expect(Who.Everyone, "Room/Door open light", "off", 3f)
                .Expect(Who.Everyone, "Room/Door/Closed sign", "on");
            stage.Check("closed room: inside is out of every other zone, open door lets them back")
                .Do(Who.A, "enter", "Room", seconds: 0.5f)
                .Expect(Who.A, "Room", "voice:private", 3f)
                .Expect(Who.B, "Room", "voice:open")
                .Do(Who.B, "call", "Room/Door", "Open", 1.5f)
                .Expect(Who.A, "Room", "voice:open", 3f)
                .Do(Who.B, "call", "Room/Door", "Close", 1.5f)
                .Expect(Who.A, "Room", "voice:private", 3f)
                .Do(Who.A, "leave", seconds: 0.5f)
                .Expect(Who.A, "Room", "voice:open", 3f);
            stage.Check("the room sign shows the room's name")
                .Expect(Who.Everyone, "Room/Room label/Room sign", "text:Meeting room");
            stage.Check("the presenter sees the desk and switches the stage light for everyone")
                .Expect(Who.A, "Presenter desk/Stage light switch", "on")
                .Do(Who.A, "press", "Presenter desk/Stage light switch")
                .Expect(Who.Everyone, "Stage light", "on");
            yield return stage;

            // --- D-E2 One person at a time at the lectern
            var lectern = new DemoSpec
            {
                Id = "demo-meetings-lectern",
                Feature = "Lectern",
                Title = "One person at a time at the lectern",
                WhatItDoes = "A lectern for one person at a time.",
                Try = "1. Step up to the lectern. 2. Ask another person to step up too. 3. Step away.",
                Expect = "The first person gets the lectern and its controls. The second sees \"Please wait\". When the first leaves, the lectern passes on by itself.",
                BuiltWith = "Player Badge (Max Holders 1) · Presence Zone: On Local Exited → Take From Me · Event Gate (All Of): this person inside + badge held by anyone (Invert) → On Satisfied → Give To Me (a local input on purpose: each person claims for themselves) · Badge Visibility (Holders, Deactivate Children) on the controls, a second (Everyone Else) on the Please wait sign · Interaction Scope (Button On = Start) on the pointer · Speak Aloud Zone on the lectern spot",
                Needed = "none",
                AlsoIn = "location",
                Source = "exhibit one-person-at-a-time (Showroom)",
                Footprint = Footprint.Floor,
                FloorWidth = 2.6f,
                FloorDepth = 2.4f,
                SyncedBudget = 5,
                Build = ctx =>
                {
                    var badge = ctx.Badge("Lectern badge", "lectern", 1);

                    var area = ctx.Area("Station area", new Vector3(0.3f, 0f, 1.0f), new Vector3(1.2f, 2.4f, 1.2f), ZoneGreen);
                    var zone = ctx.Add<PresenceZone>(area);
                    Wire.Call(zone.OnLocalExited, badge.TakeFromMe);

                    // Inside and free: take it. Also for someone already waiting inside when the holder leaves
                    var gate = ctx.Add<EventGate>(area);
                    gate.inputs = new[] { "I am inside", "Lectern is free" };
                    gate.sources = new[]
                    {
                        new EventGateSource { component = zone, state = EventGateSourceState.ZoneLocalInside },
                        new EventGateSource { component = badge, state = EventGateSourceState.BadgeHeldByAnyone, invert = true },
                    };
                    gate.mode = EventGateMode.AllOf;
                    Wire.Call(gate.OnSatisfied, badge.GiveToMe);

                    // Whoever stands on the spot in front of the desk is heard in the whole hall
                    var spot = ctx.Area("Lectern spot", new Vector3(0.3f, 0.004f, 1.6f), new Vector3(0.8f, 2.4f, 0.5f), Amber);
                    ctx.Add<SpeakAloudZone>(spot);

                    ctx.Shape("Desk", PrimitiveType.Cube, new Vector3(0.3f, DemoStationBuilder.TopHeight * 0.5f, 1.9f), new Vector3(0.9f, DemoStationBuilder.TopHeight, 0.35f), new Color(0.42f, 0.43f, 0.46f));
                    var occupied = ctx.Light("Occupied light", new Vector3(0.3f, 1.55f, 2.0f), Red);
                    Wire.SetActive(badge.OnFull, occupied, true);
                    Wire.SetActive(badge.OnNotFull, occupied, false);

                    // Only the person holding the badge sees (and can press) the controls
                    var controls = ctx.Group("Controls", new Vector3(0.3f, DemoStationBuilder.TopHeight, 1.85f));
                    var visibility = ctx.Add<BadgeVisibility>(controls.gameObject);
                    visibility.badges = new[] { badge };
                    visibility.visibleFor = BadgeAudience.Holders;
                    visibility.whenNotAllowed = HideMode.DeactivateChildren;
                    var start = ctx.Button("Start", new Vector3(-0.28f, 0f, -0.05f), InteractiveButtonMode.Toggle, Green, null, controls);
                    MrqKit.Static(ctx.Text("Start label", new Vector3(-0.28f, 0.03f, -0.12f), "Start", 0.0042f, controls, TextAnchor.LowerCenter));
                    // One level below the Badge Visibility: Active When On switches it, Deactivate Children must not
                    var machine = ctx.Group("Machine", new Vector3(0.28f, 0f, 0f), controls);
                    var running = ctx.Light("Running light", new Vector3(0f, 0.1f, 0f), Green, parent: machine);
                    start.activeWhenOn = new[] { running };
                    MrqKit.Static(ctx.Text("Machine label", new Vector3(0.28f, 0.03f, -0.12f), "Machine", 0.0042f, controls, TextAnchor.LowerCenter));

                    // The pointer can be used only while Start is on (an Interaction Scope with a phase)
                    var pointerScope = ctx.Group("Pointer scope", Vector3.zero, controls);
                    var scope = ctx.Add<InteractionScope>(pointerScope.gameObject);
                    scope.conditions = new[] { new ScopeCondition { kind = ScopeConditionKind.ButtonOn, button = start } };
                    var pointer = ctx.Button("Pointer", new Vector3(0f, 0f, -0.05f), InteractiveButtonMode.Toggle, Blue, null, pointerScope);
                    var pointerLight = ctx.Light("Pointer light", new Vector3(0f, 0.1f, 0f), Blue, parent: pointerScope);
                    pointer.activeWhenOn = new[] { pointerLight };
                    MrqKit.Static(ctx.Text("Pointer label", new Vector3(0f, 0.03f, -0.12f), "Pointer", 0.0042f, pointerScope, TextAnchor.LowerCenter));

                    // Everyone else sees "Please wait" while somebody has the lectern
                    var waiting = ctx.Group("Waiting", new Vector3(0.3f, DemoStationBuilder.TopHeight + 0.55f, 1.15f));
                    var waitingVisibility = ctx.Add<BadgeVisibility>(waiting.gameObject);
                    waitingVisibility.badges = new[] { badge };
                    waitingVisibility.visibleFor = BadgeAudience.EveryoneElse;
                    waitingVisibility.whenNotAllowed = HideMode.DeactivateChildren;
                    var sign = ctx.Group("Wait sign", Vector3.zero, waiting);
                    var wait = ctx.Text("Please wait", Vector3.zero, "Please wait", 0.008f, sign);
                    wait.color = Red;
                    wait.gameObject.SetActive(false);
                    Wire.SetActive(badge.OnFull, wait.gameObject, true);
                    Wire.SetActive(badge.OnNotFull, wait.gameObject, false);
                },
            };
            lectern.LocalIndicators.Add("Controls");
            lectern.LocalIndicators.Add("Waiting");
            lectern.Check("the first person gets the lectern, the second does not")
                .Do(Who.A, "enter", "Station area", seconds: 0.2f)
                .Expect(Who.Everyone, "Occupied light", "on", 5f) // the zone may notice the visitor only after about 1.5 s
                .Expect(Who.A, "Controls/Start", "on")
                .Expect(Who.B, "Controls/Start", "off")
                .Do(Who.B, "enter", "Station area", seconds: 1.5f)
                .Expect(Who.B, "Controls/Start", "off")
                .Do(Who.A, "leave", seconds: 0.5f)
                .Expect(Who.A, "Controls/Start", "off")
                .Do(Who.B, "leave");
            lectern.Check("the pointer works while Start is on")
                .Do(Who.A, "enter", "Station area", seconds: 0.2f)
                .Expect(Who.A, "Controls/Start", "on", 5f)
                .Do(Who.A, "press", "Controls/Start")
                .Do(Who.A, "press", "Controls/Pointer scope/Pointer")
                .Expect(Who.A, "Controls/Pointer scope/Pointer light", "on", 3f)
                .Do(Who.A, "press", "Controls/Pointer scope/Pointer")
                .Do(Who.A, "press", "Controls/Start")
                .Do(Who.A, "leave", seconds: 0.5f);
            lectern.Check("the one waiting inside sees Please wait and gets it when the first leaves").OnlyWithTwo()
                .Do(Who.A, "enter", "Station area", seconds: 0.2f)
                .Expect(Who.A, "Controls/Start", "on", 5f)
                .Do(Who.B, "enter", "Station area", seconds: 1.5f)
                .Expect(Who.B, "Controls/Start", "off")
                .Expect(Who.B, "Waiting/Wait sign/Please wait", "on", 3f)
                .Expect(Who.A, "Waiting/Wait sign", "off")
                .Do(Who.A, "leave", seconds: 0.5f)
                .Expect(Who.B, "Controls/Start", "on", 3f)
                .Expect(Who.Everyone, "Occupied light", "on")
                .Do(Who.B, "leave", seconds: 0.5f)
                .Expect(Who.Everyone, "Occupied light", "off", 3f);
            yield return lectern;
        }

        // ---------------------------------------------------------------------------------------------------------
        // Shop & Product
        // ---------------------------------------------------------------------------------------------------------

        [DemoGroup(DemoArea.Demos, "Shop & Product", 6)]
        private static IEnumerable<DemoSpec> Shop()
        {
            // --- D-S1 Configurator with a live price
            const string euro = " €";
            var configurator = new DemoSpec
            {
                Id = "demo-shop-configurator",
                Feature = "Configurator",
                Title = "Configurator with a live price",
                WhatItDoes = "A product configurator with a live price.",
                Try = "1. Pick a motor. 2. Slide the length. 3. Set the number of pieces.",
                Expect = "The price follows every change, for everyone. Ten pieces or more give a discount. The lamp is on while the price is in budget.",
                BuiltWith = "Synced Selector (3 buttons) + Interactive Slide + Synced Value (Pieces, Min 1, Value Display) → Value Formula 'Price' (9900 + pick(motor, 0, 1500, 3200) + round(length * 10) * 120 + if(pieces >= 10, -500, 0), Round 0, Format #,##0, Suffix €) → On Text Changed → text · Value Formula 'Per piece' (price / pieces, a formula as a source) · Event Gate (Value Formula At most 13500) → In budget light · Plus / Plus five / Minus → Increment / Add / Decrement",
                Needed = "Interactive Button ×3 (Plus, Plus five, Minus), Value Display",
                AlsoIn = Everywhere,
                Source = "exhibit price-configurator (Showroom)",
                ManualCheck = "Inspector preview shows 9,900 € without play mode; typing 1,5 shows the decimal-comma warning and the button",
                Footprint = Footprint.Large,
                SyncedBudget = 10,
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
                        DemoKit.InitEvents(option);
                        options.Add(option);
                    }

                    motor.options = options.ToArray();
                    motor.startSelection = 0;
                    motor.saveWithSession = false;
                    MrqKit.Static(ctx.Text("Motor label", ctx.OnTop(-0.68f, 0.3f, 0.02f), "Motor", 0.005f));

                    // Slide Length: 0 .. 0.3 m, read as 0-1
                    ctx.Shape("Rail", PrimitiveType.Cube, ctx.OnTop(0.5f, 0.4f, 0.01f), new Vector3(0.34f, 0.02f, 0.05f), MrqKit.Metal);
                    var guide = ctx.Group("Length", ctx.OnTop(0.35f, 0.4f, 0.025f));
                    var length = ctx.Add<InteractiveSlide>(guide.gameObject);
                    length.axis = SlideAxis.X;
                    length.minPosition = 0f;
                    length.maxPosition = 0.3f;
                    length.moveSpeed = 0.5f;
                    length.saveWithSession = false;
                    var knob = MrqKit.Solid(ctx, "Knob", new Vector3(0f, 0.02f, 0f), new Vector3(0.04f, 0.04f, 0.07f), MrqKit.Handle, guide);
                    length.grabColliders = new[] { knob.GetComponent<Collider>() };
                    MrqKit.Static(ctx.Text("Length label", ctx.OnTop(0.5f, 0.4f, 0.1f), "Length", 0.005f));

                    // Counter Pieces: Min 1, start 1
                    var pieces = ctx.Counter("Pieces", ctx.OnTop(-0.1f, 0.4f, 0.1f), "Pieces ", 999f);
                    pieces.min = 1f;
                    pieces.startValue = 1f;
                    Wire.Call(ctx.Button("Plus", ctx.OnTop(-0.25f, 0.1f), InteractiveButtonMode.Button, Green, "+1").OnClicked, pieces.Increment);
                    Wire.Call(ctx.Button("Plus five", ctx.OnTop(-0.08f, 0.1f), InteractiveButtonMode.Button, Green, "+5").OnClicked, pieces.Add, 5f);
                    Wire.Call(ctx.Button("Minus", ctx.OnTop(0.09f, 0.1f), InteractiveButtonMode.Button, Red, "-1").OnClicked, pieces.Decrement);

                    var price = ctx.Formula("Price", ctx.OnTop(-0.6f, 0.6f),
                        "9900 + pick(motor, 0, 1500, 3200) + round(length * 10) * 120 + if(pieces >= 10, -500, 0)",
                        ("motor", motor, FormulaSourceMember.SelectorIndex),
                        ("length", length, FormulaSourceMember.SlideNormalized),
                        ("pieces", pieces, FormulaSourceMember.SyncedValueValue));
                    price.roundDigits = 0;
                    price.format = "#,##0";
                    price.suffix = euro;
                    Wire.Text(price.OnTextChanged, ctx.Text("Price text", ctx.OnTop(-0.6f, 0.6f, 0.28f), "9,900" + euro, 0.012f));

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
                .Expect(Who.Everyone, "Price text", "text:9,900" + euro)
                .Expect(Who.Everyone, "In budget", "on");
            configurator.Check("a motor changes the price")
                .Do(Who.A, "press", "Motor Pro")
                .Expect(Who.Everyone, "Price text", "text:13,100" + euro)
                .Expect(Who.Everyone, "In budget", "on");
            configurator.Check("a longer length leaves the budget")
                .Do(Who.A, "slide", "Length", "0.15", 0.6f)
                .Expect(Who.Everyone, "Price text", "text:13,700" + euro)
                .Expect(Who.Everyone, "In budget", "off");
            configurator.Check("ten pieces get the discount, the price per piece follows")
                .Do(Who.A, "press", "Plus five").Do(Who.A, "press", "Plus five")
                .Expect(Who.Everyone, "Price text", "text:13,200" + euro)
                .Expect(Who.Everyone, "In budget", "on")
                .Expect(Who.Everyone, "Per piece text", "text:1,200.00");
            // Left standing for the late-join run
            configurator.Check("the second person chooses too").OnlyWithTwo()
                .Do(Who.B, "press", "Motor Basic")
                .Expect(Who.Everyone, "Price text", "text:10,000" + euro);
            yield return configurator;

            // --- D-S2 Product stage: variants (selector) + exploded view (movers) + demo animation (synced animator)
            var productStage = new DemoSpec
            {
                Id = "demo-shop-product-stage",
                Feature = "Product stage",
                Title = "Product stage: variants, exploded view and a demo animation",
                WhatItDoes = "A product stand.",
                Try = "1. Pick a variant. 2. Switch Explode on. 3. Switch Demo on.",
                Expect = "Only the chosen variant shows. Explode moves the parts apart. Demo makes it spin. All three stay for people who come in later.",
                BuiltWith = "Synced Selector (one option per cap variant: button in Button mode + Active When Selected) · Synced Mover ×3 (body, ring, cap; different Position Offsets) ← Explode (Toggle) → On Toggle On / Off: MoveToDestination / MoveToRest · Animator (your controller, Spin) + Synced Animator + Animator Set Bool ← Demo (Toggle, Networked off) → SetValue(true / false)",
                Needed = "Interactive Button ×5",
                AlsoIn = Everywhere,
                Source = "exhibits variants + exploded-view + product-demo-animation (Showroom)",
                Footprint = Footprint.Large,
                SyncedBudget = 10,
                Build = ctx =>
                {
                    // The product: parts below Parts (the Animator turns Parts); the cap is the variant
                    var product = ctx.Group("Product", ctx.OnTop(0.55f, 0.3f));
                    var parts = ctx.Group("Parts", Vector3.zero, product);
                    var explode = ctx.Button("Explode", ctx.OnTop(-0.38f, 0.1f), InteractiveButtonMode.Toggle, Blue, "Explode");

                    SyncedMover Mover(GameObject part, Vector3 offset)
                    {
                        var mover = ctx.Add<SyncedMover>(part);
                        mover.positionOffset = offset;
                        mover.duration = 0.8f;
                        mover.easing = MoverEasing.EaseInOut;
                        Wire.Call(explode.OnToggleOn, mover.MoveToDestination);
                        Wire.Call(explode.OnToggleOff, mover.MoveToRest);
                        return mover;
                    }

                    // About twice the size of a hand: the movement is easy to see
                    ctx.Shape("Base", PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(0.38f, 0.05f, 0.38f), MrqKit.Metal, parts);
                    Mover(ctx.Shape("Body", PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(0.3f, 0.1f, 0.3f), Blue, parts), new Vector3(0f, 0.2f, 0f));
                    Mover(ctx.Shape("Ring", PrimitiveType.Cylinder, new Vector3(0f, 0.31f, 0f), new Vector3(0.34f, 0.012f, 0.34f), Amber, parts), new Vector3(0f, 0.42f, 0f));
                    var cap = ctx.Group("Cap", new Vector3(0f, 0.43f, 0f), parts);
                    var capMover = Mover(cap.gameObject, new Vector3(0f, 0.65f, 0f));

                    var selector = ctx.Add<SyncedSelector>(ctx.Group("Variants", Vector3.zero).gameObject);
                    var options = new List<SelectorOption>();
                    var x = -0.9f;
                    foreach (var (name, shape, color) in new[] { ("Round", PrimitiveType.Sphere, Red), ("Square", PrimitiveType.Cube, Green), ("Tall", PrimitiveType.Capsule, Blue) })
                    {
                        var variant = ctx.Shape("Variant " + name, shape, Vector3.zero, shape == PrimitiveType.Capsule ? new Vector3(0.12f, 0.12f, 0.12f) : Vector3.one * 0.2f, color, cap);
                        var button = ctx.Button(name, ctx.OnTop(x, 0.1f), InteractiveButtonMode.Button, color, name);
                        x += 0.14f;
                        var option = new SelectorOption { label = name, button = button, activeWhenSelected = new[] { variant } };
                        DemoKit.InitEvents(option);
                        options.Add(option);
                    }

                    selector.options = options.ToArray();
                    selector.startSelection = 0;

                    var apart = ctx.Light("Exploded light", ctx.OnTop(0.18f, 0.3f, 0.35f), Amber);
                    Wire.SetActive(capMover.OnAtDestinationChanged, apart);

                    // The demo animation: Spin turns the parts for everyone (the Synced Animator shares the bool)
                    var animator = product.gameObject.AddComponent<Animator>();
                    animator.runtimeAnimatorController = DemoAnimators.Controller("ProductStage",
                        new[] { ("spin", AnimatorControllerParameterType.Bool) },
                        new[] { ("Idle", DemoAnimators.Hold("Parts")), ("Spin", DemoAnimators.Spin("Parts")) },
                        DemoAnimators.Transition.When("Idle", "Spin", "spin"),
                        DemoAnimators.Transition.When("Spin", "Idle", "spin", false));
                    var setBool = product.gameObject.AddComponent<AnimatorSetBool>();
                    var so = new SerializedObject(setBool);
                    so.FindProperty("parameterName").stringValue = "spin";
                    so.FindProperty("animator").objectReferenceValue = animator;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    var synced = ctx.Add<SyncedAnimator>(product.gameObject);
                    synced.animator = animator;

                    var demo = ctx.Button("Demo", ctx.OnTop(-0.2f, 0.1f), InteractiveButtonMode.Toggle, new Color(0.6f, 0.3f, 1f), "Demo");
                    demo.networked = false;
                    Wire.Call(demo.OnToggleOn, setBool.SetValue, true);
                    Wire.Call(demo.OnToggleOff, setBool.SetValue, false);
                },
            };
            productStage.Check("pick a variant for everyone")
                .Do(Who.A, "press", "Square").Expect(Who.Everyone, "Product/Parts/Cap/Variant Square", "on").Expect(Who.Everyone, "Product/Parts/Cap/Variant Round", "off")
                .Do(Who.B, "press", "Tall").Expect(Who.Everyone, "Product/Parts/Cap/Variant Tall", "on").Expect(Who.Everyone, "Product/Parts/Cap/Variant Square", "off");
            productStage.Check("apart and together for everyone")
                .Do(Who.A, "press", "Explode", seconds: 1f).Expect(Who.Everyone, "Exploded light", "on")
                .Do(Who.B, "press", "Explode", seconds: 1f).Expect(Who.Everyone, "Exploded light", "off");
            // Left spinning for the late-join run
            productStage.Check("spin for everyone")
                .Do(Who.A, "press", "Demo").Expect(Who.Everyone, "Product", "param:spin=true")
                .Do(Who.A, "press", "Demo").Expect(Who.Everyone, "Product", "param:spin=false")
                .Do(Who.A, "press", "Demo").Expect(Who.Everyone, "Product", "param:spin=true");
            yield return productStage;
        }

        // ---------------------------------------------------------------------------------------------------------
        // Rides & Platforms
        // ---------------------------------------------------------------------------------------------------------

        [DemoGroup(DemoArea.Demos, "Rides & Platforms", 7)]
        private static IEnumerable<DemoSpec> Rides()
        {
            // --- D-R1 A lift between three floors with doors and a floor display
            var lift = new DemoSpec
            {
                Id = "demo-rides-lift",
                Feature = "Lift",
                Title = "Lift between floors with doors and a floor display",
                WhatItDoes = "A lift between three floors.",
                Try = "1. Step into the cabin. 2. Press 2. 3. On floor 2, step out. 4. Press the call button.",
                Expect = "The doors close, the cabin rises, the doors on floor 2 open. The display shows the floor for everyone. A call made while it moves is served afterwards.",
                BuiltWith = "Ride Area (Stops: one marker per floor, Wrap Around off, Remember Calls) · cabin buttons and call buttons → GoToStop(n) · Interactive Hinge ×4 (Operated By Button: three landing doors and the cabin door), Open() on a stop's On Arrived, Close() on On Leaving · Synced Selector (floor display, Select(n) on On Arrived) · Unity Audio Source ×2 (ding, door)",
                Needed = "Interactive Button ×6 (3 in the cabin, 3 call buttons)",
                AlsoIn = "location, add-on, placed model",
                Source = "exhibit lift (Showroom)",
                ManualCheck = "ride it in the headset: the white light shows you are on board, you stay where you stand; the sounds in the RAUM app",
                Footprint = Footprint.Floor,
                FloorWidth = 5f,
                FloorDepth = 2.6f,
                SignTop = 2.6f,
                SyncedBudget = 15,
                HasReset = false,
                Build = ctx =>
                {
                    const float floorStep = 2.0f;
                    var start = new Vector3(-0.3f, 0f, 1.3f);

                    // Markers outside the Ride Area: one per floor
                    var stopsObject = ctx.Group("Stops", Vector3.zero);
                    var stops = new RideStop[3];
                    for (var i = 0; i < 3; i++)
                        stops[i] = MrqKit.Stop(ctx.Group("Stop " + i, start + new Vector3(0f, i * floorStep, 0f), stopsObject));

                    // Landings: floor 0 is the floor itself, 1 and 2 are decks on columns; each has a door that opens on arrival
                    var gates = new InteractiveHinge[3];
                    for (var i = 0; i < 3; i++)
                    {
                        var landing = ctx.Group("Landing " + i, new Vector3(1.65f, i * floorStep, 1.3f));
                        if (i > 0)
                        {
                            MrqKit.Solid(ctx, "Deck", new Vector3(0f, -0.05f, 0f), new Vector3(1.5f, 0.1f, 2f), MrqKit.Deck, landing);
                            var h = i * floorStep;
                            var columnX = i == 1 ? 0.6f : 0.8f;
                            ctx.Shape("Column", PrimitiveType.Cube, new Vector3(columnX, -h * 0.5f - 0.05f, 0.8f), new Vector3(0.1f, h, 0.1f), MrqKit.Metal, landing);
                            ctx.Shape("Column 2", PrimitiveType.Cube, new Vector3(columnX, -h * 0.5f - 0.05f, -0.8f), new Vector3(0.1f, h, 0.1f), MrqKit.Metal, landing);
                        }

                        var gateGo = ctx.Group("Gate", new Vector3(-0.73f, 0f, -0.95f), landing);
                        gates[i] = ctx.Add<InteractiveHinge>(gateGo.gameObject);
                        gates[i].axis = HingeAxis.Y;
                        gates[i].minAngle = 0f;
                        gates[i].maxAngle = 90f;
                        gates[i].operatedBy = HingeOperation.Button;
                        gates[i].swingSpeed = 120f;
                        ctx.Shape("Leaf", PrimitiveType.Cube, new Vector3(0f, 0.5f, 0.95f), new Vector3(0.04f, 1f, 1.9f), MrqKit.Metal, gateGo);
                        var gateLight = ctx.Light("Gate open light", new Vector3(0f, 1.2f, 0f), Green, parent: landing);
                        Wire.SetActive(gates[i].OnOpenChanged, gateLight);
                    }

                    // The cabin: its own door on the landing side
                    var platform = MrqKit.Platform(ctx, "Lift", start, 2f, rightRail: false);
                    var area = ctx.Add<RideArea>(platform.gameObject);
                    area.motion = RideMotion.Stops;
                    area.stops = stops;
                    area.startStop = 0;
                    area.speed = 2f;
                    area.acceleration = 2f;
                    area.departureDelay = 0.6f;
                    area.rememberCalls = true;
                    area.waitAtStop = 1f;
                    area.wrapAround = false;

                    var cabinDoorGo = ctx.Group("Cabin door", new Vector3(0.98f, 0f, -0.95f), platform);
                    var cabinDoor = ctx.Add<InteractiveHinge>(cabinDoorGo.gameObject);
                    cabinDoor.axis = HingeAxis.Y;
                    cabinDoor.minAngle = 0f;
                    cabinDoor.maxAngle = 90f;
                    cabinDoor.operatedBy = HingeOperation.Button;
                    cabinDoor.swingSpeed = 120f;
                    ctx.Shape("Leaf", PrimitiveType.Cube, new Vector3(0f, 0.6f, 0.95f), new Vector3(0.04f, 1f, 1.9f), MrqKit.Metal, cabinDoorGo);

                    // The sounds ride along with the cabin
                    var ding = ctx.AudioTone("Ding", new Vector3(0f, 1.0f, 0f), 880, 0.5f, platform);
                    var doorSound = ctx.AudioTone("Door sound", new Vector3(0.9f, 0.8f, 0f), 330, 0.4f, platform);
                    Wire.Call(cabinDoor.OnOpened, doorSound.Play);
                    Wire.Call(cabinDoor.OnClosed, doorSound.Play);

                    // The floor display: one text per floor, selected on arrival (everyone and later joiners see it)
                    var displayGo = ctx.Group("Floor display", new Vector3(-1.75f, 1.6f, 1.3f));
                    ctx.Shape("Panel", PrimitiveType.Cube, new Vector3(0f, 0f, 0.02f), new Vector3(0.3f, 0.4f, 0.03f), MrqKit.Dark, displayGo);
                    var display = ctx.Add<SyncedSelector>(displayGo.gameObject);
                    var displayOptions = new List<SelectorOption>();
                    for (var i = 0; i < 3; i++)
                    {
                        var number = ctx.Text("Floor " + i, new Vector3(0f, 0f, -0.005f), i.ToString(), 0.025f, displayGo);
                        var option = new SelectorOption { label = "Floor " + i, activeWhenSelected = new[] { number.gameObject } };
                        DemoKit.InitEvents(option);
                        displayOptions.Add(option);
                    }

                    display.options = displayOptions.ToArray();
                    display.startSelection = 0;
                    MrqKit.Static(ctx.Text("Display label", new Vector3(-1.75f, 1.3f, 1.3f), "Floor", 0.005f));

                    for (var i = 0; i < 3; i++)
                    {
                        var floor = i;
                        Wire.Call(stops[i].OnArrived, gates[i].Open);
                        Wire.Call(stops[i].OnLeaving, gates[i].Close);
                        Wire.Call(stops[i].OnArrived, cabinDoor.Open);
                        Wire.Call(stops[i].OnLeaving, cabinDoor.Close);
                        Wire.Call(stops[i].OnArrived, display.Select, floor);
                        Wire.Call(stops[i].OnArrived, ding.Play);
                    }

                    // On board: the floor buttons and a stand point; a light for "you are on board" (per person)
                    var console = ctx.Group("Console", new Vector3(-0.7f, 0f, -0.7f), platform);
                    ctx.Shape("Stand", PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(0.4f, 0.9f, 0.2f), MrqKit.Metal, console);
                    for (var i = 0; i < 3; i++)
                    {
                        // The rider stands behind the console (+Z) looking toward -Z: floor 0 on their left (+X)
                        var cabinButton = ctx.Button("Cabin " + i, new Vector3(0.12f - i * 0.12f, 0.95f, 0f), InteractiveButtonMode.Button, Green, null, console);
                        Wire.Call(cabinButton.OnClicked, area.GoToStop, i);
                    }

                    MrqKit.Static(ctx.Text("Console label", new Vector3(0f, 1.12f, 0f), "0    1    2", 0.0055f, console)).transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    MrqKit.Static(ctx.Text("Console front label", new Vector3(0f, 0.8f, -0.105f), "2    1    0\n(in the cabin)", 0.005f, console));
                    var onBoard = ctx.Light("On board light", new Vector3(0f, 1.25f, 0f), White, parent: console);
                    Wire.SetActive(area.OnLocalBoarded, onBoard, true);
                    Wire.SetActive(area.OnLocalLeft, onBoard, false);
                    MrqKit.Seat(ctx, platform, "Stand point (rides along)", new Vector3(0.4f, 0.1f, 0.3f), false);

                    // Call buttons: floor 0 at the post, floors 1 and 2 on their decks
                    var call0 = ctx.Button("Call 0", ctx.OnPost(-0.3f), InteractiveButtonMode.Button, Amber, "Call");
                    Wire.Call(call0.OnClicked, area.GoToStop, 0);

                    // Own reset: the lift goes home to floor 0 with the doors closed, and a reset does not replay the arrival,
                    // so the ground door and the cabin door are opened again from On Reset
                    var resetArea = ctx.Add<ResetArea>(ctx.Root.gameObject);
                    var resetButton = ctx.Button("Reset", ctx.OnPost(0f), InteractiveButtonMode.Button, new Color(0.55f, 0.55f, 0.6f), "Reset");
                    Wire.Call(resetButton.OnClicked, resetArea.ResetAll);
                    Wire.Call(resetArea.OnReset, gates[0].Open);
                    Wire.Call(resetArea.OnReset, cabinDoor.Open);
                    for (var i = 1; i < 3; i++)
                    {
                        var landing = ctx.Root.Find("Landing " + i);
                        var call = ctx.Button("Call " + i, new Vector3(0f, 0f, -0.7f), InteractiveButtonMode.Button, Amber, null, landing);
                        Wire.Call(call.OnClicked, area.GoToStop, i);
                        MrqKit.Static(ctx.Text("Call label " + i, new Vector3(0f, 0.2f, -0.7f), "Call", 0.005f, landing));
                    }
                },
            };
            lift.LocalIndicators.Add("Lift/Console/On board light");
            lift.Check("start: the display and the doors on the ground floor")
                .Expect(Who.Everyone, "Floor display/Floor 0", "on")
                .Expect(Who.Everyone, "Landing 0/Gate open light", "on");
            lift.Check("up to floor 2 for everyone: display, doors")
                .Do(Who.A, "press", "Call 2").Do(Who.A, "wait", null, "2.5", 0f)
                .Expect(Who.Everyone, "Floor display/Floor 2", "on", 4.5f).Expect(Who.Everyone, "Floor display/Floor 0", "off")
                .Expect(Who.Everyone, "Landing 2/Gate open light", "on", 2f).Expect(Who.Everyone, "Landing 0/Gate open light", "off");
            // Left at the top for the late-join run: a call made while it moves is served afterwards
            lift.Check("a call made while it moves is served afterwards")
                .Do(Who.B, "press", "Call 0")
                .Do(Who.A, "press", "Call 2").Do(Who.A, "wait", null, "2.5", 0f).Do(Who.A, "wait", null, "2.5", 0f).Do(Who.A, "wait", null, "2.5", 0f).Do(Who.A, "wait", null, "2.5", 0f)
                .Expect(Who.Everyone, "Floor display/Floor 2", "on", 6f).Expect(Who.Everyone, "Landing 2/Gate open light", "on", 2f);
            yield return lift;

            // --- D-R2 A flight on demand with two seats
            var flight = new DemoSpec
            {
                Id = "demo-rides-flight",
                Feature = "Flight",
                Title = "Flight on demand with seats on board",
                WhatItDoes = "A flight on demand. Take a seat and fly.",
                Try = "1. Press Board, or point at a seat. 2. Press Fly. 3. At the end, press Back.",
                Expect = "The platform flies a smooth loop over the demo hall and holds at the end. Everyone on board rides along. Back flies the same way home.",
                BuiltWith = "Ride Area (Motion Clip, Playback Once, Play On Start off, Carry Rotation None; the clip is made on the platform itself) · Spawner_TeleportDestination ×2 (the seats, Adjust To Seated) · Board → TeleportMe() · Fly → PlayClip(), Back → PlayClipBackward() below an Interaction Scope (usable while the platform is not moving: an Event Gate set by On Started / On Arrived, Invert) · On Started / On Arrived → the Flying light",
                Needed = "Interactive Button ×3 (Board, Fly, Back)",
                AlsoIn = "location, add-on, placed model",
                Source = "exhibit flight-on-demand (Showroom)",
                ManualCheck = "ride it in the headset: Board seats you, a smooth start and stop, you stay level; point at a seat to teleport onto it",
                Footprint = Footprint.Floor,
                FloorWidth = 3.6f,
                FloorDepth = 2.6f,
                SignTop = 2.6f,
                SyncedBudget = 7,
                Build = ctx =>
                {
                    var start = new Vector3(0.4f, 0f, 1.1f);
                    var platform = MrqKit.Platform(ctx, "Flyer", start, 1.4f);
                    var area = ctx.Add<RideArea>(platform.gameObject);
                    area.motion = RideMotion.Clip;
                    area.playback = RideClipPlayback.Once;
                    area.playOnStart = false;
                    area.departureDelay = 1f;
                    area.clip = _mrqFlightClip(start);
                    var seatA = MrqKit.Seat(ctx, platform, "Seat A", new Vector3(-0.25f, 0.1f, 0.25f), true);
                    MrqKit.Seat(ctx, platform, "Seat B", new Vector3(0.25f, 0.1f, 0.25f), true);

                    var flying = ctx.Light("Flying light", ctx.OnPost(0.1f) + new Vector3(0f, 0.2f, 0f), Amber);
                    Wire.SetActive(area.OnStarted, flying, true);
                    Wire.SetActive(area.OnArrived, flying, false);

                    // Fly and Back only while the platform stands: a gate that is "moving" between the start and the arrival
                    var movingObject = ctx.Group("Moving gate", ctx.OnPost(0.3f));
                    var moving = ctx.Add<EventGate>(movingObject.gameObject);
                    moving.inputs = new[] { "Platform is moving" };
                    moving.sources = new EventGateSource[0];
                    moving.mode = EventGateMode.AllOf;
                    Wire.Call(area.OnStarted, moving.SetInputOn, 0);
                    Wire.Call(area.OnArrived, moving.SetInputOff, 0);

                    // The console: Board for everyone at the front, Fly and Back below the scope. On board its label faces the rider
                    var console = ctx.Group("Console", new Vector3(-0.4f, 0f, -0.45f), platform);
                    ctx.Shape("Stand", PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(0.52f, 0.9f, 0.22f), MrqKit.Metal, console);
                    ctx.Shape("Top", PrimitiveType.Cube, new Vector3(0f, 0.955f, 0f), new Vector3(0.54f, 0.01f, 0.24f), new Color(0.15f, 0.17f, 0.2f), console);
                    var board = ctx.Button("Board", new Vector3(-0.17f, 0.96f, 0f), InteractiveButtonMode.Button, Amber, null, console);
                    board.transform.localScale = new Vector3(0.1f, 0.05f, 0.1f);
                    if (seatA != null) Wire.Call(board.OnClicked, seatA.TeleportMe);

                    var controls = ctx.Group("Flight controls", Vector3.zero, console);
                    var scope = ctx.Add<InteractionScope>(controls.gameObject);
                    scope.conditions = new[] { new ScopeCondition { kind = ScopeConditionKind.EventGateSatisfied, eventGate = moving, invert = true, reach = ScopeConditionReach.ThisPerson } };
                    var fly = ctx.Button("Fly", new Vector3(0f, 0.96f, 0f), InteractiveButtonMode.Button, Green, null, controls);
                    fly.transform.localScale = new Vector3(0.1f, 0.05f, 0.1f);
                    Wire.Call(fly.OnClicked, area.PlayClip);
                    var back = ctx.Button("Back", new Vector3(0.17f, 0.96f, 0f), InteractiveButtonMode.Button, White, null, controls);
                    back.transform.localScale = new Vector3(0.1f, 0.05f, 0.1f);
                    Wire.Call(back.OnClicked, area.PlayClipBackward);
                    // The rider stands behind the console (+Z) looking toward -Z: Back is on their left; outside, Board is on the left
                    MrqKit.Static(ctx.Text("Console label", new Vector3(0f, 1.12f, 0f), "Back      Fly      Board", 0.006f, console)).transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    MrqKit.Static(ctx.Text("Console front label", new Vector3(0f, 0.8f, -0.115f), "Board    Fly    Back", 0.005f, console));
                },
            };
            flight.Check("out and back for everyone")
                .Expect(Who.Everyone, "Flying light", "off")
                .Do(Who.A, "press", "Console/Flight controls/Fly").Expect(Who.Everyone, "Flying light", "on", 2.5f)
                .Do(Who.A, "wait", null, "2.5", 0f).Do(Who.A, "wait", null, "2.5", 0f).Expect(Who.Everyone, "Flying light", "off", 3.5f)
                .Do(Who.B, "press", "Console/Flight controls/Back").Expect(Who.Everyone, "Flying light", "on", 2.5f)
                .Do(Who.B, "wait", null, "2.5", 0f).Do(Who.B, "wait", null, "2.5", 0f).Expect(Who.Everyone, "Flying light", "off", 3.5f);
            yield return flight;
        }

        /// <summary>Flight clip in the station's space (local position of the platform): up, forward with a quarter turn, 4 s.</summary>
        private static AnimationClip _mrqFlightClip(Vector3 start)
        {
            var folder = DemoKit.AnimationDir;
            System.IO.Directory.CreateDirectory(folder);
            var path = folder + "/DemoFlight.anim";

            var keys = new[]
            {
                (t: 0f, p: start, yaw: 0f),
                (t: 1.5f, p: start + new Vector3(0f, 1.2f, 0f), yaw: 0f),
                (t: 4f, p: start + new Vector3(-0.8f, 1.2f, 0.6f), yaw: 90f),
            };

            var clip = new AnimationClip { name = "DemoFlight" };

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

        // ---------------------------------------------------------------------------------------------------------
        // Quiz & Learning
        // ---------------------------------------------------------------------------------------------------------

        [DemoGroup(DemoArea.Demos, "Quiz & Learning", 8)]
        private static IEnumerable<DemoSpec> Quiz()
        {
            // --- D-Q1 A quiz for the group: three questions, a result, the time
            var quiz = new DemoSpec
            {
                Id = "demo-quiz-group",
                Feature = "Quiz",
                Title = "Quiz with questions and a result",
                WhatItDoes = "A quiz for the group. One answer counts for everyone.",
                Try = "1. Press Start. 2. Answer the three questions. 3. Press Done.",
                Expect = "Right answers chime. With two or more right the Passed panel shows. The results list shows every run with its time.",
                BuiltWith = "Record Store 'Quiz' · Start → Begin, On Attempt Started → Reset Area ResetAll (Keep Record Stores) and the Synced Timer Restart · one Synced Selector per question (answers as Button-mode options, Active When Selected = the mark) · the right option's On Selected → Record Store MarkOnce(\"q1\") and Feedback PlaySuccess · Event Gate At Least 2 of the three questions right → the Passed panel · Done → Complete (On Attempt Completed → timer Pause) · Synced Timer (Stopwatch) + Timer Display · Record Table (Mark Count = Correct, Duration = Time)",
                Needed = "Interactive Button ×2 (Start, Done), Record Table, Timer Display",
                AlsoIn = Everywhere,
                Source = "exhibit quiz (Showroom)",
                ManualCheck = "the chime sounds in the RAUM app",
                Footprint = Footprint.Large,
                HasReset = false,
                SyncedBudget = 16,
                Build = ctx =>
                {
                    // Station root: a reset that keeps the records
                    var area = ctx.Add<ResetArea>(ctx.Root.gameObject);
                    area.keepRecordStores = true;
                    var store = MrqKit.Store(ctx, "Quiz store", 10);
                    var open = ctx.Light("Round open light", ctx.OnTop(-0.9f, 0.3f, 0.08f), Green, size: 0.05f);
                    Wire.SetActive(store.OnAttemptRunning, open, true);
                    Wire.SetActive(store.OnNoAttemptRunning, open, false);

                    // The questions on one panel; the chime (Feedback) flashes it
                    var panel = ctx.Group("Panel", ctx.OnTop(-0.125f, 0.6f, 0.28f));
                    ctx.Shape("Frame", PrimitiveType.Cube, new Vector3(0f, 0f, 0.012f), new Vector3(1.1f, 0.22f, 0.02f), MrqKit.Dark, panel);
                    var chime = ctx.Add<Feedback>(panel.gameObject);

                    SyncedSelector Question(string question, float x, string text, int correct)
                    {
                        var holder = ctx.Group(question + " answers", Vector3.zero);
                        var selector = ctx.Add<SyncedSelector>(holder.gameObject);
                        var options = new List<SelectorOption>();
                        foreach (var (letter, dx) in new[] { ("A", 0f), ("B", 0.15f) })
                        {
                            var buttonName = question + " " + letter;
                            var button = ctx.Button(buttonName, ctx.OnTop(x + dx, 0.12f), InteractiveButtonMode.Button, Blue, buttonName);
                            var mark = ctx.Light(buttonName + " light", ctx.OnTop(x + dx, 0.3f, 0.08f), Blue, size: 0.04f);
                            var option = new SelectorOption { label = letter, button = button, activeWhenSelected = new[] { mark } };
                            DemoKit.InitEvents(option);
                            options.Add(option);
                        }

                        selector.options = options.ToArray();
                        selector.startSelection = -1;
                        selector.pressAgainToDeselect = false;
                        // A state event, but MarkOnce lands once per attempt however often it is called
                        Wire.Call(selector.options[correct].OnSelected, store.MarkOnce, question.ToLowerInvariant());
                        Wire.Call(selector.options[correct].OnSelected, chime.PlaySuccess);
                        MrqKit.Static(ctx.Text(question + " text", new Vector3(x + 0.075f - panel.localPosition.x, 0f, -0.015f), text, 0.0042f, panel));
                        return selector;
                    }

                    var q1 = Question("Q1", -0.55f, "Q1: 2 + 2 = ?\nA: 3   B: 4", 1);
                    var q2 = Question("Q2", -0.2f, "Q2: Capital of France?\nA: Paris   B: Rome", 0);
                    var q3 = Question("Q3", 0.15f, "Q3: Sky colour?\nA: green   B: blue", 1);

                    // The round: Start begins it (and the reset puts every selector back), Done completes it
                    var startButton = ctx.Button("Start", ctx.OnTop(-0.9f, 0.12f), InteractiveButtonMode.Button, Green, "Start");
                    Wire.Call(startButton.OnClicked, store.Begin);
                    Wire.Call(store.OnAttemptStarted, area.ResetAll);
                    var done = ctx.Button("Done", ctx.OnTop(0.55f, 0.12f), InteractiveButtonMode.Button, Amber, "Done");
                    Wire.Call(done.OnClicked, store.Complete);

                    // The time of the round: a stopwatch from Start to Done
                    var clockObject = ctx.Group("Quiz clock", ctx.OnTop(-0.87f, 0.55f, 0.2f));
                    var clock = ctx.Add<SyncedTimer>(clockObject.gameObject);
                    clock.mode = SyncedTimerMode.Stopwatch;
                    clock.saveWithSession = false;
                    var clockDisplay = ctx.Add<TimerDisplay>(clockObject.gameObject);
                    clockDisplay.timer = clock;
                    clockDisplay.show = TimerDisplayValue.Elapsed;
                    clockDisplay.format = TimerDisplayFormat.MinutesSeconds;
                    Wire.Text(clockDisplay.OnTextChanged, ctx.Text("Time text", Vector3.zero, "00:00", 0.008f, clockObject));
                    Wire.Call(store.OnAttemptStarted, clock.Restart);
                    Wire.Call(store.OnAttemptCompleted, clock.Pause);

                    // Passed: at least two of the three right
                    var passedObject = ctx.Group("Passed gate", ctx.OnTop(-0.9f, 0.75f));
                    var passed = ctx.Add<EventGate>(passedObject.gameObject);
                    passed.inputs = new[] { "Q1 right", "Q2 right", "Q3 right" };
                    passed.sources = new[]
                    {
                        new EventGateSource { component = q1, state = EventGateSourceState.SelectorAtOption, number = 1 },
                        new EventGateSource { component = q2, state = EventGateSourceState.SelectorAtOption, number = 0 },
                        new EventGateSource { component = q3, state = EventGateSourceState.SelectorAtOption, number = 1 },
                    };
                    passed.mode = EventGateMode.AtLeast;
                    passed.requiredCount = 2;
                    var passedPanel = ctx.Group("Passed panel", ctx.OnTop(-0.125f, 0.78f, 0.55f));
                    ctx.Shape("Plate", PrimitiveType.Cube, new Vector3(0f, 0f, 0.012f), new Vector3(0.36f, 0.12f, 0.02f), Green, passedPanel);
                    ctx.Text("Passed text", new Vector3(0f, 0f, -0.005f), "Passed", 0.01f, passedPanel).color = MrqKit.Dark;
                    passedPanel.gameObject.SetActive(false);
                    Wire.SetActive(passed.OnSatisfied, passedPanel.gameObject, true);
                    Wire.SetActive(passed.OnUnsatisfied, passedPanel.gameObject, false);

                    // Results
                    MrqKit.Table(ctx, store, ctx.OnTop(0.71f, 0.6f, 0.25f), new[]
                    {
                        new RecordTableColumn { show = RecordTableColumnKind.Attempt, header = "#" },
                        new RecordTableColumn { show = RecordTableColumnKind.MarkCount, header = "Correct" },
                        new RecordTableColumn { show = RecordTableColumnKind.Duration, header = "Time" },
                        new RecordTableColumn { show = RecordTableColumnKind.Status, header = "Status" },
                    });

                    var reset = ctx.Button("Reset", ctx.OnTop(ctx.Width * 0.5f - 0.07f, 0.08f), InteractiveButtonMode.Button, new Color(0.55f, 0.55f, 0.6f), "Reset");
                    Wire.Call(reset.OnClicked, area.ResetAll);
                },
            };
            quiz.Check("all three right: passed, a row with 3 correct answers")
                .Do(Who.A, "press", "Start", seconds: 1.2f).Expect(Who.Everyone, "Round open light", "on")
                .Expect(Who.Everyone, "Passed panel", "off")
                .Do(Who.A, "press", "Q1 B").Expect(Who.Everyone, "Q1 B light", "on").Expect(Who.Everyone, "Passed panel", "off")
                .Do(Who.B, "press", "Q2 A").Expect(Who.Everyone, "Q2 A light", "on").Expect(Who.Everyone, "Passed panel", "on")
                .Do(Who.A, "press", "Q3 B").Expect(Who.Everyone, "Q3 B light", "on")
                .Do(Who.A, "press", "Done")
                .Expect(Who.Everyone, "Results/Table", "text:1   3", 3f).Expect(Who.Everyone, "Round open light", "off");
            // Left standing for the late-join run: the second row, one right
            quiz.Check("an answer changed back and forth counts once; one right: not passed")
                .Do(Who.B, "press", "Start", seconds: 1.2f).Expect(Who.Everyone, "Round open light", "on")
                .Expect(Who.Everyone, "Q1 B light", "off").Expect(Who.Everyone, "Passed panel", "off")
                .Do(Who.A, "press", "Q1 B").Do(Who.A, "press", "Q1 A").Do(Who.A, "press", "Q1 B")
                .Do(Who.A, "press", "Q2 B").Do(Who.A, "press", "Q3 A")
                .Expect(Who.Everyone, "Passed panel", "off")
                .Do(Who.A, "press", "Done")
                .Expect(Who.Everyone, "Results/Table", "text:2   1", 3f).Expect(Who.Everyone, "Round open light", "off");
            yield return quiz;

            // --- D-Q2 A quiz each person answers alone, with a team score
            var teams = new DemoSpec
            {
                Id = "demo-quiz-teams",
                Feature = "Team quiz",
                Title = "Quiz each person answers alone, with a team score",
                WhatItDoes = "A quiz you answer alone. Your points go to your team.",
                Try = "1. Press Red or Blue. 2. Answer on your panel. 3. Press Done.",
                Expect = "Your answers are yours only. Done adds your points to the team board, for everyone. The trainer sees a table with everyone's score.",
                BuiltWith = "Player Badges red / blue (Group quiz-team) + join / leave buttons · Record Store 'Quiz' (One Per Person, Max Records 40) · Synced Selectors A1-A3 (Networked off, Save With Session off, Start Selection -1, Button-mode options with Networked off, Active When Selected = the mark) · Group Value 'Correct' (0-3, Integer, Who Set A Value, no badge) · Value Formula 'Score' (On Call, Target Correct, Round 0: (a1 = 2) + (a2 = 0) + (a3 = 1)) · Start (Networked off) → Begin; On Local Attempt Started → A1-A3 Deselect · Done (Networked off) → Score Evaluate, Quiz RecordValue(Correct), Quiz Complete · Interaction Scope on the answers and Done: Event Gate 'MyQuizOpen' (This person's attempt is running), Reach This Person · Value Display You ← Correct On Mine Changed · Group Ranking 'Board' (Teams, Sum, Best First) · Group Ranking 'Top' (Persons, You Only, Hide Zero, Max Rows 5) · Role Visibility 'Trainer': Record Table (All, Names, Rounds Current: Person, Correct, Status) + Next group (Networked) → Correct ResetAll, Quiz StartNewRound",
                Needed = "Interactive Button ×6 (Join red, Join blue, Leave team, Start, Done, Next group), Value Display, Record Table",
                AlsoIn = "location, add-on, placed model",
                Source = "exhibit quiz-teams (Showroom)",
                ManualCheck = "the trainer's table shows the players' names (the check reads only the numbers); a guest does not see the trainer's table and button",
                Footprint = Footprint.Wide,
                SyncedBudget = 23,
                Build = ctx =>
                {
                    // 1 Teams: two badges of one group, join / leave
                    var red = ctx.Badge("Red badge", "red", 0, "demo-quiz-team");
                    var blue = ctx.Badge("Blue badge", "blue", 0, "demo-quiz-team");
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

                    // 2 The store: one attempt per person
                    var store = MrqKit.Store(ctx, "Quiz", 40);
                    store.concurrentAttempts = RecordStoreConcurrency.OnePerPerson;

                    // 6 Answer only during the own quiz: a "this person" gate behind a scope (Start stays outside)
                    var openObject = ctx.Group("MyQuizOpen", ctx.OnTop(-0.85f, 0.85f));
                    var open = ctx.Add<EventGate>(openObject.gameObject);
                    open.inputs = new[] { "My attempt running" };
                    open.sources = new[] { new EventGateSource { component = store, state = EventGateSourceState.MyAttemptRunning } };
                    open.mode = EventGateMode.AllOf;
                    var openLight = ctx.Light("Your quiz light", ctx.OnTop(-0.85f, 0.32f, 0.08f), Green, size: 0.05f);
                    ctx.Caption(openLight.transform, "Your quiz");
                    Wire.SetActive(open.OnSatisfied, openLight, true);
                    Wire.SetActive(open.OnUnsatisfied, openLight, false);

                    var answers = ctx.Group("Answers", Vector3.zero);
                    var scope = ctx.Add<InteractionScope>(answers.gameObject);
                    scope.conditions = new[]
                    {
                        new ScopeCondition { kind = ScopeConditionKind.EventGateSatisfied, eventGate = open, reach = ScopeConditionReach.ThisPerson },
                    };

                    // 3 Answers per person: a selector per question, Networked off, nothing chosen at start
                    SyncedSelector Question(string name, float x, string text, Color color)
                    {
                        var holder = ctx.Group(name, Vector3.zero, answers);
                        var selector = ctx.Add<SyncedSelector>(holder.gameObject);
                        var options = new List<SelectorOption>();
                        for (var i = 0; i < 3; i++)
                        {
                            var letter = "ABC"[i].ToString();
                            var button = ctx.Button(name + " " + letter, ctx.OnTop(x + i * 0.12f, 0.12f), InteractiveButtonMode.Button, color, letter, holder);
                            button.networked = false;
                            var mark = ctx.Light(name + " " + letter + " mark", ctx.OnTop(x + i * 0.12f, 0.3f, 0.06f), color, size: 0.04f, parent: holder);
                            var option = new SelectorOption { label = letter, button = button, activeWhenSelected = new[] { mark } };
                            DemoKit.InitEvents(option);
                            options.Add(option);
                        }

                        selector.options = options.ToArray();
                        selector.networked = false;
                        selector.saveWithSession = false;
                        selector.startSelection = -1;
                        // Readable from the visitor spot, one colour per question so the nine buttons group
                        MrqKit.Static(ctx.Text(name + " question", ctx.OnTop(x + 0.12f, 0.42f, 0.2f), text, 0.0055f));
                        return selector;
                    }

                    var a1 = Question("A1", -0.6f, "1: 3 x 3 = ?\nA 6   B 8   C 9", new Color(0.2f, 0.7f, 0.75f));
                    var a2 = Question("A2", -0.15f, "2: Capital of Italy?\nA Rome  B Paris  C Oslo", new Color(0.65f, 0.4f, 0.95f));
                    var a3 = Question("A3", 0.3f, "3: Sky colour?\nA green  B blue  C red", new Color(0.95f, 0.6f, 0.2f));

                    // 4 The count: a Group Value per person, written by an On Call formula
                    var correctObject = ctx.Group("Correct", ctx.OnTop(-0.4f, 0.85f));
                    var correct = ctx.Add<GroupValue>(correctObject.gameObject);
                    correct.startValue = 0f;
                    correct.min = 0f;
                    correct.max = 3f;
                    correct.step = 1f;
                    correct.integer = true;
                    correct.whoCounts = GroupValueWhoCounts.WhoSetAValue;
                    correct.keepWhenLeft = false;
                    correct.saveWithSession = false;

                    var score = ctx.Formula("Score", ctx.OnTop(-0.2f, 0.85f), "(a1 = 2) + (a2 = 0) + (a3 = 1)",
                        ("a1", a1, FormulaSourceMember.SelectorIndex),
                        ("a2", a2, FormulaSourceMember.SelectorIndex),
                        ("a3", a3, FormulaSourceMember.SelectorIndex));
                    score.mode = ValueFormulaMode.OnCall;
                    score.target = correct;
                    score.roundDigits = 0;

                    // 5 Start and Done, both Networked off: each press acts on the presser's device only
                    var start = ctx.Button("Start", ctx.OnTop(-0.85f, 0.12f), InteractiveButtonMode.Button, Green, "Start");
                    start.networked = false;
                    Wire.Call(start.OnClicked, store.Begin);
                    Wire.Call(store.OnLocalAttemptStarted, a1.Deselect);
                    Wire.Call(store.OnLocalAttemptStarted, a2.Deselect);
                    Wire.Call(store.OnLocalAttemptStarted, a3.Deselect);
                    var done = ctx.Button("Done", ctx.OnTop(0.78f, 0.12f), InteractiveButtonMode.Button, Amber, "Done", answers);
                    done.networked = false;
                    Wire.Call(done.OnClicked, score.Evaluate);
                    Wire.Call(done.OnClicked, store.RecordValue, correct);
                    Wire.Call(done.OnClicked, store.Complete);

                    // 7 My result: on each device for its own person
                    var you = ctx.Text("You", ctx.OnTop(-1.2f, 0.45f, 0.15f), "You: 0 of 3", 0.008f);
                    var youDisplay = ctx.Add<ValueDisplay>(you.gameObject);
                    youDisplay.prefix = "You: ";
                    youDisplay.suffix = " of 3";
                    Wire.Text(youDisplay.OnTextChanged, you);
                    Wire.Call<float>(correct.OnMineChanged, youDisplay.SetNumber);

                    // 8 The team board and the top players
                    var boardText = ctx.Text("Board", ctx.OnTop(-1.2f, 0.8f, 0.15f), "", 0.01f);
                    var board = ctx.Add<GroupRanking>(boardText.gameObject);
                    board.groupValue = correct;
                    board.rows = GroupRankingRows.Teams;
                    board.teams = new[]
                    {
                        new GroupRankingTeam { badge = red, label = "Red" },
                        new GroupRankingTeam { badge = blue, label = "Blue" },
                    };
                    board.teamValue = GroupRankingMeasure.Sum;
                    board.order = GroupRankingOrder.BestFirst;
                    board.noRowsText = "No answers yet";
                    Wire.Text(board.OnTextChanged, boardText);
                    MrqKit.Static(ctx.Text("Board label", ctx.OnTop(-1.2f, 0.8f, 0.3f), "Teams", 0.005f));

                    var topText = ctx.Text("Top", ctx.OnTop(0.15f, 0.8f, 0.15f), "", 0.008f);
                    var top = ctx.Add<GroupRanking>(topText.gameObject);
                    top.groupValue = correct;
                    top.rows = GroupRankingRows.Persons;
                    top.person = RecordTablePerson.YouOnly;
                    top.hideZero = true;
                    top.maxRows = 5;
                    top.noRowsText = "-";
                    Wire.Text(top.OnTextChanged, topText);
                    MrqKit.Static(ctx.Text("Top label", ctx.OnTop(0.15f, 0.8f, 0.3f), "Top players", 0.005f));

                    // 9 The trainer: the table and the next-group button below a Role Visibility
                    var trainer = ctx.Group("Trainer", Vector3.zero);
                    var roles = ctx.Add<RoleVisibility>(trainer.gameObject);
                    roles.visibleForRoles = MrqKit.Presenters;
                    var table = MrqKit.Table(ctx, store, ctx.OnTop(1.05f, 0.8f, 0.25f), new[]
                    {
                        new RecordTableColumn { show = RecordTableColumnKind.Person, header = "Who" },
                        new RecordTableColumn { show = RecordTableColumnKind.Value, key = "Correct", header = "Correct" },
                        new RecordTableColumn { show = RecordTableColumnKind.Status, header = "Status" },
                    });
                    table.transform.SetParent(trainer, true);
                    table.rows = RecordTableRows.All;
                    table.person = RecordTablePerson.Names;
                    table.rounds = RecordTableRounds.Current;
                    var nextGroup = ctx.Button("Next group", ctx.OnTop(1.2f, 0.12f), InteractiveButtonMode.Button, Red, "Next group", trainer);
                    Wire.Call(nextGroup.OnClicked, correct.ResetAll);
                    Wire.Call(nextGroup.OnClicked, store.StartNewRound);
                },
            };
            teams.LocalIndicators.Add("Join");
            teams.LocalIndicators.Add("Leave");
            teams.LocalIndicators.Add("Answers");
            teams.LocalIndicators.Add("You");
            teams.LocalIndicators.Add("Top");
            teams.LocalIndicators.Add("Your quiz light");
            // The Reset runs once per station, so the checks build on each other
            teams.Check("two of three right")
                .Do(Who.A, "press", "Join/Join red")
                .Do(Who.A, "press", "Start")
                .Expect(Who.A, "Your quiz light", "on", 3f)
                .Do(Who.A, "press", "Answers/A1/A1 C")
                .Do(Who.A, "press", "Answers/A2/A2 A")
                .Do(Who.A, "press", "Answers/A3/A3 A")
                .Expect(Who.A, "Answers/A1/A1 C mark", "on")
                .Expect(Who.A, "Answers/A3/A3 A mark", "on")
                .Do(Who.A, "press", "Answers/Done")
                .Expect(Who.A, "You", "text:You: 2 of 3", 3f)
                .Expect(Who.Everyone, "Board", "text:1. Red  2", 3f)
                .Expect(Who.Everyone, "Trainer/Results/Table", "text:2   done", 3f)
                .Expect(Who.A, "Top", "text:1. You  2", 3f);
            teams.Check("answers locked without an open quiz")
                .Expect(Who.A, "Your quiz light", "off", 3f)
                .Do(Who.A, "press", "Answers/A2/A2 B")
                .Do(Who.A, "wait", null, "0.5")
                .Expect(Who.A, "Answers/A2/A2 B mark", "off")
                .Expect(Who.A, "Answers/A2/A2 A mark", "on");
            teams.Check("start again clears the answers, the board counts the latest Done")
                .Do(Who.A, "press", "Start")
                .Expect(Who.A, "Your quiz light", "on", 3f)
                .Expect(Who.A, "Answers/A1/A1 C mark", "off", 3f)
                .Expect(Who.A, "Answers/A2/A2 A mark", "off")
                .Do(Who.A, "press", "Answers/A1/A1 C")
                .Do(Who.A, "press", "Answers/A2/A2 A")
                .Do(Who.A, "press", "Answers/A3/A3 B")
                .Do(Who.A, "press", "Answers/Done")
                .Expect(Who.A, "You", "text:You: 3 of 3", 3f)
                .Expect(Who.Everyone, "Board", "text:1. Red  3", 3f)
                .Expect(Who.Everyone, "Trainer/Results/Table", "text:3   done", 3f)
                .Expect(Who.Everyone, "Trainer/Results/Table", "text:2   done");
            teams.Check("each person answers alone, the teams are ranked").OnlyWithTwo()
                .Do(Who.B, "press", "Join/Join blue")
                .Do(Who.B, "press", "Start")
                .Expect(Who.B, "Your quiz light", "on", 3f)
                .Do(Who.B, "press", "Answers/A1/A1 C")
                .Do(Who.B, "press", "Answers/A2/A2 B")
                .Expect(Who.B, "Answers/A2/A2 B mark", "on")
                .Expect(Who.A, "Answers/A2/A2 B mark", "off")
                .Expect(Who.A, "Answers/A2/A2 A mark", "on")
                .Do(Who.B, "press", "Answers/Done")
                .Expect(Who.B, "You", "text:You: 1 of 3", 3f)
                .Expect(Who.A, "You", "text:You: 3 of 3")
                .Expect(Who.Everyone, "Board", "text:1. Red  3", 3f)
                .Expect(Who.Everyone, "Board", "text:2. Blue  1", 3f)
                .Expect(Who.A, "Top", "text:1. You  3", 3f)
                .Expect(Who.B, "Top", "text:2. You  1", 3f)
                .Expect(Who.Everyone, "Trainer/Results/Table", "text:1   done", 3f);
            teams.Check("next group empties the board and the table")
                .Do(Who.A, "press", "Trainer/Next group")
                .Expect(Who.Everyone, "Board", "text:No answers yet", 3f)
                .Expect(Who.Everyone, "Trainer/Results/Table", "text:No results yet", 3f)
                .Expect(Who.A, "You", "text:You: 0 of 3", 3f);
            // Left standing for the late-join run: one finished quiz in the new group, red 1
            teams.Check("the next group plays")
                .Do(Who.A, "press", "Start")
                .Expect(Who.A, "Your quiz light", "on", 3f)
                .Do(Who.A, "press", "Answers/A1/A1 C")
                .Do(Who.A, "press", "Answers/Done")
                .Expect(Who.A, "You", "text:You: 1 of 3", 3f)
                .Expect(Who.Everyone, "Board", "text:1. Red  1", 3f)
                .Expect(Who.Everyone, "Trainer/Results/Table", "text:1   done", 3f)
                .Expect(Who.Everyone, "Trainer/Results/Table", "notext:3   done");
            yield return teams;
        }
    }
}
