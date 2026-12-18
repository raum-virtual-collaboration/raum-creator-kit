using System.Collections.Generic;
using _App.AppAssets.Tools.ToolFactory;
using Raum.Sdk;
using UnityEditor;
using UnityEngine;

namespace RaumSdkTest.Showroom
{
    public static partial class ShowroomCatalog
    {
        private static readonly Color PeopleZoneGreen = new Color(0.25f, 0.75f, 0.4f);

        [ShowroomZone(ShowroomZone.PeopleAndRoles)]
        private static IEnumerable<ExhibitSpec> PeopleAndRoles()
        {
            // --- One person at a time at a station
            var onePerson = new ExhibitSpec
            {
                Id = "one-person-at-a-time",
                Title = "One person at a time at a station",
                Try = "Step onto the green field. A second person steps on too.",
                Expect = "The first person gets the station: the Occupied light turns on for everyone and only they see the controls. When they leave, the person still waiting inside gets it.",
                BuiltWith = "Player Badge (Max Holders 1) · Presence Zone: On Local Exited → Take From Me · Event Gate (All Of): this person inside + badge held by anyone (Invert) → On Satisfied → Give To Me (a local input on purpose: each person claims for themselves) · Badge Visibility (Holders, Deactivate Children) on the controls",
                Footprint = ExhibitFootprint.Floor,
                FloorWidth = 2.6f,
                FloorDepth = 2.4f,
                Build = ctx =>
                {
                    var badge = ctx.Badge("Station badge", "station", 1);

                    var area = ctx.Area("Station area", new Vector3(0.3f, 0f, 1.0f), new Vector3(1.2f, 2.4f, 1.2f), PeopleZoneGreen);
                    var zone = ctx.Add<PresenceZone>(area);
                    Wire.Call(zone.OnLocalExited, badge.TakeFromMe);

                    // Inside and free: take it. Also for someone already waiting inside when the holder leaves
                    var gate = ctx.Add<EventGate>(area);
                    gate.inputs = new[] { "I am inside", "Station is free" };
                    gate.sources = new[]
                    {
                        new EventGateSource { component = zone, state = EventGateSourceState.ZoneLocalInside },
                        new EventGateSource { component = badge, state = EventGateSourceState.BadgeHeldByAnyone, invert = true },
                    };
                    gate.mode = EventGateMode.AllOf;
                    Wire.Call(gate.OnSatisfied, badge.GiveToMe);

                    ctx.Shape("Desk", PrimitiveType.Cube, new Vector3(0.3f, ExhibitBuilder.TopHeight * 0.5f, 1.9f), new Vector3(0.9f, ExhibitBuilder.TopHeight, 0.35f), new Color(0.42f, 0.43f, 0.46f));
                    var occupied = ctx.Light("Occupied light", new Vector3(0.3f, 1.55f, 2.0f), Red);
                    Wire.SetActive(badge.OnFull, occupied, true);
                    Wire.SetActive(badge.OnNotFull, occupied, false);

                    // Only the person holding the badge sees (and can press) the station's controls
                    var controls = ctx.Group("Controls", new Vector3(0.3f, ExhibitBuilder.TopHeight, 1.85f));
                    var visibility = ctx.Add<BadgeVisibility>(controls.gameObject);
                    visibility.badges = new[] { badge };
                    visibility.visibleFor = BadgeAudience.Holders;
                    visibility.whenNotAllowed = HideMode.DeactivateChildren;
                    var start = ctx.Button("Start", new Vector3(-0.15f, 0f, -0.05f), InteractiveButtonMode.Toggle, Green, parent: controls);
                    // One level below the Badge Visibility: Active When On switches it, Deactivate Children must not
                    var machine = ctx.Group("Machine", new Vector3(0.15f, 0f, 0f), controls);
                    var running = ctx.Light("Running light", new Vector3(0f, 0.1f, 0f), Green, parent: machine);
                    start.activeWhenOn = new[] { running };
                },
            };
            onePerson.LocalIndicators.Add("Controls");
            onePerson.Check("the first person gets the station, the second does not")
                .Do(Who.A, "enter", "Station area", seconds: 0.2f)
                .Expect(Who.Everyone, "Occupied light", "on", 5f) // the zone may notice the visitor only after about 1.5 s
                .Expect(Who.A, "Controls/Start", "on")
                .Expect(Who.B, "Controls/Start", "off")
                .Do(Who.B, "enter", "Station area", seconds: 1.5f)
                .Expect(Who.B, "Controls/Start", "off")
                .Do(Who.A, "leave", seconds: 0.5f)
                .Expect(Who.A, "Controls/Start", "off")
                .Do(Who.B, "leave");
            onePerson.Check("the one waiting inside gets it when the first leaves").OnlyWithTwo()
                .Do(Who.A, "enter", "Station area", seconds: 0.2f)
                .Expect(Who.A, "Controls/Start", "on", 5f)
                .Do(Who.B, "enter", "Station area", seconds: 1.5f)
                .Expect(Who.B, "Controls/Start", "off")
                .Do(Who.A, "leave", seconds: 0.5f)
                .Expect(Who.B, "Controls/Start", "on", 3f)
                .Expect(Who.Everyone, "Occupied light", "on")
                .Do(Who.B, "leave", seconds: 0.5f)
                .Expect(Who.Everyone, "Occupied light", "off", 3f);
            yield return onePerson;

            // --- Who may use a control: presenters, the operator, only in one step
            var whoMayUse = new ExhibitSpec
            {
                Id = "who-may-use",
                Title = "Who may use a control: presenters, the operator, only in one step",
                Try = "Left: press the switch. Middle: press Take operator, then Machine. Right: press Start, then Step 2 and Start again.",
                Expect = "Only presenters see the switch; everyone sees its light. Only the operator can run the machine. Start works only in step 2 — for everyone.",
                BuiltWith = "Interactive Button: Allowed Roles = Presenter preset, When Role Not Allowed = Hide · Player Badge 'operator' (Max Holders 1) + buttons → Give To Me / Take From Me · Interaction Scope (Badges = operator, Usable For Holders) on the operator panel · Synced Selector 'step' · Interaction Scope with condition Selector Option = Step 2 on the machine controls",
                ManualCheck = "join once as a guest: the presenter switch is hidden",
                Footprint = ExhibitFootprint.Wide,
                Build = ctx =>
                {
                    // Left: presenters only
                    ctx.Text("Presenters label", ctx.OnTop(-1.3f, 0.7f, 0.45f), "Presenters only", 0.0055f);
                    var presenterLight = ctx.Light("Presenter light", ctx.OnTop(-1.15f, 0.45f, 0.25f), Blue, size: 0.09f);
                    var presenterSwitch = ctx.Button("Presenter switch", ctx.OnTop(-1.3f, 0.1f), InteractiveButtonMode.Toggle, Red, "Switch");
                    presenterSwitch.allowedRoles = Presenters;
                    presenterSwitch.whenRoleNotAllowed = RoleDeniedBehavior.Hide;
                    presenterSwitch.activeWhenOn = new[] { presenterLight };

                    // Middle: the operator
                    ctx.Text("Operator label", ctx.OnTop(-0.25f, 0.7f, 0.45f), "Only the operator", 0.0055f);
                    var badge = ctx.Badge("Operator badge", "operator", 1);
                    var take = ctx.Button("Take operator", ctx.OnTop(-0.75f, 0.1f), InteractiveButtonMode.Button, Warm, "Take operator");
                    Wire.Call(take.OnClicked, badge.GiveToMe);
                    var giveBack = ctx.Button("Give back", ctx.OnTop(-0.57f, 0.1f), InteractiveButtonMode.Button, White, "Give back");
                    Wire.Call(giveBack.OnClicked, badge.TakeFromMe);
                    var taken = ctx.Light("Operator light", ctx.OnTop(-0.75f, 0.4f, 0.25f), Warm);
                    ctx.Caption(taken.transform, "Taken");
                    Wire.SetActive(badge.OnFull, taken, true);
                    Wire.SetActive(badge.OnNotFull, taken, false);
                    var mine = ctx.Light("You are operator light", ctx.OnTop(-0.57f, 0.4f, 0.25f), White);
                    ctx.Caption(mine.transform, "You");
                    Wire.SetActive(badge.OnLocalGained, mine, true);
                    Wire.SetActive(badge.OnLocalLost, mine, false);

                    var panel = ctx.Group("Operator panel", ctx.OnTop(-0.1f, 0f));
                    var scope = ctx.Add<InteractionScope>(panel.gameObject);
                    scope.badges = new[] { badge };
                    scope.usableFor = BadgeAudience.Holders;
                    ctx.Shape("Panel", PrimitiveType.Cube, new Vector3(0f, 0.005f, 0.3f), new Vector3(0.45f, 0.01f, 0.5f), new Color(0.3f, 0.32f, 0.38f), panel);
                    var machine = ctx.Button("Machine switch", new Vector3(-0.1f, 0f, 0.12f), InteractiveButtonMode.Toggle, Green, "Machine", panel);
                    var running = ctx.Light("Running light", new Vector3(0.1f, 0.25f, 0.35f), Green, parent: panel);
                    ctx.Caption(running.transform, "Running");
                    machine.activeWhenOn = new[] { running };
                    var usable = ctx.Light("Usable light", new Vector3(-0.1f, 0.25f, 0.35f), White, parent: panel);
                    ctx.Caption(usable.transform, "You may");
                    Wire.SetActive(scope.OnUsableChanged, usable);

                    // Right: only in step 2
                    ctx.Text("Step label", ctx.OnTop(0.95f, 0.7f, 0.45f), "Only in step 2", 0.0055f);
                    var steps = ctx.Group("Steps", ctx.OnTop(0.6f, 0f));
                    var selector = ctx.Add<SyncedSelector>(steps.gameObject);
                    var options = new List<SelectorOption>();
                    var x = -0.08f;
                    for (var i = 1; i <= 2; i++)
                    {
                        var button = ctx.Button("Step " + i, new Vector3(x, 0f, 0.1f), InteractiveButtonMode.Button, White, "Step " + i, steps);
                        var light = ctx.Light("Step " + i + " light", new Vector3(x, 0.3f, 0.3f), Blue, parent: steps);
                        var option = new SelectorOption { label = "Step " + i, button = button, activeWhenSelected = new[] { light } };
                        ShowroomKit.InitEvents(option);
                        options.Add(option);
                        x += 0.16f;
                    }

                    selector.options = options.ToArray();
                    selector.startSelection = 0;

                    var controls = ctx.Group("Machine controls", ctx.OnTop(1.15f, 0f));
                    var stepScope = ctx.Add<InteractionScope>(controls.gameObject);
                    stepScope.conditions = new[] { new ScopeCondition { kind = ScopeConditionKind.SelectorOption, selector = selector, option = 1 } };
                    var start = ctx.Button("Start", new Vector3(-0.05f, 0f, 0.1f), InteractiveButtonMode.Toggle, Green, "Start", controls);
                    var stepRunning = ctx.Light("Running light", new Vector3(0.1f, 0.3f, 0.3f), Green, parent: controls);
                    ctx.Caption(stepRunning.transform, "Running");
                    start.activeWhenOn = new[] { stepRunning };
                },
            };
            whoMayUse.LocalIndicators.Add("You are operator light");
            whoMayUse.LocalIndicators.Add("Operator panel/Usable light");
            whoMayUse.Check("a presenter switches the light for everyone")
                .Do(Who.A, "press", "Presenter switch").Expect(Who.Everyone, "Presenter light", "on");
            whoMayUse.Check("nobody is operator: nobody can switch the machine")
                .Do(Who.A, "press", "Operator panel/Machine switch")
                .Expect(Who.Everyone, "Operator panel/Running light", "off")
                .Expect(Who.Everyone, "Operator panel/Usable light", "off");
            whoMayUse.Check("the operator switches, the other person watches")
                .Do(Who.A, "press", "Take operator")
                .Expect(Who.Everyone, "Operator light", "on")
                .Expect(Who.A, "You are operator light", "on")
                .Expect(Who.A, "Operator panel/Usable light", "on")
                .Do(Who.B, "press", "Take operator")
                .Expect(Who.B, "You are operator light", "off")
                .Expect(Who.B, "Operator panel/Usable light", "off")
                .Do(Who.A, "press", "Operator panel/Machine switch")
                .Expect(Who.Everyone, "Operator panel/Running light", "on");
            // Alone, B is the same client as A (still the operator): only B-side expectations after B's actions
            whoMayUse.Check("given back: free for the next person")
                .Do(Who.A, "press", "Take operator")
                .Do(Who.A, "press", "Give back")
                .Expect(Who.Everyone, "Operator light", "off")
                .Expect(Who.A, "Operator panel/Usable light", "off")
                .Do(Who.B, "press", "Take operator")
                .Expect(Who.B, "Operator panel/Usable light", "on")
                .Expect(Who.Everyone, "Operator light", "on");
            whoMayUse.Check("start is blocked in step 1, works in step 2")
                .Expect(Who.Everyone, "Steps/Step 1 light", "on")
                .Do(Who.A, "press", "Machine controls/Start")
                .Expect(Who.Everyone, "Machine controls/Running light", "off")
                .Do(Who.B, "press", "Steps/Step 2")
                .Expect(Who.Everyone, "Steps/Step 2 light", "on")
                .Do(Who.A, "press", "Machine controls/Start")
                .Expect(Who.Everyone, "Machine controls/Running light", "on");
            yield return whoMayUse;

            // --- Who sees what: presenter tools (Role Visibility), diagnostics (Debug Visibility). Whether the
            // diagnostics show depends on the test workspace's debug setting, not on the exhibit: no automated check
            var whoSees = new ExhibitSpec
            {
                Id = "who-sees-what",
                Title = "Who sees what: presenter tools, diagnostics in a debug workspace",
                Try = "Join as host and as guest. Switch the workspace's debug setting on and off (RAUM backend).",
                Expect = "Left: only presenters see the tools and the switch; everyone sees the stage light. Right: the test button shows only while debug is on.",
                BuiltWith = "Role Visibility (Visible For Roles = Presenter preset, Deactivate Children) on the parent of the presenter tools · Debug Visibility (When Hidden = Hide And Disable Colliders) on the parent of the diagnostics",
                ManualCheck = "join once as a guest: the tools are hidden; switch the workspace's debug setting off: test button and lamp disappear",
                Footprint = ExhibitFootprint.Large,
                Build = ctx =>
                {
                    ctx.Text("Presenters label", ctx.OnTop(-0.5f, 0.7f, 0.45f), "Presenters see this", 0.0055f);
                    var tools = ctx.Group("Presenter tools", ctx.OnTop(-0.6f, 0f));
                    var roles = ctx.Add<RoleVisibility>(tools.gameObject);
                    roles.visibleForRoles = Presenters;
                    roles.whenNotAllowed = HideMode.DeactivateChildren;
                    ctx.Shape("Pointer", PrimitiveType.Cylinder, new Vector3(-0.2f, 0.01f, 0.35f), new Vector3(0.02f, 0.08f, 0.02f), Red, tools)
                        .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    var lights = ctx.Button("Stage light switch", new Vector3(0f, 0f, 0.1f), InteractiveButtonMode.Toggle, Warm, "Stage light", tools);
                    var stageLight = ctx.Light("Stage light", ctx.OnTop(-0.25f, 0.45f, 0.35f), Warm, size: 0.1f);
                    ctx.Caption(stageLight.transform, "Everyone sees the light");
                    lights.activeWhenOn = new[] { stageLight };

                    ctx.Text("Debug label", ctx.OnTop(0.5f, 0.7f, 0.45f), "Only in a debug workspace", 0.0055f);
                    var diagnostics = ctx.Group("Diagnostics", ctx.OnTop(0.5f, 0f));
                    ctx.Add<DebugVisibility>(diagnostics.gameObject);
                    var test = ctx.Button("Test button", new Vector3(-0.08f, 0f, 0.1f), InteractiveButtonMode.Toggle, Red, "Test", diagnostics);
                    var lamp = ctx.Light("Test lamp", new Vector3(0.08f, 0.15f, 0.1f), Red, size: 0.06f, parent: diagnostics);
                    test.activeWhenOn = new[] { lamp };
                },
            };
            whoSees.Check("the presenter sees the tools and switches the light for everyone")
                .Expect(Who.A, "Presenter tools/Stage light switch", "on")
                .Do(Who.A, "press", "Presenter tools/Stage light switch")
                .Expect(Who.Everyone, "Stage light", "on");
            yield return whoSees;

            // --- Presence: someone arrives, two are there (two Presence Zones on one field)
            var presence = new ExhibitSpec
            {
                Id = "presence",
                Title = "Start something when someone arrives — or only when two are there",
                Try = "Step onto the green field and stay a second; step off. Then two people step on.",
                Expect = "The count shows how many are inside. The first light is on while anyone is inside, the second only while two are — for everyone and for people who join later. The welcome text appears when the first visitor enters the empty field: a moment, who joins later does not see it.",
                BuiltWith = "Presence Zone (Required Count 1) → On Count Reached / On Count Dropped → light (state), On First Entered → welcome text (moment), On Count Changed → Value Display Set Number → text · a second Presence Zone on the same field (Required Count 2) → the second light",
                Footprint = ExhibitFootprint.Floor,
                FloorWidth = 2.6f,
                FloorDepth = 2.2f,
                Build = ctx =>
                {
                    var area = ctx.Area("Field", new Vector3(0.3f, 0f, 0.9f), new Vector3(1.4f, 2.4f, 1.2f), PeopleZoneGreen);
                    var one = ctx.Add<PresenceZone>(area);
                    one.requiredCount = 1;
                    // The same box once more for the second zone (one Presence Zone per collider)
                    var twoArea = new GameObject("Field (two people)");
                    twoArea.transform.SetParent(ctx.Root, false);
                    twoArea.transform.localPosition = area.transform.localPosition;
                    var twoBox = twoArea.AddComponent<BoxCollider>();
                    twoBox.isTrigger = true;
                    twoBox.size = area.GetComponent<BoxCollider>().size;
                    twoBox.center = area.GetComponent<BoxCollider>().center;
                    var two = ctx.Add<PresenceZone>(twoArea);
                    two.requiredCount = 2;

                    // A board at the back of the field: count, the two lights, the welcome text
                    var board = ctx.Group("Board", new Vector3(0.3f, 1.15f, 1.65f));
                    ctx.Shape("Panel", PrimitiveType.Cube, new Vector3(0f, 0f, 0.02f), new Vector3(1.0f, 0.5f, 0.02f), new Color(0.13f, 0.16f, 0.22f), board);
                    var display = ctx.Add<ValueDisplay>(board.gameObject);
                    display.prefix = "Inside: ";
                    Wire.Text(display.OnTextChanged, ctx.Text("Count text", new Vector3(0f, 0.15f, 0f), "Inside: 0", 0.008f, board));
                    Wire.Call<int>(one.OnCountChanged, display.SetNumber);

                    var someone = ctx.Light("Someone inside light", new Vector3(-0.25f, -0.05f, 0f), Green, parent: board);
                    ctx.Caption(someone.transform, "1 or more");
                    Wire.SetActive(one.OnCountReached, someone, true);
                    Wire.SetActive(one.OnCountDropped, someone, false);
                    var both = ctx.Light("Both inside light", new Vector3(0.25f, -0.05f, 0f), Blue, parent: board);
                    ctx.Caption(both.transform, "2 or more");
                    Wire.SetActive(two.OnCountReached, both, true);
                    Wire.SetActive(two.OnCountDropped, both, false);

                    var welcome = ctx.Text("Welcome", new Vector3(0f, -0.19f, 0f), "Welcome!", 0.007f, board).gameObject;
                    welcome.SetActive(false);
                    Wire.SetActive(one.OnFirstEntered, welcome, true);
                },
            };
            // A moment: a late joiner did not see it (excluded from the late-join compare)
            presence.LocalIndicators.Add("Board/Welcome");
            presence.Check("one is inside: the count, the first light and the welcome")
                .Do(Who.A, "enter", "Field", seconds: 0.2f)
                .Expect(Who.Everyone, "Board/Count text", "text:Inside: 1", 5f)
                .Expect(Who.Everyone, "Board/Someone inside light", "on")
                .Expect(Who.Everyone, "Board/Both inside light", "off")
                .Expect(Who.Everyone, "Board/Welcome", "on")
                .Do(Who.A, "leave", seconds: 0.2f)
                .Expect(Who.Everyone, "Board/Someone inside light", "off", 3f);
            presence.Check("two are inside: the second light").OnlyWithTwo()
                .Do(Who.A, "enter", "Field", seconds: 0.2f)
                .Do(Who.B, "enter", "Field", seconds: 0.2f)
                .Expect(Who.Everyone, "Board/Both inside light", "on", 3f)
                .Expect(Who.Everyone, "Board/Count text", "text:Inside: 2")
                .Do(Who.A, "leave", seconds: 0.2f)
                .Expect(Who.Everyone, "Board/Both inside light", "off", 3f)
                .Expect(Who.Everyone, "Board/Someone inside light", "on")
                .Do(Who.B, "leave");
            yield return presence;

            // --- Voices: a private room with a door, and a stage everyone hears
            var voices = new ExhibitSpec
            {
                Id = "voices",
                Title = "Voices: a private room, and a stage everyone hears",
                Try = "Two people: one inside the room, one outside. Close the door by its blue handle, then open it. Then one talks on the yellow stage.",
                Expect = "Door closed: inside and outside do not hear each other, the door says Closed. Door open: the room and the people at its door hear each other. On the stage you are heard everywhere, at full volume.",
                BuiltWith = "Voice Zone 'whole location' (Low) · Voice Zone 'room' (Medium, Private Room, exactly the room, floor to 4 m) · Voice Zone 'door open' (Low, same Voice Group, room + area in front of the door, Start Active off) · Interactive Hinge door (both ways) with Voice Zone When Closed = room zone, When Open = door zone · Closed sign ← On Closed / On Opened · Voice Zone (High) around the stage · Speak Aloud Zone (trigger box) on the stage",
                ManualCheck = "voices: door closed = separated, open = together; from the stage heard everywhere",
                Footprint = ExhibitFootprint.Floor,
                FloorWidth = 5.6f,
                FloorDepth = 2.8f,
                SignTop = 3.1f,
                Build = ctx =>
                {
                    // In a location this zone covers the whole location; here only the exhibit, so the prefab copies
                    // with it. Same Voice Group as the Showroom's own whole-location zone: one room with it
                    var location = new GameObject("Voice Zone - whole location (here: this exhibit)").transform;
                    location.SetParent(ctx.Root, false);
                    var locationZone = ctx.Add<VoiceZone>(location.gameObject);
                    locationZone.size = new Vector3(ctx.Width + 1.5f, 4f, ctx.Depth + 1.5f);
                    locationZone.center = new Vector3(0f, 2f, ctx.Depth * 0.5f);
                    locationZone.voiceGroup = "showroom-location";
                    locationZone.priority = VoicePriority.Low;

                    // The room, left. Set up like a breakout room in a RAUM location (Scaramanga "Zone - Paris"): the
                    // room zone (Medium) is exactly the room, floor to 4 m, active while the door is closed; a door
                    // zone (Low, same Voice Group) over the room and the area in front of the door, active while it
                    // is open — then the room is one with the people standing at its door
                    var room = ctx.Group("Room", new Vector3(-1.0f, 0f, 1.6f));
                    var roomZone = ctx.Add<VoiceZone>(room.gameObject);
                    roomZone.size = new Vector3(2.2f, 4f, 2.0f);
                    roomZone.center = new Vector3(0f, 2f, 0f);
                    roomZone.voiceGroup = "showroom-meeting-room";
                    roomZone.priority = VoicePriority.Medium;
                    roomZone.privateRoom = true; // inside: out of every other zone (the location's RoomController token swap)
                    var doorZoneObject = ctx.Group("Voice Zone - door open", Vector3.zero, room);
                    var doorZone = ctx.Add<VoiceZone>(doorZoneObject.gameObject);
                    doorZone.size = new Vector3(3.0f, 4f, 3.6f);
                    doorZone.center = new Vector3(0f, 2f, -0.8f); // the room and 1.6 m in front of the door
                    doorZone.voiceGroup = "showroom-meeting-room";
                    doorZone.priority = VoicePriority.Low;
                    doorZone.startActive = false;
                    var wallColor = new Color(0.55f, 0.56f, 0.6f);
                    _movingSolid(ctx, "Back wall", new Vector3(0f, 1.1f, 1.0f), new Vector3(2.2f, 2.2f, 0.06f), wallColor, room);
                    _movingSolid(ctx, "Left wall", new Vector3(-1.1f, 1.1f, 0f), new Vector3(0.06f, 2.2f, 2.0f), wallColor, room);
                    _movingSolid(ctx, "Right wall", new Vector3(1.1f, 1.1f, 0f), new Vector3(0.06f, 2.2f, 2.0f), wallColor, room);
                    _movingSolid(ctx, "Front wall", new Vector3(0.45f, 1.1f, -1.0f), new Vector3(1.3f, 2.2f, 0.06f), wallColor, room);
                    ctx.Text("Room sign", new Vector3(0.45f, 2.0f, -1.04f), "Private room", 0.008f, room);

                    // Door in the front wall: hinge at its left edge, grabbed by hand, swings both ways (like the
                    // location doors: Open Direction Both, about 114 degrees)
                    var door = ctx.Group("Door", new Vector3(-1.1f, 0f, -1.0f), room);
                    var hinge = ctx.Add<InteractiveHinge>(door.gameObject);
                    hinge.axis = HingeAxis.Y;
                    hinge.minAngle = -110f;
                    hinge.maxAngle = 110f;
                    hinge.voiceZoneWhenClosed = roomZone;
                    hinge.voiceZoneWhenOpen = doorZone;
                    var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    leaf.name = "Leaf";
                    leaf.transform.SetParent(door, false);
                    leaf.transform.localPosition = new Vector3(0.4f, 1.0f, 0f);
                    leaf.transform.localScale = new Vector3(0.8f, 2.0f, 0.04f);
                    leaf.GetComponent<Renderer>().sharedMaterial = ShowroomKit.Material("Paint_Door", new Color(0.6f, 0.45f, 0.3f));
                    _movingSolid(ctx, "Handle", new Vector3(0.7f, 1.0f, 0f), new Vector3(0.03f, 0.03f, 0.12f), MovingHandle, door);
                    // "Closed" on the door while it separates the room (the location doors' Closed Sign)
                    var closedSign = ctx.Text("Closed sign", new Vector3(0.4f, 1.45f, -0.03f), "Closed", 0.006f, door);
                    Wire.SetActive(hinge.OnClosed, closedSign.gameObject, true);
                    Wire.SetActive(hinge.OnOpened, closedSign.gameObject, false);

                    var open = ctx.Light("Door open light", new Vector3(-0.6f, 2.35f, -1.0f), Warm, parent: room);
                    Wire.SetActive(hinge.OnOpened, open, true);
                    Wire.SetActive(hinge.OnClosed, open, false);

                    // The stage, right
                    var stageArea = ctx.Area("Stage", new Vector3(1.6f, 0f, 1.2f), new Vector3(1.6f, 2.4f, 1.4f), new Color(1f, 0.85f, 0.3f));
                    ctx.Add<SpeakAloudZone>(stageArea);
                    ctx.Shape("Podium", PrimitiveType.Cube, new Vector3(1.6f, 0.06f, 1.2f), new Vector3(1.6f, 0.12f, 1.4f), new Color(0.5f, 0.42f, 0.3f));
                    ctx.Text("Stage sign", new Vector3(1.6f, 2.0f, 2.0f), "Stage: heard everywhere", 0.008f);
                    var voice = ctx.Group("Voice Zone - stage", new Vector3(1.6f, 0f, 1.2f));
                    var stageZone = ctx.Add<VoiceZone>(voice.gameObject);
                    stageZone.size = new Vector3(2.0f, 3f, 1.8f);
                    stageZone.center = new Vector3(0f, 1.5f, 0f);
                    stageZone.voiceGroup = "showroom-stage";
                    stageZone.priority = VoicePriority.High;
                },
            };
            voices.Check("the door's state is the same for everyone")
                .Expect(Who.Everyone, "Room/Door open light", "off")
                .Do(Who.A, "call", "Room/Door", "Open", 1.5f)
                .Expect(Who.Everyone, "Room/Door open light", "on", 3f)
                .Expect(Who.Everyone, "Room/Door/Closed sign", "off")
                .Do(Who.B, "call", "Room/Door", "Close", 1.5f)
                .Expect(Who.Everyone, "Room/Door open light", "off", 3f)
                .Expect(Who.Everyone, "Room/Door/Closed sign", "on");
            voices.Check("closed room: inside is out of every other zone, open door lets them back")
                .Do(Who.A, "enter", "Room", seconds: 0.5f)
                .Expect(Who.A, "Room", "voice:private", 3f)
                .Expect(Who.B, "Room", "voice:open")
                .Do(Who.B, "call", "Room/Door", "Open", 1.5f)
                .Expect(Who.A, "Room", "voice:open", 3f)
                .Do(Who.B, "call", "Room/Door", "Close", 1.5f)
                .Expect(Who.A, "Room", "voice:private", 3f)
                .Do(Who.A, "leave", seconds: 0.5f)
                .Expect(Who.A, "Room", "voice:open", 3f);
            yield return voices;

            // --- Seats
            var seats = new ExhibitSpec
            {
                Id = "seats",
                Title = "Seats",
                Try = "Teleport onto the marker, or onto the chair.",
                Expect = "You sit: your view is lowered to seated height and faces the way the seat faces.",
                BuiltWith = "Spawner_TeleportDestination with Adjust To Seated · Spawner_Chair (placeholders, RAUM puts the real objects there)",
                ManualCheck = "teleport onto both seats in the headset",
                Footprint = ExhibitFootprint.Floor,
                FloorWidth = 2.6f,
                FloorDepth = 2.0f,
                HasReset = false,
                Build = ctx =>
                {
                    var teleportPrefab = ShowroomKit.SpawnerPrefab("Spawner_TeleportDestination");
                    if (teleportPrefab != null)
                    {
                        var seat = (GameObject)PrefabUtility.InstantiatePrefab(teleportPrefab, ctx.Root);
                        seat.name = "Seat (Teleport Destination, Adjust To Seated)";
                        seat.transform.localPosition = new Vector3(-0.3f, 0f, 1.0f);
                        seat.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                        var spawner = seat.GetComponent<TeleportDestinationSpawner>();
                        if (spawner != null)
                        {
                            spawner.adjustToSeated = true;
                            ctx.Changed(spawner);
                        }
                    }

                    var chairPrefab = ShowroomKit.SpawnerPrefab("Spawner_Chair");
                    if (chairPrefab != null)
                    {
                        var chair = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab, ctx.Root);
                        chair.name = "Chair (Spawner_Chair)";
                        chair.transform.localPosition = new Vector3(0.8f, 0f, 1.0f);
                        chair.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    }
                },
            };
            yield return seats;

            // --- Things on people: Attach To Player (hat for holders, name sign for others, laser for me, ring, torch)
            var hatStand = new ExhibitSpec
            {
                Id = "hat-stand",
                Title = "Things on people: a hat for holders, a name sign, a laser, a ring",
                Try = "Press Try on, then Take hat. Press both again to take everything off.",
                Expect = "You wear the ring at your feet and a laser only you see; others see a name sign over your head. The hat sits on whoever holds the hat badge. Nothing worn can be touched.",
                BuiltWith = "Attach To Player (Head + Player Badge 'hat', Everyone) · (Head, Others Only) · (Gaze, Only Me) · (Root, Everyone) · (Hand Right, Everyone), the last four with Player Badge 'tryon' · two buttons → Toggle On Me · Value Display on On Holder Count Changed",
                ManualCheck = "hands: the torch shows only on a tracked hand (app / headset)",
                Footprint = ExhibitFootprint.Medium,
                Build = ctx =>
                {
                    var badge = ctx.Badge("Hat badge", "hat");
                    var take = ctx.Button("Take hat", ctx.OnTop(-0.45f, 0.1f), InteractiveButtonMode.Button, Warm, "Take hat");
                    Wire.Call(take.OnClicked, badge.ToggleOnMe);
                    var counter = ctx.Group("Hat counter", ctx.OnTop(-0.25f, 0.1f));
                    var display = ctx.Add<ValueDisplay>(counter.gameObject);
                    display.prefix = "Hats: ";
                    Wire.Text(display.OnTextChanged, ctx.Text("Hats", ctx.OnTop(-0.25f, 0.1f, 0.12f), "Hats: 0", 0.006f));
                    Wire.Call<int>(badge.OnHolderCountChanged, display.SetNumber);
                    // Laser, torch, ring and name sign only for people who try the exhibit on (user 2026-10-12: "Laser · me"
                    // and "Torch · me" hung on every visitor's avatar all over the Showroom)
                    var tryOn = ctx.Badge("Try-on badge", "tryon");
                    var tryButton = ctx.Button("Try on", ctx.OnTop(0.4f, 0.1f), InteractiveButtonMode.Button, Warm, "Try on");
                    Wire.Call(tryButton.OnClicked, tryOn.ToggleOnMe);

                    // Where the visitor stands in the check (the runner's enter point), in front of the plinth
                    ctx.Group("Stand", new Vector3(0f, 0f, -0.9f));

                    var attachments = ctx.Group("Attachments", ctx.OnTop(0f, 0.38f));

                    var hat = ctx.Group("Hat", new Vector3(-0.3f, 0f, 0f), attachments);
                    var hatShape = ctx.Shape("Hat shape", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.14f, 0.015f, 0.14f), new Color(0.55f, 0.2f, 0.25f), hat);
                    // A collider on purpose: copies must switch it off (Check: attach-colliders-off)
                    ctx.Add<BoxCollider>(hatShape);
                    var hatAttach = ctx.Add<AttachToPlayer>(hat.gameObject);
                    hatAttach.anchor = PlayerAnchor.Head;
                    hatAttach.offsetPosition = new Vector3(0f, 0.12f, -0.02f);
                    hatAttach.badge = badge;
                    hatAttach.applyTo = AttachApplyTo.Everyone;
                    ctx.Caption(hat, "Hat");

                    var sign = ctx.Group("Name sign", new Vector3(-0.15f, 0f, 0f), attachments);
                    ctx.Shape("Name sign shape", PrimitiveType.Cube, Vector3.zero, new Vector3(0.2f, 0.06f, 0.01f), Blue, sign);
                    var signAttach = ctx.Add<AttachToPlayer>(sign.gameObject);
                    signAttach.anchor = PlayerAnchor.Head;
                    signAttach.offsetPosition = new Vector3(0f, 0.35f, 0f);
                    signAttach.applyTo = AttachApplyTo.OthersOnly;
                    signAttach.badge = tryOn;
                    ctx.Caption(sign, "Name sign");

                    var laser = ctx.Group("Laser", new Vector3(0f, 0f, 0f), attachments);
                    var laserBeam = ctx.Shape("Laser beam", PrimitiveType.Cylinder, new Vector3(0f, 0f, 1f), new Vector3(0.01f, 1f, 0.01f), Red, laser, emissive: true);
                    laserBeam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    var laserAttach = ctx.Add<AttachToPlayer>(laser.gameObject);
                    laserAttach.anchor = PlayerAnchor.Gaze;
                    laserAttach.offsetPosition = new Vector3(0f, -0.05f, 0.15f);
                    laserAttach.applyTo = AttachApplyTo.OnlyMe;
                    laserAttach.badge = tryOn;
                    ctx.Caption(laser, "Laser");

                    var ring = ctx.Group("Team ring", new Vector3(0.3f, 0f, 0f), attachments);
                    ctx.Shape("Team ring shape", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.6f, 0.005f, 0.6f), Green, ring);
                    var ringAttach = ctx.Add<AttachToPlayer>(ring.gameObject);
                    ringAttach.anchor = PlayerAnchor.Root;
                    ringAttach.offsetPosition = new Vector3(0f, 0.01f, 0f);
                    ringAttach.applyTo = AttachApplyTo.Everyone;
                    ringAttach.badge = tryOn;
                    ctx.Caption(ring, "Ring");

                    var torch = ctx.Group("Torch", new Vector3(0.52f, 0f, 0f), attachments);
                    ctx.Shape("Torch shape", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.04f, 0.06f, 0.04f), Warm, torch);
                    var torchAttach = ctx.Add<AttachToPlayer>(torch.gameObject);
                    torchAttach.anchor = PlayerAnchor.HandRight;
                    torchAttach.offsetPosition = new Vector3(0f, 0f, 0.05f);
                    torchAttach.applyTo = AttachApplyTo.Everyone;
                    torchAttach.badge = tryOn;
                    ctx.Caption(torch, "Torch");

                    // What there is to wear, shown for good: the attached objects themselves are hidden until someone
                    // wears them, so the plinth looked empty under its captions
                    var previews = ctx.Group("Previews", ctx.OnTop(0f, 0.38f));
                    ctx.Shape("Hat preview", PrimitiveType.Cylinder, new Vector3(-0.3f, 0.015f, 0f), new Vector3(0.14f, 0.015f, 0.14f), new Color(0.55f, 0.2f, 0.25f), previews);
                    ctx.Shape("Name sign preview", PrimitiveType.Cube, new Vector3(-0.15f, 0.04f, 0f), new Vector3(0.12f, 0.05f, 0.01f), Blue, previews);
                    ctx.Shape("Laser preview", PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.015f, 0.08f, 0.015f), Red, previews, emissive: true)
                        .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    ctx.Shape("Ring preview", PrimitiveType.Cylinder, new Vector3(0.3f, 0.005f, 0f), new Vector3(0.2f, 0.005f, 0.2f), Green, previews);
                    ctx.Shape("Torch preview", PrimitiveType.Cylinder, new Vector3(0.52f, 0.06f, 0f), new Vector3(0.04f, 0.06f, 0.04f), Warm, previews);
                },
            };
            // Holders and per-device copies live below Attachments and differ per device
            hatStand.LocalIndicators.Add("Attachments");
            hatStand.Check("nothing on me before Try on")
                .Expect(Who.A, "Attachments/Team ring", "notonme")
                .Expect(Who.A, "Attachments/Laser", "notonme")
                .Expect(Who.A, "Attachments/Name sign", "notonme")
                .Expect(Who.A, "Attachments/Hat", "notonme")
                .Expect(Who.A, "Attachments/Torch", "notonme");
            hatStand.Check("Try on: ring and laser on me, no name sign")
                .Do(Who.A, "press", "Try on")
                .Expect(Who.A, "Attachments/Team ring", "onme")
                .Expect(Who.A, "Attachments/Laser", "onme")
                .Expect(Who.A, "Attachments/Name sign", "notonme")
                .Expect(Who.A, "Attachments/Torch", "notonme");
            hatStand.Check("take the hat: it sits on my head, nothing on me can touch")
                .Do(Who.A, "press", "Take hat")
                .Expect(Who.A, "Attachments/Hat", "onme")
                .Expect(Who.A, "Attachments/Hat", "colliders-off")
                .Do(Who.A, "enter", "Stand")
                .Expect(Who.A, "Attachments/Hat", "follows:head")
                .Expect(Who.A, "Attachments/Team ring", "follows:root")
                .Expect(Who.A, "Attachments/Laser", "follows:gaze")
                .Do(Who.A, "leave");
            hatStand.Check("give it back: the hat goes")
                .Do(Who.A, "press", "Take hat")
                .Expect(Who.A, "Attachments/Hat", "notonme")
                .Expect(Who.Everyone, "Hats", "text:Hats: 0");
            hatStand.Check("the other person's hat, sign and ring").OnlyWithTwo()
                .Do(Who.B, "press", "Try on")
                .Do(Who.B, "press", "Take hat")
                .Expect(Who.Everyone, "Hats", "text:Hats: 1")
                .Expect(Who.A, "Attachments/Hat", "attached:1")
                .Expect(Who.A, "Attachments/Hat", "notonme")
                .Expect(Who.B, "Attachments/Hat", "onme")
                .Expect(Who.Everyone, "Attachments/Name sign", "attached:1")
                .Expect(Who.Everyone, "Attachments/Team ring", "attached:2")
                .Expect(Who.Everyone, "Attachments/Laser", "attached:1")
                .Do(Who.B, "press", "Take hat")
                .Do(Who.B, "press", "Try on")
                .Expect(Who.A, "Attachments/Hat", "attached:0");
            hatStand.Check("Try on again: everything comes off")
                .Do(Who.A, "press", "Try on")
                .Expect(Who.A, "Attachments/Team ring", "notonme")
                .Expect(Who.A, "Attachments/Laser", "notonme");
            yield return hatStand;

            // --- Is this session shared and saved? Lamps for a test session (SDK-178)
            var syncStatus = new ExhibitSpec
            {
                Id = "shared-and-saved",
                Title = "Is this session shared and saved? Two lamps that tell you",
                Try = "Look at the lamps. Open the location alone from the editor, then as a room with a second device, then as a saved session.",
                Expect = "Shared is on once the room shares state between people (a room with a person id); Saved is on once RAUM keeps the state between visits. In a quick test run one or both are off — the text names the reason, so you know why nothing comes back after a rejoin.",
                BuiltWith = "Sync Status · On Shared / On Not Shared → the Shared lamp · On Saved / On Not Saved → the Saved lamp · On Problems Changed → the text",
                ManualCheck = "in the app as a location: both lamps on and the text empty; the test runner's room has no saved state, so Saved stays off there",
                Footprint = ExhibitFootprint.Medium,
                HasReset = false,
                Build = ctx =>
                {
                    var sync = ctx.Add<SyncStatus>(ctx.Group("Status", ctx.OnTop(0f, 0.45f)).gameObject);
                    var shared = ctx.Light("Shared light", ctx.OnTop(-0.2f, 0.3f, 0.2f), PeopleZoneGreen, size: 0.08f);
                    ctx.Caption(shared.transform, "Shared");
                    Wire.SetActive(sync.OnShared, shared, true);
                    Wire.SetActive(sync.OnNotShared, shared, false);
                    var saved = ctx.Light("Saved light", ctx.OnTop(0.2f, 0.3f, 0.2f), Blue, size: 0.08f);
                    ctx.Caption(saved.transform, "Saved");
                    Wire.SetActive(sync.OnSaved, saved, true);
                    Wire.SetActive(sync.OnNotSaved, saved, false);
                    var text = ctx.Text("Status text", ctx.OnTop(0f, 0.45f, 0.4f), "", 0.0045f);
                    Wire.Text(sync.OnProblemsChanged, text);
                },
            };
            // The runner's room: a person id (shared), no RAUM session store (not saved). Saved is on only in the app
            syncStatus.Check("shared in a room with a person id; the text names what is missing")
                .Expect(Who.Everyone, "Shared light", "on", 3f)
                .Expect(Who.Everyone, "Saved light", "off")
                .Expect(Who.Everyone, "Status text", "text:No saved state");
            yield return syncStatus;
        }
    }
}
