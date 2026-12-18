# RAUM Creator Kit

*SDK stand: API level 8, built 2026-12-18 from RAUM source 3fc23461b.*

Build your own content for RAUM: whole locations, add-ons for locations, objects people place from the media
library, and scenes shown on a 3D display — with interactive things like buttons, doors, grabbable objects,
animations, voice areas and places for RAUM tools. You build in Unity, export AssetBundles, and the RAUM app
loads them for everyone in a session.

Where this document says *SDK*, it means the part of the RAUM Creator Kit in your Unity project: the folder
`Assets/_RAUM/SDK` with its components, prefabs and editor tools.

This document is the function reference of the SDK: what exists, its fields, events and methods, its limits, the
Check codes and the script API. It is written for people building RAUM content **and** for AI agents assisting them.
Every component is described with the same parts in the same order: *Use it for · Put it on · Important · Settings ·
Events · Methods · Multiplayer · Saving · Pitfalls* ([how to read the tables](#table-columns)). Rules are numbered
(R1…) so they can be referenced.

- Readable values, script-only methods and data layouts for tools and AI agents:
  [Appendix A](#for-developers). Your content itself never needs a script.
- Words like *session*, *saved state* or *late joiner* are explained in the [Glossary](#glossary).
- Section numbers are kept as they were, so references from other documents stay valid; some numbers are not used
  (1.1, 2.1, 3.1, 3.4, 3.6, 3.7, 3.10, §7, 8.3, 8.5). Refer to sections by anchor.

**Anchors and references.**
- Every chapter and component section starts with a **stable anchor** `<a id="…"></a>` that never changes or
  disappears. A component's section is its name in kebab case (`Raum.Sdk.RideArea` → `ride-area`), its generated
  field table is `ref-` plus that name (`ref-ride-area`), its traps are `ride-area-pitfalls`. Key terms of §1 have
  their own anchors (`set-or-step`, `late-joiners`, `saved-state` …), the paragraphs of Appendix B start with
  `script-` (`script-wiring-events`, `script-checking` …). A section ends at the next heading of the same or a higher
  level; an inline anchor (a pitfalls list, a paragraph) ends at the next bold lead or heading.
- Refer to sections by anchor, not by number: section numbers (§4.22) shift when components are added.
- Exact field names, types, defaults and enum numbers are only in [B.1](#component-reference); how to build, wire,
  check and export by script is in [Appendix B](#building-by-script). Rules keep their numbers R1… ([§9](#rules)).
- The line under the title names the SDK stand this file belongs to (API level, build date) — quote it when you
  report what you read.

**Contents**
- [0. What you can build](#what-you-can-build) · [Display Scenes and the 3D Stage](#display-scenes) ·
  [What the SDK does not do (yet)](#what-the-sdk-does-not-do)
- [1. How RAUM content works](#how-content-works)
- [2. Quick start](#quick-start)
- [3. Component index](#component-index): [3.2 All components](#all-components) ·
  [3.3 What works where](#what-works-where) · [3.5 Roles](#roles) ·
  [3.8 How the parts fit together](#how-the-parts-fit-together) · [3.9 People come and go](#people-come-and-go)
- [4. Interactive components](#interactive-components): one section per component, in the order of the Add Component
  groups (Interact, Logic & Values, People & Zones, Stations, Platforms, Bot, Audio; Step Sequence, Group Value, Attach To Player,
  Hit Target, Value Formula, Feedback and Group Ranking, added later, are [4.37](#step-sequence), [4.38](#group-value),
  [4.39](#attach-to-player), [4.40](#hit-target), [4.41](#value-formula), [4.42](#feedback) and [4.43](#group-ranking);
  [4.46](#synced-delay) is the Synced Delay);
  the list with links is [3.2](#all-components)
- [5. Helper components](#helper-components)
- [6. Placeholders for RAUM tools](#placeholders): [6.1 Snap Drop Zone](#snap-drop-zone) ·
  [6.2 Teleport Destination](#teleport-destination) · [6.3 Tool selection panel](#tool-selection-panel)
- [8. Building and delivering](#building-and-delivering): [8.1 When nothing happens](#when-nothing-happens) ·
  [8.2 Check findings](#check-findings) · [8.4 Scene audit](#scene-audit)
- [9. Rules](#rules) · [10. Glossary](#glossary)
- [A. For developers and AI agents](#for-developers) · [B. Building content by script](#building-by-script) ·
  [B.1 Component reference](#component-reference)

---

<a id="what-you-can-build"></a>

## 0. What you can build

| Kind | What it is | Loaded | Instances |
|---|---|---|---|
| **Location** | The environment people are in (a scene). | When the workspace opens. | one per workspace |
| **Location Add-on** | A scene or prefab added to a location (e.g. extra furniture, an exhibition stand). | Together with the location. | any number, one each |
| **Spawnable Object** | A prefab people place from the media library (model or symbol). | When someone places it. | many, also of the same prefab; saved with the session |
| **Display Scene** | A scene or prefab shown on a RAUM 3D Display, the [3D Stage](#display-scenes). | When someone picks it on the display. | one per display at a time |

Which component works in which kind: see [3.3 What works where](#what-works-where).

**The parts combine:** inputs change state, stores keep numbers and attempts, a Value Formula or an Event Gate derives
from them, and texts, lamps and doors show the result. How the parts connect is in
[3.8 How the parts fit together](#how-the-parts-fit-together).

Pitfall: the same scene shown on two displays at the same time mirrors its interactive state between them.

<a id="display-scenes"></a>

### Display Scenes and the 3D Stage

The RAUM 3D Display is the tool **3D Stage**: the entry `Stage3d` of a floor
[tool selection panel](#tool-selection-panel). People pick a Display Scene on it, and the scene appears there at real size
(1 unit = 1 m).

- **Size.** The floor mark of the stage is 8.3 × 8.3 m. RAUM does not scale or clip your content: what is larger reaches
  into the location around the stage.
- **Origin.** 0, 0, 0 of your scene is the middle of the stage, on the floor.
- **One root object.** Put everything below a single root object at position 0, 0, 0 without rotation. RAUM moves and turns
  every root object on its own, so on a turned stage several root objects no longer fit together.
- **Static flags.** RAUM moves the scene after loading it. Leave *Batching Static* off; *Contribute GI* for baking is
  fine.
- **Light.** RAUM switches off every light, camera and audio listener of the scene. Use baked light, emissive or unlit
  materials. Lightmaps belong to a scene: for baked light deliver a scene, not a prefab. Lights in a prefab stay on and
  also light the location.
- **People** can walk onto the stage and stand in your content. For a floor, steps or a podium of your own add colliders.
- **RAUM tools** (Spawner_… prefabs) and Grabbable Spawners are not supported in a Display Scene: put them into the
  location.
- **Delivery.** A bundle of its own with the scene, like a location ([§8](#building-and-delivering)); upload: see the [RAUM Help Center](https://beta.raum.app/academy/help#hc-07-asset-management-upload-download-3d-media-assets).

<a id="what-the-sdk-does-not-do"></a>

### What the SDK does not do (yet)

Limits you will meet, and what to use instead. Check this list before you plan a feature around one of them. The ids in
brackets are the SDK items that track the limit.

| Not possible today | Use instead | Read |
|---|---|---|
| **Calls to outside systems.** Content cannot call a web address, an API, a REST service or a webhook (a CRM, your own server), and cannot send data out of RAUM: no SDK component does it, and your own scripts do not run in RAUM (R1). | Prepare the data in Unity before you build and put it into the content (texts, values, selector options) | [Rules](#rules), [Appendix A](#for-developers) |
| **Exporting what people made in RAUM.** There is no exporter of your own for content created in RAUM: placed objects, a changed location, a whole workspace or scene cannot be exported by your content. | Keep your Unity sources and change them there; show results in RAUM on a Record Table; for exports of a workspace see the [RAUM Help Center](https://beta.raum.app/academy/help) | [4.26](#record-table) |
| **Groups of your own as roles.** Roles are the fixed workspace roles (guest, user, host, admin, owner, support, superadmin, billinguser); there is no "sales team" role. [SDK-170] | A Player Badge for your group, handed out by a button only staff may press, and Badge Visibility on what the group sees | [3.5](#roles), [4.23](#player-badge), [4.24](#badge-visibility) |
| **Physics between two thrown objects.** A Grabbable Spawner object with *Physics* falls, rolls, bounces off the location and can be thrown; what it hits is decided on the thrower's device and trusted by everyone, so two physics objects of two people (a ball against a pin another person just threw) meet differently on each device. | One physics object at a time in a contest; targets as Hit Targets or fixed geometry; a thrown ball judged by the thrower | [4.4](#grabbable-spawner), [4.40](#hit-target-known-limits) |
| **Names of the people present.** A Bot speaks the texts you wrote. A Presence Zone counts people; it does not name them. A Player Badge names its holders while they are in the session (On Holder Names Changed, [4.23](#player-badge)). [SDK-170] | A count on a sign, a seat label from a Player Badge, or fixed texts per case | [4.18](#presence-zone), [4.23](#player-badge), [4.32](#bot) |
| **Results out of RAUM.** Record Store data stays in the session and the workspace's saved state. Only a script can read it (`ExportJson()`), and nothing in RAUM shows it yet; there is no date. [SDK-168] | A Record Table on a sign in the location | [4.26](#record-table), [Appendix A](#for-developers) |
| **Chance.** A Value Formula has no `random()`. | A Synced Selector `SelectRandom()` (with *Networked* on one result for everyone) | [4.10](#synced-selector), [4.41](#value-formula-grammar) |
| **Different music per room in a session.** A speaker's *Station* link takes effect offline only. [SDK-144] | One music station per location | [4.35](#music-speaker-group-pitfalls) |
| **A character people talk to.** Bot Conversation is not in this release. | A Bot with prepared texts, answers on buttons (`GoTo(i)`) | [4.34](#bot-conversation), [4.32](#bot) |
| **Coming back and keeping what was yours.** A person who leaves or loses the connection is gone from the room a few seconds later ([3.9](#people-come-and-go)), so coming back, on purpose or after a drop, is always a new visit. Only what the room keeps under their account counts again (a Group Value value); a badge, a held object or grip and a running Record Store attempt belong to the visit and are gone. | Give badges again on entry (a Presence Zone at the entrance → `GiveToMe()`) or keep the join buttons reachable; keep points in a Group Value, and what must last with *Save With Session* | [3.9](#people-come-and-go) |
| **Names after people have left.** A Record Table and a Group Ranking show a person's name only while they are in the session; a saved record keeps a short key, never the name, so a list read the next day shows placeholders. [SDK-170] | Read or photograph the sign while the people are present; a ranking that must carry names over days is not possible | [4.26](#record-table-pitfalls), [4.43](#group-ranking-pitfalls) |
| **One row per person across sessions without a RAUM account.** Saved records of a guest without an account, or of attempts made before the person's RAUM id was known, are never merged into one row. | For a training that spans sessions, let people log in with their account | [4.25](#record-store-known-limits) |
| **A team name on a record, and typed text.** Records have no team dimension, and nothing in the SDK lets a person type a text. | Store the team as a number (a Synced Selector with the team names as options → `RecordValue`) and show a legend next to the table; name teams on signs | [3.8](#persons-teams-everyone), [4.25](#record-store) |
| **A placed model goes back by itself.** A Reset Area returns only what is below it in its own content; a model placed from the library (a ball, a flag, a tool) stays where it was left. | Anything that must return for the next group is a Grabbable Spawner in the location or add-on (*Start Snapped* in a Snap Drop Zone, or `ResetPosition()`); placed models are for people to put away by hand | [4.29](#reset-area), [4.4](#grabbable-spawner) |

---

<a id="how-content-works"></a>

## 1. How RAUM content works

- **Many people, one location.** Several people are in a location at the same time, each on their own
  device. Everything interactive you build has to look the same for all of them.
- <a id="state-and-moments"></a>**Two kinds of things happen:**
  - **State** — something *is* a certain way: a lamp is on, a door is open, a panel is visible.
    State is kept and shown to people who join later.
  - **Events** — something *happens*: a click, a sound, a jump animation. Events are shown to the people
    present at that moment. People who join later do not get them again.
- <a id="late-joiners"></a>**Late joiners.** A *late joiner* is someone who enters the session after something happened — ten minutes in,
  or again after losing the connection. They must see the current state. Use the state-keeping features (Toggle
  buttons, doors, Synced Animator) for anything that should still be visible later. In the Inspector, the events of
  a component are grouped under headers that say exactly this: *Shared state — for everyone, once at start
  and for people joining later*, *Moments — for everyone, never repeated for people joining later*, *This person
  only*, *This device only* and *One device only — the person acting*. A header that is specific to one component
  starts with one of these and adds its detail after a dash, e.g. *One device only — the person holding it*. The
  *Kind* and *Runs on* columns of each section's Events table say the same.
- <a id="networked-buttons"></a>**Networked buttons.** An Interactive Button is *networked* by default.
  - A networked button's events run on **every device**, not only on the device of the person who pressed it.
  - The SDK makes a press count once: whatever you call on a synced component (*Networked* on) from **On Clicked**
    — also `SelectNext()`, `Add()` or `Toggle()` — changes the shared result once, however many people are present.
    Helpers and local calls (a Voice Zone, a Music Speaker Group, a component with *Networked* off) run on every
    device for itself.
  - **State events** — On Toggle On / Off, On Opened / On Closed, On Snapped, On Count Reached, On Arrived,
    On Satisfied … — run on every device **and again for late joiners**. From them, only make *set* calls (below).
  - With *Networked* off, the events run only on the presser's device. Synced components they call still change
    for everyone.
- <a id="set-or-step"></a>**Set or step.** Every method you call from an event is one of two kinds:
  - A **set call** has a fixed result: `SetOn(true)`, `Open()`, `Select(2)`, `MoveToDestination()`,
    `SetValue(5)`. Calling it a second time changes nothing more, so it is safe from any event.
  - A **step call** changes something relative to how it is now: `ToggleState()`, `Toggle()`, `SelectNext()`,
    `Add()`, `Increment()`, `SetTrigger()`, `Step()` (Step Sequence). Every call adds a step. Call step calls from **On Clicked** only —
    never from a state event, or every device (and every late joiner) adds its own step. The Check tab warns about
    step calls wired to a button's toggle events.
- <a id="table-columns"></a>**How to read the component tables.** Every component section has the same tables:
  - **Events** — *Kind*: `state` (reported once at start and on every change; late joiners get the current value —
    wire only set calls to it) or `moment` (only when it happens; not repeated for late joiners). *Runs on*:
    `every device`, `this device` (each device for its own person) or `one device` (the cell says whose, e.g. the
    holder's). `every device (shared calls: the holder's / writer's only)`: every device runs the event for its own
    sounds and lamps, but a synced component called from it changes only once — from the device of the person who
    holds it / made the change.
  - **Methods** — *Kind*: `set`, `step` (see above) or `—` (neither). *Acts for*: `everyone` (the result is shared),
    `this person` (only whoever calls it — [R7, R10](#rules)) or `this device` (local, nothing is shared).
- <a id="saved-state"></a>**State is saved with the workspace.** Like RAUM's own tools, the state of your components (toggles, doors,
  selectors, slides, movers, animator values, timers, values, records, Ride Areas, Fire Once gates — and a Bot's current
  text or a Hold Action's progress when you turn that on) is written into the workspace's *saved state*; the next session starts where the last
  one was saved. It returns to your editor values only when the saved state is deleted in RAUM's web administration
  — see the [RAUM Help Center](https://beta.raum.app/academy/help).
  - *When:* only in workspaces where saving is switched on in RAUM (or while the workspace is in Edit Mode). One
    device in the session saves — about every minute, and right away when the last person leaves, when someone
    leaves through a portal or wormhole, takes off the headset while alone, or presses the headset's menu button.
    What changed in the last minute before a crash can be lost.
  - *What comes back:* a timer continues from the time it had when saved (time without a session does not count),
    a ride in progress counts as arrived, a Record Store attempt still running comes back as aborted.
  - *Fire Once waiting:* a Fire Once Event Gate that waits for its inputs to drop after an Ordered Reset is saved
    with "already fired" (*Save With Session*): the next session waits too.

  Turn *Save With Session* off on a component that should always start fresh (e.g. a training step).
  Never saved: Player Badges, Presence Zone counts, positions of grabbable objects (they start at their spawner),
  snap zones (contents, Snap Enabled, Locked) and motion paths.
- <a id="only-sdk-components"></a>**Only SDK components.** The RAUM app knows only the components in this SDK. You wire behavior with
  their settings and Unity Events — you do not write scripts (see R1).
- <a id="player-is-provided"></a>**The player is provided.** The RAUM app brings the person (avatar, hands, camera, locomotion). Your
  content contains only the environment or object itself.
- <a id="testing"></a>**Testing.** The SDK contains the components' settings and events, not their behaviour — that runs only
  in the RAUM app. In Unity's Play mode the RAUM components do nothing: buttons do not click, zones do not count,
  timers, Record Stores, Ride Areas and Bots stay still, the placeholders stay empty, and the per-person filters
  (Role / Badge / Debug Visibility, Interaction Scope) neither hide nor show anything (your own Animators and
  animation clips do play). So Play mode is for your own models, animations and lights only. Check your build with
  the **Check** tab ([§8.2](#check-findings)), then test everything in RAUM with the uploaded bundle (see
  [§8](#building-and-delivering)) — alone first, then with a second device for multiplayer, late joining and saving.
  In RAUM a location opened outside a session counts every role as allowed
  and holds badges on this device only.
- <a id="desktop-and-phone"></a>**Desktop and phone.** Some people join RAUM from a computer or a phone instead of a headset. They see everything
  and can press buttons with the mouse ([§4.1](#interactive-button)). They have no tracked hands: a Motion
  Recorder records only their head ([§4.27](#motion-recorder)). Grabbing objects
  ([§4.4](#grabbable-spawner)) and riding a Ride Area ([§4.31](#ride-area)) are made for headsets.
  **Build for the headset first:** in VR people use their hands, so do not add a button next to everything that can be
  grabbed. Add one only for a central action that desktop and phone users must be able to do as well, when they are
  meant to take part actively (start the exercise, open the only door, board the shuttle).

---

<a id="quick-start"></a>

## 2. Quick start — a minimal location

Open **RAUM → Building Blocks**: the *Location* tab holds every RAUM placeholder (drag it into the Scene
view); *Interaction* lists every component by group, with a button to add it to the selected object and a *Docs*
button that opens its section here; *In Scene* shows what your open scenes contain — the location basics (spawn
point, Voice Zone, teleport targets), placeholders, interactive components and how selectors, reset areas and snap
zone groups are wired, with a warning badge on objects that have problems; *Check* lists those problems, with a
*Fix* button where possible.

1. Create a scene and delete its *Main Camera*: RAUM brings the camera. Model or import your environment; give floors a
   collider so people can teleport onto them.
2. Add **Spawner_SpawnPoint** where people should appear: drag it from the Building Blocks *Location* tab, or
   search `Spawner_` in the Project window (all placeholders, see [§6](#placeholders)).
3. Add a **Voice Zone** ([§4.19](#voice-zone)) that covers the whole walkable area, *Priority* = Low — otherwise
   nobody can hear anybody (R6).
4. Add interactive components as needed ([§4](#interactive-components), [§5](#helper-components)).
5. **Save the scene** (R3), run **RAUM → Building Blocks, tab Check**, then build the AssetBundle
   ([§8](#building-and-delivering)).

Using TextMeshPro for texts (Timer Display, Room Label, signs)? Once per project: **Window → TextMeshPro → Import TMP
Essential Resources** — without them the first TextMeshPro object opens the importer and has no default font. The
Check tab reports it.

---

<a id="component-index"></a>

## 3. Component index

Every component of this SDK is in **Add Component → RAUM → *group*** (or type its name into Add Component's search
field). The Building Blocks *Interaction* tab shows the same groups.

<a id="all-components"></a>

### 3.2 All components

| Group | Component | Purpose | Synced for everyone | Late joiners see |
|---|---|---|---|---|
| Interact | [Interactive Button](#interactive-button) | Button, switch or hold-button on your own object | yes | Toggle state |
| Interact | [Interactive Hinge](#interactive-hinge) | Door, flap, lid that people open by hand | yes (live) | last angle |
| Interact | [Interactive Slide](#interactive-slide) | Drawer, sliding tray, height-adjustable table slid by hand along one line | yes (live, one person at a time) | current position |
| Interact | [Grabbable Spawner](#grabbable-spawner) | Makes your model grabbable and movable | yes (live) | current position |
| Interact | [Grab Events](#grab-events) | Grab and use events of a Spawnable Object (a model placed from the library) | held state | whether it is held |
| Interact | [Hit Source](#hit-source) | Lets a tool shoot, or a ball / sword hit | no — decides on the holder's device | — |
| Interact | [Hit Target](#hit-target) | Something that can be hit — an object or every person | count yes; hits as events | the count |
| Interact | [Tool Vibration](#tool-vibration) | Vibrates the controller of the hand holding a tool (while used, or while a Hold Action runs) | no — the holder's hand only | — |
| Interact | [Feedback](#feedback) | A ready-made sound and colour flash for success / fail, wired from any event | no — each device plays it for the events that run there | — (never replayed) |
| Interact | [Interaction Scope](#interaction-scope) | Who may use the controls below it, and when (phase, roles, badges) — without hiding them | no (per person, from shared conditions) | — (its conditions' state) |
| Interact | [Synced Mover](#synced-mover) | Move an object between two poses (drawer, sliding door, exploded view) | yes | rest or destination |
| Interact | [Synced Animator](#synced-animator) | Keeps an Animator's parameters the same for everyone | yes | parameter values |
| Logic & Values | [Synced Selector](#synced-selector) | Choose one of several options (variants, panels, materials) | yes | selected option |
| Logic & Values | [Synced Value](#synced-value) | One shared number: score, counter, dimmer, mood, progress | yes | the value |
| Logic & Values | [Group Value](#group-value) | A number per person, seen by everyone: votes, hit points, progress — sum, average, min, max, count | yes (each person their own) | all values |
| Logic & Values | [Group Ranking](#group-ranking) | Teams or people of a Group Value compared: leader, tie, scoreboard, top 5 | no (worked out on every device) | the same ranking |
| Logic & Values | [Vote](#vote) | One vote per person, the result for everyone: polls, decisions, a quiz each person answers | yes (each person their own vote) | the counts, the leader, open or closed |
| Logic & Values | [Value Formula](#value-formula) | Calculates a number from other values — a price, a score, progress, damage — live or on call | no — computed by every device from its sources | the result, computed from the sources |
| Logic & Values | [Value Display](#value-display) | A Synced Value as text (format, prefix, suffix) | via the value | the value |
| Logic & Values | [Synced Timer](#synced-timer) | Countdown, stopwatch or endless cycle, the same for everyone | yes | current time |
| Logic & Values | [Timer Display](#timer-display) | A Synced Timer's time as text (mm:ss …) | via the timer | current time |
| Logic & Values | [Synced Delay](#synced-delay) | Wait N seconds, then call — once, the same moment for everyone | yes | waiting or not |
| Logic & Values | [Hold Action](#hold-action) | "Do it for N seconds": hold a button, use a tool at a spot, stand in a zone — progress for everyone, completion once for the person who did it | yes (one person at a time) | state and progress |
| Logic & Values | [Event Gate](#event-gate) | Combine conditions: all of / any of / at least N — inputs follow other components' states by themselves | from its inputs | state of its inputs |
| Logic & Values | [Step Sequence](#step-sequence) | Steps in a set order: assembly order, code lock, riddle chain — wrong steps counted, a removed part sets it back | yes (one device decides) | current step, errors |
| Logic & Values | [Snap Zone Group](#snap-zone-group) | Counts occupied snap zones ("all ten parts placed") | from the zones | count, all occupied |
| People & Zones | [Presence Zone](#presence-zone) | How many people are in an area ("3 people at the station") | yes | count |
| People & Zones | [Voice Zone](#voice-zone) | Area in which people hear each other | via doors/toggles | active zones |
| People & Zones | [Speak Aloud Zone](#speak-aloud-zone) | Stage/podium: people inside are heard across the location | yes (everyone sees who stands inside) | — |
| People & Zones | [Room Label](#room-label) | Room sign with name/description from the location info in RAUM | — (same data for everyone) | — |
| People & Zones | [Role Visibility](#role-visibility) | Show a whole area only to certain roles | no (per person) | — |
| People & Zones | [Debug Visibility](#debug-visibility) | Show diagnostics and test controls only while the workspace's debug setting is on | no (the setting is the workspace's, the same for everyone) | — |
| People & Zones | [Sync Status](#sync-status) | Shows on this device whether per-person state is shared and saved in this session — a lamp for test sessions | no (this device's own facts) | — |
| People & Zones | [Player Badge](#player-badge) | Make a person "someone" (team, operator, player 2); limited places with Max Holders | yes | who holds what |
| People & Zones | [Badge Visibility](#badge-visibility) | Show a whole area only to holders of a Player Badge (or only to everyone else) | no (per person) | their own badges |
| People & Zones | [Attach To Player](#attach-to-player) | Your object on each person: hat, torch, ring | no (follows the avatars; who: the badge) | the copies on the people present |
| People & Zones | [Position Value](#position-value) | Where exactly a hand, head or object is, as a number: theremin, conductor, air dial | no (everyone computes it from what they see; who: Whoever Is Inside or Only Me) | nothing — it is derived |
| Stations | [Record Store](#record-store) | Attempts at a station — one at a time or one per person: who, when, how long, marks and measured values, finished/aborted; scores computed at the end; rounds; saved with the session | yes | the records |
| Stations | [Record Table](#record-table) | A Record Store's finished attempts as a table: number, person, round, duration, a mark's time, a value, finished/aborted; sorted, newest or best first; all rows, only mine, or one per person; all rounds or the current one | via the Record Store | the records |
| Stations | [Motion Recorder](#motion-recorder) | Records the head and hand paths of the person doing a Record Store attempt — only they see them | no — this person only | — |
| Stations | [Motion Path Display](#motion-path-display) | Draws recorded motion paths as lines (life size or on a miniature) | no — this device | — |
| Stations | [Reset Area](#reset-area) | Put everything below it back to its editor values with one call | yes | — |
| Stations | [Keep On Reset](#keep-on-reset) | A Reset Area above leaves this object and everything below it alone | — | — |
| Platforms | [Ride Area](#ride-area) | Lift, shuttle, moving or flying platform that carries the people standing on it | yes | where it is now (also mid-ride) |
| Bot | [Bot](#bot) | A character that speaks texts with a generated voice, mouth movement and captions (Infobot or your own model) | yes | the current text, also mid-text |
| Bot | [Bot Body](#bot-body) | Makes your own model the body of a Bot (states, mood, mouth shapes) | via the Bot | via the Bot |
| Audio | [Music Speaker Group](#music-speaker-group) | Level, mute and fades for a set of music speaker placeholders | no (drive it from shared state) | — |
| Audio | [Sound Group](#sound-zones) | Audio Sources whose loudness changes together: level, mute, fades; scaled by Sound Zones and the workspace | no — each person by where they stand | — |
| Audio | [Sound Zone](#sound-zones) | An area (one or more trigger colliders) that sets Sound Group levels for the person in it — outside quiet inside | no — each person by where they stand | — |

Not in the RAUM menu — find them by name in Add Component's search, or in the Project window:

| Kind | Component | Purpose | Synced for everyone | Late joiners see |
|---|---|---|---|---|
| Helper ([§5](#helper-components)) | Animator Set Bool / Int / Float / Layer Weight / Bool Generic | Set Animator parameters from events | no (use with Synced Animator) | — |
| Helper | Asset Toggle State | Show/hide a list of objects | no | — |
| Helper | User Role Toggle | Run events depending on the person's role | no (per person) | — |
| Helper | Trigger Event | Run events when something enters an area | no | — |
| Helper | Tag Component | Give colliders tags (e.g. for snap zones) | — | — |
| Helper | Parent Constraint | Re-parent objects at start | — | — |
| Helper | Optimize Performance | Cheaper reflection settings for headsets | — | — |
| Helper | Ignore Colorization | Parts of a Spawnable Object keep their color when people recolor it | — | — |
| Helper | Ignore Bound Calculation | Parts of a Spawnable Object that do not count for its size | — | — |
| Placeholder ([§6](#placeholders)) | Spawner_… prefabs (search `Spawner_` in the Project window) | Placeholders where RAUM places its tools | tool-dependent | tool-dependent |
| Build ([§8](#building-and-delivering)) | Assetbundle Definition / Build Settings (Create → ScriptableObjects) | Build the location | — | — |

<a id="what-works-where"></a>

### 3.3 What works where

Where each kind lives: a Location Add-on loads together with the location at the location's origin, in the location's
coordinates (a scene add-on keeps its scene positions, a prefab add-on is instantiated at 0, 0, 0 without rotation), and
nobody moves it afterwards — place it in the location's frame, with the location's floor as reference. A Spawnable
Object is placed by people where they want it, as often as they want; a Display Scene appears on the display that shows
it. Two placed copies, or a placed object and an add-on, hold no reference to each other: what links them is a Tag
Component on a collider ([6.1](#snap-drop-zone) *Allowed Tags*, [4.1](#interactive-button) *Trigger Tags*), a badge on a
person, or a shot from a [Hit Source](#hit-source) onto a [Hit Target](#hit-target); shared state (teams, scores, a
board) lives in one content, the location or an add-on.

| Component | Location | Location Add-on | Spawnable Object | Display Scene |
|---|---|---|---|---|
| Interactive Button · Interactive Hinge · Interactive Slide · Synced Animator · Synced Selector · Synced Mover · Synced Timer · Hold Action | ✔ | ✔ | ✔ each placed copy has its own state | ✔ (see the [pitfall in §0](#what-you-can-build)) |
| Role Visibility · Debug Visibility · Reset Area · Keep On Reset · Snap Zone Group · Feedback | ✔ | ✔ | ✔ | ✔ |
| Interaction Scope | ✔ | ✔ | ✔ covers the controls of its own copy | ✔ |
| Voice Zone | ✔ | ✔ | ✔ each copy is its own room unless *Voice Group* is set | ✔ for people standing on the stage |
| Speak Aloud Zone | ✔ | ✔ | ✔ | ✔ for people standing on the stage |
| Presence Zone · Event Gate · Step Sequence · Value Formula | ✔ | ✔ | ✔ each placed copy counts / combines / calculates on its own | ✔ |
| Player Badge · Badge Visibility · Record Store · Bot | ✔ | ✔ | ✔ each placed copy has its own holders / records / playback | ✔ (see the [pitfall in §0](#what-you-can-build)) |
| Record Table | ✔ | ✔ | ✔ shows the records of the Record Store it points to (in a placed copy: that copy's store) | ✔ (see the [pitfall in §0](#what-you-can-build)) |
| Group Ranking | ✔ | ✔ | ✔ reads the Group Value it points to (in a placed copy: that copy's Group Value) | ✔ (see the [pitfall in §0](#what-you-can-build)) |
| Synced Value · Group Value · Value Display | ✔ | ✔ | ✔ each placed copy has its own value | ✔ (see the [pitfall in §0](#what-you-can-build)) |
| Ride Area | ✔ | ✔ | ✔ each placed copy moves on its own | ✘ not supported |
| Motion Recorder · Motion Path Display (paths seen only by the recorded person) | ✔ | ✔ | ✔ each copy records relative to itself | ✔ |
| Room Label | ✔ | ✔ | ✘ rooms belong to the location | ✘ |
| Attach To Player | ✔ | ✔ | ✘ refused: every placed copy would dress everyone | ✘ refused |
| Position Value | ✔ | ✔ | ✔ each placed copy measures on its own | ✔ Object source; a Person source is not tested there |
| Hit Source · Hit Target (This Object) | ✔ | ✔ | ✔ each placed copy has its own hits and count | ✔ |
| Hit Target (People) | ✔ once per location | ✔ | ✘ refused at runtime | ✔ as a scene; ✘ refused in a prefab |
| Grabbable Spawner | ✔ | ✔ | ✘ the object itself is already grabbable — use [Grab Events](#grab-events) for its events | ✘ |
| Grab Events | ✔ below a Grabbable Spawner | ✔ below a Grabbable Spawner | ✔ each placed copy has its own events | ✘ |
| Spawner_… prefabs (RAUM tools) | ✔ | ✔ | ✘ except the Snap Drop Zone and the Teleport Destination (see below) | ✘ |
| Helper components ([§5](#helper-components)) | ✔ | ✔ | ✔ | ✔ |

- An Event Gate's or a Value Formula's sources must be in the same scene or prefab as the gate or formula (Unity
  references cannot cross them).
- Hold Action with Source Tool: a Grabbable Spawner as Tool exists in locations and add-ons only (like the spawner);
  in a Spawnable Object use the model's Grab Events as Tool.
- A placed model's **centre and size** (where it lands, how big it is in the library and the object menu) come from
  the bounds of **all its renderers, inactive ones included**. A long Line Renderer (a floor marking), a Trail Renderer
  (an empty trail counts as about 1 m) or a hidden big part makes the model bigger and moves its centre: a 0.9 m
  basketball hoop with a hidden 7 m floor arc landed 1.9 m off and showed as 7 m wide. Keep such renderers off placed
  models, or inside the model's own bounds.
- A Teleport Destination (Spawner_TeleportDestination) **is** created in a Spawnable Object and `TeleportMe()` works:
  a seat on a [Ride Area](#ride-area) that a BOARD button teleports to, a stand point people return to (tested with
  a placed glider course, 2026-10-12). Its syncId rules are those of every spawner (Appendix B).
- A Snap Drop Zone (Spawner_SnapDropZone) **is** created in a Spawnable Object (a magazine well on a placed tool). Give it
  *Allowed Tags* — without them the placed object snaps into its own zone — and read the zone's
  [pitfalls](#snap-drop-zone-pitfalls) about the snap point and the [box size of placed models](#snap-drop-zone-placed-scale).

<a id="roles"></a>

### 3.5 Roles

Roles: guest, user, host, admin, owner, support, superadmin (plus billinguser). Use these presets consistently in
one location:

| Preset | Roles |
|---|---|
| Presenter | host, admin, owner, support, superadmin |
| Staff | admin, owner, support, superadmin |
| Everyone | all roles (default) |

Always include **support** and **superadmin** in restricted lists, otherwise RAUM support cannot help in your
location. Controls others should not know about: hide them (the RAUM default), all under one Role Visibility. A
button everyone sees but only some may press: *When Role Not Allowed* = Disable **plus** a visible lock or a label
("Host only") — a disabled button looks exactly like an enabled one and gives no feedback.

<a id="how-the-parts-fit-together"></a>

### 3.8 How the parts fit together

Which part can feed which, who a result belongs to, what a reset and a round do, and which combinations are discouraged in
the component sections. Details stay in each component's section.

<a id="parts-roles"></a>

#### Roles: inputs → stores → derived → outputs

| Role | Parts | Gives |
|---|---|---|
| **Input** — a person does something | Interactive Button, Hinge, Slide, Grabbable Spawner / Grab Events, Snap Drop Zone, Presence Zone, Hold Action, Hit Source → Hit Target, Synced Timer | states (*On*, *Open*, *Occupied* …) and moments (On Clicked, On Local Hit, On Completed …) |
| **Store** — keeps a number, a choice or a history | Synced Value, Synced Selector (one for everyone), Group Value (one per person), Player Badge (who is someone), Step Sequence (how far, how many errors; per device with *Networked* off), Record Store (attempts) | shared state, late joiners get it, saved with *Save With Session* |
| **Derived** — calculated on every device, nothing stored | Value Formula (a number), Event Gate (yes / no), Snap Zone Group (how many placed), Group Ranking (who leads), Interaction Scope (who may use now) | follows its sources by itself; the same for everyone when every source is shared |
| **Output** — shows or plays | Value Display, Timer Display, Record Table, texts (On Text Changed), Animator helpers, Asset Toggle State, Feedback, Attach To Player, Badge / Role Visibility, a door's `Open()`, a selector's panels | nothing to store; a display follows its source |

Values travel two ways. **Sources** (a formula row, a gate input, a step source) read a state by themselves, at start,
on every change and for late joiners — no wiring. **Calls** from events write a value into a store. Set calls
(`SetValue`, `Select`, `SetOn`, `Open()`) are fine from any event. Step calls and per-person writes (`AddMine`,
`SetMine`, `RecordValue`, `Complete()`, a formula's *Target*) belong to a moment on the acting person's device
([R4](#rules), [R10](#rules)). A per-person gate (bridge 4 below) may drive only the per-person **set** calls
`GiveToMe()` / `TakeFromMe()` / `SetMine(n)`.

What each part can be in the chain (✔ = yes; a name = the member or state; — = no):

| Part | A formula reads | A gate / step follows | A formula *Target* | Into a record | A Reset Area puts back ([all rows](#reset-area)) |
|---|---|---|---|---|---|
| Interactive Button | *On* | *On* (Toggle / Hold) | — | — (`Mark` from On Clicked) | *Start On* |
| Interactive Hinge / Slide | *Angle*, *Open* / *Position*, *Normalized* | hinge *Open* | — | — | the editor pose |
| Synced Selector | *Selected index* | *Option is selected* | ✔ `Select` | `RecordValue` | *Start Selection* |
| Synced Value | *Value*, *Normalized* | *Value at least / at most* | ✔ `SetValue` | `RecordValue`, *Record At Complete* | *Start Value* |
| Synced Timer | *Elapsed s*, *Remaining s*, *Running* | *Completed*, *Running* | — | — (the attempt has its own duration) | 0, not running |
| Synced Delay | *Waiting*, *Remaining s* — App from API level 6 | *Waiting* — App from API level 6 | — | — | idle, or waiting again with *Auto Start* |
| Hold Action | *Done*, *Running*, *Progress* (0-1) — App from API level 6 | *Done*, *Running* — App from API level 6 | — | `MarkOnce` from On Completed | Waiting |
| Ride Area | *Moving*, *Current stop*, *Target stop* — App from API level 6 | *Stands at stop N*, *Moving* — App from API level 6 | — | — | its start stop, or the clip's start |
| Presence Zone | *People inside*, *This person inside* | *At least N people inside*, *This person is inside* | — | — | — (a live count) |
| Snap Drop Zone | *Occupied* | *Occupied*, *Holds a wrong part* | — | `Mark` from On Wrong Object Released | released |
| Snap Zone Group | *Occupied zones* | *All zones occupied*, *Required Count reached* | — | — | follows its zones |
| Grab Events | — | *Anyone / This person holds it* | — | — | — |
| Player Badge | *Holders*, *This person holds it* | *Anyone / This person holds it* | — | — (as *Required Badge*: who may record) | nobody holds it (not with *Keep Player Badges*) |
| Step Sequence | *Current step*, *Errors*, *Completed* | *At step N or later*, *Completed* | — | via a Synced Value (On Wrong Step → `Increment()`); *Networked* off: its On Completed → `Complete()` of the person's own attempt | step 0, errors 0 |
| Hit Target | *Hits*, *Last hit part* | *Hit at least N times* | — | via a Group Value (On Hit → `IncrementMine()`) | count 0 |
| Group Value | *This person's value*, *Sum*, *Average*, *Lowest*, *Highest*, *Count* … | *Sum / Average at least*, *At least N people …*, *This person's value …* | ✔ `SetMine` (the caller's own) | `RecordValue` (*Mine*) | everyone's value cleared |
| Group Ranking | *Leader team*, *Tie*, *Top value*, *Team value*, *My place* … | *Leader is team N*, *Top value at least* | — | — | nothing of its own: empty with its Group Value |
| Vote | *Total votes*, *Leader*, *Votes for option N*, *Closed*, *Correct count*, *This person's vote* — App from API level 7 | *Closed*, *Option N leads alone*, *This person has voted* — App from API level 7 | — | `MarkOnce` from On My Vote Correct | every vote cleared, open again |
| Value Formula | *Value* (chains) | *Formula value is at least / at most* | — | via a Target, then `RecordValue` of it | *On Call*: no value until the next `Evaluate()`; *Continuous*: recomputes |
| Event Gate | *Satisfied* | — (an Interaction Scope condition) | — | `MarkOnce` from On Satisfied | *Fire Once* re-armed |
| Record Store | *Records*, *Last duration s*, *Query*, *Current round* | *An attempt is running*, *This person's attempt is running* | — | — | no records, round 0 (not with *Keep Record Stores*) |
| Feedback · Record Table · displays | — | — | — | — | Feedback: counts 0, quiet for *Quiet Seconds* |

Not a source anywhere: Feedback, Record Table, Interaction Scope. (Hold Action and Ride Area are sources from API
level 6 ([app version](#app-version)); on an older app wire a Hold Action's On Done / On Not Done → an input's
`SetInputOn/Off`.) A record takes no formula directly: write the result into a Group Value (*Target*) or a
Synced Value with *Networked* off, then `RecordValue` that.

<a id="parts-reach"></a>

#### Reach: everyone, this person, this device

| Reach | What it is | Parts |
|---|---|---|
| **Everyone** | one value, the same on every device, kept for late joiners | Synced Value / Selector / Timer, Step Sequence, Hit Target count, Snap zones, Presence Zone count, Record Store records, Group Value results (*Sum* …), Group Ranking board |
| **This person, shared** | each person writes only their own entry; everyone sees all entries | Group Value *Mine*, Player Badge holders, Record Store One Per Person attempts |
| **This device only** | differs per person, sent nowhere, not saved | *Networked* off (also a Step Sequence with *Networked* off), every "This person …" source, *My place*, a *Mine* query, On Local … events, Feedback |

These three words are not only written here: in the SDK source every event carries its reach (`[RunsOn]`), every call
the people it acts for (`[ActsFor]`, with `[SetCall]` or `[StepCall]` for a set or a step) and every component its
reach, role and what it saves (`[SdkComponent]`). The Inspector headers, the tables in this README and the Check tab
read the same facts, so they cannot disagree ([facts by reflection](#facts-by-reflection)). App from API level 6
([app version](#app-version)).

**Bridges from this device to everyone** — the only four ways something of one person becomes shared:
1. A **networked button's On Clicked**: synced calls from it count once, for everyone ([networked
   buttons](#networked-buttons)).
2. A **per-person write** from a moment on the acting device (On Clicked, On Local …, a Hold Action's On Completed):
   `SetMine` / `AddMine`, `GiveToMe` / `TakeFromMe`, `Begin()` / `RecordValue` / `Complete()` (the caller's attempt), an
   *On Call* formula with a Group Value *Target*.
3. A **call that lands once however many devices make it**: `MarkOnce`, and Record Store calls under a *Required
   Badge* (only the holder's call counts) — safe even from state events.
4. A **per-person write from a per-person gate**: an Event Gate with a "this person" input decides on every device for
   its own person; its On Satisfied / On Unsatisfied → `GiveToMe()` / `TakeFromMe()` or `SetMine(n)` then act for each
   person, late joiners included. The Check tab notes it (`event-gate-local-source`); leave it. Set calls only: an `AddMine` there adds again for a late joiner whose gate is
   satisfied at join (`group-addmine-from-state`). If it must be a step, turn on *Fire Once*: its "fired" latch is
   shared, so a late joiner inherits it without firing — and never fires for themselves either.

**Mixing rule:** shared → this device is always fine (a person's own panel reads shared values). This device → shared
is wrong except through a bridge: a formula or gate with one "this device" input is itself "this device"; feeding it
into a networked setter or a *Fire Once* gate makes every device write its own result (`formula-local-in-shared`,
`event-gate-local-input`). Mark it on purpose (an operator's hint, a person's own price) and leave the Check finding.

<a id="persons-teams-everyone"></a>

#### Per person, per team, everyone

| Who the number belongs to | Build | When a person leaves or switches team |
|---|---|---|
| Everyone (one score, one counter) | Synced Value | stays |
| A team, points stay with the team | a Synced Value per team; buttons below an Interaction Scope with the team badge | the points stay with the team |
| A person, ranked by the team badge held **now** | Group Value (points per person) + Player Badges in one *Group* + Group Ranking *Teams* | the points go with the person; leaving takes them out of the team (with *Keep When Left* on the ranking and the Group Value: they stay in the team they held last) |
| A person, ranked person by person | Group Value + Group Ranking *Persons* (*You Only*) | the person's row goes with them |
| A person's attempts (time, marks, a score at the end) | Record Store *One Per Person*; Record Table *Rows* Mine / Best Per Person; queries *Who* Mine / Everyone | records stay; a running attempt of someone who leaves is aborted |
| Only this device (a self-assessment, a person's own input) | Synced Value / Selector with *Networked* off | gone with the device; not saved |
| An order each person follows alone (a checklist, a procedure) | Step Sequence with *Networked* off, its steps from the person's own inputs (buttons with *Networked* off, "On Local …" events) | gone with the device; not saved |

Records have **no team dimension**: tables and queries filter by *Mine* / *Everyone* and *Rounds*, never by team. A
team's live total is a Group Ranking; a team number can be stored on a record as a value (a *Networked* off Synced
Selector set from the badge's On Local Gained, then `RecordValue`) and shown in a Value column, but not totalled.

<a id="rounds-and-resets"></a>

#### New attempt, round, reset, session

| You want | Call | Changes | Keeps | Call it from |
|---|---|---|---|---|
| A **new attempt** at the station | Record Store `Begin()` | opens an attempt (One Per Person: the caller's) | everything else | the person's own event (On Clicked, On Local Gained); start the station from On Attempt Started |
| A **new round** (heat, class, week) | Record Store `StartNewRound()` | a number on the records begun from now on | **everything**: records, values, the station's state | a button only (`record-round-from-state`) |
| A **reset** of the station | Reset Area `ResetAll()` | every SDK component below back to its start ([table](#reset-area)) | *Keep Record Stores*, *Keep Player Badges*, [Keep On Reset](#keep-on-reset) | any event (a set call); *Ordered Reset* on when gates or a Step Sequence are below |
| Start one part over | Group Value `ResetAll()` · Hit Target `ResetCount()` · Step Sequence `ResetSequence()` · Event Gate `ResetGate()` · Synced Timer `ResetTimer()` | only that part | the rest | On Clicked or "On Local …" — Group Value `ResetAll()` never from a shared state event |
| Clear the results | Record Store `ClearAll()` | records gone, round back to 0 | — | a host's button |
| A **new session** | — (the workspace's saved state) | brings back what has *Save With Session*: values, records with their round, Fire Once latches, a sequence's step; a running attempt comes back aborted | never: Player Badges, Presence Zone counts, positions, snap zones | — |

A round resets nothing and a reset counts no round: a tournament needs both: one button's On Clicked calls
`StartNewRound()` and starts the parts over (Group Value `ResetAll()`, `ResetTimer()`). A rewards gate on "completed this round" re-arms by itself after
`StartNewRound()`; a *Fire Once* gate re-arms only with a reset or `ResetGate()`.

<a id="hasstate-and-resettostart"></a>**Every shared part answers two questions the same way.** `HasState` is readable
on Group Ranking, Group Value, Hit Target, Interactive Button, Interactive Hinge, Interactive Slide, Player Badge,
Presence Zone, Record Store, Snap Zone Group, Step Sequence, Synced Delay, Synced Selector, Synced Timer and Synced Value (as it
already was on Position Value, plus Event Gate, Value Formula, Hold Action and Ride Area): true once this copy has
reported its shared state — its own at start, the room's for people joining later. Before that, what you read is the
editor values; an event that decides something from a reading waits for it. `ResetToStart()` puts one part back to its
start state, the way a Reset Area does it, for a single component: Bot, Event Gate, Feedback, Grabbable Spawner, Group
Value, Hit Target, Hold Action, Interactive Button, Interactive Hinge, Interactive Slide, Motion Recorder, Player
Badge, Record Store, Ride Area, Snap Drop Zone, Step Sequence, Synced Animator, Synced Delay, Synced Mover, Synced
Selector, Synced Timer, Synced Value and Value Formula. A direct call does not look at [Keep On Reset](#keep-on-reset). Feedback and
Motion Recorder act on the device that runs the call (a networked button's call runs on every device); the others
write the start state for everyone. The named resets above stay. Where one exists it does the same (`ResetAll()`,
`ResetCount()`, `ResetValue()`, `ClearAll()`, `ResetSequence()`, `ResetPosition()`), except `ResetTimer()`:
it leaves the timer stopped, `ResetToStart()` also starts an *Auto Start* timer again. App from API level 6
([app version](#app-version)).

**A time limit per person** needs no timer per person: the attempt's own `duration` in *Computed At Complete*
(`if(duration <= 60, points, 0)`, [4.25](#record-store-computed)). **An order per person ends the attempt:** a Step
Sequence with *Networked* off runs on the person's device only, so its On Completed → `Complete()` completes that
person's own attempt (One Per Person). A networked sequence decides on one device: its On Completed → `Complete()`
would complete only the attempt of the person on that device — end per-person attempts from the person's own Done
button instead.

<a id="people-come-and-go"></a>

### 3.9 People come and go

What a person who joins late, a person who comes back, the room and the host see, component by component. A person
who loses the connection (headset put down, Wi-Fi drop) stands still for the others until the connection times out
(about 10 s), is kept as inactive for **5 seconds** more, and has then left the room; the components already treat
them as gone while they are inactive. A person who leaves on purpose is gone at once. "Comes back" = the same account
enters the room again afterwards: that is always a **new join**, like a late joiner, whether they left on purpose or
lost the connection. What the room keeps under their account counts for them again; what belonged to the visit is
gone (rule 3 below, [limits](#what-the-sdk-does-not-do)).
One line per cell, "-" where nothing special happens. The last column is the component's own *Multiplayer* paragraph.

| Component | Joins late | Comes back (a new join) | A person leaves | The host leaves | Restored from a saved session | Read |
|---|---|---|---|---|---|---|
| Interactive Button | Toggle: the current state. Hold: off until the next press | - | A Hold press of the leaver ends | - | Toggle: On / Off (*Save With Session*). Never presses or Hold | [4.1](#interactive-button) |
| Interactive Hinge | The last angle (during a hold: the angle from before the grab) | - | - | - | The angle (*Save With Session*). A lock from `SetLocked` never | [4.2](#interactive-hinge) |
| Interactive Slide | The current position, also while held still | Their old grip is gone; they grab again | The slide is free, the last confirmed position stays | A new host writes the start position if the room has none | The position (*Save With Session*), never who holds it | [4.3](#interactive-slide) |
| Grabbable Spawner | The object where it is now | - | Nothing of its own; the object is a room object and stays | A new host spawns the object if the old one left before it existed | Never saved: the object starts at the spawner | [4.4](#grabbable-spawner) |
| Grab Events | Held or not (*On Held Changed* also runs for them) | - | A leaver stops counting as a holder | - | Nothing of its own | [4.5](#grab-events) |
| Hit Target | The hit count; a hit itself never | - | The hits of a leaver stay in the count | A Contact hit before anyone has grabbed the object is decided by the host: the new host | The hit count (*Save With Session*) | [4.40](#hit-target) |
| Synced Mover | Rest or destination (a motion in progress: its end) | - | - | - | Rest or destination (*Networked* and *Save With Session*); a motion in progress comes back at its end | [4.8](#synced-mover) |
| Synced Animator | The parameter values; triggers never | - | - | - | The parameter values; never triggers | [4.9](#synced-animator) |
| Synced Selector | The selected option | - | - | - | The selected index (*Networked* and *Save With Session*) | [4.10](#synced-selector) |
| Synced Value | The value | - | - | - | The value (*Save With Session*) | [4.11](#synced-value) |
| Synced Timer | The current time: the clock is shared | - | - | Every device ends a countdown by itself on the shared clock | A running timer continues from the time it had when saved, re-anchored by the host's copy | [4.13](#synced-timer) |
| Synced Delay | Waiting or not; one that joins during the wait fires On Elapsed with the others (not On Started), one that joins after it has passed fires nothing | - | - | Nothing changes: every device decides by the shared start time | Never saved: every session starts idle | [4.46](#synced-delay) |
| Hold Action | State and progress | - | A run the leaver owned is interrupted for everyone and free for the next person | A new host writes the start state if the room has none | *Done* and the progress (*Save With Session*); a run in progress comes back *Interrupted* | [4.15](#hold-action) |
| Event Gate | From its sources. *Fire Once*: "already fired" is inherited, it does not fire for them. Without *Fire Once*: its first result runs On Satisfied or On Unsatisfied once for them | - | - | *Fire Once*: a wait for the inputs to drop after an Ordered Reset ends at the new host when the inputs are not met | *Fire Once*: "already fired" and the wait (*Save With Session*); inputs never | [4.16](#event-gate) |
| Step Sequence | The current step and the errors | - | If the deciding device leaves or loses its connection, another takes over (the master at once, the others after about 1.5 s); calls made meanwhile are kept for up to 15 s; a keypad press at that very moment may be lost | The new host claims a vacant decision at once | The step, the errors and the *Fire Once* "completed" (*Networked* and *Save With Session*) | [4.37](#step-sequence) |
| Snap Zone Group | The count, once every zone has reported. A zone that is hidden on their device counts with the last state they know for it | - | - | - | Never saved: it follows its zones | [4.17](#snap-zone-group) |
| Snap Drop Zone | What is snapped in, open / closed, locked | - | The snapped part stays | A new host puts in the *Start Snapped* part if the room never decided | Never saved: every session starts from the editor settings | [6.1](#snap-drop-zone) |
| Presence Zone | The count | They count again and the count events fire again; their flag is written fresh from where they stand now | They stop counting once the room marks them as gone (about 10 s after a lost connection) | - | Never saved | [4.18](#presence-zone) |
| Player Badge | Who holds what | Nobody holds a badge, limited or unlimited: the badge left with them, they take it again | They stop counting as a holder; a limited place is freed | A limited badge: a new host writes the place list if it was never written and frees the places of people who are gone | Never saved | [4.23](#player-badge) |
| Badge Visibility | Follows the badges | Areas for holders stay hidden until they take the badge again | Follows the badges | - | Nothing is saved: nobody holds a badge, so areas for holders stay hidden until it is given again | [4.24](#badge-visibility) |
| Group Value | All values and the results | Their value counts again (same account), if there was no Reset All since and the entry was not dropped (more than 8 departed entries with *Keep When Left* off); with a *Badge* only once they hold it again | Dropped from the results while away; with *Keep When Left* and no *Badge* it stays | - | The values of all people (*Keep When Left* and *Save With Session*), under hashed account ids | [4.38](#group-value-multiplayer) |
| Group Ranking | The same board | In the team of the badge they hold now: none until they take one again | Leaves the team; their points leave the team's number. With *Keep When Left* on the ranking (and on its Group Value): stays in the team they held last | - | Nothing of its own: derived | [4.43](#group-ranking-multiplayer) |
| Record Store | The records | An attempt that was running when they left was aborted | The running attempt is aborted (also when they lose the *Required Badge*) | A new host writes the start state if the room has none and ends the attempts of people who are gone | The records (*Save With Session*); a running attempt comes back aborted | [4.25](#record-store) |
| Record Table | The same table | - | - | - | Nothing of its own | [4.26](#record-table) |
| Reset Area | The state the reset left; the reset itself is not repeated, On Reset does not run for them | - | - | - | Nothing of its own: a reset changes the session, the save follows | [4.29](#reset-area) |
| Ride Area | Where it is now, also mid-ride, after standing still for about 1 s until the session clock is known; no On Started, On Leaving, On Departed or On Ride Finished for a ride already under way | Like a late joiner: where it is now; rides that started or ended while away fire nothing. Until the lost connection times out their device keeps it moving on its own clock | - | - | The stop it was at; a ride in progress counts as arrived | [4.31](#ride-area) |
| Bot | The rest of the current text | - | A text whose starting device left before it began is taken over by the host. *Autoplay Presence Zone*: when the only person inside loses the connection, the Bot stops and hides for everyone once the zone counts them out (about 10 s), and starts again at the first text when someone steps in | - | Which text it is at (*Save With Session*), never whether it was speaking or visible | [4.32](#bot) |
| Derived and local parts: Value Formula, Value Display, Timer Display, Interaction Scope, Role Visibility, Debug Visibility, Voice Zone, Feedback, Attach To Player, Position Value, Music Speaker Group, Sound Group / Zone | Computed from the state they read; Feedback never replays. A Value Display shows 0 and a Timer Display its start time while its source has never been active on that device. Interaction Scope: each device decides for its own person | - | - | - | Nothing of their own: they follow the parts they read. An Interaction Scope with a badge condition stays closed until the badge is given again | their sections in [4](#interactive-components) |

**The five rules behind the table**

1. **The room keeps state, not a person.** Shared state is room-owned: it stays when the person who wrote it leaves, and a
   late joiner reads all of it on joining. What belongs to one person is a separate entry (a Group Value value, a hit
   count per shooter) or a property of that person (a Player Badge, a Presence Zone flag). A property goes with them; an
   entry under their account stays in the room and counts for them again when they come back. A moment (a click, a sound, a hit) is not state and is never repeated for anyone who was
   not there.
2. **The host is one device of the room, and the next one takes over.** What only the host did once (spawn the object of
   a Grabbable Spawner, write a start value nobody has written, free the place of a person who is gone, decide a Step
   Sequence) the next host repeats at once. Nothing you build may wait for one particular device. Timers, rides and
   holds run on the session's shared clock, so the host leaving does not move them.
3. **Coming back is a new join.** The room lets a person go a few seconds after they leave or lose the connection, so
   coming back is always a new join: they read the state like a late joiner and the moments they missed stay missed.
   What the room keeps under their account counts for them again: their Group Value value (with a RAUM account) and
   their place in the join order ("who joined first"). What belonged to the visit is gone: every badge, limited or
   unlimited, and what it opened; a grip on a slide or a held object (the object stays where it is); a Record Store
   attempt that was running (aborted). Their Presence Zone flag is written fresh from where they stand. Values with
   *Networked* off live on the device and are not kept anywhere.
4. **A save keeps only what has *Save With Session*.** It is the table's last column: values, selections, angles,
   timers, records, Fire Once latches, hit counts, a Group Value with *Keep When Left*. It never keeps who holds a Player
   Badge, who stands in a Presence Zone, what is snapped in a Snap Drop Zone, where a grabbable object lies, motion paths
   or anything with *Networked* off. A timer continues from its saved time, a ride in progress counts as arrived, a
   Hold Action in progress comes back interrupted, a running Record Store attempt comes back aborted.
5. **Play mode does nothing.** None of this runs in Unity's Play mode; test it in RAUM with a second device.

---

<a id="interactive-components"></a>

## 4. Interactive components

<a id="interactive-button"></a>

### 4.1 Interactive Button

**Use it for:** buttons, switches, light switches, call buttons, anything pressed by hand (or clicked with
the mouse on desktop).

**Put it on:** your own button object. It needs a **collider** on the object or a child (recommended:
*Is Trigger* on). *Front* is the object's local blue axis (+Z), *Up* its green axis.

**Settings**

| Setting | Meaning |
|---|---|
| Mode | *Button*: click events only. *Toggle*: every press flips On/Off; the state is kept. *Hold*: On while pressed — from the first touch, there is no minimum hold time. |
| Start On | Toggle: state at session start. |
| Networked | Synchronize the press with everyone: the button's events run on every device, each press counts once. Off: the events run only on the presser's device — synced components they call still change for everyone, but the button's own Toggle state stays on the presser's device. On by default. |
| Save With Session | *Toggle* with *Networked* on: on (default), the state is kept in the workspace's saved state (see [§1](#saved-state)). No effect in the other modes. |
| Allowed Roles | Who may press it. Use the [role presets](#roles), e.g. Presenter = host, admin, owner, support, superadmin. |
| When Role Not Allowed | *Hide*: invisible for others (the button's renderers switch off). *Disable*: visible, but cannot be pressed. The **effect** still reaches everyone. |
| Trigger Collider | Which collider detects the press (empty = the first one found on the object/children). |
| Allowed Press Directions | Sides it may be pressed from (default: all). RAUM takes the side from where the hand comes from, seen from the touched point, in the button's own axes: a hand coming down onto a mushroom button or a plate on a pillar is *Up*, even if the plate faces the player. Only *Up* for a button lying on a table; leave all sides when unsure. |
| Trigger Object Names | Objects with these names also press it (e.g. a phone laid on it). Prefer *Trigger Tags*: a name is fragile (a spawned model's root becomes `…(Clone)`, a rename breaks it). |
| Trigger Tags | Colliders carrying one of these Tag Component (see [6.1](#snap-drop-zone)) tags also press it — the tag goes on exactly the part that should press (a tool's loop, not its handle). Tags are the same as a Snap Drop Zone's *Allowed Tags*. App from 2026-10-08 ([app version](#app-version)). |
| Hands Press | On (default): hands press it. Off: only *Trigger Object Names* / *Trigger Tags* do — for sensors a tool must touch (a hot wire, a key slot), where a hand must not count. App from 2026-10-08. |
| Haptics | Vibrate the pressing hand's controller. |
| Active When On / Active When Off | *Toggle/Hold*: objects that are active while the button is On / Off — kept for everyone and late joiners. Replaces `SetActive` calls in the events. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Clicked | on release — the normal "click", in every mode (*Hold* too: when the press ends normally) | moment | every device |
| On Press Started | the moment it is pressed | moment | every device |
| On Press Cancelled | a press ended without a click: the button was hidden, Set Interactable false, reset or its role taken away while held, or the person pressing left — undo what On Press Started did | moment | every device |
| On Toggle On / On Toggle Off | *Toggle*: when the state changes, and once at start | state | every device |
| On Toggle On / On Toggle Off | *Hold*: on press / on release (On Toggle Off also once at start) | moment | every device |
| On Changed (bool) | *Toggle*: the new state (true = On), at the same moments as On Toggle On / Off — wire it straight to `GameObject.SetActive` or another component's `SetOn` / `SetAtDestination` (*Dynamic bool*) | state | every device |
| On Changed (bool) | *Hold*: the new state, at the same moments as On Toggle On / Off | moment | every device |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `Press()` | presses the button as if touched; pair with `Release()` | — | everyone (*Networked* off: this device) |
| `Release()` | ends a press started with `Press()` — a click | — | everyone (*Networked* off: this device) |
| `SetOn(bool)` | *Toggle* only: sets the state | set | everyone (*Networked* off: this device) |
| `ToggleState()` | *Toggle* only: flips the state | step | everyone (*Networked* off: this device) |
| `SetInteractable(bool)` | allows or forbids pressing; `false` also ends their running press, without a click | — | this person |

Readable: `IsOn`, `IsInteractable`.

**Multiplayer:** With *Networked* on, presses and the Toggle state are shared: all events run on every device and a
press counts once, so On Clicked may call anything. On Toggle On / Off of a Toggle are state events: they also run
at start and for late joiners — only set calls from them ([R4](#rules)). *Hold* stays on while anyone holds it and
turns off when the last person lets go, hides it, or leaves the session. With *Networked* off, all events run only
on the presser's device and the button's own state is not shared.

**Saving:** *Toggle* with *Networked* on and *Save With Session* on: the On/Off state. Never saved: presses and the
*Hold* state.


<a id="interactive-button-pitfalls"></a>**Pitfalls**
- Wire things that should stay visible to **Active When On / Off** or **On Toggle On / Off** of a Toggle, not to On Clicked (R5).
- Several buttons of which only one may be "on" (tabs, variants): use a **Synced Selector** ([§4.10](#synced-selector)), not Toggles that switch each other off.
- Step calls (`ToggleState()`, `SelectNext()`, `Add()` …) belong in **On Clicked**, never in On Toggle On / Off ([R4](#rules)).
  The Check tab warns.
- *Allowed Press Directions* restricted to *Front* on a button pressed from above refuses every press by hand (a
  mouse click still works, so it looks fine on desktop). Check which side the hand really comes from; the Check tab
  warns when the trigger is flat on top and *Up* is not allowed (`button-up-not-allowed`).
- *Hold* is not "press and hold to confirm": On Toggle On fires at the first touch, On Clicked at the release. For a
  destructive action (reset, give up, delete records) use a confirmation step — e.g. a Synced Selector "Reset?" →
  "Confirm", or a [Hold Action](#hold-action) that fires only after the button was held for 1.5 s — or place the
  button apart from the others.
- A Toggle switched by an object (a ball, a seesaw end) flips back at the next contact. For "triggered once, stays
  so" wire only On Toggle On to set calls (`Select(1)`, `MoveToDestination()`), not On Toggle Off back to the start
  state — or use Button mode and On Clicked.
- Several buttons that only the operator, or only during one step, may press: put an **Interaction Scope** on their
  parent ([§4.7](#interaction-scope)) instead of Set Interactable calls or a Badge Visibility — observers still see
  the buttons move. Its conditions and the button's own Allowed Roles / Set Interactable all apply.
- `Press()` / `Release()` do not check whether the button's object is active: a button below a switched-off object
  still clicks when an event calls them. To switch a button that events press, use `SetInteractable(false / true)`
  (from set events like a Synced Value's On Reached Min / On Left Min), not `SetActive`.
- Hands press unless *Hands Press* is off — *Trigger Object Names* and *Trigger Tags* only add objects. A sensor a
  tool or key must touch turns *Hands Press* off (app from 2026-10-08; an older app ignores the setting and hands still
  press). A relay only events press keeps its trigger small and inside the model, where no hand reaches it. It still
  needs a collider (Check `button-no-collider`).
- Tags work per collider: a Tag Component (see [6.1](#snap-drop-zone)) tags the colliders on its object and below it, until the
  next Tag Component further down, which replaces them for its branch. Put the tag on the part that should press (a
  group with the loop's trigger boxes), not on the root of a tool whose handle must not count. Use tag names with a
  prefix (`hotwire-ring`, not `ring`): tags are global in the location.
- A key pressing a sensor is judged by *Allowed Press Directions* like a hand: a sensor that only takes *Down* ignores
  a key slid in from the side. A key (or a sensor) switched on while they already overlap also presses, judged from
  the sensor's centre to the key's centre; *Set Interactable* on a sensor with the key inside does not press again.
- Two objects that each detect the other with their own sensor (the usual case between two placed models, which
  cannot reference each other) can disagree: one sensor fires, the other not (slid in from the side, a flickering
  contact, refilled while inside). Let one side show its key only while its own action runs and the other side react
  only to that key.

<a id="interactive-hinge"></a>

### 4.2 Interactive Hinge

**Use it for:** doors, flaps, lids, cabinet doors, fold-down tables — opened by hand, by a button, or both.

**Put it on:** an object placed **exactly at the hinge** (its pivot is the rotation point). The moving part
is its **children**. Angle 0 = the pose you built in the editor. The moving part needs a collider to be
grabbed (e.g. a handle); without one a box is added around it, with one every collider below the moving part is a
grab handle. *Min Angle* and *Max Angle* are hard stops unless *Endless* is on ([endless mode](#interactive-hinge-endless)),
and a part let go within 3° of *Closed Angle* snaps to it while *Snap To Closed* is on.

**Settings**

| Setting | Meaning |
|---|---|
| Axis | Local rotation axis: *Y* = vertical (door), *X* = horizontal (flap), *Z* = the third axis (a lid hinged at its front edge). |
| Min / Max Angle | Limits in degrees, e.g. 0…90, or −90…0 to open the other way. Ignored with *Endless* on. |
| Endless | On: no limits — a dial, a turntable, a valve wheel. *Min* / *Max Angle* are ignored, the angle counts on past 360° (two turns = 720, in `CurrentAngle`, On Angle Changed and the formula member *Angle*). Closed = standing at the Closed Angle on any turn; `Open()` turns half a turn away the short way, `Close()` / `ResetToStart()` go to the nearest turn ([details](#interactive-hinge-endless)). Off (default): hard stops. App from API level 6 ([app version](#app-version)): an older app keeps the hard stops. |
| Closed Angle | Angle that counts as closed; released near it, the part snaps shut (see *Snap To Closed*). |
| Snap To Closed | On (default): let go within 3° of the Closed Angle, the part snaps there. Off: it stays where it was let go — a dial with no rest position. App from API level 6 ([app version](#app-version)): an older app still snaps. |
| Open Threshold | Degrees away from closed from which it counts as open. While the part moves (held, swinging, followed live) it closes again only within half of it, so it does not flicker at the threshold; once it stands still, every device judges by the threshold alone, late joiners included ([changed 2026-11-24](#app-version)). |
| Locked | Cannot be moved by hand or by the Open/Close Button (Open/Close/SetAngle/Toggle from events still work). |
| Operated By | *Grab* (default): swung by hand. *Button*: the Open/Close Button opens/closes it, it cannot be grabbed. *Grab Or Button*: both. With *Button* and no Open/Close Button it moves only by `Open()` / `Close()` / `SetOpen()` / `Toggle()` from other events — e.g. lift doors wired to a stop's On Arrived / On Leaving. |
| Open/Close Button | An [Interactive Button](#interactive-button) (Button mode): a press opens it when closed, closes it when open — for everyone. With *Grab Or Button* put it off the moving part (wall switch), otherwise touching the handle to grab also presses it. |
| Swing Speed | Degrees per second for button, Open/Close/SetAngle/Toggle and the return — everyone sees the same swing. 0 = jumps. Default 90. |
| Return On Release | Off (default): the part stays where it was let go. On: as soon as nobody holds it — let go, or the grab ended by a lock, an Interaction Scope or a reset — it swings back to the Closed Angle at Swing Speed, for everyone: a lever or handle that returns by itself. Grabbing it again during the return takes it from where it is. |
| Momentum | On (default): after letting go it keeps swinging for a moment, like a real door. Off: it stops where it was let go. Not used with Return On Release. |
| Target | Optional moving part that cannot be a child (e.g. part of an imported model). |
| Voice Zone When Open / When Closed | Optional Voice Zones switched with the door ([§4.19](#voice-zone)). |
| Save With Session | On (default): the angle is kept in the workspace's saved state (see [§1](#saved-state)). |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Opened / On Closed | when the part becomes open / closed, and once at start | state | every device |
| On Open Changed (bool) | true on opening, false on closing, at the same moments as On Opened / On Closed (e.g. → Interactive Button `SetOn`, `GameObject.SetActive`) | state | every device |
| On Angle Changed (float) | the current angle, while it changes, and once at start | state (continuous) | every device |
| On Local Grabbed | this person took hold of the moving part | moment | one device (the holder's) |
| On Local Released | this person let go normally. Runs before Return On Release: a `Close()` / `SetAngle()` from here wins over the return and over the angle it was let go at | moment | one device (the holder's) |
| On Local Cancelled | this person's grab was ended by something else — lock, an Interaction Scope closing (*End When Not Usable*), reset, Operated By switched to *Button*, the hinge hidden — instead of On Local Released | moment | one device (the holder's) |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `Open()` | opens fully (to the limit farthest from the Closed Angle). *Endless*: half a turn away from the Closed Angle, the short way | set | everyone |
| `Close()` | closes (to the Closed Angle). *Endless*: to the nearest turn of it | set | everyone |
| `SetAngle(degrees)` | moves to this angle (*Endless*: exactly this number, turns included — 540 is one and a half turns) | set | everyone |
| `SetOpen(bool)` | open or closed by a true / false, e.g. from a button's On Changed | set | everyone |
| `Toggle()` | opens when closed, closes when open — from On Clicked, never from a state event ([R4](#rules)) | step | everyone |
| `SetLocked(bool)` | locks or unlocks moving it by hand and by the Open/Close Button | — | this person |

Readable: `CurrentAngle`, `IsOpen`, `IsHeldLocally`.

<a id="interactive-hinge-endless"></a>**Endless mode** (*Endless* on, App from API level 6, [app version](#app-version)).
The hinge has no limits and counts the angle on: one turn is 360, two turns 720, and the shared angle is that number, so
every device drives to the same one. *Open* and *closed* are judged by the nearest turn with the same *Open Threshold*
and the same hysteresis while it moves: the part is closed whenever it stands at the Closed Angle on any turn, open
otherwise; On Opened / On Closed, `IsOpen`, the Event Gate source *Open* of a hinge and the formula member *Open* follow.
`Open()` turns half a turn away from the Closed Angle, the short way. `Close()` and `ResetToStart()` go to the nearest
turn of the Closed Angle (a reset does not unwind the turns), `SetAngle(x)` goes to exactly x. A spin with *Momentum*
keeps turning and slows down like a real wheel; the rest snap (*Snap To Closed* on) happens once the part has calmed,
within 3° of the Closed Angle on any turn. *Snap To Closed* off: no snap at all, in an endless or a limited hinge. For
a number between 0 and 360 on a sign or an Animator, let a [Value Formula](#value-formula) read the hinge's *Angle* and
calculate `a % 360` (the remainder is floored, so it is never negative).

**Multiplayer:** Everyone sees the part move live while someone holds it; late joiners see the last angle. The angle
becomes the shared angle only when the holder lets go, so a person who joins during a hold sees the angle from before the
grab until the release. Two people holding the part at the same moment are not sorted out: each sees the part follow
their own hand, the others see it jump between both, and the angle of the last release stays. With
Return On Release the holder's device starts the return; everyone sees it swing back, late joiners see it closed. If the
holder leaves the session while they hold it, or the door is hidden on their device while they hold it, the angle they
moved it to is kept for everyone, late joiners included. A hinge
has no *Networked* setting: it is always shared. The Voice Zones of *Voice Zone When Open / When Closed* follow the
door on every device, also for late joiners. **What hidden does:** a disabled Interactive Hinge keeps following the
shared angle and puts the part there at once, fires no event meanwhile and reports On Opened / On Closed and the angle
once when it is shown again; a grab on this device ends (On Local Cancelled) and its angle is written.

**Saving:** with *Save With Session* on: the angle. Never saved: a lock set with `SetLocked`.

<a id="interactive-hinge-known-limits"></a>**Known limits.** No endless turning without *Endless*: *Min Angle* and
*Max Angle* are hard stops. Angles are reported as turns, not wrapped: a dial that turned twice reads 720, not 0. For a
constant spin without a hand on it let a [Synced Timer](#synced-timer) drive an Animator clip.


<a id="interactive-hinge-pitfalls"></a>**Pitfalls**
- The hinge object's pivot must be at the real hinge; otherwise the part swings around the wrong point.
- Mirrored objects (negative scale) turn the rotation direction around — swap Min/Max.
- Min and Max Angle are hard stops: limits beyond ±180°, or 360° or more apart, do not give a hinge that turns
  endlessly (the Check tab notes it, `hinge-limits-wrap`) — switch *Endless* on instead.
- *Return On Release* with *Endless* swings back to the nearest turn of the Closed Angle (it never unwinds the
  turns). A dial usually wants it off; a spring-loaded crank wants it on.
- A lever that should return after letting go: use **Return On Release**, not a reset of the station (a reset also
  puts back parts, timers and progress). Do not build it from On Local Released → `Close()` with a delay: the return
  setting also covers a grab ended by a lock or a scope, and grabbing again during the return.
- To allow opening only for some people or only in one phase, put the hinge below an **Interaction Scope**
  ([§4.7](#interaction-scope)): it blocks grabbing and the Open/Close Button for the others, who still see the door
  move. Open/Close/SetAngle from events still work.
- A hinge in a **placed model**: its handle is a grab handle of its own, every other collider picks up (and with a
  second hand scales) the model — see [the slide pitfall](#handle-in-placed-model).
- **A door is not a lock against pointing or listening.** A collider that is not on the *Ignore Raycast* layer stops
  the teleport beam, triggers included (why a Presence Zone with a mesh blocks it: [§4.18](#presence-zone); any other
  walk-in trigger on Default: Check `trigger-blocks-teleport`), so walls and a door leaf with a collider are hit, not
  passed. Walls dampen no voices: a closed door makes a conversation private only through a
  Voice Zone with *Private Room* (*Voice Zone When Closed*). An in-scene
  [teleporter](#teleport-destination) (pad outside, landing point inside) takes people into a closed room all the same.

<a id="interactive-slide"></a>

### 4.3 Interactive Slide

**Use it for:** drawers, sliding trays, height-adjustable tables, machine feeds, a sliding control that people move
along one straight line by hand.

**Put it on:** the **fixed guide** (an object that does not move with the part; its local axes give the direction).
The moving part is its **children** (or *Target*). Position 0 = the pose you built in the editor; it is also where a
reset brings it back.

```text
Station
└─ HeightSlide            ← Interactive Slide, Axis Y
   ├─ TableTop            ← moves along
   ├─ Fixtures
   └─ HeightHandle        ← its collider in Grab Colliders: only this starts the grab
```

**Important**
- Grab with the normal grab button, hold, slide, let go: the part stays where it was released. It never turns or
  moves sideways, it stops hard at Min and Max, it does not swing on after letting go. Pulling the hand sideways or
  turning the controller moves it only by the part of the motion along the axis.
- **One person at a time.** When two people grab at the same moment, exactly one gets it (any participant, not only
  the host); the other's hand lets go at once. When the holder leaves the session, it stays where it was and is free
  again.
- List the handle colliders in **Grab Colliders**. Other colliders of the moving part (a table top) keep their
  collision but do not grab, and objects below with their own interaction (buttons, slides, grabbables) keep it.
  Empty = the whole moving part is the handle (a box around it is added when it has no collider).
- Slides can sit on slides: a tray slide on a height table's top moves with the table. Its axis and position 0 are
  relative to the table top. While someone holds the tray and the table moves, the tray's grab ends (On Local
  Cancelled) and the tray keeps its position on the table.
- Units are the guide's local units (metres at scale 1). An evenly scaled guide scales the travel too; keep the guide
  Exception: *Keep Grab When Moved* on the tray keeps the grab, and the hand keeps pulling relative to the moved
  slide (a bow string while the other hand holds the bow).
  and its parents at an even, positive scale (Check `slide-scale-not-uniform`).
- Objects placed by a Grabbable Spawner and other RAUM placeholders below the moving part **do not ride along** —
  RAUM places them outside your hierarchy (Check `slide-moves-spawner`). Plain objects (models, texts, buttons, nested
  slides) and Snap Drop Zones do; the object snapped in a zone rides along only with the zone's *Carry Snapped Object*
  (Check `slide-snap-zone-not-carrying`).

**Settings**

| Setting | Meaning |
|---|---|
| Axis | Local axis the part slides along: *Z* = forward (drawer), *Y* = up (table), *X* = sideways. |
| Min / Max Position | Travel relative to the editor pose, in local units: Min 0 or below, Max 0 or above. Drawer pulled out 30 cm: 0 / 0.3. Table 10 cm down and up: −0.1 / 0.1. Only backwards: −0.2 / 0. |
| Target | Optional moving part that cannot be a child (e.g. part of an imported model); moved under the slide at runtime, keeping its placement. |
| Grab Colliders | The colliders that start a grab (handles), part of the moving part. Empty = the whole moving part. |
| Locked | Cannot be moved by hand by this person (`SetPosition` / `SetNormalized` from events still work). Local, not a permission for everyone. |
| Keep Grab When Moved | The grab continues while the slide itself moves (it sits on something carried: a bow string while the other hand holds the bow); the hand pulls relative to the moved slide. Off = the grab ends when the slide moves (On Local Cancelled). |
| Move Speed | Local units per second for `SetPosition`, `SetNormalized` and a reset — everyone sees the same motion. 0 = jumps. Default 0.25. Moving by hand is not limited. |
| Save With Session | On (default): the position is kept in the workspace's saved state (see [§1](#saved-state)). |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Position Changed (float) | the position in local units while it changes, and once at start | state (continuous) | every device |
| On Normalized Changed (float) | the position as 0 (Min) … 1 (Max), same moments | state (continuous) | every device |
| On At Min Changed (bool) | true when it reaches Min, false when it leaves it, and once at start. 1 mm tolerance; while it moves it leaves only beyond 2 mm (no flicker); at rest every device judges by the 1 mm, late joiners included | state | every device |
| On At Max Changed (bool) | the same for Max | state | every device |
| On Local Grabbed | this person took hold of it (after it was confirmed nobody else holds it) | moment | one device (the holder's) |
| On Local Released | this person let go normally | moment | one device (the holder's) |
| On Local Cancelled | this person's grab was ended by something else — reset, lock, an Interaction Scope closing (*End When Not Usable*), hidden, someone else took it, the slide itself was moved — instead of On Local Released | moment | one device (the holder's) |

Each grab ends with exactly one of On Local Released / On Local Cancelled. Late joiners and a restored session get the
state events, never the grab moments. Use the state events for displays and lamps; a reaction that writes shared
state (Record Store, Synced Value `Increment`) belongs on a moment event of the person who acted ([R4](#rules)).

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `SetPosition(position)` | moves to this position (clamped to Min…Max) at Move Speed; refused while someone holds it | set | everyone |
| `SetNormalized(0…1)` | moves to Min (0) … Max (1), e.g. up/down buttons with 0 and 1; refused while someone holds it | set | everyone |
| `SetLocked(bool)` | locks or unlocks moving it by hand; locking ends this person's grab | — | this person |

Readable: `CurrentPosition`, `NormalizedPosition`, `IsHeldLocally`. A [Reset Area](#reset-area) brings it back to
position 0 and ends a grab.

**Multiplayer:** Everyone sees the part move live while someone holds it; late joiners see the current position, also
while it is held still. Only one person can hold it; calls from events cannot move it while it is held. If the holder
leaves the session while they hold it, the part stays where they moved it and is free again for everyone. **What hidden
does:** a disabled Interactive Slide keeps following the shared position and puts the part there at once, fires no
event meanwhile and reports the position once when it is shown again; a grab on this device ends (On Local Cancelled)
with its position written.

**Saving:** with *Save With Session* on: the position. Never saved: who holds it, a lock set with `SetLocked`.


<a id="interactive-slide-pitfalls"></a>**Pitfalls**
- The guide must not be part of the moving part: put the slide on the fixed frame, not on the drawer itself.
- A handle collider on a button or grabbable starts both (Check `slide-grab-collider-interactive`).
- Mirrored or unevenly scaled guides change direction and travel (Check `slide-scale-not-uniform`).
- Two buttons that call `SetPosition` while someone holds the part do nothing — wait until it is released.
- To allow sliding only for some people or only in one phase, put the slide below an **Interaction Scope**
  ([§4.7](#interaction-scope)): it blocks grabbing for the others, who still see the part move. `SetPosition` /
  `SetNormalized` from events still work.
- <a id="handle-in-placed-model"></a>**A slide or hinge in a placed model** (a bow string, a lever on a tool) is a
  grab handle of its own inside the model. Every **other** collider of the model picks up the whole model, and a
  second hand on a model someone already holds **scales** it. So a hand that misses the handle, or reaches for a
  handle that is blocked (Interaction Scope, *Locked*), takes the model, and in the other hand of the person holding
  it, scales it. Put the model's colliders near the handle into [Ignore Grab Collider](#ignore-grab-collider), never
  the handle itself (a listed handle cannot be touched at all). Keep a handle grabbable where people reach for it
  and block its **effect** instead: e.g. a bow string is always drawable, and an Event Gate (arrow on the string)
  decides whether releasing it shoots.
  **Give the model's root a convex Mesh Collider** (its real grip, a readable mesh). While someone holds a placed model
  without physics, RAUM adds a helper collider: a copy of the root's Mesh Collider, or — without one — a trigger box
  over the **whole model**. That box reaches every handle, so the second hand touches the model and scales it even
  with everything listed in Ignore Grab Collider (the helper is not part of your prefab). A bow with a Box Collider grip
  scaled on every draw; with a Mesh Collider grip on its root it does not.
  A slide on a model that is **held** moves with the hand all the time, so give it *Keep Grab When Moved*, or its
  grab ends at once (a bow string could only be drawn while the bow lay on the table).

<a id="grabbable-spawner"></a>

### 4.4 Grabbable Spawner

**Use it for:** objects people pick up, move and hand to each other — phones, headphones, product samples.

**Put it on:** an empty object where the item should lie. Put your model (meshes, ideally with colliders)
underneath as **children**. At runtime the model moves into a grabbable RAUM object at exactly this spot.

**Important:**
- Its events run only on the device of the person holding the object. Call synced things from them (`Select(2)`,
  `SetOn(true)`, a Synced Animator value …): they reach everyone.
- **No lock: you can take an object out of someone's hand.** An object someone holds stays grabbable for everyone
  else. The last person to grab it takes it over: it leaves the first person's hand (their On Released fires), and
  everyone sees it in the new holder's hand, whose device moves (with *Physics*: simulates) it. On Grabbed fires
  again on the new holder's device, and On Held Changed stays true. Two grabs in the same moment: one of the two keeps
  it, the same one for everyone, the other's hand lets go. Wire actions that do no harm when repeated; for one person
  at a time use a Player Badge or a Presence Zone in front of the object.
  App from 2026-11-26 ([app version](#app-version)).
- The second, scaling hand never uses the object. With tracked hands a pinch near a UI panel also clicks it.

**Settings**

| Setting | Meaning |
|---|---|
| Allow Scaling | Scale the object with a second hand. |
| Target | Optional: a scene object elsewhere (moved in at runtime, keeps its placement relative to the spawner), an empty container that gets content later, or a prefab from your project (created at the spawner). |
| Physics | Off (default): the object stays where it is let go. *After First Grab*: it hangs at the spawner until the first person lets it go, then it falls, rolls, bounces and can be thrown (a ball, a die, a crate). *Always*: physics from the start, it drops onto whatever is below the spawner. Whoever holds it or moved it last simulates it, everyone else sees the result; a late joiner asks that person. Needs solid colliders on the model: a Mesh Collider is made convex (its mesh must be readable), a trigger is made solid; without any collider a box around the model is used. *Allow Scaling* is off with physics (a second hand would change mass and collider in flight). App from 2026-10-19 ([app version](#app-version)). |
| Max Fall Distance | With physics: when the object has fallen this far below the spawner (metres), it is put back at the spawner, as a Reset would (a ball that rolled off a terrace). 0 = only the location's bottom, 100 m down, catches it and sends it back. |
| Enable Use | Tools: the person holding it can use it with the trigger (index finger; a pinch with tracked hands) — the On Use Started / On Use Stopped events. Off by default. Grabbable Spawners — and so the Use action — exist in locations and add-ons only ([§3.3](#what-works-where)); a model placed from the media library (Spawnable Object) gets its Use through [Grab Events](#grab-events) with *Enable Use*. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Grabbed | the first hand picks the object up (a second, scaling hand does not fire it again) | moment | one device (the grabber's) |
| On Released | the last hand lets go — also when a reset takes it out of the hand or its parent is hidden | moment | one device (the holder's) |
| On Use Started | *Enable Use*: the holding hand presses the trigger (a new press — a trigger already held when use gets allowed does not count) | moment | one device (the holder's) |
| On Use Stopped | exactly once after On Use Started: trigger released, let go (comes before On Released), reset, hidden, or use switched off | moment | one device (the holder's) |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `ResetPosition()` | puts the object back at the spawner (original size); takes it out of a hand or snap zone first — fine from any event | set | everyone |
| `SetUseEnabled(bool)` | allows or forbids use (e.g. only while a workpiece is in place, from a Snap Zone Group); off ends a running use | — | this person |

Readable: `IsHeldLocally`, `IsUsingLocally` (this person's hand, not anyone's).

**Multiplayer:** Position (and size) while grabbed are shared; late joiners see where it currently is. With *Physics*,
the person holding it or the one who moved it last owns the simulation: a thrown ball flies on their device and
everyone else sees the same flight a moment later; when it comes to rest it stops for everyone; a reset (button, Reset
Area, *Max Fall Distance*) ends a flight and puts it back for everyone. RAUM's own catch zones below a location's floor
do the same: an object that falls out of the world comes back to its spawner like after a reset (also when your model
carries its own Tag Component), it is never removed. If the owner's app dies mid-flight, the host takes the object over
with its last known speed.
There is exactly one object per session, however many people join or leave. A spawner below an inactive object
(e.g. a chapter chosen with a Synced Selector) creates its object the first time that parent becomes active; while
the parent is hidden again, the object is hidden too — for everyone, also where someone left it.

**Saving:** — the position is never saved: every new session starts with the object at the spawner.

<a id="grabbable-spawner-known-limits"></a>**Known limits.** Physics is per object and decided by one device at a time: two physics
objects of two people meet differently on each device ([What the SDK does not do](#what-the-sdk-does-not-do)); a
collision is no shared moment, so count hits with a [Hit Source](#hit-source) on the object and a Hit Target, never with
a collider of your own. A physics object below a moving part (Ride Area, Synced Mover, Synced Animator) is not carried
along and stops in the air where it came to rest; keep physics objects on still ground. Without *Physics* the object
has none: it stays where it is let go.

<a id="grabbable-spawner-parts"></a>**Parts from a CAD or agency model.** A machine exported as one GLB cannot be taken
apart in RAUM. Ask the designer for: every part people grab as its own node (its own mesh, named, with the pivot where it
is held or where it goes in), the machine body without those parts, metres and Y up, GLB or FBX ([R9](#rules)), and a
triangle budget that fits the platform. Each part then sits under its own Grabbable Spawner with a collider and a Tag
Component, its place is a [Snap Drop Zone](#snap-drop-zone) with that tag in *Allowed Tags*, and the order is a
[Step Sequence](#step-sequence).


<a id="grabbable-spawner-pitfalls"></a>**Pitfalls**
- Every new session starts with the object back at the spawner.
- Without colliders a box around the model is used for grabbing.
- *Physics* Off: the object stays where it is let go — it does not fall, roll or get thrown. A Rigidbody you add to the
  model yourself is **not** synced: every device simulates it on its own, so a crate on a seesaw or a rolling ball ends
  up in different places for different people. Use the spawner's *Physics* setting (one simulation, shared), or build
  the mechanic from synced parts — the part snaps into a Snap Drop Zone, whose On Snapped moves the seesaw with a
  Synced Mover, or a ball that rolls down a run as a Synced Animator clip started by a button.
- *Physics* on: a concave Mesh Collider becomes convex (a hollow bowl turns solid), a mesh that is not readable keeps
  only the box around the model (Check: `grab-physics-mesh-unreadable`); a model made of triggers only gets a solid box
  (`grab-physics-no-solid-collider`). A thrown object that leaves the location falls 100 m and comes back to the
  spawner; set *Max Fall Distance* for a quicker return.
- Objects that only the person at the station, or only during one step, may pick up: put the spawner below an
  **Interaction Scope** ([§4.7](#interaction-scope)). The others see the object being moved but cannot take it.

<a id="grab-events"></a>

### 4.5 Grab Events

**Use it for:** reacting when people pick up or use a **Spawnable Object** — a model people place from the media
library is grabbable by itself, so it has no [Grabbable Spawner](#grabbable-spawner) and no grab events of its own: a
lamp that lights while someone holds it, a scanner that beeps on the trigger, a counter of how often a sample was
picked up.

**Put it on:** the root of your model (the object that becomes the Spawnable Object). In RAUM it finds the grabbable
item it is placed in (a door or drawer it sits in does not count). Below a Grabbable Spawner it works too, but the
spawner's own events and *Enable Use* are the simpler choice there.

**Settings**

| Setting | Meaning |
|---|---|
| Enable Use | Tools: the person holding it can use it with the trigger (index finger; a pinch with tracked hands) — the On Use Started / On Use Stopped events. Off by default. Below a Grabbable Spawner the spawner's *Enable Use* decides. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Grabbed | the first hand picks the object up (a second, scaling hand does not fire it again) | moment | one device (the grabber's) |
| On Released | the last hand lets go — also when a reset or a snap zone takes it out of the hand, or it is hidden | moment | one device (the holder's) |
| On Use Started | *Enable Use*: the holding hand presses the trigger (a new press) | moment | one device (the holder's) |
| On Use Stopped | exactly once after On Use Started: trigger released, let go (comes before On Released), hidden, or use switched off | moment | one device (the holder's) |
| On Held Changed (bool) | whether anyone holds the object — also false when the person holding it leaves the session or drops out (headset asleep, connection lost); once at start | state | every device |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `SetUseEnabled(bool)` | allows or forbids use (e.g. only while a workpiece is in place); off ends a running use | — | this person |

Readable: `IsHeld` (anyone), `IsHeldLocally`, `IsUsingLocally`.

**Multiplayer:** On Grabbed, On Released and the use events run only on the device of the person holding the object —
call synced things from them (a Synced Value `Add`, an Interactive Button `SetOn`) to reach everyone. On Held Changed
runs on every device, also for people joining later: wire set calls (`SetActive`, `SetOn`) to it. Each placed copy has
its own events and state.

**Saving:** — nothing of its own (where the placed object lies is saved by RAUM).


<a id="grab-events-pitfalls"></a>**Pitfalls**
- Taking an object out of someone's hand (there is no grab lock, see [Grabbable Spawner](#grabbable-spawner)) is a
  release for the first person and a grab for the second: On Released runs on the first device, On Grabbed on the
  second, *held by anyone* stays true. In an older app the first hand keeps the object on its own device, and On Held
  Changed reports false when either lets go ([app version](#app-version)).
- In the SDK project nothing happens in Play mode — the object becomes grabbable only in RAUM ([§1](#testing)).
- Throwing and falling: a placed model follows RAUM's own physics, switched on in its menu and shaped by a name
  suffix ([§4.6](#model-physics)) — not by this component.
- A local effect wired straight to On Use Started — a particle system's `Emit`, a sound, an Animator Set … helper —
  plays only for the person holding the object. Synced components (Synced Animator, Synced Value) reach everyone;
  for local effects use a networked relay button.
- In a location only a Grabbable Spawner makes an object grabbable: a Grab Events that is neither below one nor in its
  *Target* never fires, and the Check tab warns (`grab-events-no-item`). On the root of a placed model it needs no spawner.

<a id="model-physics"></a>

### 4.6 Physics and magnetic snap of a placed model (name suffixes)

A **Spawnable Object** (a model people place from the media library) can fall, roll and be thrown in RAUM, and it can
stick to floors, walls and other models when someone puts it there. Both come from **suffixes in the name of the
model's root object** — there is no component for either: `_PHYS…` picks the physics ([below](#model-physics-preset)),
`_SNAP…` the side that snaps ([magnetic snap](#model-snap)).

<a id="model-physics-preset"></a>

#### Physics preset (`_PHYS`)

How a placed model behaves — weight, bounce, friction, gravity — comes from a **physics preset**, chosen by the
`_PHYS` suffix.

- **Switching it on:** a placed object starts without physics. People switch it on in the object's menu (the physics
  button); then it falls, rolls and flies when thrown. The person who moved it last computes it, everyone else sees the
  same.
- **Choosing the behaviour:** add `_PHYS` + the preset code as one part of the root's name, separated by `_` — e.g.
  `08_bowling_ball_PHYS0O`. The code must match exactly (case matters). Without a suffix, switched-on physics uses
  RAUM's default settings.
- **No dot in the name:** everything from the last `.` on is cut before the suffix is looked for (`Ball v1.2_PHYS0O`
  loses its suffix).
- Locations and add-ons have no physics for grabbable objects ([Grabbable Spawner](#grabbable-spawner)).

| Behaviour | Presets (code — name) |
|---|---|
| Falls and rolls (gravity) | `PHYS3Q` Baseball, `PHYS1c` Basketball, `PHYSr4` Beachball, `PHYS5M` Boule jack, `PHYS6z` Bouleball, `PHYS0O` Bowling ball, `PHYSlT` Bowling pin, `PHYSwD` Dice, `PHYS7D` Flummi, `PHYSDD` Football, `PHYSD8` Frisbee, `PHYSz9` Golf ball, `PHYS99` Gymnastics ball, `PHYSpL` Handball, `PHYS2L` Medicine ball, `PHYSjB` Multi bounce, `PHYSoQ` Ping pong ball, `PHYSvd` Ring, `PHYSHI` Rugby ball, `PHYS12` Shuttlecock, `PHYSml` Small bounce, `PHYSL+` Tennis ball, `PHYSZT` Throw and stick, `PHYSk9` Volleyball, `PHYSnL` Just drop |
| Floats (no gravity) | `PHYSpC` Levitate, `PHYShe` Lift |
| Stays put, others bounce off it (a surface or tool) | `PHYSEf` Badminton racket, `PHYSQX` Baseball bat, `PHYS5i` Golf club, `PHYSF5` Ping pong racket, `PHYSef` Tennis racket, `PHYSr2` Dice cup, `PHYSxr` Game boards, `PHYS8f` Game figure, `PHYSpl` Ring aim, `PHYSIE` Concrete, `PHYSP3` Fabric, `PHYSGq` Glass, `PHYS7C` Grass and soil, `PHYSaD` Pebble, `PHYSRs` Sand, `PHYSW2` Steel, `PHYSOJ` Stone, `PHYS1o` Water, `PHYSEV` Wood, `PHYSV4` Passive hard rough, `PHYScD` Passive semi hard rough, `PHYSAr` Passive semi soft, `PHYSZJ` Passive soft fully absorbent, `PHYSXS` Passive slick, `PHYSZu` Passive reactive |

<a id="model-snap"></a>

#### Magnetic snap (`_SNAP`)

A placed model can **stick to the surface it is held against** — the floor, a table top, a wall, the ceiling, or
another placed model. Which side sticks is chosen by a `_SNAP` suffix: the model's local axis that points at the
surface.

| Suffix | The side that sticks | Typical use |
|---|---|---|
| `_SNAP-Y` | underside (the ray goes down) | anything that stands on floors and tables: lamps, boxes, figures, game pieces |
| `_SNAP+Y` | top | things hanging from ceilings or the underside of shelves |
| `_SNAP-Z` / `_SNAP+Z` | back / front | pictures, signs, hooks, pins on a wall |
| `_SNAP-X` / `_SNAP+X` | left / right side | a module that docks sideways to another |

- **Naming:** one `_`-separated part of the root's name, upper case, e.g. `pin_red_SNAP-Z` or
  `lamp_SNAP-Y_PHYSnL` (both suffixes together are fine). The same cleaning as for `_PHYS` applies (no dot in the
  name, nothing after a `(`).
- **How it feels:** while the model is held, a ray from the middle of that side looks for a surface. Closer than
  about 10 cm a snap ray appears; closer than about 5 cm the model snaps and its side sits on the surface (1 cm off). It
  comes loose again when the hand pulls it further than about 8 cm away. The surface may be tilted a lot (up to 120°
  between its normal and the side) — a `_SNAP-Y` lamp also sticks to a sloped roof.
- **What it snaps to:** any collider — the location, RAUM tools, and every other placed model (a placed model is
  always a surface for others), **trigger colliders included** (the snap ray does not skip triggers: a sensor button's
  trigger box in front of a pin catches the model before the pin does). Not to hands, not to itself, and not to objects
  that carry a [Tag Component](#helper-components) tag `Unsnappable` — put that tag on sensors and other trigger boxes
  near a snap target. There is no "allowed" filter: a `_SNAP-Z` pin sticks to any wall, not only to your board.
- **Shared and saved:** the snap is the same for everyone and comes back with the saved session. A snapped model
  moves with the surface it sits on (a model on a drawer rides along).
- **Without a suffix:** the model does not snap by itself. People can still switch **dynamic snapping** on in the
  object's menu (the magnet button, for all models at once): the side that snaps then follows the direction the hand
  pushes the model — push it against a wall and the facing side sticks. With a suffix, that side is the default and
  dynamic snapping may override it while it is on.
- **Physics:** a snapped model is at rest; with physics switched on it stays where it snapped until someone takes it.

**Reacting to a snap in your content:** the snap itself raises no SDK event. To know that model A sits on model B, give
B an [Interactive Button](#interactive-button) in *Hold* mode with *Trigger Object Names* = A's name under the spot
where A's side lands: On Toggle On / Off say "A is here / gone" for everyone, an [Event Gate](#event-gate) combines
several spots. For a place that
should accept only certain parts and report them, use a [Snap Drop Zone](#snap-drop-zone) instead — that is a zone with
tags and events; `_SNAP` is the model's own magnetism.

<a id="interaction-scope"></a>

### 4.7 Interaction Scope

**Use it for:** deciding who may *use* a group of controls, and when — without hiding them. The operator presses
the station's buttons, observers watch the same buttons move but cannot press them; the press tools can only be
picked up during the pressing step; the lid can only be opened by a presenter after the timer has run out.

**Put it on:** the parent of the controls it decides for. It covers every **Interactive Button**, **Interactive
Hinge** (grabbing it and its Open/Close Button), **Interactive Slide** (grabbing it) and **Grabbable Spawner**
(picking the object up) below it. Keep
the objects its conditions read (the Event Gate, Synced Selector, toggle button) *outside* it and always active.

The controls are usable only while **all** of these hold for the person on that device:

1. every entry in *Conditions* — the phase of your content, read from shared state;
2. the person has one of the *Allowed Roles*;
3. with *Badges* set: the person holds one of them (*Usable For* = Holders), or none of them (Everyone Else).

Several scopes above one control all apply (nested = AND). A control's own *Set Interactable(false)*, *Locked* /
*Set Locked(true)*, *Allowed Roles* still apply on top: nothing a scope does can unlock what the control itself
locked, and the other way round — there is no "the last call wins".

**Settings**

| Setting | Meaning |
|---|---|
| Conditions | List; all must hold. Each entry: *Kind* — *Event Gate Satisfied* (an [Event Gate](#event-gate) is satisfied), *Selector Option* (a [Synced Selector](#synced-selector) has *Option* selected; first = 0) *Button On* (an [Interactive Button](#interactive-button) in Toggle or Hold mode is On), *Sequence At Step* (a [Step Sequence](#step-sequence) is at *Step*; *Or Later*: at that step or later; step n = n steps done) or *Sequence Completed* (a Step Sequence is completed); fill the matching field (*Event Gate*, *Selector* + *Option*, *Button*, or *Sequence* + *Step* + *Or Later*). *Invert*: usable while the condition is **not** met (e.g. the controls lock once the gate is satisfied). *Reach*: *Shared* (default) — meant to be the same for everyone; *This Person* — may differ per person on purpose (a gate fed by On Grabbed or On Local Entered). Reach is a label for the Check tab only. A condition whose object is missing never holds. Empty list = no phase condition. |
| Allowed Roles | Roles that may use the controls. Use the [role presets](#roles). Default: everyone. |
| Badges | Optional. [Player Badges](#player-badge); holding any one of them counts. Empty = badges do not matter. |
| Usable For | *Holders* (default): only people with one of the badges. *Everyone Else*: only people with none of them. |
| End When Not Usable | On (default): when the controls stop being usable while this person presses a button or holds a part below, that ends — the press ends **without** a click (the button's On Press Cancelled runs), the object, door or slide is let go (a slide's On Local Cancelled runs). Off: what is running may finish (the click still counts, the object stays in the hand until let go); only new presses and grabs are blocked. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Usable / On Not Usable | the controls become usable / stop being usable for this person — once at start, then on every change | state | this device |
| On Usable Changed (bool) | true / false at the same moments | state | this device |

**Methods:** —

Readable: `IsUsable` — whether the controls are usable for the person on this device now.

**Multiplayer:** Decided on every device for its own person; the scope itself shares nothing. It blocks only this
person's **input** — hands, the mouse pointer and `Press()` calls on this device. What others do still reaches
everyone: an observer sees the operator's button go down, the door swing, the part move. Calls from events
(`Open()`, `SetAngle()`, `SetOn()`, `ResetPosition()`) are not blocked. *Shared* conditions read synced state
(a networked toggle, a networked selector, a gate fed by shared events), so they switch for everyone, also for people
joining later. Every device reads its own copy of that state, so the switch reaches the devices a moment apart, not
at the same instant. Roles and badges are per person by nature.

**Saving:** — nothing of its own. It follows the saved state of its conditions (toggle, selector, Fire Once gate). Badges
are never saved, so after a restored session a scope with a badge condition keeps the controls closed until the badge is
given again.


<a id="interaction-scope-pitfalls"></a>**Pitfalls**
- It blocks, it does not hide. To hide as well, add Role or Badge Visibility on the same parent — both apply.
- A toggle that opens the scope must not sit **below** it: once Off, nobody can switch it On again. The same with
  *Invert*: once On, nobody can switch it Off (the Check tab flags both as `scope-locks-itself`).
- A condition object that is inactive at start, below a *Deactivate Children* visibility or switched by Active When
  On/Off / Active When Selected has not started on some devices and reads its start value there (not satisfied,
  nothing selected, Off) — keep it always active, outside switched areas (`scope-condition-hidden`).
- A *Shared* condition that reads a one-device source (a button or selector with Networked off, a gate fed by On
  Grabbed or On Local Entered) makes the controls usable for different people at different times
  (`scope-condition-not-shared`). Fine when that is the plan — then set the condition's Reach to *This Person*.
- An Event Gate reports its first result one frame after it starts, so a scope behind it may report On Not Usable
  first and On Usable a frame later. Wire set calls only (R4).
- In RAUM outside a session (a location opened without joining) every role counts as allowed, and badges are held on
  this device only. In Unity's Play mode the scope does nothing ([Testing](#testing)).

<a id="synced-mover"></a>

### 4.8 Synced Mover

**Use it for:** moving an object between two poses — a drawer, a sliding door, a lifting display, a part moving
out for an exploded view. The motion plays for everyone; late joiners see it at its end position.

**Put it on:** the moving object (or reference it in *Target*). Its pose in the editor is **rest**.

**Settings**

| Setting | Meaning |
|---|---|
| Target | Object to move (empty = this object). |
| Destination | Optional marker object: destination = its position and rotation. |
| Position Offset / Rotation Offset | Without a marker: destination = rest + offset (parent's space, like the Inspector fields). |
| Scale Factor | Size at the destination relative to rest (1,1,1 = unchanged). |
| Duration / Easing | Seconds for the motion (0 = jump); *Ease Out* (fast start, gentle stop), *Linear* (constant speed), *Ease In Out* (gentle start and stop). |
| Start At Destination | Start the session at the destination. |
| Networked | On (default): shared. Off: each person on their own. |
| Save With Session | On (default, with *Networked* on): rest/destination is kept in the workspace's saved state (see [§1](#saved-state)). |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Reached Destination / On Reached Rest | on arrival, and once at start | state | every device |
| On At Destination Changed (bool) | true on arriving at the destination, false on arriving at rest, at the same moments | state | every device |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `MoveToDestination()` | moves to the destination — fine from any event | set | everyone (*Networked* off: this device) |
| `MoveToRest()` | moves back to rest — fine from any event | set | everyone (*Networked* off: this device) |
| `SetAtDestination(bool)` | true = destination, false = rest, e.g. from a button's On Changed | set | everyone (*Networked* off: this device) |
| `Toggle()` | moves to the other end — from On Clicked, never from a state event ([R4](#rules)) | step | everyone (*Networked* off: this device) |

Readable: `IsAtDestination` (true at or on the way to the destination).

**Multiplayer:** With *Networked* on, everyone sees the same motion at the same time and late joiners see the object
at its end position. With *Networked* off, each person moves their own copy. **What hidden does:** a disabled Synced Mover keeps
following the shared state and puts the object in its end pose at once, fires no event meanwhile and reports the
arrival once when it is shown again.

**Saving:** with *Networked* and *Save With Session* on: rest or destination. A motion still running comes back at
its end.


<a id="synced-mover-pitfalls"></a>**Pitfalls**
- Parts someone can also grab: use a Grabbable Spawner instead (grabbing and moving would fight).
- A Destination marker may be a child of the moving object — it is read once at start.
- It does not carry people: someone standing on a moving floor stays behind. For lifts and platforms use Ride Area ([§4.31](#ride-area)).

<a id="synced-animator"></a>

### 4.9 Synced Animator

**Use it for:** animations whose state everybody should see — a machine running, a product opening, a screen lifting.

**Put it on:** the object with the Animator (or reference it in *Animator*).

**Settings**

| Setting | Meaning |
|---|---|
| Animator | Animator to keep in sync (empty = the one on this object). |
| Parameters | Bool/Int/Float parameters to sync (empty = all). |
| Sync Layer Weights | Also sync layer weights. |
| Save With Session | On (default): parameter values are kept in the workspace's saved state (see [§1](#saved-state)). |

**Events:** —

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `SetTrigger(name)` | fires an Animator trigger (a moment: late joiners do not get it) — from On Clicked, never from a state event ([R4](#rules)) | step | everyone |

**Multiplayer:** Whoever changes a parameter (e.g. via Animator Set Bool) shares it; late joiners get the current
values. A Synced Animator has no *Networked* setting: it is always shared. **What hidden does:** a disabled Synced
Animator writes nothing; it keeps the shared values it receives meanwhile and puts them back into the Animator when it
is shown again, so an Animator that forgot its parameters never publishes its defaults.

**Saving:** with *Save With Session* on: the synced parameter values (and layer weights with *Sync Layer Weights*).
Never saved: triggers.


<a id="synced-animator-pitfalls"></a>**Pitfalls**
- Fire triggers only through `SetTrigger` of the Synced Animator (a trigger set on the Animator directly is not
  shared), and only from On Clicked ([R4](#rules)).
- With no Animator (none in *Animator*, none on the object) nothing is synced; the Check tab warns
  (`animator-no-animator`).

<a id="synced-selector"></a>

### 4.10 Synced Selector

**Use it for:** choosing one of several options — seat variants, colors/materials, tabs of an info panel, the step
of a tutorial. Exactly one option (or none) is selected, for everyone.

**Put it on:** any object that stays active (e.g. the parent of your buttons). Add one entry per option.

**Settings**

| Setting | Meaning |
|---|---|
| Options | One entry per choice: *Label* (your note), *Button* (optional Interactive Button in **Button** mode that selects it), *Active When Selected* (objects shown only while selected), *Include In Random* (SelectRandom may pick it; default on), *On Selected* / *On Deselected* events. |
| Start Selection | Option selected at session start (0 = first, −1 = none). |
| Press Again To Deselect | Pressing the selected option's button again selects nothing. |
| Networked | On (default): one selection for everyone. Off: each person chooses for themselves. |
| Save With Session | On (default, with *Networked* on): the selection is kept in the workspace's saved state (see [§1](#saved-state)). |
| Min Interval | After a `SelectNext` / `SelectPrevious` / `SelectRandom` call, further such calls on the same device are ignored for this many seconds — for a touch area that one hand movement presses several times. 0 = off. It does not stop two people pressing at the same moment. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Selected (per option) | this option becomes selected, and once at start | state | every device |
| On Deselected (per option) | this option stops being selected, and once at start for every option that is not selected | state | every device |
| On Selection Changed (int) | the new index (−1 = none), on every change and once at start | state | every device |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `Select(index)` | selects this option (−1 = none) — fine from any event | set | everyone (*Networked* off: this device) |
| `Deselect()` | selects nothing — fine from any event | set | everyone (*Networked* off: this device) |
| `SelectNext()` | the next option (after the last: the first) | step | everyone (*Networked* off: this device) |
| `SelectPrevious()` | the previous option (before the first: the last) | step | everyone (*Networked* off: this device) |
| `SelectRandom()` | another option than the current one, among those with *Include In Random* | step | everyone (*Networked* off: this device) |

Call the step calls from a button's **On Clicked** (networked or not — a press counts once), never from a state
event ([R4](#rules)).

Readable: `SelectedIndex`.

**Multiplayer:** The selected index is shared and kept; late joiners see the selected option. With *Networked* off,
each device keeps its own selection and its events run only there.

**Saving:** with *Networked* and *Save With Session* on: the selected index.

<a id="synced-selector-known-limits"></a>**Known limits.** No "selection changed" moment exists: On Selected, On Deselected and On Selection Changed (int) are
state events and run again for late joiners. For a sound on every real change use a [Feedback](#feedback); its *Quiet
Seconds* swallow the start and join burst.


<a id="synced-selector-pitfalls"></a>**Pitfalls**
- Buttons listed in the options must be in **Button** mode — the selector keeps the state. You don't need their
  events for selecting.
- An object listed in several options stays visible while any of them is selected (use that for shared parts).
- Don't put the selector on an object that one of its options deactivates.
- A tour *sets* the step; when the order must be **checked**, use a [Step Sequence](#step-sequence).
- A sound when the choice changes: On Selection Changed (int) → a [Feedback](#feedback) `PlaySuccess()` (a function
  without parameters is listed under *Static Parameters*). It is a state event, but the Feedback is quiet for *Quiet
  Seconds* after start, join and reset, so late joiners hear nothing.

<a id="synced-value"></a>

### 4.11 Synced Value

**Use it for:** one number that is the same for everyone — a score, a counter of collected parts, a dimmer, a mood
from 0 to 1, a progress value. Buttons change it, its events drive lights, Animator values, music levels and texts.
With *Networked* off every person has their own number — for inputs that only the person sees (a self-assessment, a
local counter).

**Put it on:** any object (an empty one is fine); one component per value.

**Settings**

| Setting | Meaning |
|---|---|
| Start Value | Value at session start (and after Reset Value / a Reset Area). |
| Min / Max | Allowed range; Set Value and Add are clamped. |
| Step | How much Increment / Decrement change the value. |
| Integer | Whole numbers only (counters, scores). |
| Networked | On (default): one value for everyone. Off: every person has their own value — not shared, not saved (*Save With Session* does nothing). A button with *Networked* off changes only the value of the person who pressed; a *networked* button's `Add` / `Increment` changes every present person's own value. App from 2026-10-10 ([app version](#app-version)). |
| Save With Session | Keep the value in the workspace's saved state. On by default. |
| Smooth Seconds | Seconds over which a received change glides to the new value on this device (dimmers). 0 = jump (counters). |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Value Changed (float) · On Normalized Changed (float) · On Integer Changed (int) | the value, on every change, and once at start | state | every device |
| On Reached Max / On Left Max · On Reached Min / On Left Min | the value hits / leaves the range end; once at start | state | every device |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `SetValue(x)` | sets the value (clamped to Min..Max) | set | everyone |
| `SetNormalized(0..1)` | sets the value from 0 → 1 between Min and Max | set | everyone |
| `ResetValue()` | back to Start Value | set | everyone |
| `ResetToStart()` | the same as `ResetValue()` — named like on the other components a Reset Area resets ([which parts](#hasstate-and-resettostart)); [Keep On Reset](#keep-on-reset) does not apply to a direct call. App from API level 6 ([app version](#app-version)) | set | everyone |
| `Add(x)` | adds an amount (negative to subtract), clamped | step | everyone |
| `Increment()` / `Decrement()` | adds / subtracts Step | step | everyone |

Readable: `Value`, `Normalized`, `IsAtMax`, `IsAtMin`, `HasState` (this copy has reported its state yet — App from API level 6).

Set calls are fine from any event. Step calls belong in a button's **On Clicked** (Networked on or off — a networked
press counts once, for the person who pressed), never in a toggle or other state event (the Check tab warns).

**Multiplayer:** the value is shared state. A device sends at most a few changes per second (the last one always
arrives), so the value is for things that change on a press or a release — **not** for a control that must follow a
hand every frame; that is an Interactive Hinge (live). Wire the hinge's On Opened / On Closed or a release to
`SetValue` instead of every angle. With *Networked* off nothing is sent: late joiners start from *Start Value*, a
[Reset Area](#reset-area) resets everyone's own value, and the sources of an Event Gate or a
[Value Formula](#value-formula) on it are **this device only**. **What hidden does:** a disabled Synced Value keeps
following the shared value and fires no event meanwhile, reports its events once from the current value when it is
shown again, and a `SetValue` made while it is hidden is written at once.

**Saving:** With *Save With Session* on (default) the value is kept in the workspace's saved state; the next session
starts from it. Off: every session starts from *Start Value*. *Save With Session* has no effect with *Networked* off.


<a id="synced-value-pitfalls"></a>**Pitfalls**
- On Reached Max (and Min, Left Max / Min) is a **state**: a person who joins while the value is at Max gets it too,
  once, when they join. That suits a lamp or a door. For a one-time moment such as a "won" fanfare or a reward, wire
  On Reached Max → a [Fire Once](#event-gate) Event Gate `SetInputOn(0)` and On Left Max → `SetInputOff(0)`, then the
  fanfare from its On Satisfied: it fires once, when it happens, and not for late joiners.
- For calculations between values use a [Value Formula](#value-formula); to combine conditions an
  [Event Gate](#event-gate).
- `Increment()` from a toggle event (On Toggle On/Off) runs on every device and once for every late joiner:
  N people = N increments. On Clicked is safe.
- One number **per person** (votes, hit points)? A [Group Value](#group-value).
- Compare the teams or the people of a Group Value (who leads, a tie, a top 5)? A [Group Ranking](#group-ranking).
- With *Networked* off the value is per device. An older RAUM app does not know the field: there the value is **shared**
  ([which app version](#app-version)).

<a id="value-display"></a>

### 4.12 Value Display

**Use it for:** showing a [Synced Value](#synced-value) as text — a score, a counter, a percentage — or any whole or
decimal number an event hands over (people in a zone, finished attempts: `SetNumber`, *Value* left empty). For a Synced
Timer use the [Timer Display](#timer-display).

**Put it on:** any object, e.g. the sign that holds the TextMeshPro text. Several displays can show one value.

**Settings**

| Setting | Meaning |
|---|---|
| Value | The Synced Value to show. |
| Format | `0` whole number, `0.0` one decimal, `0.00` two, `0%` percent (with *Normalized* on), `00` at least two digits. |
| Prefix / Suffix | Text before and after the number, e.g. `Score: ` and ` pts`. |
| Normalized | Show where the value stands between Min and Max (0 → 1) instead of the value itself — use it with the `0%` format. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Text Changed (string) | the formatted text, whenever it changes, and once at start (with *Value* set). Wire it to your TextMeshPro/Text → `text` (under *Dynamic string*) | state | every device |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `SetNumber(float)` / `SetNumber(int)` | shows this number with the display's format, prefix and suffix, until the bound Synced Value changes next. Pick the one under *Dynamic float* or *Dynamic int*; leave *Value* empty when the display only shows such numbers | set | this device |

Readable: `Text`.

**Multiplayer:** It shows the shared value, so everyone and every late joiner sees the same text, as long as the
Synced Value is switched on in the scene on that device. A Synced Value whose object has never been active there (a hidden
chapter) is not started, and the display shows 0 until it is. `SetNumber` acts on
the calling device only; from a state event every device and every late joiner calls it, so everyone sees the same.

**Saving:** — (it keeps nothing itself; it shows the Synced Value, and the value is saved).


<a id="value-display-pitfalls"></a>**Pitfalls**
- Pick `text` under *Dynamic string*, not under *Static Parameters* — a static text never changes.
- Needs the TMP Essential Resources (see [§2](#quick-start)).
- A display with no *Value* and no event that calls `SetNumber` shows nothing; the Check tab warns
  (`value-display-no-feed`).

<a id="synced-timer"></a>

### 4.13 Synced Timer

**Use it for:** a countdown for a station ("60 seconds"), measuring how long a task takes, or an endless cycle that
drives an animation (a machine that runs continuously). Everyone sees the same time, also late joiners. To show the
time as text, add a [Timer Display](#timer-display).

**Put it on:** any object that stays active (e.g. the station's root).

**Settings**

| Setting | Meaning |
|---|---|
| Mode | *Countdown*: 0 → Duration, then *On Completed*. *Stopwatch*: counts up. *Loop*: repeats Duration forever. |
| Duration | Seconds. Countdown: its length. Loop: one cycle. Stopwatch: only scales *On Progress Changed*. |
| Auto Start | Runs by itself from session start (and again after a Reset Area reset). |
| Auto Reset | Countdown: when the time is up, the next run starts by itself where the last one ended — a round clock ("every 60 s"). *On Completed* and *On Started* fire once per run, people joining later see the current run; the state never reads Completed. Off (default): the countdown stops at Completed. App from API level 7 ([app version](#app-version)). |
| Networked | On (default): one timer for everyone. Off: each person has their own. |
| Save With Session | On (default): kept in the workspace's saved state — a running timer continues where it was when the session was saved; time without a session does not count. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Started | `StartTimer()`, `TogglePause()` (from Ready) or `Restart()` started a new run — with *Auto Reset* also every run that starts by itself. Not at session start with *Auto Start*; a Reset Area reset of an *Auto Start* timer does fire it | moment | every device |
| On Completed | Countdown reached its end — once per run (with *Auto Reset*: once per round) | moment | every device |
| On Elapsed Changed (float) | seconds so far — every frame while running, and once on every change | state | every device |
| On Remaining Changed (float) | Countdown: seconds left (otherwise 0). Same timing | state | every device |
| On Progress Changed (float) | 0 → 1: share of the countdown, position in the loop cycle, or stopwatch time / Duration. Same timing | state | every device |
| On State Changed (int) | Ready 0, Running 1, Paused 2, Completed 3 — on every change and once at start. Wire it to Synced Selector `Select` (one panel per state) or Animator Set Int | state | every device |
| On Done / On Not Done | a pair: *On Done* when the countdown is up (State Completed), *On Not Done* when a run starts or after a reset — on change and once at start, also for people joining later. Stopwatch and Loop never complete: *On Not Done* once at start, *On Done* never. E.g. a check mark. App from API level 6 ([app version](#app-version)) | state | every device |
| On Paused Changed (bool) | true while paused, false otherwise — on every change and once at start. E.g. for the look of a Pause/Resume button | state | every device |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `StartTimer()` | starts from 0 — only in state Ready (not started yet, or reset); while it runs, is **paused** or completed nothing happens (use `Resume()` to continue a paused timer). That makes it fine to call from every grab or a networked button | set | everyone |
| `Pause()` | stops counting and keeps the time; does nothing while the timer is not running (safe from a moment that may come before the start) | set | everyone |
| `Resume()` | continues a paused timer | set | everyone |
| `TogglePause()` | one button for pause and resume: pauses a running timer, continues a paused one, starts one that is Ready; a completed countdown stays completed — from On Clicked only (R4) | step | everyone |
| `ResetTimer()` | back to 0, not running (`StartTimer()` works again) | set | everyone |
| `Restart()` | starts again from 0, whatever the timer is doing — every call starts over, so it counts as a step call | step | everyone |
| `AddTime(seconds)` | Countdown: adds seconds to the time left — bonus seconds, also beyond the full *Duration* (the time left may then exceed it; *On Progress Changed* reads 0 until it is back in range); a negative number takes time away. Stopwatch and Loop: adds seconds to the time counted, never below 0. Only while the timer runs or is paused (Ready and Completed ignore it); the end moves on every call, so it is a step call: from On Clicked or an "On Local …" event, never from a state event. App from API level 7 ([app version](#app-version)) | step | everyone |
| `ResetToStart()` | back to the start state — what a [Reset Area](#reset-area) does: Ready, or running again with *Auto Start*. [Keep On Reset](#keep-on-reset) does not apply to a direct call. App from API level 6 ([app version](#app-version)) | set | everyone |

Readable: `IsRunning`, `State`, `ElapsedSeconds`, `RemainingSeconds`, `HasState` (this copy has reported its state yet — App from API level 6).

**Multiplayer:** Everyone sees the same time: the timer runs on a clock shared by the whole session, so late joiners
see the current time and no device runs ahead. The events with a value are state (use them for displays, Animator
values, fill bars); On Started and On Completed are moments that run on every device present — wire set calls to
them (`Select(4)`, `SetOn(true)`, R4). When two people act at the same moment, a `StartTimer()`, `Pause()` or
`Resume()` from a device that has not yet seen someone else's Reset or Restart is dropped, and that device then shows
the newer state. `ResetTimer()` and `Restart()` always take effect. With *Networked* off every person has their own
timer: the methods and events act on their device only. **What hidden does:** a disabled Synced Timer keeps following
the shared state, fires no event and no per-frame update meanwhile (a run that begins while it is hidden does not fire
*On Started*, a completion received meanwhile does not fire *On Completed*), and reports its state once when it is
shown again; a button that starts it from a device where it is hidden since loading still starts it for everyone.

**Saving:** With *Save With Session* on (default) the timer's state — Ready, running, paused or completed, and its
time — is kept in the workspace's saved state. A running timer continues from the time it had when the session was
saved; time without a session does not count. Off: every session starts from the editor values (*Auto Start*). A
timer with *Networked* off is never saved.


<a id="synced-timer-pitfalls"></a>**Pitfalls**
- The time is counted in seconds with up to ~0.1 s difference between devices right after a start.
- `Restart()` starts over on every call: wire it to On Clicked or a moment (e.g. a Record Store's On Attempt
  Started), not to a state event — those run again for every late joiner and would restart the timer for everyone.
- On Completed → `Restart()` is not a round clock: On Completed runs on every device, so every device restarts the
  timer and the last write wins — up to one restart per person per round. Use *Auto Reset* instead.
- With *Auto Reset* the state never reads Completed: an Event Gate *Completed* source stays off, *On Done* never fires.
  Use On Completed (a moment) or an *On Started* for "a new round began". A `Pause()` that reaches a round's last
  50 ms counts as that round's end: the next round starts (the pause is dropped), like a completion without Auto Reset.
- `AddTime()` is a step call: from On Clicked or an "On Local …" event. From a state event every device adds the time.
  Ready and Completed timers ignore it; a `Pause()` near the end still completes the run (SDK-70a) before any bonus.

<a id="timer-display"></a>

### 4.14 Timer Display

**Use it for:** showing a [Synced Timer](#synced-timer)'s time as text — time left at a station, the time a task
took, a clock on a machine.

**Put it on:** any object, e.g. the sign that holds the TextMeshPro text. Several displays can show one timer
(e.g. time left big, time taken small).

**Settings**

| Setting | Meaning |
|---|---|
| Timer | The Synced Timer to show. |
| Show | *Elapsed*: the time counted so far. *Remaining*: the countdown time left. |
| Format | *Minutes Seconds* (01:05), *Minutes Seconds Tenths* (01:05.3), *Seconds* (65), *Seconds Tenths* (65.3) or *Hours Minutes Seconds* (1:01:05). |
| Prefix / Suffix | Text before and after the time, e.g. `Time left: ` and ` min`. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Text Changed (string) | the formatted time, whenever it changes, and once at start (with *Timer* set). Wire it to your TextMeshPro/Text → `text` (under *Dynamic string*) | state | every device |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `SetSeconds(float)` | shows these seconds with the display's format, prefix and suffix, until the timer's own time changes next (with a running timer: at once). Use it with a *Dynamic float*, e.g. a Record Store's On Last Duration Changed; leave *Timer* empty or point it at a timer that is not running | set | this device |

Readable: `Text`.

**Multiplayer:** It shows the shared timer, so everyone and every late joiner sees the same time, as long as the
Synced Timer is switched on in the scene on that device. A timer whose object has never been active there (a hidden
chapter) is not started, and the display shows the start time (0 counting up, the full duration for the remaining time of a countdown) until it is. `SetSeconds` acts on
the calling device only; from a state event (On Last Duration Changed) every device and every late joiner calls it,
so everyone sees the same.

**Saving:** — (it keeps nothing itself; it shows the timer's time, and the timer is saved).


<a id="timer-display-pitfalls"></a>**Pitfalls**
- Remaining time rounds up: a countdown shows 0 only when it is over.
- Pick `text` under *Dynamic string*, not under *Static Parameters* — a static text never changes.
- Needs the TMP Essential Resources (see [§2](#quick-start)).
- In the editor the sign shows only what you typed into the text: the display writes the time when the location runs
  in RAUM. Type a start text (e.g. `05:00`) so the sign is not empty in the editor and in screenshots.
- A display with no *Timer* and no event that calls `SetSeconds` shows nothing; the Check tab warns
  (`timer-display-no-timer`).

<a id="hold-action"></a>

### 4.15 Hold Action

**Use it for:** "do it for N seconds" — drill for 5 s at the marked spot, hold the give-up button for 1.5 s, stand on
the platform for 3 s, keep the scanner on the label for 2 s. One component instead of a timer chain (a local timer for
the completion, a shared one for the display, Start / Resume / Pause and reset wiring). Everyone sees the progress;
the person who held it to the end gets On Completed — once.

**Put it on:** any object that stays active, e.g. the station's root or next to the button. Then pick the **Source**
— what the person does:

| Source | Counts while … | Set |
|---|---|---|
| Button | this person holds the [Interactive Button](#interactive-button) pressed (Hold or Button mode) | *Button* |
| Tool | this person uses the tool (trigger) — or holds it, with *Tool Needs Use* off; optionally only while the tool is inside a *Work Zone* | *Tool*: the [Grabbable Spawner](#grabbable-spawner)'s object, or the root of a model with [Grab Events](#grab-events) |
| Presence Zone | this person stands inside the [Presence Zone](#presence-zone) (after its *Min Dwell Seconds*) | *Presence Zone* |
| Calls | your events call `SetHolding(true)` / `SetHolding(false)` — e.g. from a slide's On Local Grabbed / On Local Released and On Local Cancelled, or a Presence Zone's On Local Entered / On Local Exited | — |

**Important:**
- **One person at a time.** The first person who starts holding owns the run; while they hold it, others who hold too
  wait (no takeover). When the owner lets go (or leaves the session), the run is free: the next person holding
  continues it (*Keep Progress*) or starts it from zero (*Start Over*) and becomes its owner.
- **On Completed runs only on the device of the person who held it to the end**, once per run — the place for a Record
  Store `Mark` / `Complete`, a Player Badge `TakeFromMe()`, a personal sound. What everyone should see goes through the
  state events (On Done, On State Changed, On Progress Changed).
- **Work Zone** = a [Spawner_SnapDropZone](#snap-drop-zone) used as a work area: *Snap Enabled* off, *Report While
  Snap Off* on, *Allowed Tags* = the tool's tag, its box small and where the tool tip has to be. The time counts only
  while the tool is held inside the box; moving out interrupts.
- After **Done** — and after a **reset** — whoever still holds must let go first; a run never restarts by itself.

**Settings**

| Setting | Meaning |
|---|---|
| Source | *Button*, *Tool*, *Presence Zone* or *Calls* (table above). |
| Button | Source Button: the Interactive Button to hold. Hold or Button mode; a Toggle flips on every press (the Check tab warns). |
| Tool | Source Tool: the Grabbable Spawner's object, or the root of a model with Grab Events. |
| Tool Needs Use | Source Tool. On (default): counts while the tool is used (trigger — switch *Enable Use* on at the tool). Off: counts while it is held. |
| Work Zone | Source Tool, optional: a Snap Drop Zone as work area (see *Important*). Empty = anywhere. |
| Presence Zone | Source Presence Zone: the zone to stand in. |
| Required Seconds | How long the person has to hold. Default 3. |
| When Interrupted | Letting go before the time is reached. *Keep Progress* (default): the time held so far stays; the next hold continues. *Start Over*: the next hold starts from zero. |
| Repeatable | After Done, the next hold starts a new run from zero (let go first). Off (default): stays Done until `ResetAction()` or a Reset Area. |
| Networked | On (default): one action for everyone — everyone sees the progress, one person at a time. Off: each person has their own (e.g. a personal give-up button). |
| Save With Session | On: Done and the progress are kept in the workspace's saved state; a run going on at a save comes back *Interrupted*. Off (default): every session starts Waiting — a hold is usually a step of an attempt, and attempts do not survive a save either. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Progress Changed (float) | 0 → 1: share of the required time held so far — every frame while someone holds, and once on every change | state | every device |
| On Remaining Changed (float) | seconds still to hold — same timing; e.g. → Timer Display `SetSeconds` | state | every device |
| On State Changed (int) | Waiting 0, Running 1, Interrupted 2, Done 3 — on every change and once at start. Wire it to Synced Selector `Select` (one panel per state) | state | every device |
| On Done / On Not Done | the required time was reached / not (any more: reset, a new run) — on change, and once at start. E.g. an Event Gate input pair, a check mark | state | every device |
| On Started | someone began holding: a new run, or continuing an interrupted one | moment | every device (shared calls: the holder's only) |
| On Interrupted | the person let go, left the work zone or the session before the time was reached | moment | every device (shared calls: the writer's only) |
| On Completed | the required time was reached — once per run | moment | one device (the person who held it to the end) |

*Shared calls: the holder's / writer's only* — every device runs these moments (a sound, a lamp), but a synced component
called from them (a Synced Selector `Select`, a Synced Timer `Pause()`) changes once: from the device that made the
change (the person holding; for a person who left, one of the others). Late joiners get only the state events.

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `ResetAction()` | back to Waiting, no progress; a person still holding has to let go and start again (also done by a Reset Area) | set | everyone |
| `ResetToStart()` | the same as `ResetAction()` — named like on the other components a Reset Area resets ([which parts](#hasstate-and-resettostart)). App from API level 6 ([app version](#app-version)) | set | everyone |
| `SetHolding(bool)` | Source Calls: this person starts (true) / stops (false) holding. From a networked button's events only the presser's call counts | set | this person |
| `SetAllowed(bool)` | allows / forbids holding on this device, e.g. only while the work piece is clamped (an Event Gate's On Satisfied / On Unsatisfied). Forbidding interrupts this person's run; allowing again continues while they still hold | set | this device |

Readable: `State`, `Progress`, `IsDone`, `IsRunning`, `IsLocalRunning` (this person holds the running run), `IsAllowed`,
`HasState` (this copy has its state: its own at start, the room's for a person joining later — App from API level 6
([app version](#app-version))).

**As a source (App from API level 6, [app version](#app-version)):** a Hold Action is an Event Gate and Value Formula
source — no On Done / On Not Done wiring. An [Event Gate](#event-gate) input follows *Done* (the required time was
reached) or *Running* (someone holds it and the time counts); a [Value Formula](#value-formula) row reads *Done* (0/1),
*Running* (0/1) or *Progress* (0-1, the share of the required time held; it changes every frame while someone holds,
so a formula text from it wants *Round Digits* 0). They are shared when *Networked* is on (everyone computes the same
state and progress from the shared run) and this device's own with *Networked* off. A gate or formula waits for
`HasState` before it reads the Hold Action. *Running* is the shared run (whoever holds it), not *this person holds
it* — for the person's own hold read `IsLocalRunning`.

**Multiplayer:** the state and the progress are the same for everyone and for late joiners: the start time and the time
held so far are shared, and every device counts the running time itself on the session's shared clock — nothing is
sent while someone holds. Exactly one person owns a run; their device alone ends it (Interrupted) or completes it
(Done). A reset or `ResetAction()` from anyone wins over a run going on: the owner's completion arriving after it is
dropped and nothing completes. If the owner loses the connection or leaves, the run is interrupted for everyone and
free for the next person: their last, unfinished hold does not count (nobody knows when they stopped — the time held
before it stays with *Keep Progress*), and at least half a second is left to hold. With *Networked* off each person has their own action:
the events and methods act on their device only.

**Saving:** With *Save With Session* on, Done and the time held so far are kept in the workspace's saved state; a run
going on when the workspace is saved comes back *Interrupted*. Off (default): every session starts Waiting.


<a id="hold-action-pitfalls"></a>**Pitfalls**
- On Completed runs on **one** device: what everyone should see (a panel, the next step) belongs on On Done or On
  State Changed, not on On Completed.
- A Work Zone without Allowed Tags reports any object held into it — a part in the other hand counts as "the tool is
  there". Give the tool a Tag Component and list its tag (the Check tab reminds you).
- A Work Zone with Snap Enabled on catches the tool: it snaps in and leaves the hand, which ends the use. Snap Enabled
  off, Report While Snap Off on (the Check tab warns).
- Tool Needs Use on with *Enable Use* off at the tool never counts — switch Enable Use on, or Tool Needs Use off.
- On Progress Changed runs every frame while someone holds: wire it to displays (Animator floats with Animation
  Duration 0, fill amounts), never to step calls ([R4](#rules)).
- Source Calls: call `SetHolding` from local events (On Local Entered, a slide's On Local Grabbed / On Local
  Released and On Local Cancelled) or a button's press events (On Press Started / On Clicked — only the presser's call counts). From a state
  event every device calls it and everyone "holds" at once.

<a id="event-gate"></a>

### 4.16 Event Gate

**Use it for:** combining conditions — "all three parts placed AND the lid closed", "any of the doors open", "at least
two of the four stations ready", "the operator is at the station and no attempt is running".

**Put it on:** any object. For each input, drag the component whose state it follows into the input's **Source**
and pick the **State** (e.g. a [snap zone](#snap-drop-zone) → *Occupied*, a Player Badge → *Anyone holds it*): the
gate reads the state at start and follows every change by itself ([Sources](#event-gate-sources)). An input without a
source is set by wiring: a state event → `SetInputOn(i)`, the opposite state event → `SetInputOff(i)`.

**Settings**

| Setting | Meaning |
|---|---|
| Inputs | One box per input: its name (for your overview; index 0, 1, 2 … for `SetInputOn/Off`) and its optional source. *Add input* / *−* add and remove inputs. |
| Inputs → Source | Optional: the object whose state the input follows — Snap Drop Zone, Snap Zone Group, Interactive Button, Synced Selector, Synced Value, Player Badge, Presence Zone, Record Store, Grab Events, Interactive Hinge, Synced Timer, Step Sequence, Group Value, Hit Target, Group Ranking, Value Formula, Hold Action, Ride Area, Synced Delay (the last three from API level 6, [app version](#app-version)). Drag the object; if it has several of these components, drag the component itself. Empty = the input is set by `SetInputOn/Off`. |
| Inputs → State | Which state of the source turns the input on (the list shows only the states of that component, see the [table](#event-gate-sources)). |
| Inputs → Option / Limit / People | Only for *Option is selected* (the option, −1 = nothing selected), *Value at least / at most* (the limit), *At least N people inside* (N), a Step Sequence's *At step N or later* (the step; n = n steps done) and a Group Value's *Average / Sum at least*, *This person's value at least* (the limit) and *At least N people counted / at the threshold* (N), a Hit Target's *Hit at least N times* (N), a Value Formula's *Formula value is at least / at most* (the limit), and a Group Ranking's *Leader is team N* (the *Team* number, 0 = no leader) and *Top value at least* (the limit), and a Ride Area's *Stands at stop N* (the *Stop*, 0 = first). |
| Inputs → Invert | The input is on while the state is **not** true — the zone is empty, nobody holds the badge, no attempt is running. |
| Mode | *All Of*: every input on. *Any Of*: at least one. *At Least*: Required Count or more. |
| Required Count | *At Least*: how many inputs must be on. |
| Fire Once | Fire On Satisfied only the first time in the session (also not again for late joiners) and stay satisfied until `ResetGate()` or a Reset Area. After an *Ordered Reset* with the inputs still met, it fires again only once they have dropped and are met again. |
| Save With Session | *Fire Once*: remember "already fired" in the workspace's saved state. |

Below each source the Inspector says whether it is **shared** (the same on every device) or **this device only**.

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Satisfied | without *Fire Once*: the gate becomes satisfied, and once at start if it is (like On Toggle On) | state | every device |
| On Unsatisfied | without *Fire Once*: the gate stops being satisfied, and once at start if it is not. Never with *Fire Once* | state | every device |
| On Satisfied | with *Fire Once*: only the first time in the session, at the moment it happens — not again for late joiners | moment | every device (shared calls: the writer's only) |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `SetInputOn(index)` | turns input *index* on (first = 0) — wire a state event, e.g. On Toggle On. Ignored for an input with a Source | set | this device |
| `SetInputOff(index)` | turns input *index* off — wire the matching state event, e.g. On Toggle Off. Ignored for an input with a Source | set | this device |
| `ResetGate()` | *Fire Once*: allows firing again — fires at once if the inputs are met. A Reset Area does it too (with *Ordered Reset*: waits for the inputs to drop first). No effect without *Fire Once* | set | everyone |
| `ResetToStart()` | the same as `ResetGate()` — named like on the other components a Reset Area resets ([which parts](#hasstate-and-resettostart)). App from API level 6 ([app version](#app-version)) | set | everyone |

Readable: `IsSatisfied`, `ActiveCount`, `GetInput(index)`, `GetSource(index)` (null = no source), `HasState` (the gate has
reported its first result on this device — App from API level 6, [app version](#app-version)).

<a id="event-gate-sources"></a>

#### Sources

| Source component | State | Input is on while … | Shared? |
|---|---|---|---|
| [Snap Drop Zone](#snap-drop-zone) | Occupied | an object is snapped in (with *Accept Wrong Parts*: a right part) | shared |
| Snap Drop Zone | Holds a wrong part (Accept Wrong Parts) | *Accept Wrong Parts*: a wrong part is snapped in ([refuse or accept](#snap-drop-zone-wrong-parts)) | shared |
| [Snap Zone Group](#snap-zone-group) | All zones occupied | every zone of the group is occupied | shared |
| Snap Zone Group | Required Count reached | at least the group's *Required Count* zones are occupied | shared |
| [Interactive Button](#interactive-button) | On (Toggle / Hold) | the button is on. Not in *Button* mode (no state). *Hold*: late joiners see it off until the next press | shared — this device only with *Networked* off |
| [Synced Selector](#synced-selector) | Option is selected | the chosen option is selected (−1: nothing is selected) | shared — this device only with *Networked* off |
| [Synced Value](#synced-value) | Value at least / Value at most | the value is the *Limit* or more / or less (with *Smooth Seconds* it follows the glide on each device) | shared — this device only with *Networked* off |
| [Player Badge](#player-badge) | Anyone holds it | at least one person holds the badge | shared |
| Player Badge | This person holds it | **this person** holds the badge | **this device only** |
| [Presence Zone](#presence-zone) | At least N people inside | the zone's count is N or more | shared |
| Presence Zone | This person is inside | **this person** is inside (after Min Dwell Seconds) | **this device only** |
| [Record Store](#record-store) | An attempt is running | an attempt is open (One Per Person: at least one) | shared |
| Record Store | This person's attempt is running | **this person** has a running attempt | **this device only** |
| [Grab Events](#grab-events) | Anyone holds it | anyone holds the object | shared |
| Grab Events | This person holds it | **this person** holds the object | **this device only** |
| [Interactive Hinge](#interactive-hinge) | Open | the part is open (beyond its *Open Threshold*) | shared |
| [Synced Timer](#synced-timer) | Completed | the countdown has reached its end (Countdown only) | shared — this device only with *Networked* off |
| Synced Timer | Running | the timer runs (not ready, paused or completed) | shared — this device only with *Networked* off |
| [Step Sequence](#step-sequence) | At step N or later | N steps are done (N = the number of steps: completed) | shared — this device only with *Networked* off |
| Step Sequence | Completed | every step is done | shared — this device only with *Networked* off |
| [Group Value](#group-value) | Average at least | someone counts and the average is the *Limit* or more | shared |
| Group Value | Sum at least | the sum of the counted values is the *Limit* or more | shared |
| Group Value | At least N people counted | N or more people count | shared |
| Group Value | At least N people at the threshold | N or more counted people are at *Count Threshold* or above | shared |
| Group Value | Everyone counted at the threshold | everyone counted is at *Count Threshold* or above (and someone counts) | shared |
| Group Value | This person's value at least | **this person's** own value is the *Limit* or more | **this device only** |
| Group Value | This person's value is counted | **this person's** own value counts (e.g. they voted) | **this device only** |
| [Hit Target](#hit-target) | Hit at least N times | the target has taken N hits or more from all shooters since the last reset (N below 1 counts as 1) | shared |
| [Value Formula](#value-formula) | Formula value is at least / Formula value is at most | the formula's value is the *Limit* or more / or less (with the formula's *Compare Tolerance*); **off while the formula has an error or no value yet — also with *Invert*** | shared when all its sources are; otherwise this device only |
| [Group Ranking](#group-ranking) | Leader is team N (0 = no leader) | the leading team is team N (the *Team* number; 0 = no leader: a tie or nothing ranked). *Persons*: 1 = one person leads alone | shared |
| Group Ranking | Top value at least | something is ranked and the value at place 1 is the *Limit* or more | shared |
| [Hold Action](#hold-action) | Done | the required time was reached (the Hold Action is Done). App from API level 6 ([app version](#app-version)) | shared — this device only with *Networked* off |
| Hold Action | Running | someone holds it and the time counts (the shared run, not only this person's hold). App from API level 6 ([app version](#app-version)) | shared — this device only with *Networked* off |
| [Ride Area](#ride-area) | Stands at stop N | the ride stands at stop N (0 = first) and is not moving or waiting to leave — off from the request on, until it arrived. Never on for a Ride Area that plays a clip (no stops: the Check tab warns). App from API level 6 ([app version](#app-version)) | shared — this device only with *Networked* off |
| Ride Area | Moving | a ride is under way — from the request, *Departure Delay* included, until it arrived — or the clip plays. App from API level 6 ([app version](#app-version)) | shared — this device only with *Networked* off |
| [Synced Delay](#synced-delay) | Waiting | the delay waits: started and the time is not up yet. Off when idle, cancelled or elapsed. App from API level 6 ([app version](#app-version)) | shared — this device only with *Networked* off |
| [Vote](#vote) | Closed | the vote is closed (by `Close()` or by its *Close When* rule): the counts are final. App from API level 7 ([app version](#app-version)) | shared |
| Vote | Option N leads alone | option *Number* (0 = the first) has the most votes and no other option has as many. Never while the vote is *Secret* and open. App from API level 7 | shared |
| Vote | This person has voted | **this person** has a vote in the current round. App from API level 7 | **this device only** |

- Every source state is a **state**: the gate gets it at start, after every change and for late joiners — it needs no
  wiring and cannot get out of balance like an On X / On Not X pair.
- **One writer per input:** an input with a source ignores `SetInputOn/Off`; the Check tab reports wiring to it.
- A source that is hidden (inactive) keeps the state it had; one that was never shown on this device counts as not on
  — also with *Invert* — until it is shown and has its state (Grab Events: nobody holds a hidden object, so "held"
  is off and *Invert* on). A Grab Events without a grabbable object above it counts as not held right away.
- The gate waits with its first report until a source that would turn its input on has reported its real state
  (e.g. a Synced Value of a placed object still waiting for the network) — at most 10 seconds.
- **A Value Formula as source** reads off while it has an error (also with *Invert*) and until it has reported its
  first value.
- **A Group Ranking's *Leader is team N*** with a team that does not exist (below 0, above the team count, or 2 or more
  with *Persons*) never turns on; the Inspector says so under the input.

**Multiplayer:** the gate decides on every device from its own inputs. It is the same for everyone only when **every
input is shared**: a shared source from the table, or a wired shared event (buttons with Networked on, timer,
selector, snap zones, Snap Zone Group, Presence Zone count). One *this device only* source ("this person holds the
badge", "this person is inside", a button with Networked off) or one wired one-device event (On Grabbed, On Use
Started, On Local Entered, Role Visibility) makes the result differ between people — right for something only this
person sees or does (show the operator's hint, enable their controls), wrong for shared things. The Inspector marks
each source, the Check tab reports both cases. **Late joiners:** with *Fire Once*, "already fired" is taken over from
the session and nothing fires for the late joiner. Without *Fire Once*, the late joiner's gate reports its first result as
soon as it has read its inputs, so On Satisfied or On Unsatisfied runs once on that device. **The host leaves:** the gate
does not depend on the host, with one exception: a *Fire Once* gate that was still waiting for its inputs to drop after an
*Ordered Reset* ends that wait at the new host if the inputs are not met. **Fire Once and shared calls:** every device
runs On Satisfied for its own lamps and sounds, but a synced component called from it (`Increment()`, `Mark()`,
`StartTimer()`) changes once: from the device of the person whose action completed the inputs, like a networked
button's On Clicked. A gate with a *this person* source runs it for each person (bridge 4). Exceptions: when a timer's
completion or a people count completes the inputs, every device acts; when two people complete the last inputs in the
same instant, the shared calls can be lost.

<a id="event-gate-fire-once-change"></a>**Changed 2026-11-24 — per-person calls from a *Fire Once* gate.** Until then a
*Fire Once* On Satisfied made every device call, so a `SetMine(1)` from it gave **every person present** their own
entry ("everyone gets the tick"). Now only the device of the person whose action completed the inputs makes calls into
synced components; for a per-person call that is that one person's entry. If every person should get something when
the gate fires, give the gate a *this person* input (bridge 4 in [§3.8](#how-the-parts-fit-together)) — then it decides
for each person on their own device — or let each person write their own entry from their own moment (On Clicked, an
"On Local …" event). Content built before 2026-11-24 that relies on the old way: check the Event Gates with *Fire Once*
and per-person calls on On Satisfied, and rebuild them with one of these two ways.

**Saving:** With *Fire Once* and *Save With Session* (on by default), "already fired" is kept in the workspace's
saved state: the next session does not fire again until `ResetGate()`. A gate that waits for its inputs to drop
after an *Ordered Reset* is saved with that wait: the next session waits too. The inputs are never saved — they come back
from their sources (or the state events wired to them). Without *Fire Once* the gate keeps nothing.


<a id="event-gate-pitfalls"></a>**Pitfalls**
- Use states as inputs, never clicks: a source is always a state; for wired inputs use state events (On Toggle On/Off,
  On Snapped/Unsnapped) — late joiners only get state events.
- A *this device only* source makes the gate differ between people; do not drive shared things (a Synced Timer
  `Pause()`, Record Store `Complete()`) from such a gate.
- An input with a source ignores `SetInputOn/Off`: remove old wiring when you give an input a source.
- A gate in a station that is reset: put it **below** the station's Reset Area and turn on *Ordered Reset* — the reset
  then fires nothing for its in-between states. A gate outside the area reports every step of the reset.
- Interactive Button in *Button* mode has no state — the *On* source needs Toggle or Hold.
- A Value Formula's gate sources use the formula's *rounded* value: with Round Digits 0 a result of 12.4 compares as 12.
- **First team to N**: per team an *All Of* gate with *Leader is team n* + *Top value at least N* and *Fire Once*, on a
  Reset Area with *Ordered Reset*. A tie at N is no winner until the next point.
- A step-by-step tour or training needs no gate: that is a **Synced Selector** (`SelectNext()`, `Select(i)`, each
  option's On Selected / On Deselected as "step entered / left"). An order that must be **checked** is a
  [Step Sequence](#step-sequence).

<a id="snap-zone-group"></a>

### 4.17 Snap Zone Group

**Use it for:** "all parts placed" in an assembly or sorting task — without counting On Snapped events yourself
(counting events goes wrong for late joiners: they receive the state of every zone once).

**Put it on:** the parent of the snap zones ([Spawner_SnapDropZone](#snap-drop-zone)) of one
task.

**Settings**

| Setting | Meaning |
|---|---|
| Zones | The snap zones of the group; empty = every snap zone below this object (also inactive ones). |
| Required Count | How many occupied zones count as done for On Required Reached / On Required Lost. 0 (default) = all zones. On All Occupied always means every zone. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Count Changed (int) | number of occupied zones — on every change, and once at start | state | every device |
| On All Occupied | every zone is occupied — on change, and once at start if so | state | every device |
| On Not All Occupied | not every zone is occupied (any more) — on change, and once at start if so | state | every device |
| On Required Reached / On Required Lost | at least *Required Count* zones are occupied / fewer again — on change, and once at start. With Required Count 0 they fire together with On All Occupied / On Not All Occupied | state | every device |

**Methods:** —

Readable: `OccupiedCount`, `AllOccupied`, `RequiredReached`.

**Multiplayer:** It has no state of its own: it reads the shared state of its zones. It shows the same for everyone
only while every zone of the group is shown on every device. A zone that is hidden on a device (Role Visibility, Debug
Visibility, a switched-off object) is not counted as empty there: it counts with the last state that device knew for it,
and a zone that device has never shown counts as empty. On that device the group can differ until the zone is shown
again. A late joiner gets the count once, after every zone has reported — not 0 first and then the count.

**Saving:** — (no state of its own; snap zone contents are never saved).


<a id="snap-zone-group-pitfalls"></a>**Pitfalls**
- Its events are state: they also run at start and for late joiners — wire things with a fixed result (R4).
- Zones below a hidden parent count as not occupied: put one group per chapter/variant.
- A zone with *Accept Wrong Parts* that holds a wrong part counts as **not** occupied (only a right part counts) — for
  "a wrong part is in" use the zone's On Snapped Wrong or the Event Gate state *Holds a wrong part (Accept Wrong Parts)*.

<a id="presence-zone"></a>

### 4.18 Presence Zone

**Use it for:** reacting to people in an area — start a demo when someone steps onto the stage, open a door when
three people are at the station, show a hint while nobody is there.

**Put it on:** an empty object with your own collider(s) (Box, Sphere, Capsule or convex Mesh Collider, *Is Trigger*
on); several colliders form one area. A person counts by where their **head** is. Never put it below a Role
Visibility (people would count differently). Keep visible parts (a floor marker) on a child: RAUM moves the pure
zone object to the *Ignore Raycast* layer so people can teleport into the zone — a mesh on the same object keeps it
on its layer, and the box blocks the teleport pointer.

**Settings**

| Setting | Meaning |
|---|---|
| Min Dwell Seconds | How long a person must stay inside before counting — people walking through do not. Default 1. |
| Required Count | On Count Reached fires at this many people or more, On Count Dropped below. Default 1. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Count Changed (int) | the number of people inside, on every change; once at start and when the zone is shown again | state | every device |
| On Count Reached / On Count Dropped | Required Count reached / no longer reached; once at start and when the zone is shown again | state | every device |
| On First Entered / On All Left | the first person enters an empty zone / the last one leaves | moment | every device |
| On Local Entered / On Local Exited | *this person* entered (after the dwell time) / left or the zone was hidden. At On Local Entered the *Count* does not include this person yet — it is the number of **others** (On Count Changed follows a moment later) | moment | this device |

**Methods:** —

Readable: `Count`, `IsAnyoneInside`, `IsLocalInside`.

**Multiplayer:** the count is the same for everyone and for late joiners. Someone who loses the connection stops
counting as soon as the room marks them as gone (a headset's connection timeout is about 10 s); when they come back
they count again like anyone who enters, and the count events fire again.

**Saving:** — (never saved: the count always starts from the people who are there).

<a id="presence-zone-known-limits"></a>**Known limits.** It counts people; it does not name them ([SDK-170](#what-the-sdk-does-not-do)). At On
Local Entered the count does not include the person who just entered: it is the number of others. A person counts only
after *Min Dwell Seconds*. Content that already reads the count at that moment depends on this, which is why it is
documented and not changed.


<a id="presence-zone-pitfalls"></a>**Pitfalls**
- On Count Changed / Reached / Dropped are state: they run again when the zone is shown again — wire things with a
  fixed result (R4/R5). Use On First Entered for one-off actions.
- On Local Entered/Exited run on one device only; calling shared things from them (a Synced Timer `Pause()`) acts for
  everyone, but every person entering does it.

<a id="voice-zone"></a>

### 4.19 Voice Zone

**Use it for:** deciding who hears whom — rooms, booths, stages, the whole location.

**Put it on:** an empty object; set the box with *Size* / *Center* (shown as a gizmo).

**Settings**

| Setting | Meaning |
|---|---|
| Size / Center | The zone box (local units). |
| Voice Group | Zones with the same Voice Group are one room (e.g. an L-shaped room from two boxes). Empty = a room of its own. |
| Start Active | Active at session start. |
| Priority | *Low*, *Normal*, *Medium* (default) or *High*. Where zones overlap, a listener inside both hears the higher one: while someone in the higher zone speaks, the voices of the lower zone are muted for them. *Normal* is like ordinary voice chat. Use Low for the location-wide zone, Medium for rooms, High for stages. |
| Private Room | Off (default): the zone wins only by Priority, and only while someone in it speaks — a person inside still hears the location-wide zone when the room is quiet, and people outside hear them. On: a person inside hears and is heard only by the people in this zone (and its Voice Group); every other zone, the location-wide one too, drops them. Like the breakout rooms of RAUM locations. Use it for meeting rooms. |
| Voice Levels | In which voice levels of the workspace the zone is used: *Whole Location*, *Floors Or Areas*, *Sectors* — default all three (*Everything*). Only for big locations: they describe themselves once per level, see [Voice Levels](#voice-levels). Rooms, door zones and stages keep all three. *Nothing* = never used (the Check reports it). |

**Events:** —

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `SetZoneActive(bool)` | switches the zone on or off — drive it from shared state ([R7](#rules)) | — | this person |

Readable: `IsZoneActive`.

**Multiplayer:** Nothing of its own is shared: every device decides from its own zones who hears whom. The zones are
the same for everyone as long as you switch them only from shared state — a door's *Voice Zone When Open / When
Closed* ([§4.2](#interactive-hinge)), a Toggle's On Toggle On / Off. Late joiners then get the zones that this
state says.

**Saving:** — nothing of its own. Zones switched by a door or a Toggle follow that component's saved state.


<a id="voice-zone-pitfalls"></a>**Pitfalls**
- Outside all zones nobody hears anybody ([R6](#rules)).
- Only a zone with *Private Room* on is a closed room for voices. Leave it off for open areas: outdoors, a lobby, a seating
  group, a stage.
- A room zone without *Private Room* is not private: everyone in it is also in the location-wide zone, so people
  outside hear them, and they hear the outside whenever nobody in the room speaks.
- A zone decides *who* hears whom, not how loud: inside it voices are spatial and fade with distance like in real
  life, silent at about 50 m. "Everyone hears everyone in the location" is one big Voice Zone. Do not add a Speak
  Aloud Zone for that ([§4.20](#speak-aloud-zone)). In a big location, give the workspace finer levels as well
  ([Voice Levels](#voice-levels)): with many people RAUM switches to *Sectors*, and one big zone would still put
  everyone into one channel (Check `voice-levels-suggested`).
- `SetZoneActive` from a button with *Networked* off switches the zone only for the person who pressed.
- *Voice Levels* need a RAUM app built after 15.10.2026; an older app uses every zone in every level. Keep the *Whole
  Location* set Priority Low, then an older app behaves like the level *Whole Location*.

<a id="voice-levels"></a>**Voice Levels — big locations**

A workspace runs one of three voice levels. An admin picks it in the workspace settings; RAUM also switches to
*Sectors* by itself when the workspace's features are switched off for many people (finer zones = fewer voices per
channel). RAUM's own big locations describe themselves three times, each time finer:

| Level (workspace setting) | Zones | Example (Scaramanga, 3 floors, 100 × 60 m) |
|---|---|---|
| *Whole Location* (Global) | one zone over everything, Priority Low | 1 box 100 × 35 × 60 m |
| *Floors Or Areas* (Levels, the app's default) | one zone per floor or area, as high as the floor | 3 boxes 80 × 5 × 60 m |
| *Sectors* | small cells, 10–20 m, one floor high, overlapping | about 60 cells, 4.8 m high |

Rooms, door zones and stages are not part of a level: keep *Voice Levels* at all three, they work the same in
every level.

*How overlap works.* Two people hear each other when they share at least one zone (or one Voice Group). A person
in two overlapping zones speaks into both and hears both. Sharing is not passed on: A and B share a zone, B and C
share another — A does not hear C. So overlap is how you join places:
- *Sectors:* let neighbouring cells overlap by half their size or more (Scaramanga: cells about 11 m, set 3–5 m apart). The
  people around you then change smoothly while you walk; without overlap a voice cuts off at a hidden line.
- *Stairs, ramps, a gallery:* add one zone over the stairs that reaches about 1 m into the floor below and the floor
  above, used in *Floors Or Areas* and *Sectors* (both ticked). People at the foot and at the top of the stairs then
  share it and talk across the floors; the rest of the two floors stays apart. A void or atrium that people look
  down into: one zone over the void and the edges of both floors.
- *Open areas:* cover them without gaps in every level — where a level has no zone, nobody hears anybody (Check
  `voice-level-gap` samples the places the *Whole Location* zones cover, 1.6 m above every floor).
- Do not stack a big zone and small cells in the same level: whoever is in the big one hears everyone in it.

*Test it offline (no app, also in the SDK project):* **RAUM/Voice Check** — pick a level and the door state, move
the *Speaker* and *Listener* points in the Scene view; the window says whether the listener hears the speaker and
through which zone, with Private Room and doors (open / closed as at start) applied. Priority, walls (they do not
dampen voices) and the fading after ~50 m are not part of it. The **Check** tab reports zones in no level, levels
without zones, gaps and oversized door zones. What people really hear needs headsets in RAUM — ask an admin to
switch the workspace's voice level for that test.

<a id="speak-aloud-zone"></a>

### 4.20 Speak Aloud Zone

**Use it for:** a stage, podium or lectern — whoever stands there is heard across the location, not only nearby.

**Put it on:** an **empty** object with your own **trigger collider(s)**: Box, Sphere, Capsule or convex Mesh
Collider, *Is Trigger* on. Several colliders on the object form one zone (e.g. stage plus steps). Colliders on child
objects do not count. At runtime RAUM changes this object's layer — keep renderers off this object.

**Settings**

| Setting | Meaning |
|---|---|
| Hearing Distance | How far (meters) the voices of people inside carry. Default 500. |
| Unmute On Enter | Switches the microphone of a person stepping in on (a presenter entering the stage). |
| Mute On Exit | Switches it off again when the person leaves (and is in no other Speak Aloud Zone). |

**Events:** —

**Methods:** —

**Multiplayer:** It works for everyone without extra wiring: every device sees who stands inside. *Unmute On Enter*
and *Mute On Exit* switch only the microphone of the person who steps in or out.

**Saving:** — (it keeps no state).


<a id="speak-aloud-zone-pitfalls"></a>**Pitfalls**
- Only for a stage, podium or lectern — a small area. Inside it voices carry *Hearing Distance* (500 m) instead of
  the normal ~50 m, so they hardly fade any more: over a whole location everybody sounds equally loud from
  everywhere and the voices lose their direction and distance. The Check warns above 100 m² (`speak-aloud-too-large`).
- It only changes how *far* a voice carries. Who hears whom at all is still decided by Voice Zones ([§4.19](#voice-zone)): the zone
  must lie inside a Voice Zone the listeners share (e.g. the location-wide zone).
- *Mute On Exit* also mutes people who only walked across the stage — leave it off where the stage is on a path.
- A solid (non-trigger) collider would block people; the Check tab reports it.

<a id="room-label"></a>

### 4.21 Room Label

**Use it for:** door signs and room names. The names and descriptions are kept in RAUM's location info, so they
can change (per location, e.g. renamed meeting rooms) without rebuilding your bundle.

**Put it on:** the sign object; wire its events to your TextMeshPro text.

**Settings**

| Setting | Meaning |
|---|---|
| Room Id | Id of the room in RAUM's location info (RAUM tells you the ids of your location's rooms). |
| Fallback Name | Shown until the location info is there, in the editor, or if RAUM has no room with this id. Empty = nothing. |

**Events** (each fires once at start with the fallback, then when RAUM's room data arrives)

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Name Changed (string) | the room name → TextMeshPro `text` (under *Dynamic string*) | state | every device |
| On Description Changed (string) | the description (may be empty) → a second text | state | every device |
| On Label Text Changed (string) | name and, in smaller type below, the description as one rich text — for a sign with one text | state | every device |
| On Has Name Changed (bool) | true while there is a name → e.g. `GameObject.SetActive` of the sign's backplate | state | every device |

**Methods:** —

Readable: `RoomName`, `Description`.

**Multiplayer:** Everyone sees the same name: it comes from RAUM's location info, not from the session.

**Saving:** — (the names come from RAUM's location info, not from the saved state).


<a id="room-label-pitfalls"></a>**Pitfalls**
- Wire at least *On Name Changed* or *On Label Text Changed* — otherwise the sign stays as designed in the editor.

<a id="role-visibility"></a>

### 4.22 Role Visibility

**Use it for:** areas only certain roles see and use — presenter controls, host panels, staff-only doors.

**Put it on:** the parent of everything that belongs to the area. Set it once instead of on every button.

**Settings**

| Setting | Meaning |
|---|---|
| Visible For Roles | Roles that see and use the content. Use the [role presets](#roles) (e.g. Presenter = host, admin, owner, support, superadmin); restricted lists always include support and superadmin. |
| When Not Allowed | *Hide And Disable Colliders* (default): renderers, colliders and canvases below switch off; everything keeps running. *Deactivate Children*: the children are deactivated. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Allowed / On Not Allowed | once at start and when the person's role changes | state | this device |

**Methods:** —

Readable: `IsAllowed` (true outside a session).

**Multiplayer:** Per person, nothing is shared. Effects of hidden buttons pressed by others still reach everyone.
For areas that depend on something your content gives out (a team, the operator), use Badge Visibility
([§4.24](#badge-visibility)).

**Saving:** —

<a id="role-visibility-known-limits"></a>**Known limits.** The roles are the fixed workspace roles (guest, user, host, admin, owner,
support, superadmin, billinguser); there are no groups of your own such as "the sales team". For your own group use a
Player Badge handed out by a button only staff may press, and a [Badge Visibility](#badge-visibility)
([SDK-170](#what-the-sdk-does-not-do)).


<a id="role-visibility-pitfalls"></a>**Pitfalls**
- Outside a session (editor test) everything counts as allowed.
- *Deactivate Children* switches the direct children back ON when the role fits again — also children a Synced
  Selector, a button's Active When On/Off or an Asset Toggle State switched off. Put those one level deeper (the
  Check tab flags it).
- It hides; to keep the controls visible for everyone but usable only by some, use an Interaction Scope
  ([§4.7](#interaction-scope)).

<a id="player-badge"></a>

### 4.23 Player Badge

**Use it for:** making the person who presses a button or steps into an area *someone* — "Team Red", "Operator",
"Player 2" — so your content can react per person and everyone sees who holds what. With *Max Holders* it is a
limited place: "only two players", "one person at the station".

**Put it on:** any object (an empty one is fine); one component per badge. Badges are not roles: roles come from the
workspace (Role Visibility), badges from your content, and they live in the session only.

**Settings**

| Setting | Meaning |
|---|---|
| Badge Name | Its name, e.g. `red` or `operator`. It matters within a Group: components with the same Group and Badge Name are one badge, so within a group give every badge its own name. Without a Group the badge is *this component*: two components with the same name are two different badges. |
| Group | Optional. A person holds at most one badge of a group (`team`: red *or* blue) — taking one replaces the other (and frees its place). |
| Max Holders | 0 = everyone may hold it. 1 or more = limited: when all places are taken, *Give To Me* is denied. Use exactly ONE component per limited badge — every component keeps its own places. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Holder Count Changed (int) | the number of holders, on every change, and once at start | state | every device |
| On Anyone Holds / On Nobody Holds | someone / nobody holds it | state | every device |
| On Full / On Not Full | limited badge: all places taken / a place is free | state | every device |
| On Local Gained / On Local Lost | *this person* got it / lost it (Take From Me, replaced within the group, cleared) | moment | this device |
| On Local Denied | *this person's* Give To Me was refused (full) | moment | this device |
| On Holder Names Changed (string) | the names of the holders present, ", "-joined in the order they joined the session (one person with two devices is listed once), "" when nobody holds it — once at start, on every change, and for people joining later; with *Max Holders* 1 it is the seat's name. Names are personal data ([Person](#group-ranking) on a Group Ranking says the same): show them only where the people agree. App from API level 6 ([app version](#app-version)) | state | every device |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `GiveToMe()` | gives the badge to this person; a limited badge that is full denies it (On Local Denied). From a **networked** button's On Clicked only the person who pressed gets it; from a Presence Zone's *On Local Entered* the person who entered | set | this person |
| `TakeFromMe()` | takes it from this person and frees their place | set | this person |
| `ToggleOnMe()` | Give To Me when this person does not hold it, Take From Me when they do | step | this person |
| `GiveBalancedToMe()` | of the active badges in this badge's Group, gives this person the one with the fewest holders (ties at random) — balanced teams on boarding. Nothing happens when the person already holds a badge of the group, so it is fine from a state event or a late-join replay; a limited badge that is full is passed over while another has room. Without a Group it is the same as `GiveToMe()` (the Check tab notes it). From a **networked** button's On Clicked only the person who pressed gets it. Two people boarding in the same moment may land on the same team. [Details](#player-badge-balanced). App from API level 6 ([app version](#app-version)) | set | this person |
| `TakeFromEveryone()` | clears it for everyone and frees all places (also done by a Reset Area) | set | everyone |

Readable: `IsLocalHolder`, `HolderCount`, `IsFull`, `IsLimited`, `HolderNames` (App from API level 6).

<a id="player-badge-balanced"></a>**Balanced teams.** Put the team badges (red, blue, green) in one *Group*, e.g. `team`, and
call `GiveBalancedToMe()` on any of them: it picks the badge of the group with the fewest holders right now and gives
it to this person. The *Group* is the list, there is nothing else to maintain. Only badges that are active on the
device count as candidates (a badge hidden since loading is not one). The call makes the choice on the device of the
person who boards; two people who board in the same second may both see the same smallest team and land together.

**Multiplayer:** who holds what is the same for everyone and for late joiners. Two people claiming the last
place in the same moment get exactly one winner (the other gets On Local Denied). A badge belongs to the visit: someone
who loses the connection stops counting as a holder at once, and a few seconds later they have left the room; a
limited place (*Max Holders* 1 or more) is freed. Coming back is a new join ([3.9](#people-come-and-go)): they hold no
badge, limited or unlimited, and take it again — a Presence Zone at the entrance (On Local Entered → `GiveToMe()`) or a
reachable button does it. In a new session nobody holds a badge either. A badge given before the session connected is
carried into it. All of it by component: [3.9](#people-come-and-go).

**Saving:** — (never saved: badges live in the session only).


<a id="player-badge-pitfalls"></a>**Pitfalls**
- Everything "Local" runs on one device only — like On Grabbed. What everyone should see goes through the shared
  events (counts) or through synced components the holder operates.
- *On Holder Names Changed* shows the display names of the people present, read from their session names. Nothing is
  written to the room or saved with them, and a person who leaves drops out of the text. Names are personal data: show
  them only where the people at the station agree.
- Giving a badge does not lock anything: others can still press the station's buttons. Gate what matters with the
  holder's local events, a Required Badge on a Record Store, or an Interaction Scope on the controls
  ([§4.7](#interaction-scope)).

<a id="badge-visibility"></a>

### 4.24 Badge Visibility

**Use it for:** areas only the holders of a Player Badge see and use — the operator's controls, Team Red's hints, the
panel of the person at the station — or, with *Everyone Else*, what only people *without* the badge see (the
"Become operator" button, a waiting-area sign).

**Put it on:** the parent of everything that belongs to the area, like Role Visibility ([§4.22](#role-visibility)).
Keep the Player Badge itself (and the button that gives it) outside this object.

**Settings**

| Setting | Meaning |
|---|---|
| Badges | One or more Player Badge components ([§4.23](#player-badge)). Holding any one of them counts. |
| Visible For | *Holders* (default): only people with one of the badges see the content. *Everyone Else*: only people with none of them. |
| When Not Allowed | Same as Role Visibility: *Hide And Disable Colliders* (default) or *Deactivate Children*. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Allowed / On Not Allowed | this person may / may not see the content — once at start and whenever this person gains or loses one of the badges | state | this device |

**Methods:** —

Readable: `IsAllowed` — whether the person on this device sees the content now.

**Multiplayer:** Per person, nothing is shared: every device shows or hides for its own person. A person who comes
back holds no badge (badges belong to the visit), so the area stays hidden until they take the badge again; then it
opens without any wiring ([Player Badge](#player-badge)).

**Saving:** — nothing of its own. It follows this person's badges, and Player Badges are never saved.


<a id="badge-visibility-pitfalls"></a>**Pitfalls**
- It hides, it does not lock: a door or lever hidden for some people still moves for them when a holder operates it.
- Do not put a Presence Zone below it (hidden for some people, so people would count differently) — the Check tab
  flags it.
- *Deactivate Children* switches the direct children back ON when the person is allowed again — also children a
  Synced Selector, a button's Active When On/Off or an Asset Toggle State switched off meanwhile. Put such objects
  one level deeper, or use *Hide And Disable Colliders* (the Check tab flags it). Same for Role Visibility.
- Outside a session the badge is held on this device only, so testing in the editor works with *Give To Me*.
- It hides; to keep the controls visible for everyone but usable only by some, use an Interaction Scope
  ([§4.7](#interaction-scope)).

<a id="record-store"></a>

### 4.25 Record Store

**Use it for:** keeping the attempts made at a station — who, when, how long, finished or aborted, with marks and
measured values — for everyone, and with *Save With Session* across sessions: training runs, lap times, assembly
runs with an error count — and several learners at once, each on their own attempt; a **score worked out when the
attempt ends** (hits and misses, a bonus for speed, a percentage of a target value); and several rounds in a row
("round 2 of the course", [Rounds](#record-store-rounds)) with a table that shows only the current one.

**Put it on:** the station object. One attempt runs at a time for the station (default), or one per person
(*Concurrent Attempts*, [below](#record-store-per-person)): `Begin()` by the person at the station,
`Complete()` or `Abort()` ends it; `Mark(name)` and `RecordValue` add to the running attempt (One Per Person: to the
caller's own). The store keeps a person's key (a short hash of their RAUM account), never a name or the account id.

**Settings**

| Setting | Meaning |
|---|---|
| Max Records | Finished attempts the station keeps (1–100, default 5). Nothing is overwritten: when full, Begin is denied until `ClearAll()` or `DeleteOldest()`. In One Per Person a running attempt reserves a place too. |
| Concurrent Attempts | *One At A Time* (default): one attempt for the station; Begin is denied while one runs. *One Per Person*: each person runs their own attempt at the same time; Mark, values, Complete and Abort act on the caller's own attempt, Abort All ends everyone's ([One per person](#record-store-per-person)). |
| Save With Session | Keep the records in the workspace's saved state. An attempt still running when the workspace is saved comes back as aborted. |
| Required Badge | Optional [Player Badge](#player-badge): only its holder may Begin, Mark, record values and Complete. Abort and Abort All are open to everyone (One Per Person: Abort ends only the caller's own attempt). |
| Record At Complete | Synced Values recorded automatically when the attempt completes (key = the object's name) — an error counter, a score. |
| Computed At Complete | Values worked out by a formula at the moment the attempt completes. Each entry has a *Key* (the value it is stored under) and an *Expression*. The entries are calculated in list order, so a later entry may use an earlier entry's key. The results are stored on the record like any value (a Value column, a Sort Key, a [Value Formula](#value-formula) query) and count toward the 20 values of an attempt. See [Computed at complete](#record-store-computed). |
| Schema Version | Your own version number for the mark names and value keys you use. It is stored with the records; raise it when you change them, so whoever reads the records later can tell old from new ([Appendix A](#for-developers)). |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Record Count Changed (int) | number of finished attempts (completed and aborted), on every change and once at start | state | every device (shared calls: the writer's only) |
| On Attempt Running / On No Attempt Running | an attempt is running / none (One Per Person: at least one attempt is running / none) | state | every device (shared calls: the writer's only) |
| On Last Duration Changed (float) | duration of the last completed attempt of anyone (0 if none) | state | every device (shared calls: the writer's only) |
| On Full / On Not Full | Max Records reached / room again (One Per Person: finished plus running attempts) | state | every device (shared calls: the writer's only) |
| On Round Changed (int) | the store's round number, on every change and once at start (0 until the first `StartNewRound()`) ([Rounds](#record-store-rounds)) | state | every device (shared calls: the writer's only) |
| On Attempt Started / Completed / Aborted | the moment it happens (Aborted also when the person at the station left or lost the Required Badge) — once per attempt (One Per Person: Abort All of three attempts fires On Attempt Aborted three times) | moment | every device (shared calls: the writer's only) |
| On Marked (string) | a mark landed on the running attempt — its name | moment | every device (shared calls: the writer's only) |
| On Begin Denied | *this person's* Begin was refused (an attempt is running — One Per Person: this person's own —, the store is full — One Per Person: running attempts count too —, no badge) | moment | this device |
| On Change Denied (string) | *this person's* Mark / value / Complete was refused — the reason: `no-attempt`, `badge`, `place-changed` (the badge place was freed and taken again since Begin), `limit`, `full`, `conflict` (others kept changing the records at the same moment), `invalid` (empty name, or a value that is not a number). Wire it to a hint | moment | this device |
| On Compute Failed (string) | a *Computed At Complete* formula could not be worked out when the `Complete()` of this device landed — `"key: reason"`, e.g. `total: no value for 'K_E'`. The attempt completed anyway, without that key. Wire it to a hint on the learner's panel | moment | this device (the one whose `Complete()` landed) |
| On Local Attempt Started | this person's attempt began (seen live — never for the state found on joining) | moment | the attempt's person's device — calls from it always act |
| On Local Attempt Completed | this person's attempt was completed | moment | the attempt's person's device — calls from it always act |
| On Local Attempt Aborted | this person's attempt was aborted — by Abort, Abort All, Clear All or a Reset Area, losing the Required Badge, or leaving | moment | the attempt's person's device — calls from it always act |

*Shared calls: the writer's only* — every device runs these events, but a synced component called from them (a Synced
Timer `Pause()`) changes only from the device that made the change to the records; on the other devices only local
things happen (a sound, a lamp). Late joiners get the state events this way too.

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `Begin()` | starts an attempt for this person; denied (On Begin Denied) while one is running (One Per Person: this person's own), when the store is full or this person lacks the Required Badge | — | this person |
| `Mark(string)` | puts a named mark with the time since Begin on the running attempt; marks of the same name add up (laps, "wrong_part") — a Static string | step | this person |
| `MarkOnce(string)` | puts a named mark on the running attempt only if it has no mark of that name yet — checked in the same shared change, so calls from several devices at once (a state event, a gate's On Satisfied, a late joiner) land once. Again: nothing happens and nothing is denied. A call without a running attempt or (with a Required Badge) from someone else does nothing either, without On Change Denied — the onlookers' devices stay quiet. A Static string | set | this person |
| `RecordValue(SyncedValue)` | stores a Synced Value's current value on the running attempt (key = its object name; the same key overwrites) — drag the Synced Value into the slot | set | this person |
| `RecordValue(SyncedSelector)` | stores a Synced Selector's selected option on the running attempt (0 = first, −1 = none; key = the selector's object name) — for per-person inputs use a selector with *Networked* off | set | this person |
| `RecordValue(Group Value)` | stores this person's own value (*Mine*) of a Group Value on the running attempt (key = the Group Value's object name) — with One Per Person exactly the caller's own | set | this person |
| `Complete()` | ends the running attempt as completed; its duration becomes the last duration | set | everyone (with a Required Badge only the holder's call counts); One Per Person: the caller's own attempt |
| `Abort()` | ends the running attempt as aborted; it keeps the marks, values and the time until the abort. Open to everyone | set | everyone; One Per Person: the caller's own attempt only |
| `AbortAll()` | ends every running attempt as aborted — everyone's. Open to everyone, no badge needed. In One At A Time the same as `Abort()` | set | everyone |
| `CompleteAll()` | ends every running attempt as **completed** — everyone's, open to everyone, no badge needed: *Record At Complete* and *Computed At Complete* run as for `Complete()`. Each device completes its own person's attempt at the moment of the call; the host completes what is still open (the person left, or their store is hidden) about 1.5 s later, with the same end time, so durations and scores do not depend on who wrote them. Quiet on devices without an attempt (no On Change Denied). The time-out of a quiz or round. App from API level 6 ([app version](#app-version)) | set | everyone |
| `DeleteOldest()` | removes the oldest finished attempt (frees a place) | step | everyone |
| `ClearAll()` | removes everything and aborts the running attempts (also done by a Reset Area); the round goes back to 0 | set | everyone |
| `StartNewRound()` | adds 1 to the store's round for everyone. Attempts begun from now on carry the new round; a running attempt keeps the round it began in ([Rounds](#record-store-rounds)) | step | everyone |

Readable: `RecordCount`, `IsAttemptOpen` (anyone's), `IsMyAttemptOpen` (the person on this device has a running attempt),
`IsFull`, `LastDurationSeconds`, `OpenAttemptSeconds` (One Per Person: this person's own attempt), `CurrentRound`; for
scripts `TryGetAggregate(RecordQuery query, out float value, out string error)` ([Record queries](#record-store-queries)).

*This person* here means: the call counts for the person whose device runs it — the attempt belongs to whoever called
`Begin()`, and with a Required Badge only its holder may Begin, Mark, record values and Complete. The result (the
attempt, its marks and values) is the same for everyone. From a networked button's On Clicked only the presser's call
counts; from a state event every device calls it, and the Check tab warns.

Limits per attempt: 50 marks, 20 values and 20 texts (texts are set by script, [Appendix A](#for-developers)) — more
is refused (On Change Denied "limit"); longer names and keys are cut to 32 characters, texts to 200. The whole store holds 32 KB; an attempt takes about 250 bytes, a mark about 32 and a value about 26
more — about 30 attempts with 20 values and 8 marks. A running attempt reserves a place of Max Records. The Record
Store's Inspector shows the estimate, and the Check tab warns when Max Records does not fit. A change beyond the limit
is refused (On Change Denied "full", On Begin Denied for Begin), so keep the records small. Computed values are stored
like measured values: each takes about 26 bytes plus the key's length, and counts toward the 20 values of an attempt
(recorded and computed keys together). The round adds about 10 bytes per attempt and a few for the store. The
Inspector's estimate and the Check tab's `record-budget` count the computed keys.

**Multiplayer:** the records are the same for everyone. When two people change them at the same moment, the second
change is tried again by itself, or refused with On Change Denied. Every device sees the events of a change, but
shared actions wired to them act once: the device that made the change does them (also the cleanup after someone left), the other
devices only do local things (a sound, a lamp). So On Attempt Aborted → Synced Timer `Pause()` pauses once. If the person at the station
loses the connection or the Required Badge (takes it off, is replaced in the group), their attempt is aborted.
Durations and mark times are the same on every device.

<a id="record-store-per-person"></a>**One per person:** with *Concurrent Attempts* = One Per Person every person runs
their own attempt at the same time; the records are still one list, the same for everyone. Which attempt a call acts on
is decided by the person whose device runs it:

| Call | In One Per Person |
|---|---|
| `Begin()` | starts the caller's attempt; denied while the caller has one running, when finished plus running attempts reach Max Records, or without the Required Badge |
| `Mark`, `MarkOnce`, `RecordValue`, `Complete` | act on the caller's own running attempt; without one: On Change Denied `no-attempt` (quiet only for `MarkOnce`; `RecordValue` and the value setters are denied too) |
| `Abort()` | ends the caller's own attempt only, no badge needed; without one nothing happens, nothing is denied |
| `AbortAll()` | ends every running attempt (note `abort`), open to everyone — "time's up" or a trainer's button |
| `CompleteAll()` | ends every running attempt as completed, open to everyone — "time's up" with a score: each device completes its own person's attempt, the host the rest a moment later; quiet where there is no attempt |

- The *On Local Attempt …* events fire only on the device of the attempt's person, and only for changes seen live
  (never for the state found on joining). Calls wired to them **always act**, also when another person's action caused
  them (a Reset Area, Clear All, Abort All): use them to steer the person's own panel — a lamp, a selector, the
  buttons of their attempt.
- The shared events (On Attempt Started / Completed / Aborted, On Marked) fire once **per attempt** on every device.
  On Attempt Running means "at least one attempt is running"; the Event Gate source *This person's attempt is running*
  ([Sources](#event-gate-sources)) and `IsMyAttemptOpen` are per person.
- Finished attempts are listed in the order they **finished**. Attempt numbers are given at Begin, so with several
  people at once they are not monotonic in that order (attempt 4 can finish before attempt 3).
- With a *Required Badge* use **one device per person**: a second device of the same account joins without the badge
  and aborts the first device's attempt.
- Changes made by one device in one frame are sent together, in the order of the calls (a Done press with several
  values and `Complete()` is usually stored as one change). It is **not** all-or-nothing: each call is checked for
  itself, so one that is refused (store full, no running attempt, a limit) is reported with On Change Denied while the
  others of the same frame still land — a `Complete()` can land without the value a refused call before it should have
  stored. Keep one press to few calls, and show On Change Denied on the learner's panel.
- *One At A Time*: a change denied as `conflict` (others kept writing first) or `full` also drops the changes queued
  behind it in that moment — each gets On Change Denied with the same reason, so a `Complete()` after a dropped
  `RecordValue` does not land without its value. Endings (Abort, a person leaving, a lost badge) stay queued.
- Per-person inputs (which case, which option): a [Synced Selector](#synced-selector) with *Networked* off and a "+" /
  "−" pair of buttons (*Networked* off) → `SelectNext()` / `SelectPrevious()`, stored at the end with
  `RecordValue(selector)`. A Synced Value works too with *Networked* off (`RecordValue(SyncedValue)` stores this
  device's number); with *Networked* on it is shared, so every person's record would get the same number.

**Saving:** With *Save With Session* on (default) the records are kept in the workspace's saved state. An attempt
still running when the workspace is saved comes back as aborted, with its time until the save (every running attempt, in One Per Person). Never saved: names —
the store keeps only the person's key (a short hash of their RAUM account).

<a id="record-store-computed"></a>

#### Computed at complete

*Computed At Complete* turns the numbers of one attempt into a result the moment it completes: a score from the marks,
a bonus for being fast, a percentage of a target. It is **not** a live display — for a number that follows something
while it happens, use a [Value Formula](#value-formula). The result is part of the record: everyone sees it, late
joiners and saved sessions get it unchanged, and it is not worked out again.

**Names you can use in an expression** (everything else of the formula language — operators, `abs`, `min`, `max`,
`clamp`, `round`, `if`, `pick` … — is described in [Value Formula](#value-formula-grammar)):

| Name | Meaning | If it is missing |
|---|---|---|
| `duration` | seconds from Begin to this Complete (exactly the duration the record keeps) | — |
| `attempt` | the attempt's number | — |
| `round` | the round the attempt began in | — |
| any other word, e.g. `errors` | the value key of that name on this attempt: a value recorded with `RecordValue`, a *Record At Complete* value (key = the object's name), or an earlier Computed At Complete key | **no result** (see below) |
| `value("key")` / `value("key", 0)` | the same for any key — **needed for keys with spaces, umlauts or the names `duration` / `attempt` / `round`**; with a second number it is the fallback when the key is missing | no result without a fallback |
| `has("key")` | 1 when the attempt has that value key, otherwise 0 | — |
| `mark("name")` / `mark("name", 0)` | seconds after Begin of the **first** mark of that name (as the table's Mark Time); with a second number the fallback when there is no such mark | no result without a fallback |
| `marks("name")` | how many marks of that name; `marks("")` = all marks (as the table's Mark Count) | 0 (never an error) |

Text in `value`, `has`, `mark` and `marks` is written in quotes (`"hit"` or `'hit'`, no escapes); a name is cut to 32
characters like every key. `value` and `mark` take a name and at most **one** fallback number, `has` and `marks` only a
name — anything else is a Check tab error. Text values do not exist: results are numbers.

Examples:

| Key | Expression | Does |
|---|---|---|
| `score` | `marks("hit") * 10 - marks("miss") * 5` | points from the marks |
| `bonus` | `if(duration < 120, 5, 0)` | 5 points for an attempt under two minutes |
| `total` | `score + bonus` | uses the two entries above (they must stand above it) |
| `pct` | `clamp(100 - abs(F_Sum - F_Soll) / F_Soll * 100, 0, 100)` | percent of a target value |
| `errors_safe` | `if(has("errors"), errors, 0)` | a counter that may never have been set (the same as `value("errors", 0)`) |

**Rules**
- **Order:** top to bottom. An entry that uses a key defined *below* it (or its own key) fails; the Check tab says so
  (`record-formula-order`). Two entries with the same key: the second one is skipped.
- **A missing value is "no result", never a silent 0.** If an entry needs a value key or a mark that the attempt does
  not have (and has no fallback), that entry's key is **left out** of the record, every later entry that uses it fails
  too, the attempt still completes, and On Compute Failed tells the person. A Record Table shows the Empty Cell for it.
  Where a missing counter should mean 0, write the fallback: `value("errors", 0)`.
- **The same inputs, the same result on every device:** the formula is worked out inside the change that completes the
  attempt, from the values that change writes — also the `RecordValue(...)` calls of the same press. Whoever's
  `Complete()` lands computes it (One At A Time: possibly not the attempt's person; the inputs are in the record, so
  the result is the same).
- **Never recomputed.** Old records keep their values: loading a session, joining late, restoring a saved state or
  changing an expression does not recalculate anything. If you change what a key means, raise *Schema Version* so the
  old records can be told apart ([Appendix A](#for-developers)).
- **Abort computes nothing.** An aborted attempt keeps only what was recorded. A score for an attempt that timed out needs
  its own wiring (the Synced Timer's On Completed → `Complete()` instead of `Abort()`, or a Value Formula on the live
  numbers).
- **Complete is never refused by a formula.** A formula that fails, or a result that does not fit (20 values), only
  leaves its key out; On Compute Failed says `key: limit` / `key: not a number` / the engine's reason. A Complete over
  the 32 KB budget is refused "full" as before.
- The Inspector shows each entry's state (compiles / error with the position), which names it uses and whether
  anything records them, and a "Try it" box with number fields that shows the results for sample inputs. Nothing is
  written from the Inspector.

<a id="record-store-rounds"></a>

#### Rounds

A **round** is a number the store counts for the whole station: 0 until someone calls `StartNewRound()`, then 1, 2 …
Every attempt carries the round that was current **when it began**; a learner still finishing round 1 after the trainer
switched to round 2 belongs to round 1. Use it for "this week's training", "the second heat", "today's class".
A round resets nothing: the station, the timers and the records stay. Putting the station back is a **reset** (a
[Reset Area](#reset-area)); clearing every person's points is **starting over** (Group Value `ResetAll()`, Hit Target
`ResetCount()`).

- `StartNewRound()` (a trainer's button, networked or not): adds 1 once for everyone. `StartNewRound()` and `Begin()` in
  one event: the new attempt gets the **new** round (the calls are applied in order).
- Show the number with On Round Changed (int) → a Value Display `SetNumber`. It is a state event: late joiners get the
  current round, and it fires once at start.
- A [Record Table](#record-table) with *Rounds* = Current lists only attempts of the current round; the *Round* column
  shows each row's round. A [record query](#record-store-queries) with *Rounds* = Current counts only those too.
- `ClearAll()` (and a Reset Area that clears the store) sets the round back to 0 together with the attempt numbers.
- Old records and stores that never call `StartNewRound()` are all round 0 = the current round, so *Rounds* = Current
  shows everything until the first new round.
- Start a new round from a **button** (a local event or a networked button's On Clicked), never from a state event:
  every device would step it and the round would jump by the number of people (`record-round-from-state`).
- A rewards gate on "completed this round" re-arms silently after `StartNewRound()` (its number drops to 0): the gate
  sees a state change; nothing is credited twice. Rewards that must happen once go through `MarkOnce` (once per attempt) or a
  Fire Once gate that the `StartNewRound()` button re-arms with `ResetGate()` (once per round).

<a id="record-store-queries"></a>

#### Record queries

A **Record Query** reads one number from the *finished* attempts (a running attempt never counts): the best score, my
last time, how many attempts I completed, the average time of this round. You meet it in two places: as a source row of a
[Value Formula](#value-formula) (member *Query* of a Record Store), and in scripts as `TryGetAggregate`.

| Field | Choices |
|---|---|
| Aggregate | *Last* (the newest matching attempt), *Count*, *Sum*, *Average*, *Min*, *Max*, *Exists* (1 or 0) |
| Field | *Record* (the attempt itself, 1 each — to count attempts), *Value* (Key), *Duration* (completed only), *Elapsed*, *Mark Count* (Key; empty = all marks), *Mark Time* (first mark named Key), *Attempt Number*, *Round* |
| Key | the value key or mark name (Value, Mark Count, Mark Time) |
| Who | *Everyone* (the same number on every device) or *Mine* (the attempts of the person on this device — **this device only**) |
| Rounds | *All* or *Current* |
| Completed Only | leave aborted attempts out (default on) |
| Use Empty Value / Empty Value | what to give instead of an error when there is nothing to read |

An attempt "has" the field when: Record, Elapsed, Attempt Number, Round and Mark Count — always; Duration — when it is
completed; Value — when that key was set; Mark Time — when it has a mark of that name. *Count* = matching attempts that
have the field, *Sum* / *Average* / *Min* / *Max* work over those. **Count, Sum and Exists never fail** (0 when there is
nothing). **Last, Average, Min and Max with nothing to read are an error** — the Value Formula shows its *On Error*
and its error value, not a 0 that looks like "zero points" — unless *Use Empty Value* is on. *Last* is an error too
when the newest matching attempt lacks the field.

The query's *Pick* menu in the Value Formula's Inspector fills the fields: My last completed (time), Last completed
time (anyone) (both fill Field = Duration; switch to Value + Key for a score),
Best by key (Max), Lowest by key (Min), My best (Max), Count of mine, Average time this round.

Script: `bool TryGetAggregate(RecordQuery query, out float value, out string error)` returns false with the reason in
`error` (for example `no matching record`, `the newest record lacks the field`, `no key`). It does not allocate.
A second member, *Current round* of a Record Store, gives the round number to a Value Formula.

<a id="record-store-known-limits"></a>**Known limits.** No export out of RAUM yet: `ExportJson()` is script-only and nothing reads it
([SDK-168](#what-the-sdk-does-not-do)). The whole store holds 32 KB, an attempt 50 marks, 20 values and 20 texts. Records
have no team dimension ([3.8](#persons-teams-everyone)).


<a id="record-store-pitfalls"></a>**Pitfalls**
- Start attempts, set marks and delete records from a **local** event (On Local Entered, On Wrong Object Released,
  a button's On Clicked — networked or not: a networked press counts once, for the person who pressed). From a
  state event (toggle events, zone counts, On All Occupied, timers, gates) they run on every device: `Begin()` —
  everyone tries, one wins, the attempt belongs to the winner; `Mark()` / `DeleteOldest()` — three people, three
  marks or three deleted records. A mark that should count once per attempt: `MarkOnce()` — safe from state events.
  A Required Badge makes state events safe for Mark/Complete (only the holder's
  call counts); the Check tab warns.
- Records are personal data of the people in your workspace: decide who may see names (Role Visibility on the
  display) and give people a way to clear them (Reset Area / Clear All).
- A full store refuses new attempts on purpose — wire On Full to a visible hint.
- Start everything that belongs to a new attempt (timers `Restart()`, Reset Area `ResetAll()`, state flags) from
  **On Attempt Started**, not from the event that calls `Begin()`: Begin can be refused (full store, an attempt
  running, no badge), and the timers would run for an attempt that does not exist. Wire On Begin Denied to a hint
  and, with a Required Badge, to the badge's `TakeFromMe()`.
- Timers and selectors that show a running attempt: *Save With Session* off. An attempt still running at a save comes
  back aborted, but a saved timer would go on running. Show the last result from On Last Duration Changed instead.
- One Per Person: `Mark()`, `MarkOnce()`, `RecordValue()`, `Complete()` from a state event (toggle events, zone
  counts, On All Occupied, a gate, a timer) run on every device and act on the attempt of **everyone** who has one — also
  of people who did nothing here. Drive them from the person's own button or a local event. `Begin()` from a state event
  or from a sensor (a button with Trigger Objects / Tags) starts an attempt for everybody present, and again for every
  late joiner. The Check tab warns about both.
- One Per Person: the calls of one press (`RecordValue` …, `Complete()`) are sent together but checked one by one — a
  refused call (On Change Denied) does not stop the later ones, so `Complete()` can land without a value. Keep the
  press short and show On Change Denied.
- One Per Person: a time limit without a score is `AbortAll()` from the timer's On Completed. `Abort()` ends only the
  caller's own attempt, `AbortAll()` everyone's. **An aborted attempt gets no *Computed At Complete* values.** For a
  score at time-out wire the timer's On Completed → `RecordValue(…)` (if needed) and `CompleteAll()`: On Completed runs
  on every device present, and each device stores and completes the attempt of **its** person (computed values
  included); the host completes what is still open about 1.5 s later with the same end time. A device whose person has
  no running attempt stays quiet — no On Change Denied. (`Complete()` from the timer does the same per person, but
  every device without an attempt gets On Change Denied `no-attempt` for **each** call, and the Check tab warns,
  `record-per-person-mark-state`.)
- Per-person numbers: `RecordValue(SyncedValue)` stores the value **this device** has — with *Networked* off that is
  this person's own number; with *Networked* on it is the same number for everyone (the Check tab reports it,
  `record-per-person-shared-input`). *Record At Complete* follows the same rule: the completing device records the
  number it has, so a Synced Value with *Networked* off is per person there too (the Check reports only networked
  ones). Selectors with *Networked* off in the "+" / "−" form and a Group Value's *Mine*
  (`RecordValue(GroupValue)`) are per person too (see *One per person*).
- A **networked** button that calls the store and also steps a local selector (*Networked* off) or switches an object
  runs the store once, for the presser, but steps the selector on every device. Turn *Networked* off on the learners'
  buttons.
- *Keep Record Stores* on a Reset Area keeps running attempts across the reset too: wire a trainer's `AbortAll()` when
  the running attempts should end with the reset.
- A **missing value or mark is "no result"**, not 0: use `value("errors", 0)` / `mark("press", 0)` where 0 is right. The
  Check tab warns about names nothing records (`record-formula-unknown-value`, `record-formula-unknown-mark`).
- Keys with spaces or umlauts (`Error Counter`) cannot be written as a bare word: `value("Error Counter")`. A key named
  `duration`, `attempt` or `round` is shadowed by the built-in name; read it with `value("duration")`.
- **Abort computes nothing**, and **nothing is ever recomputed**. After changing an expression raise *Schema Version*.
- *Computed At Complete* formulas are compiled once per session from the bundle: changing one needs a new build and
  upload, not a live edit.
- The Check tab's `record-formula-unknown-value` stays quiet for a bare `k` when `has("k")` appears anywhere in the same
  expression (meant for `if(has("k"), k, 0)`); a bare `k` outside such a guard is then not reported either.
- An entry that does not compile still counts as defining its key for the order and unknown-value checks: fix
  `record-formula-syntax` first, then read the other findings again.
- One Per Person: the `RecordValue(...)` calls and `Complete()` of one press are sent together and the formula sees all
  of them. A call that was refused (limit, full) leaves its key missing: the entry fails visibly (On Compute Failed)
  instead of producing a score from a 0. Keep one press short.
- `StartNewRound()` from a state event steps once per device. Use a button.
- A **Mine** query or table is per device. Do not send its result into a networked setter or a Fire Once gate
  (`formula-local-in-shared`); use it for the person's own panel.
- Saved records rank one by one: records saved in an earlier session keep their old (account-less) identity and are
  never merged into a person's row, and a person's attempts from before their RAUM id was known form a second row
  (Best Per Person).
- Mixed app versions: see [Which RAUM app version](#app-version) — an older app that writes drops the round numbers.

<a id="record-table"></a>

### 4.26 Record Table

**Use it for:** showing the finished attempts of a [Record Store](#record-store) as a table on a sign — the last five
attempts with their times, a leaderboard of the fastest runs, the error count per attempt. One station runs the attempts
again and again; the table shows the results from the records, so you do not keep a copy of the station per attempt.
Also a **leaderboard with one row per person** (everyone's best), the current round only, and your own row marked.

**Put it on:** any object, e.g. the sign that holds the TextMeshPro text; point *Record Store* at the station's store.
Several tables can show one store (e.g. history on the wall, best times at the entrance).

**Settings**

| Setting | Meaning |
|---|---|
| Record Store | The store whose finished attempts are shown (required). |
| Columns | The columns from left to right. Each has *Show* (what), *Key* (which mark, value or text), *Header* (optional title), *Format* (number format for Value and Mark Count: `0`, `0.0`, `0.00`) and *Position* (see below). Default: Attempt, Duration. |
| Sort | *Newest First* (default, a history), *Oldest First*, *Fastest First* (shortest completed duration on top; aborted ones after them), *Highest Value First* / *Lowest Value First* (by *Sort Key*; attempts without that value after them). Same time or value: the earlier attempt keeps the better place. |
| Sort Key | The value key to sort by, e.g. `errors` or `score` (Highest / Lowest Value First). |
| Completed Only | Leave aborted attempts out — for a leaderboard. |
| Rows | *All* (default): every finished attempt. *Mine*: only the attempts of the person looking at the table — each person sees their own, and *Max Rows* counts their rows. ***Best Per Person***: one row per person — the person's best attempt by *Sort* ([below](#record-table-best)). Works with both Record Store modes. |
| Rounds | *All* (default), or *Current*: only attempts begun in the Record Store's current round ([Rounds](#record-store-rounds)). |
| Mine Row Prefix / Mine Row Suffix | Text put before / after every row that is yours — in every *Rows* mode: `> `, or `<b>` and `</b>` for bold, `<color=#ffd700>` and `</color>` in a TextMeshPro text. Everyone sees the marker on their own row. |
| Show My Row When Cut | Best Per Person only: when your own row is cut off by *Max Rows*, it is added as one extra last line with its real place. |
| Max Rows | At most this many rows (1–100, default 10), cut off after sorting. |
| Time Format | How Duration, Elapsed and Mark Time are written: *Minutes Seconds* (01:05), *Minutes Seconds Tenths* (01:05.3, default), *Seconds*, *Seconds Tenths* or *Hours Minutes Seconds* — like the [Timer Display](#timer-display). |
| Person | What the Person column shows: *You Only* (default: `You` on your own rows, *Empty Cell* on the others — no names) or *Names* (the person's name while they are in the session, otherwise the label *Participant* (in RAUM shown as *Teilnehmer*) and four characters of their key — a fixed label, not changeable). |
| You Text | The text on your own rows in the Person column (You Only), default `You`. |
| Separator | Between two columns (when a column's *Position* is 0), default three spaces. |
| Empty Cell | A cell without data — an aborted attempt's Duration, a mark that was never set, someone else's row in the Person column. Default `-`. |
| Completed Text / Aborted Text | What the Status column shows, default `done` / `aborted`. |
| No Rows Text | The text while there is no row yet, e.g. `No results yet`. |

**Columns** (*Show*):

| Show | The cell | Key |
|---|---|---|
| Place | the row's place in the table: 1, 2, 3 … (a ranking with Fastest First or a value sort) | — |
| Attempt | the attempt's number: 1 for the first attempt after Clear All (or a Reset Area), counting on — it stays when older records are deleted | — |
| Person | `You` on your own rows, or names (see *Person*) | — |
| Duration | time from Begin to Complete; *Empty Cell* for an aborted attempt | — |
| Elapsed | time from Begin to the end — completed or aborted | — |
| Mark Time | seconds after Begin of the **first** mark with that name; *Empty Cell* when there is none | the mark name |
| Mark Count | how many marks with that name (Key empty: all marks) | the mark name |
| Value | a measured value; *Empty Cell* when it was never set | the value key (Record At Complete: the Synced Value's object name) |
| Text | a text of the attempt (set by an editor tool's script); line breaks become spaces, one line per row | the text key |
| Status | *Completed Text* or *Aborted Text* | — |
| Round | the round the attempt began in (0 until the first `StartNewRound()`) | — |

*Position:* 0 = the column follows the previous one after the *Separator*. 1–100 = the column starts at this percent
of the text's width (a TextMeshPro `<pos>` tag) — straight columns in one TextMeshPro text however long a cell is, e.g.
Positions 0 / 15 / 45 / 75. A UI Text does not understand it: use the Separator there.

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Text Changed (string) | the whole table — a title line when a column has a *Header*, then one line per row — whenever it changes, and once at start. Wire it to your TextMeshPro/Text → `text` (under *Dynamic string*) | state | every device |
| On Row Count Changed (int) | number of rows shown, on change and once at start — e.g. a "No results yet" panel at 0 | state | every device |
| On Row Text Changed (string), one per row | optional, element 0 = the top row: that row's text (`""` when the table has fewer rows) — for a sign with one TextMeshPro per line | state | every device |

The rows are the same on every device; only the Person column differs: everyone sees `You` on their own rows. With *Rows* Mine each device lists only its own person's attempts.

**Methods:** none — the table follows its Record Store by itself.

Readable: `Text`, `RowCount`, `GetRowText(row)` (0 = the top row).

**Multiplayer:** The table keeps and sends nothing itself: it shows the Record Store's records, which are the same for
everyone and for people joining later — also when the store's station is hidden on this device (e.g. below a Role
Visibility). It changes when the records change (an attempt finishes, Delete Oldest, Clear All) and when people come
or go (names, `You`).

**Saving:** — (it keeps nothing; the Record Store's records are saved as set on the store, attempt numbers included).

<a id="record-table-best"></a>

#### Best Per Person

*Rows* = Best Per Person shows **one row per person**. Which attempt is "best" is decided by the table's existing
*Sort*: *Fastest First* = the shortest completed duration, *Highest / Lowest Value First* = the highest / lowest *Sort
Key*; *Newest* / *Oldest First* = the person's newest / oldest attempt (not their best — the Check tab says so,
`record-rank-no-ranking-sort`). A tie: the earlier finished attempt keeps the place. Then *Max Rows* cuts the list.

- *Completed Only* is applied first: with it off, an aborted attempt can be someone's best (a Fastest First table lists
  an aborted row for a person who never completed one). Leaderboards normally want Completed Only on.
- The Place column counts the deduplicated rows: 1, 2, 3 … With *Show My Row When Cut* your own row below the cut keeps
  its real place (7 under a list of 5).
- The person is the RAUM account (or the session identity of a guest). **Saved** records (from an earlier session, with
  no account) are never merged: each saved record is a row of its own. A person's attempts from before their RAUM id
  was known form a second row.
- Add a Person column (*Names* only below a Role Visibility, see the [pitfalls](#record-table-pitfalls)) or the rows do
  not say whose they are; *You Only* shows `You` on your row and the *Mine Row Prefix* marks it
  (`record-rank-no-person`).
- The best of a Max / Min query on the same store and the top row of a Best Per Person table are the same number
  (the same code reads both).


<a id="record-table-pitfalls"></a>**Pitfalls**
- It shows **finished** attempts. The running attempt's time: a Synced Timer with a [Timer Display](#timer-display).
- Mark Time shows the first mark of that name. For a step that happens once per attempt use `MarkOnce` in the store,
  so a repeated event cannot add a second mark ([§4.25](#record-store)).
- Keys are case-sensitive and cut to 32 characters, as in the store. A Value column for a Synced Value from Record At
  Complete uses the Synced Value's **object name**. The Check tab reports keys nothing in the scene writes.
- The store keeps at most its *Max Records* (≤ 100); a leaderboard of the best of many runs needs a store large
  enough and someone who clears it now and then (Clear All, or a Reset Area).
- Attempt numbers start again at 1 after Clear All or a Reset Area that clears the store.
- *Names* are personal data of the people in your workspace: the default *You Only* shows none. Show names only where
  the people at the station agree, e.g. on a sign below a Role Visibility ([§4.22](#role-visibility)); the Check tab
  reminds you.
- Pick `text` under *Dynamic string*, not under *Static Parameters*. Give the TextMeshPro box room for Max Rows lines
  (or *Auto Size*). Needs the TMP Essential Resources (see [§2](#quick-start)).
- In the editor the sign shows only what you typed into the text: the table is written when the location runs in
  RAUM. Type a sample table so the sign is not empty in the editor and in screenshots.
- Rounds Current on a store nobody ever calls `StartNewRound()` on shows everything (all attempts are round 0); the
  same for a [record query](#record-store-queries) with Rounds Current
  (`record-round-filter-unused`).
- Mine Row Prefix / Suffix wrap the whole row text, including the row events (On Row Text Changed): a TextMeshPro tag
  such as `<b>` needs a TextMeshPro text; a UI Text shows it literally.
- The Mine marker needs the person's RAUM id; the table refreshes by itself when it arrives.

<a id="motion-recorder"></a>

### 4.27 Motion Recorder

**Use it for:** letting the person who did an attempt at a station see how they moved — the paths of their head and
both hands, e.g. after a training run ("how did I reach the screws?"), and compared over their last attempts.

**Put it on:** the station, next to its Record Store ([§4.25](#record-store)) (positions are recorded relative to this
object, so paths of two stations or two placed copies are comparable).

**Important:**
- **This version: only the person who did the attempt sees their paths.** A trainer or onlookers see nothing, and the
  paths are gone after leaving or reloading the session. Plan the station so the trainee looks at their own paths.
- **How it works:** it follows the Record Store — `Begin()` starts recording **for the person whose attempt it is, on
  their own device**; `Complete()` or `Abort()` ends it. The path is kept in memory on that device (the last *Keep
  Paths* attempts) and shown with a Motion Path Display ([§4.28](#motion-path-display)). Nothing is sent to the others
  and nothing is saved.

**Settings**

| Setting | Meaning |
|---|---|
| Record Store | The station's Record Store (required). |
| Head · Left Hand · Right Hand | What to record. Hands only while they are tracked (controllers or hand tracking). |
| Record Head Rotation | Also keep where the head pointed (stored with the path; not drawn in this version). |
| Sample Rate | Points per second (5–30, default 20). |
| Simplify (mm) | Points closer than this to a straight line are dropped (1–50, default 5) — the path stays within this distance of the real motion. |
| Max Seconds | Recording stops after this long (10–1800, default 300); the attempt itself goes on. |
| Keep Paths | Paths this device keeps (1–10, default 5); the oldest goes first. A deleted record (Delete Oldest, Clear All, Reset Area) takes its path along, so more than the store's *Max Records* is never kept. |

**What is recorded:** a path shows gaps where the motion was not continuous (tracking lost, a teleport or snap turn,
a jump of the head or a hand, an avatar change, the recorder switched off and on, joining or leaving), while riding a
Ride Area or walking with the stick keeps it continuous.

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Recording Started | this device started recording (its person's attempt opened) — wire a "recording" lamp ([R11](#rules)) | moment | one device (the recorded person's) |
| On Recording Stopped | recording ended: attempt completed or aborted, limit reached, recorder switched off, left the session | moment | one device (the recorded person's) |
| On Limit Reached | Max Seconds or the size limit of 64 KB per path was reached (usually after about 6 minutes, with very busy motion after about 3); the path is kept up to there and marked as cut short | moment | one device (the recorded person's) |
| On No Hand Source | hands selected but none tracked in the first 3 s (desktop, controllers off); only the head is recorded | moment | one device (the recorded person's) |
| On Path Count Changed (int) | number of paths kept on this device — once at start and on every change | state | this device |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `ClearPaths()` | removes the paths kept on this device | set | this device |

Readable: `IsRecording` · `RecordingSeconds` (of the running attempt, 0 when not recording) · `PathCount` ·
`LastPathCutShort` (the newest path was cut short by Max Seconds or the size limit).

**Multiplayer:** only the person whose attempt is running is recorded, on their own device; nobody else records or sees
the path. The Record Store's records (with the person's name and times) are shared as usual. Motion paths are
personal data ([R11](#rules)).

**Saving:** — motion paths are never saved: they stay in memory on the recording device and are gone after leaving or
reloading the session. The Record Store's records are saved as set on the Record Store.


<a id="motion-recorder-pitfalls"></a>**Pitfalls**
- No own Start/Stop: recording follows the Record Store. When the store is full (Max Records), Begin is refused and
  nothing is recorded — give the station a Delete Oldest or Clear button.
- Only one Motion Recorder per Record Store.
- Desktop and phone users have no tracked hands: only their head is recorded (On No Hand Source).
- Tell people at the station that their movement is recorded for their own review ([R11](#rules)).

<a id="motion-path-display"></a>

### 4.28 Motion Path Display

**Use it for:** drawing the recorded paths of a Motion Recorder ([§4.27](#motion-recorder)) as lines where the motion
happened, or on a small model of the station.

**Put it on:** any object (e.g. the station or a results panel); point *Recorder* at the Motion Recorder. Several
displays may show one recorder (life size and a miniature).

**Important:**
- **It shows what THIS device recorded** — the person who did the attempt sees their paths; others see nothing (use On
  Shown Count Changed = 0 for a hint like "Paths are shown only to the person who did the attempt").

**Settings**

| Setting | Meaning |
|---|---|
| Recorder | The Motion Recorder whose paths are shown (required). |
| Show | What is shown at start: *None*, the *Last* finished path (default) or *All* kept paths. Show… / Hide calls switch it and it stays; a newly finished path is shown in the current choice. |
| Show While Recording | Also draw the running attempt's path as it grows — independent of *Show* (off by default). |
| Fade Older Paths | With several paths, older ones are drawn fainter, the newest at full colour (on by default). |
| Anchor | Optional: draw on a miniature instead of life size. Put an empty inside the miniature **at the point that matches the Motion Recorder's object** (same relative position and rotation) and scale it like the miniature (1:10 → 0.1). |
| Head / Left Hand / Right Hand Color | Default cyan / orange / magenta — put a small legend next to the paths. |
| Line Width | Metres at life size (default 0.006); on an anchor it shrinks with the anchor — on a 1:10 model use about 0.03 (the Check tab warns below 2 mm). |
| Line Material | Optional; it must use vertex colours (Sprites or Particles unlit), otherwise all paths take the material's colour and nothing fades. |
| Start And End Markers | Small spheres where each piece starts and ends (gaps = tracking lost, teleport). |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Shown Count Changed (int) | paths drawn now (0 = nothing to show here) — once at start and on every change | state | this device |
| On Shown Record Changed (int) | the Record Store index of the one path shown (-1 for none or several) — e.g. → show that attempt's time | state | this device |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `ShowLast()` | shows the newest finished path; new paths keep showing as they finish | set | this device |
| `ShowAll()` | shows all paths this device keeps | set | this device |
| `ShowPrevious()` / `ShowNext()` | steps to the previous / next (newer) of this device's paths, one at a time | step | this device |
| `ShowRecord(int)` | shows the Record Store's finished attempt at that index (0 = the oldest finished attempt) — someone else's attempt shows nothing | set | this device |
| `Hide()` | shows nothing until a Show… call | set | this device |

**Multiplayer:** shows what this device recorded; nothing is shared in this version.

**Saving:** — nothing: motion paths are never saved, and every session starts with the *Show* setting.


<a id="motion-path-display-pitfalls"></a>**Pitfalls**
- Only the recorded person sees anything ([R11](#rules)) — plan the station so the trainee looks at their own paths.
- A Line Material without vertex colours draws every path in one colour and nothing fades.
- On a miniature the lines shrink with the anchor; the Check tab warns below 2 mm.

<a id="reset-area"></a>

### 4.29 Reset Area

**Use it for:** a "Reset" button for a training station, a demo or a whole add-on — one call instead of one per object.
The area knows what belongs to the station: no Unsnap, ResetPosition or ResetGate calls of your own.

**Put it on:** the parent of everything that should be reset. Things that must survive the reset (results, the
operator's badge, a language choice) stay below it with a [Keep On Reset](#keep-on-reset) or a Keep setting.

**Settings**

| Setting | Meaning |
|---|---|
| Ordered Reset | Reset in a fixed order and let it settle before anything reports ([below](#reset-area-ordered)). Off (default): every component resets on its own, as before. |
| Settle Seconds | *Ordered Reset*: how long input below stays blocked and the Event Gates wait after a reset (default 1 s, at least 0.2 s) — time for objects to fly back and *Start Snapped* parts to snap in again. |
| Keep Record Stores | Record Stores below keep their records (and Motion Recorders their paths) — the station resets, the results stay. |
| Keep Player Badges | Player Badges below keep their holders (the operator stays the operator). |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Reset | after a reset — with *Ordered Reset* when the start values are back, before it has settled | moment | every device |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `ResetAll()` | puts every SDK component below the Reset Area back to its start values (except what it keeps) — fine from any event, from networked and local buttons alike | set | everyone |

Readable: `IsResetting` (*Ordered Reset*: true while the reset settles).

What `ResetAll()` resets (everything below the Reset Area, also inactive objects):

| Component | Back to |
|---|---|
| Interactive Button (Toggle) | *Start On* |
| Interactive Hinge | the pose built in the editor (angle 0) |
| Interactive Slide | position 0 (the pose built in the editor), moving there at *Move Speed*; a person holding it is let go (On Local Cancelled); *Locked* stays as it is |
| Synced Selector | *Start Selection* |
| Synced Mover | rest (or destination with *Start At Destination*) |
| Synced Animator | the Animator's values at start |
| Grabbable Spawner | the object back at the spawner, original size (out of hands and snap zones) |
| Spawner_SnapDropZone | released |
| Synced Timer | 0, not running (running from 0 with *Auto Start*) |
| Synced Delay | idle (waiting again with *Auto Start*); On Elapsed does not fire for the delay that was cut off |
| Hold Action | Waiting, no progress; whoever still holds lets go before a new run |
| Ride Area | *Start Stop* (riders on it are taken along), or the clip's start (playing again with *Play On Start*) |
| Synced Value | *Start Value* |
| Event Gate | *Fire Once*: allowed to fire again. Without *Ordered Reset* it can fire during the reset if its inputs are still met; with it, it waits until they drop once |
| Player Badge | nobody holds it, all places free — not with *Keep Player Badges* |
| Step Sequence | the first step, errors 0, *Fire Once*'s "completed" cleared (like `ResetSequence()`) |
| Group Value | everyone's value cleared (like `ResetAll()`): back to Start Value; with *Who Set A Value* nobody counts until they set one again |
| Group Ranking | nothing of its own: it follows its Group Value and is empty at once after the reset |
| Hit Target | hit count 0 (like `ResetCount()`) |
| Value Formula | *Continuous*: nothing of its own — it follows its sources. *On Call*: "never evaluated" — gate sources *Formula value is at least / at most* and formulas reading it get no value until the next `Evaluate()`; no events |
| Feedback | success and fail counts 0, sound and flash stopped; quiet again for *Quiet Seconds* |
| Record Store | no records, attempt numbers and the round back to 0 (like Clear All) — not with *Keep Record Stores* (then records, attempt numbers and the round stay) |
| Motion Recorder | the paths of the deleted records are gone — not with *Keep Record Stores* |
| Bot | stopped at the first text; hidden again with Autoplay *Presence Zone* |
| anything below a [Keep On Reset](#keep-on-reset) | unchanged |

**Networked off:** a component with *Networked* off holds a state of its own on each device, so its reset is not
written to the room. The reset reaches every device and each one puts its own copy back to the start value (a Synced
Selector to *Start Selection*, a Synced Value to *Start Value*).

<a id="reset-area-ordered"></a>

#### Ordered Reset

With *Ordered Reset* on, every device runs the reset in this order, from the moment it resets:

1. **Input below is blocked** — Interactive Buttons, Hinges, Slides and Grabbable Spawners below take no new press or grab
   (like an [Interaction Scope](#interaction-scope) that is closed), and a running press or grab ends (the press ends
   without a click, the part is let go). A Synced Selector's option buttons are Interactive Buttons and are blocked
   too. A Hold Action is not blocked itself: with a *Presence Zone*, *Tool* (Grab Events) or *Calls* source it can
   start counting again during the settle time.
2. **Timers and Hold Actions stop** (back to their start; a hold that was just completing is refused).
3. **Snap zones are released.**
4. **Everything else goes back to its start values** — objects back to their spawners, hinges, selectors, values …
5. **Event Gates below wait.** They follow their inputs but report nothing while the reset settles (*Settle Seconds*).
   Then each gate decides once, from its sources:
   - without *Fire Once*: only the net change — nothing if it is satisfied after the reset as it was before, else one
     On Satisfied / On Unsatisfied;
   - with *Fire Once*: it is cleared (`IsSatisfied` false). If its inputs are still met (a part outside the area still
     lies in a zone, a person still stands in the Presence Zone) it does **not** fire; it waits until the inputs drop
     once and fires the next time they are met. People joining later and the next session inherit the wait — also
     someone joining while the reset still settles.
6. **Input is allowed again.**

Controls below a [Keep On Reset](#keep-on-reset) stay usable during the reset; Event Gates *outside* the area are
not held (the Check tab notes a gate that follows sources inside the area). Areas inside each other that reset
together (one button calls both, or the outer area's On Reset calls the inner `ResetAll()`) each hold the gates below
them: a gate decides once, when the last of them has settled.

<a id="reset-area-keep"></a>

#### Keep: what survives a reset

Tick *Keep Record Stores* / *Keep Player Badges*, or put a [Keep On Reset](#keep-on-reset) on any object below the
area: that object and everything below it is left as it is (a language selector, a score that counts across resets, the
operator's badge). No need to move such objects outside the station any more.

**Multiplayer:** The reset happens on every device at once; objects below inactive parents (e.g. a hidden chapter)
start from their editor values when they become active. **Late joiners:** the reset is a moment, not state, and is
never repeated for someone who joins later or comes back. On Reset does not run for them; they read the state the
components hold after the reset. The reset counter starts again at 0 in every session and is never saved, so a restored
session knows nothing of earlier resets. **Late actions do not come back:** every reset counts up a
number for the area; a snap, a selection, a value, a timer change, a gate latch or a Record Store mark that someone
made just before they saw the reset is dropped when it arrives after it — it does not bring the old state back.
Each value is judged on its own (a late lock does not discard a fresh snap), two people resetting at the same moment
count up twice, and a change made right after a reset that came in through a networked button counts as after it.
The very first reset of an area in a session counts without that check: two people resetting it at the same moment
then count once.

**Saving:** — nothing of its own. A reset changes the state of the session; the saved workspace follows with the
next save.


<a id="reset-area-pitfalls"></a>**Pitfalls**
- It resets the state of the session, not the saved workspace (that is replaced by the next save anyway).
- Without *Ordered Reset*, *Fire Once* Event Gates below it are cleared too, and if the gate's inputs are still met at
  that moment — a part still lies in a zone that is released later in the same reset — it fires again. Turn on
  *Ordered Reset* instead of chaining your own reset order (Unsnap → ResetAll → ResetGate); the Check tab lists calls
  the area already does.
- Changes made during the reset are no new user actions: do not count them (wire counters to the user's events, not
  to On Unsnapped of a reset).
- *Ordered Reset* blocks the controls below for *Settle Seconds* — also the reset button itself, if it sits below.
- A Fire Once gate whose inputs stay met after an *Ordered Reset* (a person standing in the start zone) fires only after
  they leave and come back. If the next run should start right away, start it from On Reset instead — with set calls
  only (`StartTimer()`, `Select(1)`): On Reset runs on every device, so a Record Store `Begin()` or a Player Badge
  `GiveToMe()` belongs to the person's own event (On Local Entered, a button's On Clicked), never to On Reset.

<a id="keep-on-reset"></a>

### 4.30 Keep On Reset

**Use it for:** something inside a station that a [Reset Area](#reset-area) must leave alone — a language selector, a
score that counts across resets, the operator's badge, the station's results.

**Put it on:** the object to keep (it covers everything below it). It needs a Reset Area above it; a Reset Area further
**below** it still resets what is below that inner area.

**Settings:** —

**Events:** —

**Methods:** —

**Multiplayer:** — nothing of its own; every device's Reset Area skips the same objects. Controls below it stay usable
while an *Ordered Reset* settles.

**Saving:** —

<a id="keep-on-reset-pitfalls"></a>**Pitfalls**
- On the Reset Area's own object it keeps nothing — put it on a child (the Check tab warns).
- Kept objects also keep their late writes: a selection made just before the reset stays (nothing was reset).

<a id="ride-area"></a>

### 4.31 Ride Area

**Use it for:** a floor that moves and takes the people standing on it along — a lift between floors, a shuttle or
ferry from A to B in any direction, a turning platform, a platform flying a pre-animated path. It is a real ride (no
fade and jump): people stay where they stand on it, can look around, walk on it and hold objects.

**Put it on:** the moving object itself — the cabin or platform with its floor colliders, walls, railings, buttons
and seats below it. The Ride Area moves this object; nothing else may move it (no Animator, Synced Mover or Synced
Animator on the same object — the Check tab flags it).

**Settings**

| Setting | Meaning |
|---|---|
| Motion | *Stops*: between stop markers. *Clip*: plays an Animation Clip on this object. |
| Stops | One entry per stop (stop 0 is the first): a **Marker** (empty GameObject **outside** the Ride Area) plus its own events *On Arrived* / *On Leaving* (e.g. this floor's doors and lamps). **Add Stop Here** (right-click the component) creates the marker for you: an empty object next to the Ride Area (same parent), at the Ride Area's current position and rotation, appended as the last stop. The Ride Area's **pivot goes exactly onto the marker's position and rotation**. Quickest way: move the Ride Area to the stop in the editor, right-click the component → **Add Stop Here**, repeat. Selected, it shows its outline at every stop. |
| Start Stop | Stop where the session starts. Put the Ride Area there in the editor too (otherwise it jumps onto the marker at start — the Check tab warns). A saved session starts at the stop it was saved at. |
| Speed / Acceleration | Top speed (m/s, default 1) and how gently it speeds up and slows down (m/s², default 0.5). A pure turn takes time too. |
| Departure Delay | Seconds between a request and the start of the motion (default 1) — time for doors to close. It counts from every request, for a clip ride too (`PlayClip()`, `PlayClipBackward()`); a clip that starts by itself with *Play On Start* (session start, after a Reset Area reset) has none. A call for the stop it already stands at or travels to is ignored, so it has no delay either. *On Leaving* / *On Started* fire at the request, *On Departed* (App from API level 6, [app version](#app-version)) when the motion really begins. |
| Remember Calls | On (default): a call while it travels is served after it arrived (one call, the latest wins): *On Leaving* / *On Started* fire *Wait At Stop* seconds after the arrival and the motion begins *Departure Delay* later still. Off: calls while it travels are ignored. |
| Wait At Stop | Seconds it stands at a stop before it leaves for a remembered call (default 3 — time to get off). |
| Wrap Around | On (default): *Next* after the last stop goes to the first, *Previous* before the first to the last (a shuttle). Off: they do nothing there (Up/Down buttons of a lift). |
| Clip | Animation of this object, made in Unity's Animation window **on this object** (not a child). No Animator needed. |
| Playback | *Loop* (the clip must end where it starts), *Ping Pong* (back and forth), *Once* (`PlayClip` rides it once and it holds at the end; `PlayClipBackward` rides it back). |
| Play On Start | Clip starts by itself at session start (and after a Reset Area reset) — for Loop / Ping Pong flights. **Turn it off for Once rides** started by a button. |
| Carry Rotation | *Yaw Only* (default): turns about the vertical axis turn the riders along. *None*: riders keep their view direction (more comfortable for long turning flights). Tilt is never passed on — riders stay level. |
| Boarding Size / Center | Optional box in this object's space that counts as "on board". Size 0 (default) = whoever stands on a floor collider below this object. |
| Networked | On (default): the same motion for everyone in the session. Off: each person has their own. |
| Save With Session | On (default): its position is kept in the workspace's saved state (what exactly: **Saving**). Off: every session starts from the editor values. |

**Getting on and off**
- On: teleport onto its floor (or a seat on it), or walk onto it while it stands still.
- Off: teleport away, or walk off while it stands still (counts after about a second, so leaning over the railing
  does not drop you).
- While it moves, riders stay on board — leaning out or turning does not drop them, and it never picks up people it
  passes.
- Seats and stand points: Spawner_TeleportDestination ([§6.2](#teleport-destination)) **below** the Ride Area ride
  along; teleporting to one while it moves lands where it is now.

**Comfort**
- Speed up to 1.5 m/s, gentle Acceleration (0.5 m/s² is a calm lift).
- Turn either standing still (a stop that only turns) or slowly; do not turn and travel fast at the same time.
- Clips: ease in / ease out at the keys (default "Auto" tangents), no sudden changes of direction; long turning
  flights feel better with Carry Rotation *None*.
- Walls or railings and a visible horizon help; never tilt the floor (riders stay level anyway).

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Arrived | it arrived at a stop, at the end of a Once clip, or back at the start after `PlayClipBackward()` — also once at start and for late joiners while it stands there: shows the current state (doors open on this floor, lamps) | state | every device |
| On Stop Reached (int) | the number of the stop it arrived at (0 = first), same timing as On Arrived — e.g. a floor display | state | every device |
| A stop's On Arrived | it arrived at this stop, same timing as On Arrived | state | every device |
| On Started | a ride was requested (towards a stop, or a clip), seen live; fires at the request, before Departure Delay | moment | every device |
| On Departed | it really sets off: Departure Delay is over and the motion begins (a clip starts playing) — once per ride, after On Started and A stop's On Leaving, before On Ride Finished. For the doors that are shut by now, a departure chime, the motor sound. Seen live only, never at start or for late joiners. App from API level 6 ([app version](#app-version)) | moment | every device |
| A stop's On Leaving | it is about to leave this stop (at the request, before Departure Delay) | moment | every device |
| On Ride Finished | a ride just ended — only seen live, never at start or for late joiners: chimes, sounds | moment | every device |
| On Local Boarded / On Local Left | the person on this device got on / off ([R10](#rules)) | moment | this device |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `GoToStop(int)` | Stops: travels to that stop (0 = first). While it travels: remembered (Remember Calls) or ignored | set | everyone |
| `Next()` / `Previous()` | Stops: travels to the next / previous stop (see Wrap Around) | step | everyone |
| `PlayClip()` | Clip: starts playing (Once: from the start; ignored while it plays or when it stands at the end) | set | everyone |
| `PlayClipBackward()` | Clip, Once: rides the clip back from its end to the start (ignored unless it stands at the end) | set | everyone |
| `StopClip()` | Clip: stops and **jumps** back to the start of the clip, riders with it | set | everyone |
| `ResetToStart()` | back to the start stop (riders with it) or the clip's start — what a [Reset Area](#reset-area) does; named like on the other components it resets ([which parts](#hasstate-and-resettostart)). App from API level 6 ([app version](#app-version)) | set | everyone |

All of them are fine from any button's On Clicked — a networked press counts once. `Next()` and `Previous()` are step
calls ([set or step](#set-or-step)): never from a state event or a timer ([R4](#rules)); use `GoToStop(n)` there.
"Everyone" means with Networked on; with Networked off they move this person's own ride.

Readable: `IsMoving` (a ride is under way, including Departure Delay, or a clip plays) · `CurrentStop` (the stop it
stands at or last left, -1 = none and with motion Clip) · `TargetStop` (the stop it travels to, -1 with motion Clip) ·
`IsLocalPlayerOnBoard` · `HasState` (this copy has its state: its own at start, the room's for a person joining later —
App from API level 6, [app version](#app-version)).

**As a source (App from API level 6, [app version](#app-version)):** a Ride Area is an Event Gate and Value Formula
source. An [Event Gate](#event-gate) input follows *Stands at stop N* (the *Stop*, 0 = first: on while it stands there,
off from the request until it arrived — the doors of the stop it is about to leave are closing) or *Moving* (from the
request, *Departure Delay* included, until it arrived; with motion Clip: the clip plays). A [Value Formula](#value-formula)
row reads *Moving* (0/1), *Current stop* or *Target stop*; with motion Clip both stop numbers read -1 (the Check tab
warns) and *Moving* is the clip playing — a stopped or ended Once clip is not moving. Shared when *Networked* is on, this
device's own with *Networked* off; a gate or formula waits for `HasState` before it reads the Ride Area.

**Multiplayer:** Same motion for everyone, computed from the shared session time — late joiners see it
where it is now, also mid-ride, but it stands still for about a second after they join, until their device knows the
session time. For a ride already under way they get no On Started, On Leaving, On Departed or On Ride Finished, only the arrival
events of where it stands. Someone who loses the connection mid-ride keeps riding on their device's own clock until the
connection times out; coming back, they see the ride where it is now, like a late joiner, and rides that started or
ended while they were away fire no events. Every device carries
its own person. The others see a rider's avatar slightly behind
the floor while it moves (about speed × 0.15 s: 20 cm at 1.5 m/s, gone when it stops) — keep it at **1.5 m/s or
slower** and give the cabin walls; the Check tab warns above. Two people calling different stops at the same moment:
the last call wins (a short correction at the start of the ride).

**Saving:** with Save With Session on (default): the stop it was at (a ride in progress — and a remembered call —
counts as arrived); a looping clip keeps playing; a Once ride in progress counts as arrived at its end. Off: every
session starts from the editor values (Start Stop, Play On Start).

<a id="ride-area-known-limits"></a>**Known limits.** A Ride Area is not a condition of an Interaction Scope: block or show things by the shuttle's position
with a Synced Selector set from On Stop Reached. On an app older than API level 6
([app version](#app-version)) it is not an Event Gate or Value Formula source either, and no event marks the start of the
motion after *Departure Delay*: On Started and a stop's On Leaving fire at the request.


<a id="ride-area-pitfalls"></a>**Pitfalls**
- Stop markers below the Ride Area move along — keep them outside (siblings). So in a Spawnable Object the Ride Area
  is not the prefab root but a child next to its markers.
- A clip stores absolute positions of the object (in its parent's space): moving the object in the editor afterwards
  does not move the flight. Move the parent instead.
- Loose physics objects lying on it are not carried (they would fall off differently for everyone) — make them
  kinematic. Objects people hold are carried.
- If the Ride Area is hidden or switched off mid-ride, the ride ends for its riders where they are.
- A Reset Area above it puts it back at its start stop (riders with it) or restarts the clip.
- Do not put a spawn point on it (the session may restore it somewhere else).
- Nested Ride Areas (a car on a ferry) work: the innermost one carries.

<a id="bot"></a>

### 4.32 Bot

**Use it for:** a character that talks people through a station with a spoken voice, a moving mouth and captions:
a welcome at the entrance, a guided tour through an exhibit, step-by-step instructions at a training place.

**Put it on:** an empty object where the character should stand (or set *Body Anchor*). With Body *Infobot* RAUM
places its Infobot there when the session starts; with Body *Custom* your own model with a Bot Body ([§4.33](#bot-body)) speaks.
Write the texts into the list in the Inspector; each text has a mood and optional cues.

**Important:**
- **The Bot speaks only in the RAUM app, not in Unity's Play mode** — in the editor nothing is heard.
- **How the voice works:** each device generates the voice live the first time a text is played (a text-to-speech
  service) and keeps it in a cache on that device. The **first play of a text waits for the voice, usually one to two
  seconds** (longer for long texts); a text already in the device's cache starts almost at once. With Autoplay
  *Presence Zone* every device starts preparing the first text as soon as someone enters the zone.
- If the RAUM app has no voice service configured, On Failed reports "The voice service is not available in this RAUM
  app. Please tell your RAUM contact." and the Bot shows its texts instead of speaking them (**When the voice fails**).

**Settings**

| Setting | Meaning |
|---|---|
| Texts | The texts, in order. Each has *Text*, *Mood* (Neutral, Friendly, Sad, Annoyed, Excited) and *Cues* (words sent to On Cue when this text starts, e.g. `lamp_on`). Mood drives On Mood Changed and the Mood parameter of your own Bot Body; the Infobot and the voice ignore it. |
| Body | *Infobot*: RAUM's Infobot character. *Custom*: your model with a Bot Body. |
| Body Anchor | Where the Infobot stands — a point on the floor. Empty = this object. |
| Hover Height | Infobot only: how high it floats above the Body Anchor (metres, default 1.5 = eye level). 0 = right at the anchor, for an anchor you placed in the air yourself. |
| Custom Body | Body Custom only: your Bot Body. Empty = the Bot speaks without a body. |
| Show Captions | The Infobot shows what it says on a card above its head, turned to each viewer: 0.9 m wide, two lines; a longer text turns the page as the Bot speaks. On by default. |
| Language | The language the texts are written in, as a language code: `de-DE`, `en-US`, `en-GB`, `fr-FR`, `nl-NL`, `ja-JP` … (not a word like `deutsch`). RAUM has its own voices for German, English (US, GB), French, Spanish, Italian, Dutch, Portuguese (BR, PT), Polish, Czech, Hungarian, Swedish, Danish, Norwegian, Finnish, Greek, Turkish, Russian, Chinese (zh-CN), Japanese and Korean; any other language is read by a multilingual voice — check the pronunciation. The Check tab warns about both. |
| Voice Gender / Voice Name | Female or male; RAUM picks a voice for the language. *Voice Name* sets an exact voice of the voice service instead (e.g. `de-DE-KatjaNeural`). |
| Speaking Rate | How fast the Bot speaks, 0.5–2 (1 = normal). |
| Translate / Fixed Language | *None*: speak the texts as written. *Workspace Language*: translate into the language set for the workspace. *Fixed*: translate into *Fixed Language* (a language code; empty = nothing is translated). |
| Volume | Loudness on this device (0–1). |
| Hearing Distance | Metres from the Bot at which it falls silent (2–30, default 8). Full loudness up to 1 m, then softer and softer until silence at this distance: people farther away hear nothing, so several Bots in one hall stay apart. |
| Play Order | *Single*: Play speaks one text; Next/Previous choose which. *Sequence*: Play speaks all texts in a row from the current one; after the last text, the next Play starts at the first. |
| Gap Seconds | Sequence only: seconds between two texts, a slider from 0 to 30 (default 1). |
| Autoplay / Presence Zone | *None*: only Play starts it. *Presence Zone*: the Bot is hidden until the first person enters the zone ([§4.18](#presence-zone)), then appears and starts at the first text; it stops and disappears when the last person leaves. |
| Networked | On (default): everyone hears the same text at the same time. Off: every person has their own Bot at the same spot and controls it alone — the others see that Bot standing still. With Autoplay Presence Zone, every person's Bot starts as soon as anyone enters the zone. |
| Save With Session | Keep which text the Bot is at in the workspace's saved state. Off by default: a Bot usually should greet the next session from its first text. |

**When the voice fails:** a device waits for a voice 8 seconds plus 1 second per 200 characters of the text (at most
60 seconds). If the voice is not ready by then, or the voice service refuses it, On Failed reports why. With Show
Captions on (Infobot) or On Full Text Changed wired in the Inspector, **the text is shown instead and the Bot goes
on**: the text stays on the card for a reading time (3 seconds, or 0.06 seconds per character for longer texts),
then the Sequence continues with the next text. Without anything to show it, the Bot stops and Play works again.

**Empty texts:** an empty entry in the list is passed over in silence: its On Text Started and On Text Finished
still fire, nothing is spoken, no On Failed, and a Sequence goes on after the gap. The numbers of the other texts stay
as in the Inspector. The Check tab warns about empty texts.

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Playing Changed (bool) | true from Play until the Bot stops or finishes (also while the voice is prepared, while paused and between two texts), then false — e.g. for the look of a Play/Pause button | state | every device |
| On Paused Changed (bool) | true while paused, false otherwise | state | every device |
| On Full Text Changed (string) | the whole text being spoken now (translated) — for your own text field | state | every device |
| On Caption Changed (string) | the few words spoken right now — for subtitles | state (late joiners get the current words) | every device |
| On Mood Changed (int) | the mood of the current text (Neutral = 0 … Excited = 4) | state | every device |
| On Appeared / On Disappeared | the body is shown / hidden | state (late joiners: once, if it differs from the start) | every device |
| On Started | the Bot starts speaking (Play, Replay, `PlayText(int)`, Autoplay). `PlayText(int)` restarts the run on every device, so On Started fires again everywhere | moment | every device |
| On Text Started / On Text Finished (int) | a text starts / was spoken to the end, with its number (0 = first) | moment | every device |
| On Cue (string) | a cue of the text that starts | moment | every device |
| On Finished | the last text of a Sequence (Single: the one text) was spoken to the end; never after Stop | moment | every device |
| On Loading Changed (bool) | this device prepares a voice (true) / is done (false) | moment (each change) | this device |
| On Failed (string) | this device could not prepare the voice, with the reason; with Show Captions (Infobot) or On Full Text Changed wired the text is shown instead and the Bot goes on, otherwise the Bot is idle and Play works again | moment | this device |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `Play()` | speaks the current text (Sequence: from there on); shows the Bot if hidden; continues a paused text | set | everyone |
| `TogglePause()` | one button for play and pause: pauses a playing Bot, continues a paused one, otherwise starts it like Play | step | everyone |
| `Pause()` / `Resume()` | pauses in the middle of the text / continues there. Pressed while the voice is prepared or between two texts, Pause pauses before the coming text; Resume or Play then starts it | set | everyone |
| `Stop()` | stops; the current text stays, Play starts it from the beginning | set | everyone |
| `Replay()` | the current text again from the beginning | step | everyone |
| `Next()` / `Previous()` | the next / previous text, spoken at once if the Bot was speaking; nothing happens past the first or last text | step | everyone |
| `GoTo(int)` | the text with this number (0 = first), spoken at once if the Bot was speaking. Takes a Static number or a *Dynamic int* | set | everyone |
| `PlayText(int)` | goes to the text with this number (0 = first) and speaks it from the beginning, also while another text plays (Sequence: from there on); shows the Bot if hidden. A fixed result, so it is fine from a Presence Zone's On Local Entered: every entrant restarts the greeting, for everyone (*Networked* on) or on their own device (off). A call that reaches a device as a replay (a late joiner, a state event) does nothing. App from API level 6 ([app version](#app-version)) | set | everyone |
| `Appear()` / `Disappear()` | shows / hides the body; Disappear also stops | set | everyone |
| `SetVolume(float)` | loudness on this device (0–1) | set | this device |

All of them can be wired in the Inspector and are fine from any button's On Clicked (Button mode, networked or not): a
networked press counts once. "Everyone" means with Networked on, whoever calls them; with Networked off they act for
this person's own Bot. Step calls ([set or step](#set-or-step)) never from a state event ([R4](#rules)).

Readable: `IsPlaying` · `IsPaused` · `IsVisible` · `CurrentIndex` (number of the current text, 0 = first) ·
`TextCount` · `CurrentText` (as spoken, translated; "" before the first play).

**Multiplayer:** Everyone hears the same text at the same moment, and a late joiner hears the rest of the current
text. Play, Pause, Next and the other methods act for everyone, whoever calls them (Networked on). With Autoplay
Presence Zone the device of the person who entered starts the Bot; the others prepare the voice and follow. A device
that cannot get the voice shows the text instead (with Show Captions or On Full Text Changed wired) and stays in step
with the others. With nothing to show it, a following device stays silent while the others go on, and the starting
device stops the Bot for everyone. When the Presence Zone empties, the Bot stops and disappears for everyone — also when
the only person inside loses the connection (the zone counts them out after about 10 s). Back in the zone, the Bot starts
again at the first text. Offline, or with Networked off, everything runs on the device alone.

**Saving:** with Save With Session on, which text the Bot is at; the next session starts from it. Off by default.
Never saved: whether the Bot was speaking, paused or visible — a saved Bot starts silent on its text, shown as at a
fresh start (hidden only with *Autoplay* = Presence Zone, until someone steps in).

<a id="bot-known-limits"></a>**Known limits.** A Bot speaks the texts you wrote: it cannot say names or build a text from a value (one text per
case instead, picked with `GoTo(i)`). Autoplay *Presence Zone* starts it for the first person who enters;
`PlayText(0)` from the zone's On Local Entered greets each one. Bot Conversation is not in this release ([4.34](#bot-conversation),
[SDK-170](#what-the-sdk-does-not-do)).


<a id="bot-pitfalls"></a>**Pitfalls**
- Wire the Bot from **On Clicked** (Button mode, networked or not): the Bot shares its playback by itself. Avoid a
  networked Toggle's On Toggle On/Off: it runs on every device and again for late joiners, so `Next()` there
  steps once per person.
- On Started, On Cue, On Text Started / Finished and On Finished fire on **every device** that hears the Bot. Wire
  them to local things or to set calls (`Select(n)`, `SetOn(true)`, Animator Set Bool), never to step calls
  (`Next()`, `Add()`, `ToggleState()`), or each person adds a step.
- Nothing starts a Bot with Autoplay None by itself: set Autoplay to Presence Zone or wire a button to `Play()` or
  `TogglePause()`. The Check tab warns.
- The first play of a text is not instant (**How the voice works**). Let a Presence Zone start the Bot, or play the
  first text while people walk up, rather than expecting a button press to start speaking at once.
- Do not put the Presence Zone below the Body Anchor or the Custom Body (it would move or be switched off with the
  body), and do not put the Bot below a Role/Badge Visibility in Deactivate Children mode: people who are not allowed
  neither see nor hear it. The Check tab warns.
- Role or Badge Visibility hide the body but people still hear the Bot (its voice keeps playing, so the shared
  playback stays in step for everyone). To keep a Bot to one area, use Hearing Distance and the Presence Zone.
- *Voice Name* wins over Translate: with translation, leave it empty so RAUM picks a voice for the target language.
- Long texts take longer to prepare and can run into the waiting time (**When the voice fails**); split a long
  explanation into several texts of a few sentences each.

<a id="bot-body"></a>

### 4.33 Bot Body

**Use it for:** your own character as the body of a Bot ([§4.32](#bot)) or a Bot Conversation
([§4.34](#bot-conversation)): Body = Custom, Custom Body = this.

**Put it on:** the root of your model — a child of the Bot or anywhere else in the scene, never the Bot's own object
or one of its parents (Disappear switches the body off). Everything is optional: a body without an Animator is
simply shown and hidden.

**Settings**

| Setting | Meaning |
|---|---|
| Animator | Layer 0 states used when they exist: `Appear`, `Idle`, `Thinking` (while the voice is prepared; for a Bot Conversation also while it works on an answer), `Talking`, `Disappear`. An int parameter `Mood` receives the mood of the current text (Neutral = 0, Friendly = 1, Sad = 2, Annoyed = 3, Excited = 4). |
| Mouth Renderer | The Skinned Mesh Renderer with the mouth. |
| Viseme Blend Shapes | For each of the 22 mouth shapes (table **Mouth shapes**): the blendshape on the Mouth Renderer (none = not used). The Inspector shows them as a list of shape → blendshape name; **Auto-map mouth shapes** fills it from the blendshape names (expression/FACS, Meta viseme and ARKit naming). |
| Mouth Material Property | Optional float on the Mouth Renderer's material (e.g. `_SpeechMasks`): opens while a sound is spoken, 0 at silence. |
| Mouth Strength | How far the mouth opens, 0.1–1 (default 1 = the blendshapes at full weight). Lower it when your shapes look too strong for speech. Also scales the Mouth Material Property. |
| Mouth Blend Seconds | Time to blend from one mouth shape to the next (default 0.07; 0 = switch at once). 0.05–0.1 looks like speech; longer looks mumbled. |
| Look At Bone | Optional: this bone's forward (+Z) axis turns towards the viewer while the Bot speaks or appears (on each device towards that person, up to 120° per second), and is released when idle. Empty = the model does not turn. |

Without a `Disappear` state the object is switched off when the Bot disappears; with one, the state plays and the
object stays on (end the clip with the model scaled to zero or hidden).

**Mouth shapes** (the 22 shapes the voice service reports while speaking, with English examples):

| Id | Sounds | Id | Sounds | Id | Sounds |
|---|---|---|---|---|---|
| 0 | silence | 8 | o (go) | 15 | s, z |
| 1 | a (cat), uh | 9 | ow (now) | 16 | sh, ch, j |
| 2 | ah (father) | 10 | oy (boy) | 17 | th (the) |
| 3 | aw (law) | 11 | eye (my) | 18 | f, v |
| 4 | e (bed), oo (book) | 12 | h | 19 | d, t, n, th (thin) |
| 5 | er (bird) | 13 | r | 20 | k, g, ng |
| 6 | y, ee (see), i (sit) | 14 | l | 21 | p, b, m |
| 7 | w, oo (food) | | | | |

Seven to ten blendshapes are enough: give similar sounds the same index (e.g. 1, 2, 9, 11 = open; 21 = closed lips).

**Events:** — use the events of its Bot ([§4.32](#bot)) or Bot Conversation ([§4.34](#bot-conversation)).

**Methods:** —

**Multiplayer:** It follows its Bot, so everyone sees the same state, mood and mouth. With a Bot Conversation it shows
what the conversation does on each device (that one runs on each person's own device). The Look At Bone turns towards
each viewer on their own device.

**Saving:** — nothing of its own; it shows what its Bot does.


<a id="bot-body-pitfalls"></a>**Pitfalls**
- Never put it on the Bot's own object or one of its parents: Disappear would switch off the Bot too.
- Without a `Disappear` state the body vanishes at once; add one for a fade or a shrink.

#### Mouth shape mapping (Auto-map)

**Mapping for models with expression (FACS-style) blendshapes.** This table was tested with `jawDrop`, `lipFunneler`,
`lipPucker`, `lipStretcher`, `lipPressor`, `lipSuck` and `upperLipRaiser`. Seven blendshapes cover all 22 shapes.

| Mouth shape ids | Blendshape | Looks like |
|---|---|---|
| 0 | none (-1) | silence |
| 1, 2, 9, 11, 12, 20 | `jawDrop` | open |
| 3, 5, 8, 10, 13, 16 | `lipFunneler` | rounded |
| 4, 6, 15 | `lipStretcher` | wide |
| 7 | `lipPucker` | pursed |
| 14, 17, 19 | `upperLipRaiser` | tongue and teeth sounds |
| 18 | `lipSuck` | f, v: lower lip under the teeth |
| 21 | `lipPressor` | p, b, m: lips closed |

*Auto-map* produces exactly this table for expression names; the list in the Inspector shows it as shape → blendshape name.

**Other model types** — *Auto-map* fills these as below (checked against their naming, not yet on a real model of that kind):
- *Ready viseme blendshapes* (Oculus/Meta style: `viseme_aa`, `viseme_O`, `viseme_PP` …): map each of the 22 shapes to
  the nearest viseme blendshape, e.g. 21 → `viseme_PP`, 18 → `viseme_FF`, 7 and 8 → `viseme_O`.
- *ARKit-style blendshapes:* open → `jawOpen`; rounded → `mouthFunnel`; pursed → `mouthPucker`; wide →
  `mouthStretch_L` or `_R` (pick one side, or use a combined shape if your model has one); closed → `mouthClose` or
  `mouthPressLeft`; f, v → `mouthRollLower`.

<a id="bot-conversation"></a>

### 4.34 Bot Conversation (not in this SDK release)

A character people talk with by voice or prepared questions, answered by a persona set up in RAUM Manage. It needs a
RAUM speech relay service and a microphone path on every device, neither of which is released yet, so the component is
not part of this SDK: it is not in the Building Blocks window and not in the shipped scripts. For a character with fixed
texts in a fixed order use the Bot ([§4.32](#bot)); a Bot Body ([§4.33](#bot-body)) built for it will serve the Bot
Conversation too when it ships. See the [RAUM Help Center](https://beta.raum.app/academy/help) for the date.

<a id="bot-conversation-pitfalls"></a><a id="ref-bot-conversation"></a>

<a id="music-speaker-group"></a>

### 4.35 Music Speaker Group

**Use it for:** making the music station's speakers follow your content — the hall's music fades out with a mood
slider, the lobby and the hall play different stations, the doorway lets the other room's music through while a
door is open.

**Put it on:** an empty object above the speaker placeholders of one area (empty *Speakers* = every
Spawner_MusicSpeaker below), or list the placeholders.

**Settings**

| Setting | Meaning |
|---|---|
| Speakers | The speaker placeholders of this group. Empty = every Spawner_MusicSpeaker below this object, also inactive ones. |
| Fade Seconds | Seconds Fade In and Fade Out take (default 1). 0 = switch at once. |

**Events:** —

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `SetLevel(0..1)` | sets the loudness of every speaker of the group (0 = silent, 1 = the music station's volume) | set | this device |
| `SetMuted(bool)` | mutes or unmutes every speaker of the group | set | this device |
| `FadeIn()` | fades to full level over *Fade Seconds* | set | this device |
| `FadeOut()` | fades to silence over *Fade Seconds* | set | this device |

Every one acts for the person whose device runs it (R7); the music station's own volume stays untouched and the
person's position still decides what they hear.

**Multiplayer:** Nothing is shared: each device sets its own speakers. Call the methods from shared state so everyone
gets the same result: a Synced Selector's option events, an Interactive Hinge's On Opened / On Closed, an Event
Gate's On Satisfied / On Unsatisfied, a Synced Value's On Normalized Changed.

**Saving:** — (it keeps no state; the shared state you drive it from is what is saved).

<a id="music-speaker-group-known-limits"></a>**Known limits.** A speaker's *Station* link works offline only; in a session every speaker plays the first
station, so plan one music station per location ([SDK-144](#what-the-sdk-does-not-do)).


<a id="music-speaker-group-pitfalls"></a>**Pitfalls**
- A speaker never gets louder than the music station plays; Level 1 is the station's volume.
- *Station* must point at a Spawner_MusicStation or MusicStationDouble; whether a location may hold two stations
  depends on the workspace configuration in RAUM — see the [RAUM Help Center](https://beta.raum.app/academy/help) before building on it.
- *Station* takes effect offline (demo runs). In a session the link from a speaker to its station is not
  applied yet (SDK-144): after a short wait such a speaker plays the first station, as if *Station* were empty, and says
  so once in the log. Different music per room in a session comes with that item; until then plan one station per
  location.

<a id="debug-visibility"></a>

### 4.36 Debug Visibility

**Use it for:** diagnostics only the team should see — test buttons, state lamps, value readouts, a "reload" or
"fill up" shortcut for testing.

**Put it on:** the parent of everything that belongs to the diagnostics. Set it once instead of on every lamp.

**Settings**

| Setting | Meaning |
|---|---|
| When Hidden | *Hide And Disable Colliders* (default): renderers, colliders and canvases below switch off while the workspace's debug setting is off; everything keeps running. *Deactivate Children*: the children are deactivated. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Debug On / On Debug Off | once at start and when the workspace's debug setting changes | state | this device |

**Methods:** —

Readable: `IsShown` (true outside a session).

**Multiplayer:** Nothing is shared, but the setting is the workspace's, so everyone in the location sees the same:
the content is shown while the workspace's debug setting is on and hidden for everyone while it is off. Switching
the setting during a session shows or hides it within about a second. Effects of a hidden test button pressed by
someone else still reach everyone.

<a id="debug-visibility-setting"></a>**Switching the debug setting.** In the RAUM web backend open the workspace's
configuration; under **Developer Mode → Debug** tick **Debug** and save (the neighbouring *Debug audio* and *Debug UI*
are separate settings and do not affect this component). Whether you see the *Developer Mode* section depends on your
account's rights — UNVERIFIED which roles see it; see the [RAUM Help Center](https://beta.raum.app/academy/help) if it is missing. Untick it before the
workspace is used by visitors.

<a id="debug-or-role"></a>**Debug Visibility or Role Visibility?** A role says *who* sees something, the debug setting
says *when* (while the team is testing). Use Role Visibility for staff controls that stay in the live workspace, Debug
Visibility for diagnostics nobody should see in normal use, and both nested (Debug Visibility on the parent, Role
Visibility below, or the other way round) for diagnostics only staff see while testing — content shows only when both
allow it.

**Saving:** —


<a id="debug-visibility-pitfalls"></a>**Pitfalls**
- Outside a session (editor test) the content is shown.
- An older RAUM app without this component shows the content to everyone (the component is missing there). Check the
  app version you deliver for ([which app version](#app-version)), or keep test controls harmless.
- It is not a role check: anyone in a debug workspace sees the content. For staff-only controls use Role Visibility
  ([§4.22](#role-visibility)).
- *Deactivate Children* switches the direct children back ON when the setting turns on — also children something
  else switched off. Put those one level deeper (the Check tab flags it), like Role Visibility.

<a id="step-sequence"></a>

### 4.37 Step Sequence

**Use it for:** things that must happen **in a set order** — parts assembled one after the other, a keypad code,
riddles solved in a row, a checklist. The order is the condition: a wrong order is counted (and can set the sequence
back), a removed part takes it back to that step, and when the last step is done it is completed.

**Put it on:** any object that stays active, for example next to the station. It is not the same as a
[Synced Selector](#synced-selector) (a tour that *sets* its step, nothing checks it) or an [Event Gate](#event-gate)
(all inputs at once, in any order).

A step is done in one of two ways:
- **With a source:** the component whose state marks the step — a [Snap Drop Zone](#snap-drop-zone) *Occupied*, a hinge
  *Open*, a selector *Option is selected* — exactly as an [Event Gate input](#event-gate-sources). The step is done
  while that state is on; it needs no wiring.
- **Without a source:** done by a call — `SetStepDone(i)` from a state event (a toggle button), or `Step(id)` from a
  button press (a keypad key).

**Settings**

| Setting | Meaning |
|---|---|
| Steps | One box per step, in their order (first = 0): *Name* (for your overview; the box is titled `0 · Name`), the optional *Source* row and, for a step without a source, an *Id*. *Add step* / *−* / ↑ ↓ add, remove and move steps. |
| Steps → Source | Optional: the object whose state marks the step. Drag the object; if it has several components, drag the component itself. Empty = the step is done by `SetStepDone(i)` or `Step(id)`. |
| Steps → State | Which state of the source marks the step done — the list shows the states of that component, see the [Event Gate sources](#event-gate-sources). |
| Steps → Step / Option / Limit / People | Only for the states that need a number: *Option is selected* (the option), *Value at least / at most* (the limit), *At least N people inside* (N), a Step Sequence's *At step N or later* (the step). |
| Steps → Invert | The step is done while the state is **not** true. |
| Steps → Id | Only for a step without a source: `Step(id)` matches it. Several steps may have the same id (a code 1-9-1-9). A new step gets its index as id. |
| On Wrong Step | What a step done out of order does. *Count Only*: count it, the progress stays. *Back One Step*: count it and go back one step. *Reset All*: count it and start again at the first step. |
| Regression | On (default): a done step whose source turns off (a part taken out) sets the sequence back to that step (On Regressed). Off: done stays done. |
| Fire Once | Once completed, stay completed — ignore every step, no wrong steps, no regression — until `ResetSequence()` or a Reset Area. On Completed then fires only at the moment of completing, not again for people joining later. |
| Networked | On (default): one sequence for everyone. Off: each device runs its own — nothing shared or saved. |
| Save With Session | Keep the current step, the error count and Fire Once's "completed" in the workspace's saved state (see [§1](#saved-state)). |

Below each source the Inspector says whether it is **shared** or **this device only**.

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Step Reached (int) | the current step changed, and once at start and for people joining later | state | every device |
| On Progress Changed (float) | the progress (current step / number of steps, 0 to 1) changed, and once at start | state | every device |
| On Error Count Changed (int) | the number of wrong steps changed, and once at start | state | every device |
| On Completed | without *Fire Once*: every step is done, and once at start if it already is | state | every device |
| On Completed | with *Fire Once*: at the moment the last step is done — not again for people joining later | moment | every device (synced calls from it: once, from the deciding device) |
| On Uncompleted | no longer completed (a part taken out, a reset), and once at start if it is not | state | every device |
| On Wrong Step (int) | a step was done out of order; the argument is the step that was expected | moment | every device (synced calls from it: once, from the deciding device) |
| On Regressed (int) | a done step was undone (a part taken out); the argument is the step the sequence went back to | moment | every device (synced calls from it: once, from the deciding device) |

**What the numbers mean.** Steps count from 0. *On Step Reached (n)*: n steps are
done, step n is next; n = the number of steps when the sequence is completed. The same numbers are used by *Sequence At
Step* of an [Interaction Scope](#interaction-scope) and by the Event Gate source *At step N or later*.

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `SetStepDone(index)` | this step counts as done — no order check; the order is checked by sources and `Step(id)`. Only for a step without a source; wire state events to it | set | everyone |
| `SetStepUndone(index)` | this step no longer counts as done; with *Regression* the sequence goes back to it | set | everyone |
| `Step(id)` | the next step by its id (a keypad key): the current step without a source with this id is done; any other id is a wrong step | step | everyone |
| `ResetSequence()` | back to the first step: errors 0, Fire Once's "completed" cleared. A Reset Area does it too | set | everyone |
| `ResetToStart()` | the same as `ResetSequence()` — named like on the other components a Reset Area resets ([which parts](#hasstate-and-resettostart)). App from API level 6 ([app version](#app-version)) | set | everyone |
| `SkipToStep(index)` | jumps to that step: no wrong step, no moment (operator help) | set | everyone |

Call `Step(id)` from a button's **On Clicked** only, never from a state event or a sensor button (Trigger Tags /
Trigger Object Names) — it is a step call ([R4](#rules)). `SetStepDone` is a set call and belongs to state events.

Readable: `CurrentStep`, `StepCount`, `ErrorCount`, `IsCompleted`, `Progress`, `LastWrongStep`, `IsStepDone(index)`,
`GetSource(index)` (null = no source), `HasState` (this copy has reported its state yet — App from API level 6).

**Multiplayer:** One device decides for everyone (the master first; if its sequence is not running there, another
device takes over after about 1.5 s). The same happens when the deciding device loses its connection, as soon as the
room marks it as gone (about 10 s). Calls made while nobody decides are kept for up to 15 seconds and counted once a new
decider is there; after that they are dropped. Everyone else sends its calls to it and gets the result back: the current step,
the error count and "completed" are the same for everyone, a late joiner gets them. Every device fires the events
for itself. The moments (On Wrong Step, On Regressed, a Fire Once On Completed) fire on every device when they
happen, and synced calls from these moments run once (for everyone) — a Synced Value `Increment()` from On Wrong Step
counts one wrong step, not one per device. A keypad press in the second the deciding device leaves may be lost. With
*Networked* off each device runs its own sequence: its own current step, its own events, nothing shared or saved.

**Saving:** with *Networked* and *Save With Session* on: the current step, the error count and Fire Once's "completed".
The steps done by sources come back from their sources; call-driven steps keep their done flags.


<a id="step-sequence-pitfalls"></a>**Pitfalls**
- *Back One Step* and *Reset All* do not move parts: a step whose part is still in place counts as done again at
  once. Use *Count Only*, or wire On Wrong Step to a Reset Area's `ResetAll()`.
- Taking a snapped part out again is a removal (On Regressed / On Uncompleted). For a one-time victory use *Fire Once*.
- `Step()` only from a hand-pressed button's On Clicked — never from state events or from a sensor button (Trigger Tags
  / Trigger Object Names); the Check tab warns.
- Keep the sequence and its sources always active, outside switched areas.
- A station that is reset: put the sequence **below** the Reset Area and turn on *Ordered Reset* — otherwise parts
  going back can count as wrong steps once the 1.5 s after the reset are over.
- A *this device only* source (a button with Networked off, "this person holds it") makes one person's view decide for
  everyone, or the sequence differ between people; the Inspector and the Check tab note it.
- The moments fire on every device; synced calls from them run once. A Record Store `Complete()` from On Completed
  needs an attempt opened before (`Begin()` from a click).
- An older RAUM app without this component does nothing here ([which app version](#app-version)).

<a id="group-value"></a>

### 4.38 Group Value

**Use it for:** a number **per person** that everyone sees added up — a vote ("how was it, 1 to 5?") with the
average and the turnout on the wall, hit points per player with a team total, progress per person ("3 of 7 are
done"), a live high score. Each person changes only **their own** value (*Mine*); every device shows the same sum,
average, lowest, highest and count of all values.

**Put it on:** any object that stays active. It is not a [Synced Value](#synced-value) (one number for everyone: a
press by anyone changes it) and not a [Record Store](#record-store) (a history of attempts, not live results).

**Settings**

| Setting | Meaning |
|---|---|
| Start Value | Each person's value before they change it, and after *Reset Mine* / *Reset All*. Average, Min and Max show it while nobody counts. |
| Min / Max | Smallest and largest value a person can have; their value is clamped to it. |
| Step | How much `IncrementMine()` / `DecrementMine()` change this person's value. |
| Integer | Whole numbers per person (votes, hit points). The average stays a decimal. |
| Badge | Optional: only holders of this [Player Badge](#player-badge) count (a team, only players). Empty = everyone. |
| Who Counts | *Who Set A Value*: only people who set a value count (polls). *Everyone Present*: everyone present counts, with Start Value until they change it (hit points, progress). |
| Keep When Left | On: a person's value stays in the results after they leave (votes). Off: it drops out while they are away (hit points); back with the same account, it counts again. |
| Count Threshold | A person counts for *Count At Threshold* / *All At Threshold* when their value is at least this (e.g. 100 = done). |
| Save With Session | With *Keep When Left*: the values go into the workspace's saved state, the next session starts with them. Without *Keep When Left* it does nothing. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Mine Changed (float) | this person's value changed, and once at start (Start Value until they set one) | state | this device |
| On Mine Normalized Changed (float) | the same, mapped to 0 → 1 between Min and Max — a bar | state | this device |
| On Mine Reached Max / On Mine Left Max | this person's value reached Max / is below it again; also once at start | state | this device |
| On Mine Reached Min / On Mine Left Min | this person's value reached Min / is above it again; also once at start | state | this device |
| On Count Changed (int) | the number of people who count changed, and once at start | state | every device |
| On Sum Changed (float) | the sum of the counted values changed | state | every device |
| On Average Changed (float) | the average of the counted values changed | state | every device |
| On Average Normalized Changed (float) | the average, mapped to 0 → 1 between Min and Max | state | every device |
| On Min Changed (float) / On Max Changed (float) | the lowest / highest counted value changed | state | every device |
| On Count At Threshold Changed (int) | how many counted people are at *Count Threshold* or above ("3 of 7") | state | every device |
| On All At Threshold / On Not All At Threshold | everyone counted is at the threshold (and someone counts) / not; also once at start | state | every device |

All events are **state**: people joining later get them, nothing fires twice. The Mine events run on the device of
the person concerned; the others run on **every device**, so a synced call from them runs on every device — **set
calls only** ([R4](#rules)). **While nobody counts** the sum is 0, the count and *Count At Threshold* are 0, *All At
Threshold* is off and the average, lowest and highest are Start Value — a "0.0" can mean "nobody voted yet": show *On
Count Changed* ("turnout") next to an average.

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `SetMine(value)` | this person's value = value (clamped to Min..Max). From a shared state event every present person sets their own, and late joiners again | set | this person |
| `AddMine(amount)` | adds the amount to this person's value (negative to subtract) | step (per person) | this person |
| `IncrementMine()` / `DecrementMine()` | adds / subtracts *Step* | step (per person) | this person |
| `ResetMine()` | back to Start Value **and not counted** — a withdrawn vote | set | this person |
| `ResetAll()` | clears everyone's value: everyone starts over. A [Reset Area](#reset-area) does it too. Not from a shared state event: a late joiner would clear everyone (`group-reset-from-state`) | set | everyone |
| `ResetToStart()` | the same as `ResetAll()` — named like on the other components a Reset Area resets; [Keep On Reset](#keep-on-reset) does not apply to a direct call. App from API level 6 ([app version](#app-version)) | set | everyone |

"This person" is whoever's device runs the call; from a networked button that is only **the person who pressed**.
`SetMine` / `ResetMine` fit On Clicked, every "On Local …" event and a button with Networked off. `AddMine`,
`IncrementMine` and `DecrementMine` are step calls: On Clicked or an "On Local …" event only — never from a shared
state event or a sensor button (Trigger Tags / Trigger Object Names) ([R4](#rules), [R10](#rules)). `ResetAll`: On
Clicked, "On Local …" or a Reset Area — never from a shared state event: a late joiner would reset everyone.

Readable: `Mine`, `MineNormalized`, `IsMineCounted`, `Count`, `Sum`, `Average`, `AverageNormalized`, `Lowest`,
`Highest`, `Min`, `Max`, `CountAtThreshold`, `AllAtThreshold`, `HasState` (this copy has reported its state yet).
`Lowest` and `Highest` are the lowest and highest **counted value** — the *Min* / *Max* settings are the limits a
value is clamped to, a different thing. `Min` and `Max` read the same as `Lowest` and `Highest` and stay for older
content; prefer the new names. A value read right after `SetMine` in the same event is already current. `Lowest`,
`Highest` and `HasState`: App from API level 6 ([app version](#app-version)).

<a id="group-value-multiplayer"></a>**Multiplayer: this person's value and the results**

Every person has one value, written only by them. Who is in the results:

| Situation | Counts? | Value shown |
|---|---|---|
| Present, set a value since the last Reset All | yes | their value |
| Present, no value (*Who Set A Value*) | no | — |
| Present, no value (*Everyone Present*) | yes | Start Value |
| Left, *Keep When Left* off | no, while away | — |
| Left, *Keep When Left* on | yes (only if they set a value) | their value |
| *Badge* set | only while they hold it; a person who left does not count — their badge left with them. A `SetMine` / `AddMine` from a person without the badge is stored but not counted | their value or Start Value |
| The same account on two devices | one person: the last change wins | — |
| Back with the same account | counts again with their value, if there was no Reset All since | their value |

*Reset All* starts over: every value set before it is ignored at once. Everyone sees the same results;
the results show no names. A networked button counts for the person who pressed, not for every device. All Group
Values on one device send together, at most five room writes per second per device; rapid presses coalesce.

**Saving:** with *Keep When Left* and *Save With Session* on, the values of all people are saved with the workspace
(stored per person under a hashed account id) and the next session starts with them. A Group Value that is not
running on the host when the workspace is saved is saved anyway, even with *Save With Session* off.

<a id="group-value-known-limits"></a>**Known limits.** *Keep When Left* keeps a leaver's value only while no *Badge* is set, and it takes room space
(Check `group-keep-budget`). The results show no names.


<a id="group-value-pitfalls"></a>**Pitfalls**
- `AddMine` / `IncrementMine` / `DecrementMine` only from On Clicked or an "On Local …" event: from a shared state
  event every device adds for its own person, and again for everyone who joins later. `SetMine` from a state event
  makes every present person set their own value. The Check tab warns.
- A networked button acts only for the person who pressed — that is why a vote counts once per person.
- An Event Gate with *Fire Once* acts like a networked button since 2026-11-24: `SetMine` / `AddMine` from its On
  Satisfied write only the entry of the person who completed the inputs ([changed](#event-gate-fire-once-change)).
- A vote pressed within about a second of someone's *Reset All* is lost. A reset during many simultaneous Record
  Store writes can take a few seconds.
- *Keep When Left* costs room space: ≈ 8.5 KB live, plus ≈ 55 B for every person who ever left (until the room
  closes) only in rooms made by a RAUM app older than 2026-10-10 (newer apps delete emptied room state) — the Check tab notes it for up to 100 people.
- *Keep When Left* with a *Badge*: a person who left does not count — their badge left with them.
- The same account on two devices is one person: the last change wins.
- A person's entry also carries the Player Badges they held when they last wrote it (about 20 bytes per held badge,
  saved with the entry; written again when their badges change while they have a value). A Group Ranking with *Keep
  When Left* reads the team of a person who left from it ([4.43](#group-ranking)). Hit Target entries carry none.
  App from API level 6 ([app version](#app-version)).
- The values are visible to everyone's device — the results show no names, but the hashed account ids are saved with
  *Save With Session*.
- With *Save With Session* off, a Group Value that is hidden on the host when the workspace is saved is saved anyway.
- While nobody counts, *Average* shows Start Value: show the turnout (*On Count Changed*) next to it.
- A limited badge's `GiveToMe()` and `SetMine()` in one event: the value counts once the badge has arrived.
- An older RAUM app without this component does nothing here ([which app version](#app-version)).

<a id="attach-to-player"></a>

### 4.39 Attach To Player

**Use it for:** things that belong **on people** — a hat for a team, a name sign over the head, a torch in the hand, a
ring at the feet, a laser from the eyes. You build the object once; every person who qualifies gets a copy that follows
their body, on every device.

**Put it on:** the object itself. The object is the template: it stays where you built it in the editor (the gizmo
draws a person around it, so you see where it will sit), and at runtime it is hidden and each person gets a copy. Do not
parent content below an avatar yourself — avatars come and go; this component does the following for you.

**Settings**

| Setting | Meaning |
|---|---|
| Anchor | The point on each person the object follows — see the table below. Default Head. |
| Offset Position | Distance from the point in metres, in the point's own directions: x to the right, y up, z forward. |
| Offset Rotation | Turn from the point in degrees, in the point's own directions. |
| Badge | Optional: a [Player Badge](#player-badge). Only people who hold it get a copy; it appears when they get the badge and disappears when they lose it. Empty = everyone. |
| Apply To | *Everyone* (default): on every person, yourself included. *Others Only*: others see it on you and you see it on them — a name sign. *Only Me*: only on yourself, and only you see it — something in front of your own eyes. |
| Mirror For Left Hand | Hand Left only: mirrors the offset, so an offset tuned on the right hand fits the left one. On by default. |

**The five points**

| Anchor | Where it is | On your device | On other people |
|---|---|---|---|
| Root | At the feet: on the floor below the person, turned the way their body faces | below your own body | below their avatar |
| Head | The eyes: where the person looks from, turning and tilting with the head | your headset | their avatar's head |
| Gaze | Like Head, but stays level when the head tilts sideways | your headset, kept level | their avatar's head, kept level — for a laser or a spotlight |
| Hand Left / Hand Right | The grip point, where a grabbed object sits in that hand | your visible hand, controller or hand tracking | their visible hand |

A hand copy is hidden while that hand is not tracked and shows again when it is.

**Events:** — none of its own. The badge's *On Local Gained / Lost* already say when you get or lose a copy.

**Methods:** —

Readable: `AttachedCount` — how many copies are shown on this device right now; `IsOnMe` — whether this person wears a
copy right now.

**Multiplayer:** Nothing is synced. Every device builds the copies from the people present and their badges, so people
who join later see the copies of everyone present within about a second. Copies are only visuals: their colliders are
switched off, so nothing on a person can be pressed, grabbed or blocked. Each copy keeps the template's world size
(avatars are never scaled).

**Saving:** — nothing. It follows the people present and their badges, and Player Badges are never saved.


<a id="attach-to-player-pitfalls"></a>**Pitfalls**
- No interaction: the colliders of a copy are off, and buttons, hinges, slides, grabbable spawners, Grab Events, Hold
  Actions and other synced components would be copied for every person. Keep them out; the Check tab reports them as
  errors.
- Your own head: you do not see your own copy at Head or Gaze when *Apply To* is *Everyone*. Your avatar's own head is
  hidden from your cameras, and RAUM hides your copy of a hat, a visor or a name sign the same way (the others see it).
  Something meant for your own eyes (a laser, a heads-up object) uses *Apply To* Only Me: that copy you do see.
- Not in a Spawnable Object or a Display Scene: every placed copy would dress everyone. The component refuses to start
  there and the object stays visible where it was built.
- Not nested: an Attach To Player below another one does not work, only the outer one does.
- At a seat or in seated mode, a person who stands can land about 0.4 m lower than the real floor, and Root goes with it.
- Hand copies are hidden while the hand is not tracked.
- Copies of other people lag like their avatars (about 150 ms); Root can be slightly ahead of the body while walking.
  Content on your own Head trails your head by up to one frame — fine for a hat, but a heads-up display is
  noticeable.
- Switching the template on or off does nothing. To hide the whole thing for some people use a *Badge*, or switch a
  parent.
- Every copy runs its own content: sounds, particles and lights per person. Keep it light for Quest.
- Mirror turns the offset, it does not reflect the model: an asymmetric model stays asymmetric.
- An older RAUM app without this component shows the object where it was built, to everyone ([which app
  version](#app-version)).

<a id="hit-target"></a>

### 4.40 Hit Target and Hit Source

**Use it for:** a shot, a thrown ball or a swing that **hits something and counts** — plates in a shooting gallery, a
hoop, a sword on a dummy, a water gun, laser tag where people hit each other. A **Hit Source** is the tool (or ball,
sword, turret) that hits; a **Hit Target** is what can be hit — an object, or every other person.

**Where it may sit:** a *People* Hit Target belongs **in the location** — it is refused inside a Model Book item or
add-on (below a ToolInstance). Hit Sources and object targets also work inside placed models: a turret and its plates
inside one placed model work.

**Put it on:**
- *Hit Source:* on the tool's model below a [Grabbable Spawner](#grabbable-spawner), on a Model Book model with
  [Grab Events](#grab-events), or on a turret fired by a button. For *Contact* the object needs a Rigidbody — any
  grabbable or placed model has one.
- *Hit Target:* on the target object (*This Object*); for *People* once, anywhere in the location — never on an
  avatar. Every other person then gets invisible hit boxes on the head, the torso and the hands.

**Settings — Hit Target**

| Setting | Meaning |
|---|---|
| Targets | *This Object*: the colliders below this object can be hit. *People*: every other person can be hit (head, torso, hands) — put one anywhere in the location, nothing on the avatar. |
| Badge | People: only holders of this [Player Badge](#player-badge) can be hit. Empty = everyone except you. |
| Body Parts | People: which parts count (Head, Torso, Hands). For a headshot bonus use two Hit Targets: one with Head, one with Torso and Hands. |
| Ignore Shooter Badges | Hits by holders of any of these badges do not count (your own team, people who are out). |
| Direction Check | This Object: *From Above* counts only hits moving down through it (a ring, a basket); *From Front* only hits from the side its blue Z faces. |
| Effect Point | Moved to the hit point just before On Hit Effect — put a particle system or a sound here. |
| Save With Session | The hit count goes into the workspace's saved state; the next session starts with it. |

**Settings — Hit Source**

| Setting | Meaning |
|---|---|
| Mode | *Ray*: a shot from the muzzle when the holder pulls the trigger. *Particles*: each particle of the particle system is a shot. *Contact*: the object itself hits (ball, sword). |
| Shoot On Use | Ray: shoots when the holder pulls the trigger (Grab Events or a Grabbable Spawner with *Enable Use*, on this object or above). Off: only `Shoot()`. |
| Automatic | Ray: keeps shooting while the trigger is held, one shot per *Cooldown*. |
| Muzzle | Ray: where the shot starts, along its blue Z. Empty = this object. |
| Range | Ray: how far a shot reaches, in metres. |
| Radius | Ray: 0 = a thin ray; 0.05 = a forgiving 10 cm beam. |
| Spread | Ray: degrees of random deviation per shot. |
| Cooldown | Ray: seconds between two shots (also the rate of *Automatic* and of a burst). |
| Burst | Ray: shots per trigger pull, *Cooldown* apart — 1 (default) = one shot, 3 = a three-round burst. With *Automatic* the bursts repeat while the trigger is held. App from API level 7 ([app version](#app-version)). |
| Ammo | Ray: an optional magazine — a [Synced Value](#synced-value) with *Integer* on, *Min* 0, *Max* = the magazine size, *Start Value* = full (*Smooth Seconds* 0). Every shot takes 1; at 0 nothing shoots (*On Empty*, the click) until `Reload()`. Empty = unlimited shots. Everyone sees the magazine (a Value Display on the Synced Value); a late joiner sees it too. App from API level 7. |
| Reload Seconds | Ray with *Ammo*: seconds `Reload()` takes until the magazine is full again; no shots meanwhile. App from API level 7. |
| Hit Interval | All modes: the same target (the same person) counts at most once per this many seconds from this source. |
| Particles | Particles: the particle system whose particles are shots. Empty = the first one below. Keep its Random Seed automatic. |
| Min Speed | Contact: metres per second; slower touches do not hit (a sword resting on a target). |

**Events — Hit Target**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Hit | once per hit: count scores here (Group Value `IncrementMine()`) | moment | the device that decided the hit — the shooter, the person holding the tool, or whoever moved the object last |
| On Local Hit | the person was hit: damage here (Group Value `AddMine(-1)`, `GiveToMe()`, `TeleportMe()`). Never fires for *This Object* | moment | the device of the person who was hit |
| On Hit Effect | once per hit: sounds, particles at *Effect Point* | moment | every device present (the deciding device at once, the others on arrival) |
| On Hit Count Changed (int) | the number of hits since the last reset changed (all shooters), and once at start | state | every device |

**Events — Hit Source** (this person only: the device of the person holding or moving it)

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Shot | every Ray shot, hit or miss: the bang, the recoil | moment | this device |
| On Scored | a shot, particle or contact counted on a Hit Target: vibration, hit marker | moment | this device |
| On Missed | a Ray shot that counted nowhere | moment | this device |
| On Empty | Ray with *Ammo*: a trigger pull or `Shoot()` on an empty magazine — the click; also when a burst runs dry. App from API level 7 | moment | this device |
| On Reload Started | Ray with *Ammo*: `Reload()` began — the reload sound, the animation. App from API level 7 | moment | this device |
| On Reloaded | Ray with *Ammo*: the magazine is full again, *Reload Seconds* after `Reload()`. App from API level 7 | moment | this device |

On Hit, On Local Hit and On Hit Effect are **moments**: people who join later never see a hit. Only the hit count is
state. A synced call from On Hit Effect acts on the deciding device only — use it for effects.

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| Hit Source `Shoot()` | Ray: one shot now — a burst of *Burst* shots. Nothing while cooling down, reloading or with an empty magazine (then *On Empty*), nothing when a networked click is replayed on the other devices | — | the person whose device runs it; from On Clicked or an "On Local …" event only |
| Hit Source `Reload()` | Ray with *Ammo*: fills the magazine (the Synced Value back to its *Max*) after *Reload Seconds*. Nothing without *Ammo*, while reloading, with a full magazine, or when a networked click is replayed on the other devices. App from API level 7 ([app version](#app-version)) | set | the person whose device runs it; from On Clicked (a reload button) or an "On Local …" event (Grab Events On Released) |
| Hit Target `ResetCount()` | the hit count back to 0: start over. A [Reset Area](#reset-area) does it too | set | everyone |

Readable: Hit Target `HitCount`, `LastHitPart`, `LastHitPoint`, `WasLastHitMine`; Hit Source `IsCoolingDown`,
`IsReloading`, `IsEmpty`, `AmmoLeft` (-1 without *Ammo*). A
`HitCount` read right after a hit on the deciding device is already current. Inside On Local Hit, `LastHitPart` is the
body part of **this** person that was hit (one call per hit, also for several hits in one frame).

<a id="hit-source"></a>**Who decides a hit**

| Mode | Decided by |
|---|---|
| Ray | the shooter: the device that pulls the trigger or runs `Shoot()` |
| Particles | the person holding the tool; for a particle system placed in the scene, the host (the first person in the session) |
| Contact | whoever holds or moved the object last; before any grab, the host |

A Grabbable Spawner item is decided by the person who grabbed it last. *Carry* a ball through a ring = a Grabbable
Spawner; *throw* it = a Model Book model with a `_PHYS` name and physics on, judged by the thrower. A shot is stopped
by solid colliders (walls, plates that refuse the hit); triggers and colliders with *Ignore Raycast* do not stop it.

**Multiplayer:** shooter-authoritative: the device that decides counts and tells the others; the count is shared state
(one entry per shooter), a hit is a moment late joiners never see. The person who was hit gets On Local Hit on their own
device a moment later. There is no rewind: the person hit may see the hit "behind cover".

**Saving:** with *Save With Session* on, the hit count is saved with the workspace and the next session starts with it.

<a id="hit-target-known-limits"></a>**Known limits.** Hits are decided on the shooter's device and trusted by everyone: not for competitions
with prizes. A thrown ball is a Grabbable Spawner with *Physics* (a Hit Source Contact on its model, judged by the
thrower) or a placed `_PHYS` model ([Grabbable Spawner](#grabbable-spawner-known-limits)). With
more than 32 different shooters on one target and no reset, the earliest departed shooters' hits drop out of the count.


<a id="hit-target-pitfalls"></a>**Pitfalls**
- The magazine is the Synced Value: *Integer* on, *Min* 0 and *Smooth Seconds* 0, or the count never reaches empty or
  reads a glide (the Check tab warns). A *Start Value* below *Max* starts the blaster half-empty. The shots are taken
  with the value's `Add(-1)` on the holder's device: two holders of one shared blaster within 0.2 s both count.
- `Reload()` acts for the person whose device runs it: from a shared state event every device reloads the magazine
  (the Check tab warns). *Automatic* with *Burst*: the bursts repeat while the trigger is held; on an empty magazine
  the click repeats once per *Cooldown*.
- Hits are decided on the shooter's device and trusted by everyone (there is no server that checks them, like every
  other SDK state). Fine for training, team games and fun; not meant for competitions with prizes or anything a
  manipulated client must not be able to influence.
- A trigger ring and a solid plate belong on separate objects: one contact relay per object decides trigger vs solid by
  its first collider.
- Test with two different accounts: two devices logged in with the **same** account count as one person for Group Value
  and every other per-person value.
- Latency: the person hit may see the hit "behind cover" — there is no rewind, the hit boxes are padded.
- Rates: hits from one shooter on one target are accepted at most 5 per second (*Hit Interval* 0.2 s by default); hit
  counts are written at most every 0.5 s and coalesced device-wide, so a count display may trail a burst by a moment.
- The hit boxes are not the avatar: padded spheres on head and hands and a capsule for the torso; no legs.
- To take a target out of the game, disable the Hit Target component (or its object): a disabled target takes no hits
  and is back as soon as it is enabled.
- No self-hits. Your own team only with *Ignore Shooter Badges*.
- On Hit = the deciding device, On Local Hit = the person hit: score from On Hit, damage from On Local Hit. The Check tab
  warns about the wrong side.
- On Hit Effect is for effects only: synced calls there act only on the shooter.
- A Synced Value `Increment` from On Hit loses a point when two people score within about 0.2 s — use a
  [Group Value](#group-value). Automatic fire into a Group Value score sends at most 2–5 writes per second per person
  (by design).
- Particles fly through people (the hit still counts). A bouncing dart can count on a box just behind a wall for that
  one frame. Keep the particle system's Random Seed automatic. Each live particle is one cast per frame on the deciding
  device — keep the live particles per source under about 100.
- A hidden People target gives no On Local Hit (score without damage).
- A tool from the Model Book cannot reference location targets — put the feedback on the Hit Source (On Scored).
- Contact needs a Rigidbody and a networked object (grabbable or placed model); otherwise the host decides.
- A Hit Source belongs on the model, not on the Grabbable Spawner object.
- Colliders with *Ignore Raycast* and triggers do not stop shots; solid colliders do — also a plate that refuses the hit
  (direction).
- A model placed from the library stops shots with its grab collider: a copy of its root Mesh Collider, or a box around
  its bounds when it has none ([4.6](#model-physics)). An obstacle placed by people can block more than its visible shape;
  give obstacle models a Mesh Collider on the root.
- Hits while a reset is still on its way count after the reset, or are dropped when someone else's reset wins.
- More than 32 different shooters on one target without a reset: the earliest departed shooters' hits drop out of the
  count.
- Shooting people in jail still scores — build the jail out of sight and reach.
- An older RAUM app: nothing can be hit, the events never fire ([which app version](#app-version)).

<a id="value-formula"></a>

### 4.41 Value Formula

**Use it for:** a number **calculated from other numbers** in your content, without a script — a price from the chosen
options, a score from several counters, progress in percent, a tolerance check, a code-lock number, damage per hit. You
type the calculation (`(a + b) * 0.5`); every name in it becomes a row that reads a value of another component (a
[Synced Value](#synced-value), the chosen option of a [Synced Selector](#synced-selector), a slide's position, a
[Group Value](#group-value)'s sum, another formula …) or a fixed number. The result drives texts, lights, animators and
[Event Gates](#event-gate).

**Put it on:** any object that **stays active** — the root of the station is a good place (RAUM → Logic & Values →
Value Formula). One formula per result; several may sit on one object. It is not a [Synced Value](#synced-value) (that
stores a number; a formula only calculates one), not an [Event Gate](#event-gate) (that decides yes or no from
conditions) and not a [Record Store](#record-store) (a history of attempts).

**Settings**

| Setting | Meaning |
|---|---|
| Expression | The calculation, e.g. `(a + b) * 0.5`. Every name in it becomes a row in the table below ([the grammar](#value-formula-grammar)). |
| Variables | One row per name: *Source* (the component — drag its object in) and *Member* (which value of it), or *Constant* and a number. A name without a binding is an error. The Inspector creates the rows by itself. |
| Mode | *Continuous* (default): recomputes whenever a source changes, on every device, and fires state events. *On Call*: computes only when `Evaluate()` is called (a button's On Clicked, a hit) and can write the result into a Target. |
| Target | On Call only: a Synced Value (`SetValue`), a Synced Selector (`Select`, rounded) or a Group Value (`SetMine`, for the person whose device calls). Empty = only the events. |
| Round Digits | Digits of the result: 0 = whole numbers, 1–6 decimals (default 2), -1 = **Off**: the exact value. Events fire only when the rounded value changes; with *Off* on every change of the exact value. A formula that reads this one gets the rounded value. |
| Clamp, Clamp Min / Max | Keeps the result between the two (applied after rounding). |
| Compare Tolerance | `=` and `!=` count values this close as equal; the edges of `<` `<=` `>` `>=` use it too (default 0.0001). It is also the tolerance of the [Event Gate sources](#event-gate-sources) on this formula. |
| On Error Value | The value while the formula has an error (default 0). The error stays visible: *On Error*, the Inspector, the Check tab. |
| Format, Prefix, Suffix | Of *On Text Changed*, like a [Value Display](#value-display): `0` whole number, `0.0` one decimal (default), `#,##0` thousands separator, `0'%'` a percent sign, `0%` multiplies by 100. Empty = `0.##`. |

In the Inspector:
- The **expression field** shows a syntax error in red right under the field with a caret at the position, and
  warnings in yellow. A **Help: functions and conventions** foldout lists every function with a one-line example; the
  buttons *Start from:* Sum, Percent and Condition fill an empty field with a starting formula.
- The **variable table** lists each name once, in the order of first use. Drop a GameObject on a row: the first
  component on it that has values is taken (several: a menu). If a name equals the name of an object with a fitting
  component near the formula (below the formula's own object, then its parent's, then its grandparent's — "the
  station"), the row offers a button *Bind 'Motor' → Motor (Synced Selector · Selected index)*. Nothing is bound by
  itself.
- Every row shows its **reach**: *shared* (the same on every device) or *this device only* (a "this person" value, or
  a source with *Networked* off). A formula that mixes both is marked yellow ([Multiplayer](#value-formula-multiplayer)).
- A **preview** shows `= 9,900 €` with the values the sources have in the editor (their start values), **without play
  mode**. Values of a Group Ranking and of a Record Store query count as 0 in the preview. In play mode the Inspector
  shows the live value, the error and the value of each row.
- The button **Use decimal points** appears when the formula contains a decimal comma (`round(1,5)`).
- *Target* only appears in *On Call*; *Compare Tolerance* and *On Error Value* sit under *Advanced*.

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Value Changed (float) | Continuous: the result, once at start (when every source has its value) and then when it changes. On Call: after every `Evaluate()` | Continuous: state · On Call: moment | Continuous: every device · On Call: every device that runs `Evaluate()` |
| On Integer Changed (int) | the result rounded to a whole number — for a Synced Selector `Select`, an Animator Set Int | same | same |
| On Text Changed (string) | the result as text (Prefix + Format + Suffix) — for a text. Only listeners wired in the Inspector receive it (a listener added from a script gets no text — use On Value Changed and format it yourself): a formula nobody shows builds no strings | same | same |
| On Error (string) | the formula has an error (division by zero, a source without a value, …): the message. Again when the message changes | same | same |
| On Error Cleared | the formula computes again after an error (Continuous: also at start when fine) | same | same |

Continuous events are **state** events: people joining later get them, nothing fires twice. On Call events are
**moments**. While there is an error the value events carry *On Error Value*. Nothing fires before every source has
its value ("first report"): a formula started with the scene reports once, with the final value, not with the
intermediate ones. A hidden object keeps computing, but its events fire only while it is active, and once more when it
is shown.

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `Evaluate()` | *On Call*: reads all sources now, computes, writes the Target (when the calculation worked), fires the events. *Continuous*: computes now and fires what changed | moment call | this device; with a Target: Synced Value / Synced Selector for everyone, Group Value for this person |

`Evaluate()` reads the sources **at the moment of the call**, including what the same event has just written (a second
quick press counts the first one). It belongs to **On Clicked** or an "On Local …" event (On Local Hit) — never to a
shared state event when the formula has a Target ([R4](#rules), [R10](#rules); the Check tab warns). Without a Target it
does no harm anywhere.

Readable: `Value` (the rounded, clamped result, or *On Error Value* during an error), `HasError`, `ErrorMessage`
(empty when fine), `IsLocal` (whether the result can differ between devices), `HasState` (the first result is there:
Continuous after the first report, On Call after the first `Evaluate()` — App from API level 6, [app version](#app-version)).
`ResetToStart()` (App from API level 6): what a [Reset Area](#reset-area) does to it — On Call goes back to "never
evaluated", Continuous follows its sources, which the reset put back.

<a id="value-formula-sources"></a>**Sources — what a row can read**

| Component | Member (the name in the popup) | Gives | Reach |
|---|---|---|---|
| Synced Value | Value · Normalized (0-1) | the agreed value (not the glide of *Smooth Seconds*) · its place between Min and Max | shared — this device only with *Networked* off |
| Synced Selector | Selected index (-1 = none) | the chosen option's number | shared — this device only with *Networked* off |
| Interactive Slide | Position · Normalized | where the part is | shared |
| Interactive Hinge | Angle · Open (0/1) | the angle · 1 while open | shared |
| Synced Timer | Elapsed s · Remaining s · Running (0/1) | seconds · 1 while it runs | shared — this device only with *Networked* off |
| Presence Zone | People inside · This person inside (0/1) | the count · 1 when this person is inside | shared · **this device only** |
| Snap Zone Group | Occupied zones | how many zones are occupied (a zone holding a wrong part does not count) | shared |
| Snap Drop Zone | Occupied (0/1) | 1 while a part is snapped in (with *Accept Wrong Parts*: a right part; a wrong part reads 0) | shared |
| Player Badge | Holders · This person holds it (0/1) | how many hold it · 1 when this person does | shared · **this device only** |
| Record Store | Records · Last duration s | the number of records · the last attempt's seconds | shared |
| Record Store | Query | one number read from the finished attempts ([Record queries](#record-store-queries)): Last / Count / Sum / Average / Min / Max / Exists of a field; the *Pick* menu fills it. Nothing to read → the formula's error (unless *Use Empty Value*) | shared for *Who* = Everyone, **this device only** for *Who* = Mine |
| Record Store | Current round | the store's round number ([Rounds](#record-store-rounds)); default name `round` | shared |
| Group Value | This person's value · This person's value normalized (0-1) | the value of the person whose device computes | **this device only** |
| Group Value | Sum · Average · Lowest · Highest · Count · Count at threshold | the results of everyone counted | shared |
| [Group Ranking](#group-ranking) | Leader team · Tie (0/1) · Top value · Ranked rows · Teams | the leading team (0 = no leader) · 1 while two or more rows share place 1 · the number at place 1 · rows in the ranking (not capped by *Max Rows*) · teams read; default names `leader`, `tie`, `top`, `rows`, `teams` | shared |
| Group Ranking | Team value · Team members | the number of team *Team* · how many people count in it; the row has a **Team** number (1-based; outside 1 … Teams is the error "Team number outside 1..Team Count"); default names `team1`, `members1` | shared |
| Group Ranking | My place · My team | this person's place (0 = not ranked) · the first team this person holds a badge of (0 = none); default names `myplace`, `myteam` | **this device only** |
| Step Sequence | Current step · Errors · Completed (0/1) | steps done · wrong steps · 1 when done | shared — this device only with *Networked* off |
| Hit Target | Hits · Last hit part (Head 1, Torso 2, Hands 4) | the hit count · the part of the last hit (inside *On Local Hit*: the hit of this person) | shared · **this device only** |
| Value Formula | Value | another formula's result (chains; an error there is an error here) | the other formula's |
| Event Gate | Satisfied (0/1) | 1 while the gate is satisfied | this device only if any of its sourced inputs is |
| Interactive Button | On (0/1) | 1 while a Toggle / Hold button is on | shared — this device only with *Networked* off |
| [Hold Action](#hold-action) | Done (0/1) · Running (0/1) · Progress (0-1) | 1 once the required time was reached · 1 while someone holds it and the time counts · the share of the required time held (0 Waiting … 1 Done); it changes every frame while someone holds, so a text from it wants *Round Digits* 0; default name of Progress `progress`. App from API level 6 ([app version](#app-version)) | shared — this device only with *Networked* off |
| [Ride Area](#ride-area) | Moving (0/1) · Current stop · Target stop | 1 from the request (*Departure Delay* included) until it arrived, or while a clip plays · the stop it stands at or last left · the stop it travels to (equals Current stop at rest); with motion Clip both read -1 (the Check tab warns); default names `moving`, `stop`, `target`. App from API level 6 ([app version](#app-version)) | shared — this device only with *Networked* off |
| [Synced Delay](#synced-delay) | Waiting (0/1) · Remaining s | 1 while the delay waits (started, the time not up yet) · the seconds left while it waits, 0 when idle, cancelled or elapsed; it changes every frame while it waits, so a text from it wants *Round Digits* 0; default name of Remaining s `remaining`. App from API level 6 ([app version](#app-version)) | shared — this device only with *Networked* off |

A member whose component is not in the build reads as *not available* (the Check tab reports it). A source that has no
value on this device yet (it never started here) gives the formula the error *no value* until it has one; the error
clears by itself. A formula that reads a Group Ranking follows it with at most one frame of delay.

<a id="value-formula-grammar"></a>**The grammar — what you can write**

Numbers use a **decimal point** (`0.5`, `.5`); no `1e3`, no thousands separator. Spaces and line breaks are free.
Names are letters, digits and `_` (not starting with a digit; umlauts are fine: `Stück`). **Variable names are
case-sensitive** (`Motor` is not `motor`); function names and `and` / `or` / `not` are not. A name followed by `(` is a
function, so `max` and `round` are legal variable names. At most 2000 characters, 64 nested brackets, 255 arguments.

From the weakest to the strongest binding:

| Operator | Meaning | Example |
|---|---|---|
| `or` | 1 if either side is not 0 — the right side is only computed when needed | `a > 5 or b > 5` |
| `and` | 1 if both sides are not 0 — same | `a > 0 and b > 0` |
| `not` | 1 if the value is 0, else 0 | `not (a > 5)` |
| `=` `==` `!=` `<>` `<` `<=` `>` `>=` | compares; the answer is **1 or 0**; `=` and `==`, `!=` and `<>` are the same. Not chainable: `a < b < c` is an error — write `a < b and b < c` | `pieces >= 10` |
| `+` `-` | add, subtract | `base + extra` |
| `*` `/` `%` | multiply, divide, remainder (**floored**: `-1 % 4` is 3, `7 % 4` is 3) | `total % 10` |
| `-x` `+x` | sign | `-offset` |
| `^` | power; binds **tighter than the sign** and goes right to left: `-2^2` is **-4** (write `(-2)^2` for 4), `2^3^2` is 512 | `side^2` |
| `( )` | brackets | `(a + b) * 0.5` |

| Function | Result | Example |
|---|---|---|
| `abs(x)` | without sign | `abs(measured - target)` |
| `floor(x)` · `ceil(x)` | round down · up | `floor(7.9)` is 7 |
| `round(x)` · `round(x, d)` | to `d` digits (0–10); halves go **away from zero**: `round(2.5)` is 3, `round(-2.5)` is -3, `round(1.005, 2)` is 1.01 | `round(length * 10)` |
| `sqrt(x)` | square root (of a negative number: error) | `sqrt(area)` |
| `pow(a, b)` | the same as `a ^ b` | `pow(2, 8)` |
| `min(a, b, …)` · `max(a, b, …)` | smallest · largest of 1–255 values | `max(0, 300 - seconds)` |
| `clamp(x, lo, hi)` | `x`, but not below `lo` and not above `hi` | `clamp(hp - 15, 0, 100)` |
| `lerp(a, b, t)` | `a` to `b` by `t`; `t` is held between 0 and 1: `lerp(0, 10, 2)` is 10 | `lerp(20, 80, slide)` |
| `if(c, a, b)` | `a` when `c` is not 0, else `b`; **only the chosen side is computed**, so `if(n != 0, s / n, 0)` is safe | `if(pieces >= 10, -500, 0)` |
| `pick(i, v0, v1, …)` | the `i`-th value, counting from 0; `i` is rounded; only that value is computed. An index outside the list is an error — a Synced Selector with nothing selected (-1) too | `pick(motor, 0, 1500, 3200)` |
| `sin(x)` · `cos(x)` · `tan(x)` | angles in **degrees** | `load * length * cos(angle)` |

**Equal means almost equal.** `a = b` is true when the two differ by at most *Compare Tolerance*, `a < b` only when `a`
is smaller by more than that, `a <= b` when it is smaller or within it. So `0.1 + 0.2 <= 0.3` is true and exactly one of
`a < b`, `a = b`, `a > b` holds. "Not 0" in `and` / `or` / `not` / `if` is exact.

Not in the grammar: text (a formula calculates numbers), loops, assignments, your own functions, `random()` and the
time of day — the same inputs always give the same result on every device. Text in quotes is only for the Record
Store's [Computed At Complete](#record-store-computed) formulas. The result of a formula is always one number.

<a id="value-formula-errors"></a>**Errors — never silent**

A formula that cannot calculate does not show a quiet 0. It sets *Has Error*, fires *On Error* with a message, shows the
message in the Inspector and in the Check tab, and takes the value *On Error Value* meanwhile. Typical messages:

| Message | Cause |
|---|---|
| `unexpected '*' at 4: …* b)` · `formula ends too early at 6: (end)` | the formula cannot be read: what is wrong, the position and an excerpt (the Inspector shows it with a caret while you type) |
| `'motor' is not bound` · `unknown function 'sqr' — did you mean sqrt?` | a name without a binding · a misspelled function |
| `division by zero at 12: …/ x)…` | a divisor of exactly 0 (also `% 0`) |
| `not a number at …` | the result is not a finite number: `sqrt(-1)`, `0 ^ -1`, `(-8) ^ (1/3)` |
| `pick: index 3 but only 3 values (0-2)` | a `pick` index outside its list |
| `no value for 'K_E'` · `'Motor' (Synced Selector on Motor) has no value on this device` | a source has no value (yet) |
| `F_Head has an error` | a formula this one reads has an error |
| `cycle: F_A → gate Lock → F_A` | formulas and gates read each other in a circle |

While a formula has an error its value is *On Error Value*, an On Call formula **writes nothing** into its Target, and an
[Event Gate](#event-gate) source on it reads **off** — also with *Invert* (a broken formula does not open a door or
deal damage).

<a id="value-formula-multiplayer"></a>**Multiplayer**

A Value Formula is **derived state**, like an Event Gate: nothing of it is synced or saved. Every device computes from
its own sources, so the result is the same for everyone **when every source is shared**. A row that reads a "this
person" value (*This person's value* of a Group Value, *This person inside*, *This person holds it*, *Last hit part*,
*My place*, a Record Store *Query* with *Who* = Mine) or a source with *Networked* off makes the result **differ between
people**: right for something only this person sees (their own price, their own HP), wrong for something everyone must
agree on (a shared door). The Inspector marks each row *shared* / *this device only* and turns the formula yellow when it
mixes the two; the Check tab reports it (`formula-local-in-shared`), also when a this-device-only formula feeds a
networked setter or an Event Gate with *Fire Once*.

| Situation | What happens |
|---|---|
| Joining later, or restoring a saved session | The sources apply the room's state first; the formula reports **once** with the final value. No intermediate results, no events twice. |
| Several sources change in the same moment | The formula computes **once per frame**, after all of them, in dependency order: a chain `F_Pct` → `F_Total` → `F_Head` shows no in-between value, and an Event Gate on `F_Pct` sees no false step. The result is at most one frame behind its source. |
| *On Call* from a networked button | The press runs on **every** device: everyone computes and fires the events with their own values, but only **the person who pressed** writes the Target. A Group Value Target is written for the presser's own entry. |
| *On Call* from a moment on every device (a Synced Timer's On Completed, an Event Gate's On Satisfied) with a Group Value Target | Every device computes with its own values and writes **its own** entry — the per-person bridge of [§3.8](#how-the-parts-fit-together) (bridge 2). An Event Gate with *Fire Once* writes only the entry of the person who completed its inputs ([changed 2026-11-24](#event-gate-fire-once-change)). With a Synced Value Target use On Clicked instead. |
| Two quick presses | The second reads what the first wrote, not an old value — a counter does not count once for two presses. |
| A Synced Value with *Smooth Seconds* | The formula reads the **agreed** value, not the glide (a gliding value would make the result depend on timing). |
| Hidden formula or hidden source | A hidden formula keeps computing; its events fire only while it is active. A formula whose object was **inactive since the scene loaded** computes nothing until it is first shown (see the pitfalls). A source hidden after it started keeps the last value it had. |
| Last decimals | `sin` / `cos` / `tan` / `^` may differ in the last bit between a headset and a PC. The rounding and the tolerance hide this, except exactly on a rounding or threshold edge. |

**Saving:** nothing. The formula is always computed from its sources, which save themselves; a Target (Synced Value,
Group Value) keeps what it was given by its own saving rules.

<a id="value-formula-known-limits"></a>**Known limits.** A formula calculates one number: no `random()`, no time of day, no text. For chance use a
Synced Selector `SelectRandom()` ([4.10](#synced-selector)).


<a id="value-formula-pitfalls"></a>**Pitfalls**
- **A decimal comma:** `1,5` is not 1.5 — the comma separates arguments. `max(1,5)` is a valid call with two
  arguments, so nothing is changed silently. Outside a call `1,5` is an error ("decimal comma? write 1.5"); inside one
  the Inspector offers *Use decimal points* when the formula has no `.` at all and every comma sits between two digits
  (`round(1,5)`); the Check tab notes it (`formula-decimal-comma`). `pick(i,0,1,2)` and `clamp(x, 0, 1.5)` are not flagged.
- **No feedback in Continuous mode:** do not let a Continuous formula's events change one of its own sources (On Value
  Changed → `SetValue` of a Synced Value it reads). The Check tab reports it as an error (`formula-cycle`); at runtime
  such a loop settles when the value stops changing, at the cost of one calculation per frame. For "take the old value
  and change it", use an *On Call* formula with a Target.
- **`Evaluate()` with a Target only from a moment** — a button's On Clicked or an "On Local …" event. From a shared
  state event (On Toggle On, On Satisfied, On Value Changed of a Synced Value, a Group Value event) it runs on every
  device and again for everyone who joins later: the Target is written several times (`formula-evaluate-from-state`).
  A Synced Timer's On Started / On Completed is the exception: every device sees that moment, so the Check tab only
  notes it (`formula-from-timer-moment`) — right with a Group Value as Target (each device writes its own entry), one
  write per device with a Synced Value.
- **Put formulas on an object that is always active** (the station root). A formula whose object was inactive when the
  scene loaded starts computing only when the object is first shown; until then what depends on it has "no value" (the
  Check tab: `formula-inactive-at-start`). Hiding it later is fine.
- **A name must match exactly:** `Motor` and `motor` are two names. A misspelling creates a new, unbound row and the old
  row stays (greyed — remove it).
- **A Synced Value's glide is not read.** The formula uses the agreed value; the [Event Gate](#event-gate) source *Value
  at least* follows the glide on each device. Compare like with like.
- **The chain reads the rounded value.** A formula reading another gets what that one *shows* (Round Digits). For exact
  chaining set the upstream formula to *Off*; keep the rounding for the text.
- **On Text Changed reaches only listeners wired in the Inspector.** A script listener gets no text; use On Value Changed
  and format the number yourself.
- **Timer and slide sources change every frame.** With Round Digits *Off* or many decimals, *On Text Changed* fires
  every frame; use 0–2 digits (`formula-timer-unrounded`).
- **Last hit part is only valid inside *On Local Hit*** — there it is the part of the hit of this person. Anywhere else
  it is the last hit this device has seen. A `pick` over it needs five values (index 0–4: none, head, torso, —, hands).
- **A `pick` needs a value for every option.** A Synced Selector with four options and `pick(motor, a, b, c)` fails when
  the fourth is chosen (`formula-pick-short`).
- **Local in a shared chain:** the price of one person on a shared sign is different on every device. Look for the
  yellow mark in the Inspector. A Record Store *Query* with *Who* = Mine is per device, like every local source.
- **`-2^2` is -4, `%` is floored, `round` goes away from zero, `0%` in a format multiplies by 100** — see the grammar.
  Use brackets when in doubt.
- **A source that never started on this device has no value;** the formula shows the error "no value" until it does.
- The expression and the rows cannot be changed from a script at runtime — build them in the editor.
- An older RAUM app without this component computes nothing: its events never fire and the Event Gate sources on it read
  off ([which app version](#app-version)).

**For agents and tools:** set `expression` and `variables` through a `SerializedObject`; the rows are created
by `SyncRows()` (also by the Inspector) — call it, or let `OnValidate` do it after `ApplyModifiedProperties`. A row is
`{name, source, member, constant, number, record}`; `member` is the number of `FormulaSourceMember`
([B.1](#ref-value-formula)), `constant` is a `double` (write `doubleValue`, never `floatValue`), `number` is the team of
*Team value* / *Team members*, `record` the `RecordQuery` of a Record Store *Query*. Check the result with the Check tab
(`formula-syntax`, `formula-unbound`) and the readables `HasError` / `ErrorMessage`.

<a id="feedback"></a>

### 4.42 Feedback

**Use it for:** an instant "yes!" or "no!" — a chime and a green flash when a part snaps into the right place, a buzz
and a red flash for the wrong one, the right answer on a quiz button, a target hit. You do not need a clip, an Audio
Source or a material: add the component and wire `PlaySuccess()` / `PlayFail()` from an event.

**Put it on:** the object that should flash, for example the part, the button or the lamp (RAUM → Interact →
Feedback). The sound comes from there. It flashes every renderer below it, or the ones in *Flash Renderers*.

**Settings**

| Setting | Meaning |
|---|---|
| Success Sound · Fail Sound | A built-in sound: Chime (default for success), Ding, Coin, Buzz (default for fail), Thud, Click. None = no sound. |
| Success Clip · Fail Clip | Your own clip instead of the built-in sound. |
| Volume | 0 … 1 (default 0.6). |
| Heard Everywhere | Off (default): the sound comes from this object and is quieter further away. On: the same loudness everywhere in the location. Use it only for announcements. |
| Flash | On (default): a short colour pulse on the renderers. |
| Flash Renderers | Which renderers flash. Empty = every renderer below this object. |
| Success Color · Fail Color | The pulse colour (green / red). |
| Flash Seconds | How long the pulse takes (0.1 … 2, default 0.35). |
| Vibrate | Optional: a [Tool Vibration](#tool-vibration). Every feedback also pulses it, which only the person holding that tool feels. |
| Min Interval | Calls of the same kind closer than this (seconds, 0 … 2, default 0.15) are dropped. |
| Quiet Seconds | Silent for this long after start, joining, content being shown and a reset (0 … 5, default 1). 0 = never quiet. |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `PlaySuccess()` · `PlayFail()` | sound + flash (+ vibration) | — | this device only |
| `PlayResult(bool)` | success for true, fail for false. Use it from an event with a true / false value | — | this device only |
| `SetMuted(bool)` | this device: sounds off / on. Flash and vibration still run | — | this device only |

**Events** (this device only, and only when a feedback really plays — not while quiet or rate-limited)

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Success Played · On Fail Played | a success / fail feedback played | moment | this device |

Readable: `SuccessCount` · `FailCount` (played on this device since start or the last reset) · `IsQuiet` · `IsMuted`.

**Multiplayer — who hears it:** nothing is sent over the network. A Feedback plays on every device where the event that
calls it runs. Wired from a shared event (On Snapped, On Clicked of a networked button), everyone present hears and sees
it at the object. From a "this person" event (On Wrong Object Entered, On Local Hit), only that person does. People who
join later never get feedback for what happened before they came.

**Quiet after start, join and reset:** shared state events also fire once at start and for late joiners (an occupied
zone fires On Snapped when you arrive). A Feedback therefore ignores calls for *Quiet Seconds* after each of these on
the device: it was switched on (start, content shown, a placed model spawned), the session was joined or rejoined,
any synced component on the device received its stored state, or a [Reset Area](#reset-area) reset the content. It
stays quiet while an *Ordered* reset settles. This depends only on the time, not on whose change it was. A real
change within that second also plays nothing.

**Rate limit:** same-kind calls within *Min Interval* are dropped. The other kind always plays and restarts the
flash. One device starts at most four Feedback sounds per quarter second; further calls only flash.

**Saving:** nothing — a feedback is never replayed.


<a id="feedback-pitfalls"></a>**Pitfalls**
- **State events are safe here.** Wired to a state event (On Selection Changed, On Toggle On, On Count Reached), a
  Feedback plays only for real changes: *Quiet Seconds* swallows the burst at start and join ([quiet after start,
  join and reset](#feedback)).
- **On a place the outline is hidden while a part is in:** the only thing a Snap Drop Zone shows is its outline, and
  the snapped part is not below the zone. A Feedback on the zone object therefore flashes nothing on success. Put the
  Feedback on the place's visible geometry (the tray, the socket), or set *Flash Renderers* to it. The Check tab
  reports it (`feedback-no-renderers`).
- *Heard Everywhere* makes every feedback as loud in the far corner as next to it. Keep it off for anything that
  belongs to an object.
- Events that fire very often (On Value Changed while dragging a fader) are rate-limited, not silenced: prefer an
  Event Gate threshold, which fires once.
- The SDK project plays nothing: the sounds are made by the RAUM app. Hear them in the app.
- A Feedback flashes through the renderers' colour (base colour), not emission. A black or unlit material shows little.
- An older RAUM app without this component plays nothing: missing script, its events never fire ([which app
  version](#app-version)).

<a id="group-ranking"></a>

### 4.43 Group Ranking

**Use it for:** comparing the people of a [Group Value](#group-value) — **by team** or **person by person**. A team
scoreboard ("Red 7 : Blue 5"), a light for the team that leads, "the first team at 10 wins", a top 5 of the best
players, "fewest errors wins" (*Lowest First*). Everyone sees the same ranking; nothing is stored or sent — each device
works it out from the Group Value's numbers and the [Player Badges](#player-badge) people hold now.

**Put it on:** any object, **next to ONE Group Value** (drag it into *Group Value*; RAUM → Logic & Values → Group
Ranking). Several Group Rankings may read the same Group Value — for example a team board and a top-5 board. It is not
a Group Value (it holds no numbers of its own: people change their points in the Group Value) and not a
[Record Table](#record-table) (that lists finished attempts of a Record Store, this compares current numbers). Keep the
Group Value active from the start (see the pitfalls).

**Settings**

| Setting | Meaning |
|---|---|
| Group Value | The Group Value whose per-person numbers are compared. |
| Rows | *Teams* (default): one row per team in the list below. *Persons*: one row per counted person. |
| Teams | *Teams* only: the [Player Badges](#player-badge) of the teams — best one badge *Group*, for example `team`, so a person is in one team at a time. A team's number is its position: 1, 2 …. At most 8 teams are read. Each team has a *Label* (its name on the board; empty = the badge's object name) and its own events (below). |
| Team Value | *Teams* only: what a team's number is — the **Sum** of its members' values, their **Average**, the **Max** or **Min**, **Count** (how many people count), or **Count At Threshold** (how many are at the Group Value's *Count Threshold* or above). |
| Keep When Left | *Teams*: a person who left stays in the team they last held, with their value. Needs *Keep When Left* on the Group Value and no *Badge* there (the Check tab warns): that keeps the value, this keeps the team. Off (default): the points of a leaver leave the team. App from API level 6 ([app version](#app-version)): an older app does not know the field and drops the leaver's points from the team as before |
| Lowest First | The lowest number ranks first (fewest errors, least damage). *Top Value* is then the lowest number, too. |
| Order | *Teams* only: *Best First* is a ranking, the best team on top. *Team Order* keeps the order of the *Teams* list ("Red 3 : Blue 5" side by side); places are still computed. |
| Hide Empty | *Teams* only (on by default): a team without counted members has no row and cannot lead. Off: it is listed after the ranked teams without a place, and still never leads. |
| Hide Zero | A row whose number is 0 is not shown and cannot lead (both modes). Use it for a top 5 without zeros. |
| Max Rows | How many rows the board shows (1-100, default 5). It changes neither the places nor the leader nor a tie. |
| Row Format | The text of one row. Tokens: `{place}`, `{name}`, `{value}`, `{members}` (how many people count in the team; empty for *Persons*). Default `{place} {name}  {value}`. |
| Value Format | How `{value}` is written: `0` whole number (default), `0.0` one decimal, `0.00` two (.NET number formats, not a Value Display's `0%`). |
| Place Texts | The text for `{place}` per place; element 0 is place 1 (default `1.`, `2.`, `3.`). Beyond the list: `4.`, `5.` …. Put medals or sprite tags here. A row without a place (an empty team) has an empty `{place}`. |
| Person | *Persons*, `{name}`: *You Only* (default) — "You" on your own row and *Empty Cell* on the others (no names on a public sign) — or *Names* (the name while the person is in the session). Names are personal data: show them only where the people at the station agree ([Role Visibility](#role-visibility) / [Badge Visibility](#badge-visibility) on the sign). |
| You Text / Empty Cell | *You Only*: the name on your own row / on the other people's rows (defaults `You` / `-`). |
| No Rows Text | The text while no row is shown, for example "No points yet". Empty = an empty text. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Leader Changed (int) | the leader changed, and once at start. *Teams*: the number of the team that leads **alone**; *Persons*: 1 while one person leads alone; **0 = no leader** (a tie, or nothing ranked) | state | every device |
| On Tie / On No Tie | at least two rows share place 1 / not (any more); also once at start | state | every device |
| On Top Value Changed (float) | the number at place 1 changed (0 while nothing is ranked), and once at start | state | every device |
| On Text Changed (string) | the whole board changed (one line per row) — wire it to a TextMeshPro / Text *text* (Dynamic string); also once at start. "You" rows differ per person | state | every device |
| On Row Count Changed (int) | the number of rows shown changed — hide the board at 0 | state | every device |
| On Row Text Changed (string), one per row | optional: the text of row 1, 2 … (empty when the row is empty) — a board with one TextMeshPro per line | state | every device |
| Teams → On Value Changed (float) | this team's number changed, and once at start | state | every device |
| Teams → On Members Changed (int) | how many people count in this team changed, and once at start | state | every device |
| Teams → On Leading / On Not Leading | this team leads alone (place 1, no tie) / does not (any more); also once at start | state | every device |
| On My Place Changed (int) | this person's place changed (*Teams*: the place of their team); 0 = not ranked; also once at start | state | **this device only** |
| On My Team Changed (int) | the number of the first team whose badge this person holds changed; 0 = none; also once at start | state | **this device only** |

All events are **state**: people joining later get them, nothing fires twice. Everything above "This person" runs on
**every device**, so a synced call from it runs on every device — **set calls only** ([R4](#rules)): `Select(n)`,
`SetActive`, `SetNumber`, never `Increment` / `Add` / `Step` or a Group Value's `AddMine`. The two "My …" events run on
the device of the person concerned. Events fire only while the object is active; when it is shown again it reports
once. Changing the numbers is not a Group Ranking job: people change their points in the Group Value.

**Methods:** none — nothing here changes anything.

| Readable | Gives | Reach |
|---|---|---|
| `LeaderNumber` | the leader as in On Leader Changed (0 = no leader) | every device |
| `IsTie` | at least two rows share place 1 | every device |
| `TopValue` | the number at place 1; 0 while nothing is ranked | every device |
| `RowCount` | rows shown on the board (at most *Max Rows*) | every device |
| `RankedCount` | rows in the ranking, **not** capped by *Max Rows* | every device |
| `TeamCount` | number of teams read (at most 8) | every device |
| `Text` | the board text shown now | this device (a "You" row differs per person) |
| `GetTeamValue(number)` | the number of team `number` (1, 2 …); 0 when there is no such team | every device |
| `GetTeamMembers(number)` | how many people count in team `number`; 0 when there is no such team | every device |
| `GetRowText(row)` | the text of row `row` (0 = top row); empty when there is none | this device |
| `MyPlace` | this person's place; 0 = not ranked | **this device only** |
| `MyTeamNumber` | the number of the first team whose badge this person holds; 0 = none | **this device only** |

A value read in the same event as the change that caused it is already current. A [Value Formula](#value-formula) reads
these values as its sources (*Leader team*, *Team value* …, [the list](#value-formula-sources)).

**How the ranking is worked out**

1. Only people the Group Value counts take part (its *Who Counts*, *Badge*, *Keep When Left* and the current round).
2. *Teams*: a person belongs to the teams whose [Player Badge](#player-badge) they hold **now** and who are in the
   session — or, with *Keep When Left*, held **last** (see below). A team's number is made of its members' numbers by *Team Value*. A person with no team badge is in no row.
   *Persons*: every counted person is a row.
3. A row is **ranked** when it has at least one counted person (a *Persons* row always) and is not hidden by *Hide Zero*.
4. Ranked rows are sorted by number — highest first, or lowest first with *Lowest First*; numbers within 0.00001 are
   equal. Equal numbers **share a place** and the next place is skipped ("1, 1, 3"). Equal rows keep the order of the
   *Teams* list; people with equal numbers keep a fixed order of their ids (never "who got there first").
5. The **leader** is the row at place 1 when it is alone there; with two or more rows at place 1 there is a **tie** and
   no leader (0). *Top Value* is the number at place 1.

<a id="group-ranking-multiplayer"></a>**Multiplayer: points belong to the person, the team is the badge they hold now**

| Situation | In the ranking |
|---|---|
| A person scores, then switches team | Their points go with them: the new team has them, the old team does not. |
| A person leaves (or loses the connection) | They leave their team, and their points leave the team's number. With *Keep When Left* on the Group Value only, they stay in its total, but in **no** team. With *Keep When Left* on the **ranking** as well (and none on the Group Value's *Badge*), they stay in the team they held last, also after a switch and a leave: the last one counts. |
| A person holds two team badges | Counted in **both** teams (the Check tab notes it when the badges are not in one *Group*). |
| A person holds no team badge | Counted by the Group Value, in no team row (no "Others" row). |
| The same account on two devices | One person; the device that joined first decides the team, the same on every device. On the second device *My Team* and *My Place* are those of the team the person is scored in, not of the badge that device holds. |
| The Group Value is reset (*Reset All*, a Reset Area) | The ranking is empty at once on every device; *No Rows Text* shows. |
| A person joins late | Sees the same board, leader and tie as everyone. |

Everyone sees the same board; only a "You" row differs per person. The ranking itself sends nothing. Teams are not
remembered by the ranking: they are the badges people hold at that moment (*Keep Player Badges* on a [Reset Area](#reset-area) keeps
the teams over a reset). The one exception is *Keep When Left*: a person's [Group Value](#group-value) entry now carries
the badges the person held when they last wrote it (and is written again when their badges change while they have a
value), and the ranking reads the team of a person who left from that entry. The entry of a person who left before the
badge was stored (an older session) has no team. Hit Target entries carry no badges.

**Saving:** nothing — the ranking is always worked out from the Group Value (which saves by its own rules) and the
badges people hold.

<a id="group-ranking-known-limits"></a>**Known limits.** Teams are the badges people hold now: a leaver's points leave the team's number, unless *Keep When
Left* is on at the ranking and at its Group Value (then the team they held last). Points that stay with the team
without that: one Group Value per team. At most 8 teams are read.


<a id="group-ranking-pitfalls"></a>**Pitfalls**
- A person who **leaves takes their points out of the team**: the team's number drops, and may then be overtaken. Turn
  *Keep When Left* on at the ranking and at its Group Value (no *Badge* there) and a leaver stays in the team they last
  held; the Check tab warns (`group-ranking-keep-without-value-keep`) when only one of the two is on. Or count the
  points in a [Synced Value](#synced-value) per team instead.
- A **tie at the goal means no winner**: with *Leader is team N* the gate waits for the next point. Two teams reaching
  N in the same moment share place 1.
- **"First team to N" needs a Reset Area with *Ordered Reset* on.** Without it a device (also the one that pressed
  Reset) can see the gates again before the reset has reached it, and the winner fires a second time
  ([4.29](#reset-area)).
- Every event is **shared state** and runs on every device: set calls only (`Select(n)`, `SetActive`). A step call
  (`Increment`, `Add`, `SkipToStep`, a Group Value's `AddMine`) runs once per device and again for everyone who joins;
  the Check tab warns.
- *Top Value* with *Lowest First* is the **lowest** number, and the gate *Top value at least N* then reads "the lowest
  number is N or more" — rarely what is meant. Use *Leader is team N* alone, or a Group Value that counts down.
- **Hide Zero** hides a row at 0 and it cannot lead: with it on, a team on 0 against a team on 3 has no row and team
  2 leads; with everyone on 0 there is no row and no leader.
- Max Rows only shortens the board; places, leader and tie always cover all rows.
- `{value}` uses .NET number formats (`0`, `0.0`), not the Value Display formats (`0%`). A wrong format shows as `0`.
- *Names* show personal data. Use *You Only* on a public sign. A person who has left shows with the same fixed,
  untranslated label and four characters of their id as in a [Record Table](#record-table) (*Person*).
- **After coming back** a person holds no team badge: badges belong to the visit, limited or unlimited, and nobody
  holds one in a new session either. Their points stay in the Group Value (same account) but count for no team until
  they take a team badge again, then for that team; keep the join buttons reachable ([Player Badge](#player-badge)).
- At most **8 teams** are read; team numbers are the list positions — reordering the *Teams* list renumbers the teams
  (and the gates that name a number).
- Put the **Group Value where it is active from the start**. A Group Value that is hidden since loading still feeds the
  ranking, but the ranking then reads the room twice a second instead of at once, and allocates a little memory each
  time (a Group Value that is shown later switches the ranking over by itself).
- A Group Value with a *Badge* in the team badges' *Group* (or one of the team badges itself) leaves all other teams
  empty — the Check tab warns; give the Group Value no badge, or one outside the team group.
- The ranking is only as honest as the points: like every SDK state, the numbers are written by the players' devices
  and trusted (no server checks them) — fine for games, not for prizes.
- An older RAUM app without this component does nothing here: missing script, its events never fire, the gate sources
  read off ([which app version](#app-version)).

<a id="position-value"></a>

### 4.44 Position Value

**Use it for:** turning **where exactly** a hand, a head or an object is into a **number** — a theremin whose pitch
follows your hand, a conductor whose hand height sets the music level, an air dial for a light, "raise your hand to
answer", a ball that fills a bar as it rolls over a pad. It is not a trigger: it has no collider, it never blocks,
touches or counts. A [Presence Zone](#presence-zone) says *whether* someone is in an area; a Position Value says *where
in it*.

**Put it on:** any object. The object's position, rotation and scale place the volume (the gizmo shows it when you
select the object): a **Box** like a Box Collider, or a **Distance** from the object's position or from a short rod
(RAUM → People & Zones → Position Value). One component measures **one** thing — one hand, or one object. For two
hands use two components.

**Settings — Volume**

| Setting | Meaning |
|---|---|
| Shape | *Box*: X, Y and Z values along the box's own edges. *Distance*: one value, how far the point is from this object (or from its rod). |
| Center, Size | *Box:* centre and size in the object's own space, scaled with the object (like a Box Collider). |
| Distance To | *Distance:* *Point* (this object's position, a sphere) or *Line* (a rod from the position along the object's own up direction). |
| Line Length | *Line:* the rod's length in metres (not scaled). |
| Min Distance, Max Distance | *Distance:* the distance where the value is *Value At Start* and where it is *Value At End*, in metres in the world (not scaled). Closer than Min stays at the start value; farther than Max counts as **outside**. |

**Settings — What is measured**

| Setting | Meaning |
|---|---|
| Source | *Person*: a point on a person. *Object*: one of your objects. |
| Anchor | *Person:* Root (feet), Head (eyes), Gaze (level head), Hand Left / Hand Right — the grip point, like [Attach To Player](#attach-to-player). An untracked hand counts as **outside**. |
| Who | *Person:* *Whoever Is Inside* — anyone; with several people inside, the one who joined the session earliest (someone who leaves and comes back keeps their place in that order) plays, the same on every device. *Only Me* — only the person on this device: everyone plays their own. |
| Target | *Object:* the object that is measured. It uses a child named `_TRACK` when it has one (see the [glossary](#glossary)), else the object itself. For a grabbable object use the **model below** the [Grabbable Spawner](#grabbable-spawner), not the spawner. |
| Offset | The measured point is moved by this many metres in the point's own directions (x right, y up, z forward) — for a fingertip in front of the hand, about `0, 0, 0.07`. |

**Settings — Values.** *X*, *Y*, *Z* (Box) or *Distance* each have the same six fields:

| Setting | Meaning |
|---|---|
| Value At Start | The value at the start edge: the box's −X / −Y / −Z side, or *Min Distance*. |
| Value At End | The value at the end edge: the +X / +Y / +Z side, or *Max Distance*. Swap the two values to reverse the direction. |
| Curve | *Linear*, or *Exponential*: equal steps feel equal (pitch, loudness). Both values must be greater than 0, else it is Linear (the Check tab reports it). |
| Dead Zone | The part of the range at each end that already counts as that end (0 = none, 0.2 = the outer fifth). |
| On Exit | When nobody is inside: *Hold* keeps the last value (on each device), *Go To Rest* glides to *Rest Value*. |
| Rest Value | The value before anyone was inside, and where *Go To Rest* glides to. |

| Setting | Meaning |
|---|---|
| Smooth Seconds | The values follow in about this time (two thirds of the way). 0 = at once. Default 0.05. |
| Round Digits | Digits of the values (0 = whole numbers). Events fire only when the rounded value changes. −1 = Off: exact value, fires on every change. Default 3. |

**How a value is made:** the point inside the volume → 0…1 along the edge (or distance) → dead zone → curve →
*Value At Start … Value At End* → smoothing → rounding → event. Inside the volume a value never leaves its range; once
the point is out, *On Exit* decides.

**Events** — all six are **state events**: they fire once at start, on every change, and for people joining later.

| Event | When | Runs on |
|---|---|---|
| On X Changed, On Y Changed, On Z Changed (float) | Box: the rounded value changed (and once at start) | every device for *Whoever Is Inside* and synced objects; this device for *Only Me* |
| On Distance Changed (float) | Distance: the rounded value changed (and once at start) | same |
| On Entered | someone (or the object) is inside — also at start and for people joining while someone is inside | same |
| On Exited | **nobody** is inside — also at start when the volume is empty | same |

A hand-over between two people inside fires neither On Entered nor On Exited — only the values change. Wire the value
events to *Dynamic float* (straight into AudioSource `pitch` / `volume`, UI Image `fillAmount`, Animator Set Float,
Music Speaker Group `SetLevel`), and On Entered / On Exited only to **set** calls (`SetActive`, `SetValue(n)`,
`SetMine(n)`, `Animator Set Bool`), never to step calls ([pitfalls](#position-value-pitfalls)).

**Methods:** —

Readable: `X`, `Y`, `Z`, `Distance` (smoothed, not rounded); `IsInside`; `IsMine` (the person playing is the person
on this device; always false for an Object source); `ControllerActor` (actor number of the person playing, 0 = nobody
and always 0 for an Object source); `HasState`; `IsLocal`.

**Multiplayer:** Nothing is synced. Every device computes the values from what it sees.

| Source / Who | Value on devices | Events run |
|---|---|---|
| Person / Whoever Is Inside | the same, up to the delay of the other person's avatar | every device |
| Person / Only Me | each device its own person | this device |
| Object, synced (below a Grabbable Spawner, a moving part of a Hinge, Slide or Synced Mover, a Synced Animator) | the same, up to the sync delay | every device |
| Object with local physics (a Rigidbody that is not kinematic and not below a Grabbable Spawner) | can differ | every device, each its own |

With several people inside, the one who joined the session earliest (someone who leaves and comes back keeps their place in that order) plays — the same on every device, after about a
fifth of a second. A person joining later starts at *Rest Value* and sees the real values as soon as someone is inside;
*Hold* is per device and does not travel.

**Saving:** — nothing. It is derived from where people and objects are now.


<a id="position-value-pitfalls"></a>**Pitfalls**
- **Whoever Is Inside picks one person** — the one who joined the session earliest (someone who leaves and comes back keeps their place in that order), the same on every device. The
  others inside are ignored until that person leaves; the hand-over fires no On Entered / On Exited. For everyone to
  play their own, use *Only Me*.
- **Two components, two selections.** Each Position Value chooses its own person. Two Position Values on the two hands
  of a theremin may follow different people; use *Only Me* on both for one player on each device.
- **Hold is per device.** A person joining later (or a component that is switched on again) starts at *Rest Value*
  until the next entry. For a shared level use *Go To Rest*, or let the next entry set it.
- **Seated mode:** Root and the head can be about 0.4 m lower than a standing person. Measure heights relative to Head,
  or make the volume generous.
- **A remote player's value is delayed** like their avatar (about 150 ms): fine for sound and light, not for hit timing.
- **Hands are the grip point.** For a fingertip use *Offset* (about `0, 0, 0.07`). An untracked hand counts as outside.
- **Box is local and scaled, Distance is in world metres.** Resize the object and the box follows; *Min / Max Distance* and *Line Length* do not scale.
- **No collider.** It cannot be touched, blocks nothing and triggers nothing; a Presence Zone says whether someone is in an area.
- **A Value Formula reads the last reported (rounded) value and one frame later.** The *X / Y / Z / Distance value* members
  use the rounded value, as the events do; the readable `X` is the smoothed one.
- **Never per frame into a Synced Value.** The values change many times a second: a networked target would send them all
  (the Check tab warns). Drive local things (Audio Source, Animator Set Float, a light), or use *Only Me* and a set call at
  a moment.
- **On Entered / On Exited are state events** (every device, at start, for people joining later). A step call
  (`SelectNext`, `Toggle`, `Increment` …) into a shared component adds a step per device. Use a call with a fixed
  result.
- **`_TRACK` is a child name,** not a suffix: unlike `_SNAP` it names the measured point of an object (a child called
  exactly `_TRACK`, inactive ones included).
- **Grabbable objects:** reference the model **below** the Grabbable Spawner. The spawner itself stays at the spawn spot
  while the model moves; a prefab or asset in the project is never moved (the Check tab reports both).
- An older RAUM app without this component does nothing here: missing script, its events never fire ([which app
  version](#app-version)).

<a id="sound-zones"></a>

### 4.45 Sound Group and Sound Zone

**Use it for:** sounds that change with where a person stands: the outside hum gets quiet when you walk into the
building and comes back when you walk out, the hall music is faint in the yard and full in the hall, a quiet booth
silences everything around it.

Two components work together:
- <a id="sound-group"></a>**Sound Group** — a set of Audio Sources that get louder or quieter together ("Outside", "Hall music", "Fountain").
- <a id="sound-zone"></a>**Sound Zone** — an area that sets the level of one or more Sound Groups for the person standing in it.

**Put it on:** the Sound Group on an empty object above its Audio Sources (empty *Sources* = every Audio Source below
it), or list the sources. The Sound Zone on an empty object with its trigger colliders on it or below it.

**How loud a source is** — several values are multiplied:

```
volume in RAUM = the source's own Volume (Inspector)
               × the group's level            (Start Level, SetLevel / FadeTo; 0 when muted)
               × the level a Sound Zone sets  (where the person stands; no zone = 1)
               × the workspace's factor       (per category: Ambience, Music, Effects; 1 if not set)
```

The source's own *Volume* is its full loudness; the group only scales it down. Nothing is louder than that.

**Settings — Sound Group**

| Setting | Meaning |
|---|---|
| Sources | The Audio Sources of this group. Empty = every Audio Source below this object, also inactive ones. |
| Category | *Ambience* (the background of a place), *Music* (music from your own Audio Sources), *Effects* (sounds of things). The workspace can turn each category down for everyone. |
| Start Level | The group's level at the start (0 … 1, default 1). |
| Fade Seconds | Seconds `FadeIn()` and `FadeOut()` take (default 1). |
| Pause When Silent | Pause the sources while the group is silent (level 0, muted, or a zone at 0) and go on where they stopped — saves work on the headset (default on). Off: they play on silently and stay in time (two sources that must stay in step). |

<a id="sound-group-level"></a>**Settings — Sound Zone**

| Setting | Meaning |
|---|---|
| Group Levels | One row per Sound Group: the group and its level for a person inside (0 = silent, 1 = unchanged). |
| Priority | Where zones overlap, the zone with the higher Priority sets a group's level. At the same Priority the lower level wins. Levels of zones are **not** multiplied. |
| Fade Seconds | Seconds the groups fade when a person enters or leaves (default 1.5). |
| Shape Tag | Optional: colliders that carry this tag (Tag Component) also belong to the area — in the same placed content, else in the same scene (a tagged collider in another scene, e.g. an add-on, does not join). |
| Start Active | Active at the start; `SetZoneActive(bool)` switches it later. |

**The area.** Every collider on the zone object and below it is part of the area (Box, Sphere, Capsule or convex
Mesh Collider, *Is Trigger* on). Several colliders form one area: an L-shaped hall from two boxes, a building from a
box per wing. A collider below a nested Sound Zone belongs to that zone, not to this one. With *Shape Tag* you can
reuse colliders that are elsewhere in the hierarchy (e.g. the trigger boxes of a building's rooms): put a Tag
Component with that tag on them. A person counts by where their head is. A concave Mesh Collider counts by its
bounds box (Check: `sound-zone-concave`).

**Methods — Sound Group**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `SetLevel(0..1)` | sets the group's level at once | set | this device |
| `FadeTo(level, seconds)` | fades the group's level (by script) | set | this device |
| `FadeIn()` / `FadeOut()` | fades to 1 / to 0 over *Fade Seconds* | set | this device |
| `SetMuted(bool)` | mutes or unmutes the group at once; the level is kept | set | this device |
| `RefreshSources()` | finds the group's sources again (after adding a source at runtime) | — | this device |

Readable: `Level`, `IsMuted`, `Members()`.

**Methods — Sound Zone:** `SetZoneActive(bool)` (set, this device). Readable: `IsZoneActive`.

**Multiplayer:** Nothing is shared — each person hears the groups by where they stand, and every method acts for the
person whose device runs it (R7). Call `SetLevel`, `SetMuted`, `SetZoneActive` from shared state (a Synced Selector,
an Interactive Hinge's On Opened / On Closed, a Toggle's On Changed) so everyone gets the same result, also people
joining later.

**Saving:** — (it keeps no state; the shared state you drive it from is what is saved).

<a id="sound-zones-overlap"></a>**Overlapping zones.** Per group, of all zones that hold the person, the zone with the
highest *Priority* sets the level; at the same Priority the lower level wins; a zone that does not list the group
does not touch it. Give nested areas rising Priorities: the yard 0, the building 1, a booth inside 2. Leave the space
between two areas without a zone if it should sound like outside, or give a stairwell or a doorway its own zone with
a level in between (e.g. Outside 0.6) so the change is gentle. The fade over *Fade Seconds* smooths every change;
the change happens where the head crosses the collider.

<a id="sound-zones-door"></a>**With a door.** A closed door keeps the outside out; an open one lets it in. Give the
building two zones over the same area: "inside, door closed" (Outside 0.2) and "inside, door open" (Outside 0.6,
Start Active off). The door's Interactive Hinge: On Opened → closed zone `SetZoneActive(false)`, open zone
`SetZoneActive(true)`; On Closed the other way round. With two doors, drive both from an Event Gate (Any Of).

<a id="sound-zones-workspace"></a>**The workspace factor.** The workspace configuration can set a factor per category
(Ambience, Music, Effects; 0 … 1) — e.g. a workspace for talks turns the Ambience of every location down. It
multiplies every group of that category; a workspace without the setting uses 1. Pick the category that fits, so the
setting means the same in every location.

**Test it offline:** **RAUM/Sound Check** (no app needed) — place the Listener point in the Scene view, move it, and
read each group's level there and the zone that sets it. *Zones: All on* also counts zones switched off at the start;
the workspace sliders preview the factor. Fades and levels set by events are not part of it: test those in RAUM.


<a id="sound-zones-pitfalls"></a>**Pitfalls**
- The group owns the volume of its sources: a volume set by an event or a script counts as the source's new full
  loudness only at the group's next change — until then it plays unscaled (Check: `sound-volume-from-event`).
  Change the group's level instead.
- An Audio Source in two groups: both write its volume (Check: `sound-source-two-groups`).
- A person counts by where their head is, about 1.6 m above the floor: a zone whose colliders end lower than that
  (a flat box laid on the floor) never holds a standing person (Check: `sound-zone-below-head-height`).
- A zone does not make a sound quieter for people outside it, and 3D sources still fade with distance on top.
- Voices are not affected — that is the [Voice Zone](#voice-zone)'s job. The RAUM Music Box is the
  [Music Speaker Group](#music-speaker-group)'s.
- An older RAUM app without these components plays every source at its own volume ([which app
  version](#app-version)); they need a RAUM app built after 15.10.2026.

<a id="synced-delay"></a>

### 4.46 Synced Delay

**Use it for:** "wait N seconds, then do something" — the same moment for everyone: doors that close 5 s after the
request, a hint 10 s after the station was reset, the next question after a pause. It is one shared start time on the
session's clock: people who join during the wait fire with the others, people who join after it fire nothing. App from
API level 6 ([app version](#app-version)).

**Put it on:** any object that stays active (e.g. the station's root).

**Important:** it is a one-shot latch. `StartDelay()` starts it only when it is idle (never started, cancelled, or
reset). While it waits and after it has elapsed, `StartDelay()` does nothing — that is what makes it safe to call from a
state event or from every device. To start over use `RestartDelay()` (from a button), or `CancelDelay()` first, or a
reset. On Elapsed is a **moment on every device**: wire set calls to it (`Close()`, `SetActive(true)`, `Select(2)`), never
a step call (`Increment()`, `Add()`, `SelectNext()`), or each person adds one. For a display, a pause or a loop use a
[Synced Timer](#synced-timer).

**Settings**

| Setting | Meaning |
|---|---|
| Seconds | The length of the wait, from the start to On Elapsed. At least 0.01, default 3. |
| Auto Start | Starts by itself at session start (no On Started for that one) and again after a [Reset Area](#reset-area) reset (that one fires On Started). |
| Networked | On (default): one delay for everyone, the same moment on every device. Off: each person has their own, started and elapsed on their device only. |

There is no *Save With Session*: a delay belongs to a moment, the next session starts idle.

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Started | a run was started — `StartDelay()` from idle, `RestartDelay()`, or *Auto Start* after a Reset Area reset. Seen live only: not for people joining later and not for *Auto Start* at session start | moment | every device |
| On Elapsed | the time is up — once per run, on every device that is in the session at that moment (also one that joined during the wait). Not for people who join after it. A delay that ended while the object was hidden fires it when it is shown again | moment | every device |
| On Waiting Changed (bool) | true while it waits, false otherwise — on every change and once at start, also for people joining later. E.g. a "doors closing" lamp | state | every device |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `StartDelay()` | starts the wait for everyone — only when idle; while it waits and after it elapsed nothing happens. Fine from any event, also a state event: several devices calling it from one event produce one run | set | everyone |
| `RestartDelay()` | a new wait from now, whatever it is doing — the end moves. From On Clicked only, never from a state event ([R4](#rules)) | step | everyone |
| `CancelDelay()` | stops the wait for everyone; On Elapsed does not fire. `StartDelay()` works again | set | everyone |
| `ResetToStart()` | back to the start state — what a [Reset Area](#reset-area) does: idle, or waiting again with *Auto Start*. The wait that was cut off does not fire On Elapsed | set | everyone |

Readable: `IsWaiting`, `RemainingSeconds` (0 when it does not wait), `HasState` (this copy has reported its state yet).

**As a source (App from API level 6, [app version](#app-version)):** a Synced Delay is an Event Gate and Value Formula
source — no On Waiting Changed wiring. An [Event Gate](#event-gate) input follows *Waiting* (started, the time is not
up yet); a [Value Formula](#value-formula) row reads *Waiting* (0/1) or *Remaining s* (the seconds left while it waits,
0 when idle, cancelled or elapsed; it changes every frame while it waits, so a formula text from it wants *Round Digits*
0). They are shared when *Networked* is on (everyone computes them from the shared start time) and this device's own
with *Networked* off. A gate or formula waits for `HasState` before it reads the Synced Delay.

**Multiplayer:** The start time is shared on the session's clock, and every device decides on its own when the time is
up, so On Elapsed fires at the same moment for everyone (up to ~0.1 s apart). Late joiners during the wait get the
rest of it and fire On Elapsed with the others, without On Started; people joining after the end get *Waiting* off and no
event. Nothing is written when the time runs out, so a host who leaves changes nothing. When two devices call
`StartDelay()` from the same event, one run starts; a `StartDelay()` from a device that has not yet seen someone else's
start, cancel or restart is dropped and that device shows the newer state. `RestartDelay()`, `CancelDelay()` and a reset
always take effect. A call that reaches a device as a replay of someone else's button press writes nothing: the presser's
device decides. With *Networked* off every person has their own delay and the methods act on their device only.
**What hidden does:** a disabled Synced Delay follows the shared state but fires nothing meanwhile; a wait whose time
passes while it is hidden fires On Elapsed when it is shown again.

**Saving:** — (never saved; the next session starts idle, or with a new wait if *Auto Start* is on).


<a id="synced-delay-pitfalls"></a>**Pitfalls**
- After it has elapsed, `StartDelay()` does nothing until `CancelDelay()` or a reset. For a button that should start
  over every time use `RestartDelay()` (On Clicked only), not `StartDelay()`.
- On Elapsed and On Started are moments on every device: set calls only. A step call (`Increment()`, `Add()`,
  `SelectNext()`) from them runs once per person.
- It is not a timer: no display, no pause, no loop, no saving. It is not an Event Gate or Value Formula source yet; use
  On Waiting Changed (bool) for a lamp.
- The wait is counted on the session clock with up to ~0.1 s difference between devices.
- An older RAUM app without this component does nothing here: missing script, its events never fire ([which app
  version](#app-version)).

<a id="vote"></a>

### 4.47 Vote

**Use it for:** one vote per person with the result for everyone — a poll ("coffee or tea?"), a decision in a
workshop, a readiness check, or a **quiz each person answers alone** instead of the first presser deciding for all. Each person votes for one option, everyone sees the count per option, the
total and which option leads; the vote closes by hand or by itself. App from API level 7 ([app version](#app-version)).
For a grade from 1 to 5 with an average use a [Group Value](#group-value).

**Put it on:** any object that stays active (the station's root). The buttons are networked [Interactive
Buttons](#interactive-button): a networked click acts for the person who pressed.

**Settings**

| Setting | Meaning |
|---|---|
| Options | The choices, in order: `VoteFor(0)` is the first. Each option has a *Name* (for the sign and the Check tab) and its own events (below). Two or more. |
| Change Vote | On (default): a person may change their vote while the vote is open. Off: the first vote counts, later ones are ignored. |
| Close When | *Manual* (default): only `Close()` closes. *Required Votes*: closes by itself once *Required Votes* votes are in. *Everyone Present*: closes by itself once everyone present (with a *Badge*: every present holder) has voted. |
| Required Votes | *Required Votes*: how many votes close the vote. |
| Badge | Optional: only holders of this [Player Badge](#player-badge) may vote and count (a jury, the players). Empty = everyone. |
| Secret | The counts stay hidden (0, nobody leads) until the vote is closed — a secret ballot, a quiz. The total (turnout) and each person's own vote are always known. |
| Correct Option | Quiz: the number of the correct option; -1 (default) = no quiz. Once the vote is closed, each person gets *On My Vote Correct* or *On My Vote Wrong* and everyone *On Correct Count Changed*. |
| Keep When Left | On (default): a person's vote stays in the result after they leave (a poll). Off: it drops out while they are away; back with the same account, it counts again. |
| Save With Session | With *Keep When Left*: the votes and the closed state go into the workspace's saved state; the next session starts with them. Without *Keep When Left* it does nothing (the Check tab warns). |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On My Vote Changed (int) | this person's vote (the option number, -1 = none), on every change and once at start | state | this device |
| On My Vote Correct | quiz: this person chose the *Correct Option* — once the vote is closed (also for people joining later) | state | this device |
| On My Vote Wrong | quiz: this person chose another option, or none — once the vote is closed | state | this device |
| On My Vote Undecided | not judged: the vote is open, or there is no quiz. Once at start if so, and after `ResetVotes()` | state | this device |
| On Total Votes Changed (int) | how many people have voted (turnout) — known while *Secret* too | state | every device |
| On Leader Changed (int) | the option that leads alone (its number); -1 = a tie or no votes; -1 while *Secret* and open. Once the vote is closed: the winner | state | every device |
| On Vote Open | the vote takes votes — once at start if so, and after `ResetVotes()` | state | every device |
| On Vote Closed | the vote is closed: the counts are final (and shown, with *Secret*) — once at start if so, and for people joining later | state | every device |
| On Correct Count Changed (int) | quiz: how many people chose the *Correct Option*; 0 while *Secret* and open | state | every device |
| Option → On Count Changed (int) | how many people chose this option; 0 while *Secret* and open | state | every device |
| Option → On Leading / On Not Leading | a pair: this option leads alone (the most votes, no tie) / it does not (a tie, another option, no votes yet). Never leading while *Secret* and open | state | every device |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `VoteFor(int n)` | this person votes for option n (0 = the first). Nothing while the vote is closed, after this person voted with *Change Vote* off, without the *Badge*, or for an unknown option (the Check tab reports a wired number out of range) | set | this person — from On Clicked of a networked button or an "On Local …" event; from a shared state event every present person would vote the same |
| `WithdrawMyVote()` | this person's vote no longer counts, while the vote is open | set | this person |
| `Close()` | closes the vote for everyone: the counts are final, `VoteFor` does nothing. Fine from On Clicked, "On Local …" events and moments (a timer's On Completed) | set | everyone |
| `ResetVotes()` | clears every vote and opens the vote again — a new round | set | everyone — from On Clicked, an "On Local …" event or a [Reset Area](#reset-area); from a shared state event a late joiner would clear everyone's votes |
| `ResetToStart()` | back to the start state — what a Reset Area does: no votes, open. Same as `ResetVotes()` | set | everyone |

Readable: `MyVote` (-1 = none), `HasVoted`, `TotalVotes`, `Leader` (-1 = tie / none / hidden), `IsClosed`, `CountOf(n)`,
`CorrectCount`, `IsMyVoteCorrect`, `OptionCount`, `HasState`. There is no `Reopen()`: a closed vote stays closed until the
next round (`ResetVotes()`).

**As a source:** an [Event Gate](#event-gate) input follows *Closed*, *Option N leads alone* or *This person has voted*
(this device only); a [Value Formula](#value-formula) row reads *Total votes*, *Leader*, *Votes for option N* (the row's
*Option* number), *Closed* (0/1), *Correct count* or *This person's vote* (this device only). A gate or formula waits for
`HasState` before it reads the Vote.

**Multiplayer:** Each person's vote is their own room entry (the Group Value's machinery: one writer per person, keyed
by the account); every device counts the same entries, so the counts, the total and the leader are the same everywhere
and a late joiner gets them with the closed state. Two devices logged in with the same account are one voter. A vote
that closes by itself (*Required Votes*, *Everyone Present*) is written by every device that sees the rule hold — the
same value, so it needs no host. *Everyone Present* re-evaluates when someone leaves: the vote may close then. A person
who leaves keeps their vote with *Keep When Left* (default); without it the vote drops out while they are away and is
back with the same account. A `VoteFor` within about a second of someone's `ResetVotes()` is lost (the reset wins).
**What hidden does:** a disabled Vote keeps following the room and reports once when it is shown again; a button that
votes from a device where the Vote is hidden since loading still votes.

**Saving:** with *Keep When Left* and *Save With Session* the votes and the closed state are saved with the workspace;
the next session starts with them (a closed vote stays closed until `ResetVotes()`).


<a id="vote-pitfalls"></a>**Pitfalls**
- `VoteFor(n)` from a shared state event (a toggle, a gate, a selector) makes every present person vote n, and late
  joiners too — a vote is a personal choice: On Clicked of a networked button, or an "On Local …" event.
- The option numbers are the order in *Options*: inserting an option in the middle renumbers the buttons' arguments
  and the *Correct Option*. A vote for an option that no longer exists is not counted.
- *Secret*: the counts show 0 and nobody leads until the vote is closed — a Value Display shows 0 on purpose; the total
  still counts the turnout.
- An auto-closing vote (*Required Votes*, *Everyone Present*) reopens only with `ResetVotes()`; `Close()` on a closed
  vote does nothing. *Everyone Present* with one person present closes at the first vote.
- Two devices with the same account are one voter (the second device changes the first one's vote, with *Change Vote*
  on). Test with two different accounts.
- A test session without a person id (the editor alone) keeps every vote on its
  own device: nothing is shared or counted across devices — a [Sync Status](#sync-status) lamp shows it.
- An older RAUM app (before API level 7) does not know this component: missing script, its events never fire, the
  gate sources read off ([which app version](#app-version)).

<a id="sync-status"></a>

### 4.48 Sync Status

**Use it for:** a lamp or a text that tells the team whether this device is really sharing and saving — the silent
trap of a test session: in the editor alone, in a session without a person id, or in a session without a saved state,
per-person state (Group Value, Vote, Record Store, Hit Target counts) stays on this device and nothing warns. App from
API level 7 ([app version](#app-version)). Local: nothing is synced; the Check tab reports the same facts in play mode
(`runtime-not-shared`, `runtime-not-saved`).

**Put it on:** a lamp or a text below a [Debug Visibility](#debug-visibility), so only the team sees it.

**Events** (this device only)

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Problems Changed (string) | what is not shared or not saved on this device — one reason per line, once at start and on every change; empty when everything is fine. Wire it to a TextMeshPro / Text → text (Dynamic string) | state | this device |
| On Shared / On Not Shared | a pair: this device shares with the session (in a room, with a person id — per-person values reach everyone) / it does not (not in a session, or no person id yet). Once at start, then on change | state | this device |
| On Saved / On Not Saved | a pair: the session keeps a saved state (components with *Save With Session* are saved) / nothing is saved (not in a session, or a test session without a saved state: the editor). Once at start, then on change | state | this device |

Readable: `IsShared`, `IsSaved`, `Problems`; and for the whole device without a component in the scene `SyncStatus.SharedNow`,
`SyncStatus.SavedNow`, `SyncStatus.ProblemsNow` (the Check tab reads these).

**Multiplayer:** nothing is shared — each device reports its own facts, which usually agree (the same session). The
person id arrives a moment after the join: On Not Shared may fire first, then On Shared.


<a id="sync-status-pitfalls"></a>**Pitfalls**
- It reports the device, not a component: a Group Value without a syncId (the Check tab reports that) still works
  locally only while Sync Status says "shared".
- In the editor's play mode it always says "not saved": the RAUM app's session store does the
  saving, and test sessions have none.

<a id="helper-components"></a>

## 5. Helper components (local — no syncing of their own)

These run on each device separately. Driven by a networked Interactive Button, their effect still happens
for everyone present — but late joiners do not see it (use the state features of [§4](#interactive-components) for that).

| Component | Use it for | Settings / methods |
|---|---|---|
| Animator Set Bool / Int / Float | Set an Animator parameter from an event | *Parameter Name*; event calls `SetValue(value)`; Float: *Animation Duration* blends the value |
| Animator Set Layer Weight | Fade an Animator layer in/out | *Layer Index*, *Animation Duration*; `SetValue(weight)` |
| Animator Set Bool Generic | Set any bool by name | `ActivateBoolParameter(name)`, `DeactivateBoolParameter(name)` |
| Asset Toggle State | Show/hide a list of objects together | *Toggle Objects*; `Show()`, `Hide()`; events On Show / On Hide |
| User Role Toggle | Run events depending on the role (only to show/hide: prefer Role Visibility, [§4.22](#role-visibility)) | *Selected Roles*, *Stage* (when it checks); events *On Enable* (role matches) / *On Disable* (role does not match) |
| Trigger Event | Do something when a person's head (or an object) enters/leaves an area | Collider with *Is Trigger*; *Trigger Name* (default `Head`), *Delay*, *Trigger Once*; events *Job List Start* + *Job List* (enter), *Job List Exit* (leave); `DoTrigger()` |
| Tag Component | Label colliders (e.g. for a snap zone's Allowed Tags) | *Tags*, *Tag Children* |
| Parent Constraint | Re-parent objects under this one at start | *Childs* |
| Optimize Performance | Cheaper reflection probe use on headsets | *Probe Anchor* (optional) |
| Ignore Colorization | Spawnable Object: keep the original color of some parts (logo, chain, glass) when someone picks a color for the model | *Excluded Renderers*; empty = every renderer below this object |
| Ignore Bound Calculation | Spawnable Object: leave parts out of the size used for placing and scaling (helper planes, effects, far-reaching cables) | *Excluded Renderers*; empty = every renderer below this object |
| Ignore Grab Collider | Spawnable Object or Grabbable Spawner model: colliders that must not be a grab handle (sensors, corridors, decoration) — hands ignore them ([below](#ignore-grab-collider)) | *Ignored Objects*; empty = every collider below this object |

Pitfalls: *User Role Toggle* treats "no session" (editor test) as *role does not match*. *Trigger Event*:
filter by **Trigger Name**; leave *Trigger Tag Name* empty (it does not filter reliably). A Trigger Event where
people walk blocks the teleport pointer while its box is on the *Default* layer — the pointer stops at triggers too
(Check `trigger-blocks-teleport`). RAUM moves a pure trigger object (all colliders triggers, no mesh on it) to
*Ignore Raycast* by itself, like a Presence Zone (app from 2026-11-04 ([app version](#app-version))); for an older
app, or with a mesh on the same object, set the layer yourself — the trigger still fires there. *Ignore Colorization* /
*Ignore Bound Calculation* only act on Spawnable Objects. Put them on the parts to protect, not on the model root with
an empty list — that would exclude the whole model.

<a id="ignore-grab-collider"></a>**Ignore Grab Collider** (RAUM → Interact → Ignore Grab Collider, app from 2026-10-08). In a model people pick up,
**every** collider is a grab handle: a hand that touches a sensor box, a trigger corridor or a decoration grabs the
whole model there. Put Ignore Grab Collider on the model and list the objects whose colliders hands should ignore
(*Ignored Objects*, their children included; empty = this object and everything below it) — e.g. a game board that
should be picked up only by its base plate lists everything except the plate. Hands then neither grab there nor collide
with those colliders; other objects still do (a tool's key still presses a sensor, physics still hits it).
Pressing is not affected: a hand presses an [Interactive Button](#interactive-button) with its fingertip, not with
the collider it grabs with, so buttons may be in the list too (then the model is picked up only by the handle you
left out). Do **not** list the handle of an [Interactive Slide or Hinge](#handle-in-placed-model) inside the model:
hands ignore a listed collider whatever it belongs to, so the slide could not be grabbed at all — list the model's
colliders around it instead. A part switched on later is ignored within about a second. An older app without this component ignores nothing: every collider grabs, as before.

<a id="tool-vibration"></a>**Tool Vibration** (RAUM → Interact → Tool Vibration). Vibrates the controller of the hand
that holds a tool — a drill that buzzes while it works, a scanner that rattles. Only the holder's own hand vibrates:
never the other hand, never other people's controllers; nothing is sent over the network, and people joining later
feel nothing. Tracked hands without controllers: nothing happens.

| Setting / method | Meaning |
|---|---|
| Tool | The object with the [Grabbable Spawner](#grabbable-spawner), or the root of a model with [Grab Events](#grab-events). Empty = this object. |
| While Using | On (default): only while the trigger is pressed (needs *Enable Use* on the tool). Off: as long as the tool is held. |
| Only While Running | Optional [Hold Action](#hold-action): vibrates only while it runs — not when the drill is just picked up, not outside the work zone, not after Done. Only the person doing the work feels it. |
| Start Active | Allowed from the start. `SetActive(false)` from an event switches it off on this device, `SetActive(true)` on again. |
| Strength | 0 … 1 (default 0.5). |
| Pulse Interval | Seconds from one short pulse to the next (0.03 … 0.5, default 0.08): small = an even buzz, larger = a rattle. |
| `Pulse()` | One short pulse to the holding hand of this person — e.g. from a Hold Action's On Completed. Nothing if they do not hold the tool. |

Readable: `IsVibrating`. *Drill at a work spot:* Tool Vibration on the drill's spawner, Only While Running = the
station's Hold Action (Source Tool, Work Zone), On Completed → `Pulse()`. It stops by itself when the trigger or the
drill is let go, the drill leaves the zone, the action is done or reset, or the tool is hidden. Vibration cannot be
felt in the editor: test it on the headset, with each hand.

<a id="sounds"></a>**Sounds.** Use Unity's own **Audio Source** and play it from an event (`Play()`, `Stop()`). A sound that belongs to
an object or a place in the room is 3D: *Spatial Blend* 1, **Spatialize on**, *Doppler Level* 0. RAUM runs a
spatializer, so the sound comes from where the object is, also when you turn your head; a 3D source without
*Spatialize* is only panned left and right. *Spatialize* only works together with a *Spatial Blend* above 0 (use 1):
at 0 the source is 2D whatever the checkbox says. The *Spatialize* checkbox is greyed out in the SDK project — the
spatializer plugin ships with the RAUM app only — but the setting is kept and the app reads it: the Check
([§8.2](#check-findings), `audio-not-spatialized`) sets it per source with **Spatialize**, or set it in the Inspector's
Debug mode or by script (`audioSource.spatialize = true`). Spatialized is the rule; a sound is heard everywhere alike
(*Spatial Blend* 0, 2D) only when that is wanted on purpose — an announcement, an ambient bed — and the Check lists
every such source (`audio-heard-everywhere`) so the choice stays visible. In Unity's Play mode the SDK project plays
3D sources without the spatializer, so they only sound right in RAUM.

<a id="sounds-pitfalls"></a>**Sounds — pitfalls.** A short sound built from a looping clip (a tone or noise that an
Animator fades in and out with its *Volume*) must stand at **Volume 0** in the scene: after the clip the Animator goes
back to a state without a clip and writes the scene values back — with the scene volume above 0 the loop keeps
sounding forever. *(UNVERIFIED:)* 3D sources were silent when testing in a RAUM development editor; check sounds in the
headset, not by ear in the editor.

---

<a id="placeholders"></a>

## 6. Placeholders for RAUM tools (Spawner prefabs)

Drag them from the Building Blocks *Location* tab, or search `Spawner_` in the Project window. A *placeholder* is not
a [Grabbable Spawner](#grabbable-spawner): it marks where RAUM puts one of its own tools. Place the prefab; the gizmo shows size and
orientation. The arrow is the front, the side people look at: +Z for most placeholders, but **−Z for Spawner_Billboard,
Spawner_WorkspacePoster, Spawner_MediaMenu, Spawner_CameraPanel and Spawner_BuildVersion**, so on a wall their +Z points
into the wall. At runtime the app puts the real RAUM tool there. Whether some tools appear also depends on
the workspace configuration in RAUM (marked *config*). **Bold** names are the RAUM product names (also shown in
the Building Blocks window); placeholders without one keep their prefab name.

**Hidden with its placeholder:** a placeholder below an object that is switched off — a Synced Selector's *Active
When Selected*, *Active When On/Off*, a Role or Badge Visibility in *Deactivate Children* mode — hides its tool too,
and shows it again with the object: switchable seating layouts, a variant with its own seats or stand points, a
closed-off gallery with its teleporter. Exceptions are the tools RAUM shares over the network (**Music Box**, Chair,
**Bin**, Ladder): once spawned they stay, so keep those placeholders outside switched areas.

<a id="tool-routing"></a>**How RAUM tools enter a location (by need):**
- **Dedicated `Spawner_*` placeholder** (table below) — fixed single-purpose items: seats, Music Box & speakers, Archive, Media menu, Broadcast Panel, Billboard, Workspace Poster, Logo, Bin, Weather Station, Wool Ball, Basketball, Ladder.
- **Hand tools → `Spawner_ToolBox`** — **Pen** (3D drawing), **Bebber Block** (sticky notes), **Laser Pointer**, and **Camera** (selfies/snapshots) always come from `Spawner_ToolBox`. There is no separate placeholder for a pen, sticky note, laser pointer or camera.
- **Wall & floor stations → `Spawner_ToolSpawner` (Plus, [§6.3](#tool-selection-panel))** — **Display** (videos, slideshows, websites/browser, screen share, AirCursor), **Canvas Board**, **Blox**, **3D Stage**, **Smart Desk** (with Space Grid), **Smart Pod**, **Tables**, **Shelf**, **World Map**, **Persona**, **Platforms**, **Stairs**, **Remote Desk**, or a selectable **Music Box**. There is no standalone `Spawner_Display`, `Spawner_Video`, `Spawner_Canvas` or `Spawner_Table`.
- **Provided by the app (no placeholder)** — **VR Keyboard**, **Option Menu**, **Wormholes** (spawned from workspace destinations via Media menu / Archive), and **AirCursor** (spawned from a Display's menu).

| Prefab | Places | Settings |
|---|---|---|
| Spawner_SpawnPoint | Where people appear | — |
| Spawner_TeleportDestination | A place people teleport to: a stand point, a seat of your own model, or an in-scene teleporter (point here, arrive there) | see **[§6.2](#teleport-destination)** — landing point and direction, pointer area, marker, *Adjust To Seated* |
| Spawner_Chair · Spawner_ChairLounge | Chair (*config: chairs*) · lounge chair | — |
| Spawner_SnapDropZone | A surface where grabbed objects snap into place | see **[§6.1](#snap-drop-zone)** — tags, open/close, lock, offset, start object, outline; *On Snapped* / *On Unsnapped* for everyone |
| Spawner_Billboard | Image/media panel with content set up in RAUM | *Size*, *Id* (content id in RAUM), *Enable Seated Adjustment*, *Enable Shadow*. Front = −Z (white arrow) |
| Spawner_WorkspacePoster | **Workspace Poster** (*config*): the workspace's cover image, title and description as a large sign — people see at arrival which workspace they are in, also when several workspaces share this location. Put it where people look first. | *Size*. Front = −Z (white arrow) |
| Spawner_BrandingLogo | The workspace's logo | *Use Scale* (your object's scale sizes the logo) |
| Spawner_MusicStation · MusicStationDouble | **Music Box** · **Music Box Double**: a shared record player (*config*) — everyone hears the same music, each at their own volume. For arrivals, breaks, focus work or informal gatherings; the speakers below decide where it is heard. | — |
| Spawner_MusicSpeaker | Speaker for the music | *Is Directional*, *Forward / Behind Distance*, *Is Visible*; content control: *Range* (how far it is heard, 0 = 30 m), *Start Level* (0..1), *Start Muted*, *Station* (which Spawner_MusicStation it plays — for different music per room; offline only until SDK-144, in a session the speaker plays the first station, see [§4.35](#music-speaker-group-pitfalls)); methods `SetLevel(0..1)`, `SetMuted(bool)` — for the person whose device runs them (R7). Group them with a Music Speaker Group ([§4.35](#music-speaker-group)). |
| Spawner_ToolBox | **Tool Box**: the four grabbable RAUM hand tools (*config*) — **Pen** (3D drawing), **Bebber Block** (sticky notes), **Laser Pointer**, and **Camera** (snapshots/selfies). Grab one, use it, hand it to someone else, no menus. Put it where the work happens (a table, a station). There is no separate placeholder for these four tools. | *Add Media Spawner* *(currently ignored at runtime — place Spawner_MediaMenu directly if you want a media picker nearby)* |
| Spawner_ToolSpawner | **Plus**: a tool selection panel — people pick the function this spot needs (from the list set up in RAUM, or *Tool List*) and it stands here in every session: set up once, ready every time, found where it makes sense. | *Id* (configuration in RAUM — required and unique per location; empty falls back to the object name), *Selector Offset*, *Override Tool Config* + *Tool List* — all tools: **[§6.3](#tool-selection-panel)** |
| Spawner_MediaMenu | **Media menu**: a small menu with buttons for photos, images, symbols and models. A button opens the list, people take out what they need and place it in the room. It is only the menu, without furniture: use it at a table or a wall where the cabinet of Spawner_Archiv is too large. Symbols and models are greyed out when the archive is switched off for the workspace. | Front = −Z |
| Spawner_CameraPanel | **Broadcast Panel**: the camera operator's desk (PC VR) — save camera angles, switch between them and output the active view for recordings, live demos or streaming. Put it out of the way of the presenters. | — |
| Spawner_Archiv | **Archive**: a cabinet with drawers of content (own uploads, team assets, RAUM content) — open a drawer, take out what you need and place it in the room, without leaving the session. | *Drawer Count*, *Negative Direction* |
| Spawner_Bin | **Bin** (*config*): drop objects in to remove them — keeps a workspace that is saved from session to session tidy. | — |
| Spawner_WeatherStation | **Weather Station** (*config*): shows the outside weather, local time and sun position, or sets the weather and atmosphere of the location — a shared sky for a team spread over time zones, or a deliberate mood (calm, focus, presentation). | — |
| Spawner_Woolknot | **Wool Ball** (*config*): a yarn ball to toss, pass and fidget with — an ice breaker for warm-ups and breaks that gets quiet people involved before they have to speak. | — |
| Spawner_Game_Basketball_Pole | **Basket Ball Court** (*config*): shoot a few hoops between focused work phases — a short movement break the whole team can share. Needs free space in front of it. | — |
| Spawner_Ladder | Ladder (*config*) | — |
| Spawner_BuildVersion | App version display (testing) | — |

<a id="snap-drop-zone"></a>

### 6.1 Snap Drop Zone (Spawner_SnapDropZone)

**Use it for:** a place where a grabbed object snaps in — assembly slots, a tray, a key in a lock, step-by-step
trainings. Not to be confused with the magnetic snap of a placed model (`_SNAP` in its name, [§4.6](#model-snap)):
that is the model sticking to any surface by itself, without tags or events; a Snap Drop Zone is a place that accepts
certain parts and reports them.

**Not for** a table, a shelf or a floor where people just put things down, and never as a grid of zones over a surface.
That needs no zone: a Grabbable Spawner object stays where it is let go; with *Physics* on it drops onto the collider
below it. `ResetPosition()` or a [Reset Area](#reset-area) brings it back. Use one zone per real holder: if it does not
matter which part sits there, or whether one does, leave the zone out.

**Put it on:** where the object should end up; the arrow shows the snap direction. Objects that should snap need a
collider (Grabbable Spawner models get one automatically) and, for Allowed / Excluded Tags, a **Tag Component**.

**Important:**
- The placeholder has **no collider in the editor**: RAUM puts its snap zone there when the session starts and gives
  it the trigger box from *Size* and *Trigger Offset* (the gizmo shows it). Raycasts, physics queries and the Check
  in the editor do not see the box — keep it out of walkways, teleport landing points and other zones yourself.
- **Which point lands on the arrow:** a snapped object takes the placeholder's position and rotation with its
  **pivot** — for a Grabbable Spawner that is the spawner object itself; the model keeps the offset it has to the
  spawner. Put the spawner's pivot where the part should sit (e.g. at the bottom of the part, so it rests on the
  placeholder), or raise the placeholder by the distance from the pivot to the part's bottom. A **placed model** (a
  Spawnable Object, e.g. a magazine) lands with its **prefab's origin** on the arrow (*Snap Placed Model At Origin*,
  on by default): put the placeholder where the origin of the part's prefab should sit, like the pivot of a Grabbable
  Spawner, and do not raise it. This also holds when the two models are placed at different scales.
  <a id="snap-drop-zone-origin-change"></a>**Changed 2026-11-24:** before, and still in older RAUM apps, a placed model
  landed with the **bounds centre of all its renderers** (inactive ones included), because RAUM centres a placed
  model's content on that point; content then raised the placeholder by that centre. Content built that way: lower the
  placeholder to the origin, or turn *Snap Placed Model At Origin* off to keep the old pose
  ([app version](#app-version)).

**Settings**

| Setting | Meaning |
|---|---|
| Size | World-space size of the trigger box; in a Spawnable Object metres at the model's 1:1 size ([placed scale](#snap-drop-zone-placed-scale)). |
| Allowed Tags | Only objects with one of these Tag Component tags snap. Empty = all. |
| Excluded Tags | Objects with one of these tags never snap ("all except"). Works together with Allowed Tags. |
| Accept Wrong Parts | A part **without** one of the *Allowed Tags* snaps too, but counts as **wrong**: On Snapped Wrong instead of On Snapped, for everyone and for people who join later. A wrong part is never locked and does not count for a Snap Zone Group. *Excluded Tags* still never snap. Needs *Allowed Tags* ([refuse or accept](#snap-drop-zone-wrong-parts)). App from 2026-10-10 ([app version](#app-version)). |
| Snap Duration | Seconds the object glides into place. 0 = instant. |
| Snap Enabled | Whether snapping is on at start. `SetSnapEnabled(false)` closes the zone (nothing hovers or snaps; a snapped object stays; an object held inside gets On Object Exited). |
| Report While Snap Off | While snapping is off, On Object Entered / Exited still report a held object that may snap here coming in and going out (let go inside, it counts as inside until it is moved out) — the zone as a **work area** without snapping, e.g. a tool held at the work piece. No outline, no snap. Switching snapping on with the object held inside goes on without a second On Object Entered. With *Accept Wrong Parts* a held wrong part is not reported while snapping is off (neither On Object Entered nor On Wrong Object Entered). |
| Lock Snapped Object | Once snapped, the object cannot be grabbed out until `SetLocked(false)`, `Unsnap()` or a Reset Area. |
| Apply Rotation | Off: the object keeps the rotation it was let go with; only its position snaps. |
| Trigger Offset | Moves the trigger box away from the snap position (meters): let go at the box, the object lands at the arrow. |
| Snap Placed Model At Origin | On (default): a placed model (Spawnable Object) lands with its prefab's origin on the arrow. Off: with its renderer-bounds centre, the behaviour before 2026-11-24 ([changed](#snap-drop-zone-origin-change)). |
| Push Out Refused Parts | A part let go inside that does not snap (a wrong part, the zone is occupied, the later of two at once) moves just out of the box towards the person who let it go. Off (default): it stays where it was let go. Parts with physics fall as usual. |
| Carry Snapped Object | The snapped object moves along when the zone moves — a zone on an Interactive Slide, an Interactive Hinge or a Ride Area. Off (default): the zone moves, the object stays where it snapped. |
| Start Snapped | A Grabbable Spawner whose object starts in this zone — and is snapped in again by a Reset Area. Place its spawner near the zone. |
| Highlight Prefab · Highlight Color · Always Show Highlight | Your own outline (mesh + material only) where the object will land; a tint for it (fully transparent = its own colour); show it all the time while the zone is empty and open, not only while an object hovers. |

**Events**

| Event | Fires | Kind | Runs on |
|---|---|---|---|
| On Snapped / On Unsnapped | an object snapped in / was taken out or released. With *Accept Wrong Parts*: On Snapped only for a right part; On Unsnapped also when a wrong part leaves | state | every device |
| On Snapped Wrong | *Accept Wrong Parts*: a wrong part snapped in. A wrong part blocks the place like any part: take it out before the right one fits. When two people snap into the place at once, the loser's part is pushed out, and their device gets On Unsnapped first, then the new event | state | every device |
| On Object Entered / Exited | an object that may snap here was brought in / taken out again | moment | one device (the holder's) |
| On Wrong Object Entered / Released | an object that may NOT snap here (tags) was brought in / let go inside. With *Accept Wrong Parts*: On Wrong Object Entered also for a wrong part that will snap as wrong (On Object Entered / Exited then report right parts only); On Wrong Object Released only for parts with an *Excluded Tag* | moment | one device (the holder's) |

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `Unsnap()` | releases the snapped object; it stays where it is | set | everyone |
| `SetSnapEnabled(bool)` | switches snapping on or off; an object already snapped stays | set | everyone |
| `SetLocked(bool)` | locks (true) or frees (false) the snapped object — locked, nobody can grab it out | set | everyone |
| `SetLockedForEveryone(bool)` | the same as `SetLocked`, named for what it does: a lock on an Interactive Hinge or Slide is for this person only, this one is for everyone. App from API level 6 ([app version](#app-version)) | set | everyone |
| `ResetToStart()` | back to the start state, what a Reset Area does to this zone: the snapped object released, the zone empty, snapping and the lock at the editor values ([3](#hasstate-and-resettostart)). App from API level 6 | set | everyone |

All of them are set calls: safe from any event.

Readable: `IsSnapped` (with *Accept Wrong Parts*: a right part is in) · `IsSnappedWrong` · `IsOccupied` (right or
wrong) · `IsSnapEnabled` · `IsLocked` (each the same for everyone).

**Multiplayer:** the snapped object, open/closed and locked are the same for everyone and for late joiners:
an occupied zone takes no second object, whoever lets it go. Hiding the zone on one device (a chapter, Role
Visibility) does not empty it for the others.

**Saving:** — nothing is saved: what is snapped in, open/closed and locked start from the editor settings (Start
Snapped, Snap Enabled, Lock Snapped Object) in every session.

<a id="snap-drop-zone-wrong-parts"></a>**Refuse (default) or accept wrong parts?**

| | Refuse (*Accept Wrong Parts* off) | Accept (*Accept Wrong Parts* on) |
|---|---|---|
| A wrong part let go inside | does not snap, floats where it was let go (*Push Out Refused Parts*: slides out) | snaps in |
| Who learns about it | only the holder (On Wrong Object Entered / Released, moments) | everyone and late joiners (On Snapped Wrong, state) |
| Event Gate / Snap Zone Group | sees an empty zone | gate source *Holds a wrong part*; the group counts right parts only |
| Lock Snapped Object | — | the wrong part is never locked: it can always be taken out again |
| Use it for | "only the right part fits" (a key, a plug) | sorting and assembly tasks that should show the mistake |

A refused part stays where it was let go by default — right for a workbench where parts are laid down next to their
slots. Turn on *Push Out Refused Parts* when nothing should float in the place: the part slides just out of the box
towards the person who let it go. The device of that person moves it, and everyone sees it. Parts with physics fall as
usual instead.

<a id="snap-drop-zone-known-limits"></a>**Known limits.** A part the zone refuses (an *Excluded Tag*, or a wrong tag without *Accept Wrong Parts*) floats where
it was let go; pushing refused parts back out is planned. What the zone holds and its open / locked state are never
saved. A snapped part must keep touching the zone's own trigger box.


<a id="snap-drop-zone-pitfalls"></a>**Pitfalls**
- On Object Entered / Exited and the Wrong events run on one device only — wire shared things (a counter) to On
  Snapped / On Unsnapped instead, and give an Event Gate input the zone as Source ([R10](#rules),
  [§4.16](#event-gate); the Check tab reports wired local inputs of Event Gates).
- A locked object with no way back stays for the whole session — put the zone below a Reset Area or wire
  `SetLocked(false)` / `Unsnap()` (the Check tab reminds you).
- Objects already held inside the zone when it opens count once they are moved out and in again (with *Report While
  Snap Off* they hover at once).
- A work area (*Report While Snap Off*) reports where the object is, not that it touches the right spot: the trigger
  box is the whole area. Make the box small and place it where the tool tip has to be.
- The trigger boxes of two zones must never overlap — also not after moving one with *Trigger Offset*. A part held in
  both boxes is handed to one zone only; if that is the other one (occupied, or the wrong tag), letting go does
  nothing and the part never snaps. Zones close together (a crest in each corner of a gate, rails on one wall) get
  boxes no larger than their slot. The Check tab warns (`snap-zones-overlap`).
- <a id="snap-drop-zone-touch-box"></a>A snapped part must keep **touching the zone's own trigger box**: the snap pulls
  it to the arrow, and if none of its colliders overlaps the box there, it is unsnapped at once — it never stays in.
  Never move the box and the snap point apart: *Trigger Offset* moves only the box. A slot out of reach (a funnel high
  up) gets its whole zone at hand height. The Check tab warns
  (`snap-point-outside-box`) for parts it can find (Start Snapped, Grabbable Spawners with an allowed tag).
- <a id="snap-drop-zone-own-object"></a>A zone on something grabbable — a Snap Drop Zone in a Spawnable Object, or below
  a Grabbable Spawner — sees the colliders of its own object: without *Allowed Tags* the held object hovers in its own
  zone (the highlight shows as soon as it is grabbed) and snaps into it when let go (it jumps). Always set *Allowed
  Tags* there. For a placed model as the part (its Tag Component on the model's collider), the tags match only in a
  RAUM app that checks every collider of the object (core fix SDK-97); older apps compared the item menu's collider
  and never snapped a placed model into a zone with Allowed Tags ([which app version](#app-version)).
- <a id="snap-drop-zone-placed-scale"></a>In a Spawnable Object, *Size* and *Trigger Offset* are metres **at the model's
  1:1 size**, and the box scales with the placed model: a model appears at its small menu size and is scaled up
  afterwards. Older apps fixed the box once, at the menu size, so after scaling to 1:1 it was several times too large
  (core fix SDK-95, [which app version](#app-version)). Part and zone fit only when both placed models have the same
  scale: a magazine still at its menu size does not fit a 1:1 gun.
- A sensor that reacts only from one side (an [Interactive Button](#interactive-button) with *Allowed Press
  Directions*) is not pressed when the part glides into the zone from another side: hold the part where it enters the
  sensor the allowed way, or switch the key on only after the snap, when the part sits straight.
- A wrong part occupies the place: a right part does not snap in until the wrong one is taken out (it is never locked,
  so that always works).
- *Accept Wrong Parts* without *Allowed Tags* makes nothing wrong: every part is right. The Check tab warns
  (`snap-wrong-no-allowed-tags`).
- A wrong part is never locked, also with *Lock Snapped Object* on or after `SetLocked(true)`: a locked zone with a wrong
  part in can still be emptied by hand. The lock holds again once a right part is in.
- Parts with an *Excluded Tag* are still refused and float (On Wrong Object Released, holder only). Pushing refused
  parts back out is planned.
- An older RAUM app sees a zone holding a wrong part as empty ([which app version](#app-version)).

<a id="teleport-destination"></a>

### 6.2 Teleport Destination (Spawner_TeleportDestination)

**Use it for:** a fixed place people teleport to by pointing at it — a seat, a stand point or an in-scene teleporter.
Not needed to move around: people teleport freely onto any floor with a collider ([§2](#quick-start), step 1), also
back down from a place an in-scene teleporter took them to.

**Put it on:** a placeholder prefab, not a component you add: place Spawner_TeleportDestination in the scene, usually
on the floor. The prefab comes with three child objects that do the work:

| Child | Field | What it is | Default |
|---|---|---|---|
| `targetPosition` | Teleport Destination | Where people land, and which way they face (its blue Z arrow) | at the placeholder |
| `colliderPosition` | Teleport Collider | The area people point at: a sphere as wide as this child's largest scale | 1 m wide, at the placeholder |
| `defaultCursor` | Teleport Visual | The round marker people see | at the placeholder |

All three sit **at** the placeholder: put it on the floor and people arrive standing exactly there. A seat is the
same placeholder with **Adjust To Seated** on — RAUM then lands standing people 0.4 m lower (seated eye height) and
lifts the marker over the seat; nothing to move by hand.

**Hidden with its placeholder:** below a switched-off object (Active When Selected, Active When On/Off, a visibility
filter in Deactivate Children mode) the destination is off — no pointer area, no marker, no magnetic pull, and
`TeleportMe()` does nothing (the Console warns once). Switching the object on brings it back. That is how one of
several seating layouts works: one Synced Selector option per layout, the layout's placeholders below its *Active
When Selected* object ([§4.10](#synced-selector)).

**Settings**

| Setting | Meaning |
|---|---|
| Teleport Destination | Where people land and which way they face (only the turn around the vertical counts). Height counts exactly: there is no snapping to the floor. Empty = the placeholder itself. |
| Teleport Collider | The area people point at: a sphere at this transform's position, as wide as its largest scale (scale 1 = 1 m). Scale the child to make the target easier or harder to hit. Empty = the placeholder. |
| Teleport Visual | Where the marker shows. Empty = the placeholder. |
| Adjust To Seated | Seat: standing people land 0.4 m below Teleport Destination (seated eye height), people in seated mode land on it (they already sit for real), the marker hovers 0.46 m over it. Off = a stand point, everyone lands at Teleport Destination. |

**Events:** —

**Methods**

| Method | Does | Kind | Acts for |
|---|---|---|---|
| `TeleportMe()` | moves the person to this destination exactly as pointing at it would (seat drop, seated mode, a moving Ride Area) | set | the person whose device runs it |

Call it from On Clicked or an "On Local …" event (Hit Target On Local Hit, Group Value On Mine Reached Min); never from a
shared state event: everyone present would be teleported, and late joiners again (the Check tab warns).

**Multiplayer:** everyone teleports for themselves; nothing is shared. Two people may land on the same point.

**Saving:** — nothing to save.


<a id="teleport-destination-pitfalls"></a>**Pitfalls**
- A seat (Adjust To Seated) whose `targetPosition` was moved landed people 0.4 m below the **placeholder**, wherever
  `targetPosition` was (the seat's seated-mode offset reset the landing point to the placeholder at start — SDK-183,
  fixed 2026-11-06). With that fix `targetPosition` counts again; the recipe stays "placeholder on the floor,
  `targetPosition` at 0" all the same — then the gizmo, the Check tab's floor test and the landing point agree.
- A seat hidden with its placeholder while the person switched between standing and seated mode came back with the
  landing height of the old mode (0.4 m too low after hide → sit down → show — SDK-184, fixed 2026-11-08); it picks the
  current mode up when it shows again now.
- Keep the three children below the placeholder (they move with it, also on a Ride Area — [§4.31](#ride-area)); do
  not delete them — an empty field falls back to the placeholder, which changes the landing height.
- A marker and a pointer area far from the landing point are fine (that is the teleporter), but people should see
  where they will arrive.
- The teleport beam is magnetic: resting it within about 0.75 m of a destination (or on its pointer area) for a
  moment pulls it onto the destination; turning the beam 10° away releases it. Destinations closer together than
  that compete — keep seats and stand points about a metre apart.
- Scale `colliderPosition` evenly. The pointer area is always a sphere as wide as the largest scale: an arch opening
  scaled 1.5 × 2.4 × 0.3 becomes a 2.4 m ball that reaches over the floor in front of the arch, and people who point
  at that floor are teleported through the arch (the Check warns: `teleport-area-stretched`).
- The beam stops at colliders that are not on the *Ignore Raycast* layer: a wall or a door leaf with a collider is hit,
  not passed ([§4.18](#presence-zone), [door pitfalls](#interactive-hinge-pitfalls)). An in-scene teleporter (the pad
  outside, the landing point inside) takes people into a closed room all the same.

<a id="tool-selection-panel"></a>

### 6.3 Tool selection panel (Spawner_ToolSpawner)

**Use it for:** a spot where people choose a RAUM tool themselves — a screen on a wall, a table in the middle of a
room. One panel holds one tool at a time. There is no separate placeholder for a screen, a board or a table: this is
the one to use.

**Put it on:** the wall or the floor where the tool should stand. Give every panel its own *Id*.

<a id="tool-selection-panel-position"></a>**Position.** The gizmo shows only the Plus, not the tool. The tool's place follows
from the Plus, so keep these values:

| Panel | Height above the floor | Rotation | Offers |
|---|---|---|---|
| Wall | 1.055 m, 1 cm in front of the wall | Y only; the green arrow (+Z) points into the room | wall tools |
| Floor | 0.005 m | X −90 (the green arrow points up); Y turns the tool: with Y 0 its front faces +Z | floor tools |

Do not scale the placeholder. At another height a wall tool hangs too high or stands in the floor. Free space for the
largest tools: a Display is up to 6.4 m wide, a 3D Stage 8.3 × 8.3 m.

**Which tools it offers:** with *Override Tool Config* off, the list set up in RAUM for this *Id*. With it on, the
entries ticked in *Tool List* — all are off at first, so tick at least one or the panel offers nothing.

| *Tool List* entry | Tool | Usual place |
|---|---|---|
| Canvas | **Canvas Board**: shared workshop board with 15 switchable method templates — **Agenda**, **Business Model Canvas**, **Customer Journey**, **Design Thinking**, **Empathy Map**, **Funnel**, **Jobs to Be Done**, **Kanban Board**, **OKR**, **SWOT**, **Focus Mapping**, **Idea Board**, **PDCA**, **Value Proposition**, **XY Axis** (Pen & Bebber on its frame; replaces retired Whiteboard) | wall |
| Blox | **Blox**: spatial sticky-note blocks and sequences arranged in the room | wall |
| Display | **Display**: shared screen for videos, slideshows/presentations, websites/web browser, Launchpad and screen sharing; its menu also spawns **AirCursor** | wall |
| Worldmap | **World Map**: mark and discuss geographic places together | wall |
| Shelf | **Shelf** (furniture) | wall |
| Persona | **Persona**: a figure that stands for a user/target group | wall |
| Tablesmall · Tablemedium · Tablelarge | Table in three sizes | floor |
| Taskdesk | **Smart Desk**: shared work surface with **Space Grid** and quick media access | floor |
| Stage3d | **3D Stage**, the RAUM 3D Display: shows switchable full-size [Display Scenes](#display-scenes) (8.3 × 8.3 m) for the group | floor |
| LearnPod | **Smart Pod**: one topic in the centre, four transparent boards around it | floor |
| PlateauFull · PlateauHalf · PlateauThird · PlateauQuad · PlateauSix · PlateauThree | Platform in six layouts; all but PlateauFull bring further tool selection panels | floor |
| ViewingPlatform | Stairs / viewing platform | floor |
| Deskremote | Remote control desk | floor |
| Musicstation | **Music Box** (selectable); for a fixed place use Spawner_MusicStation | floor |

**Pitfalls**
- **No standalone screen/table/pen placeholders:** for videos, presentations, a web browser, a board, a 3D Stage or tables, always place `Spawner_ToolSpawner` with *Override Tool Config* on and the matching entry ticked. For hand tools (**Pen**, **Bebber** sticky notes, **Laser Pointer**, **Camera**), place `Spawner_ToolBox` ([§6](#placeholders)) — they are not in *Tool List*.
- `Whiteboard` and `Poster` exist as values in the script but not in *Tool List*: they have no effect. Use **Canvas** or
  **Display** for a board, Spawner_WorkspacePoster or Spawner_Billboard for a poster.
- *Briefing board:* a panel on the wall with *Override Tool Config* on and only **Display** (slides, video) or **Canvas**
  (notes) ticked. People still choose the tool once in RAUM; after that it stays in the workspace.
- Leave room for the largest tool you tick and for the people who use it. Nothing of it shows in the editor.

---

---

<a id="building-and-delivering"></a>

## 8. Building and delivering

0. Run **RAUM → Building Blocks, tab Check** and fix the errors. It finds missing scripts and custom scripts (R1),
   copied objects that share an ID (R3), buttons that cannot be pressed, Toggle buttons in a selector, missing
   meshes/materials (R9), broken animation bindings, KTX2 models without the KTX package, and — for locations —
   a missing spawn point or Voice Zone, and tool selection panels (Spawner_ToolSpawner) without an Id or with
   the same Id. It reads the open scenes only: a bundle of prefabs (Spawnable Objects, prefab Add-ons) is checked
   through an instance in a scene.
1. Create *Assets → Create → ScriptableObjects → Assetbundle Definition*: set *Bundle Name* and the content —
   a scene (Location, scene Add-on, Display Scene), or prefabs (prefab Add-on, Spawnable Objects), or a folder.
   Use one of the three, not several. Prefabs that share textures or materials belong into one definition: the bundle then
   holds the shared assets once. Separate bundles share nothing, each one brings its own copy.
2. In your *AssetBundle Build Settings* add the definition, tick *Include In Build* on the definition, choose
   the platforms (**Windows** and **Android** for Quest headsets) and press **Build Bundles**. Keep *Add Platform To
   Filename* and *Use Asset Bundle Extension* on: the files are then named `<bundle>_<platform>.assetbundle`, for example
   `training_android.assetbundle`. New settings assets have both on; in one you created with an older SDK, tick them.
   **Platforms.** **Windows** and **Android** (Quest and Pico headsets) are the standard: always build both. *OSX*,
   *iOS* and *Vision OS* are optional, only when people join with a Mac, an iPhone or iPad, or an Apple Vision Pro. Vision
   OS needs Unity Pro, Enterprise or Industry, the *visionOS Build Support* module and the package `com.unity.xr.visionos`,
   with the Apple visionOS loader ticked under *Project Settings → XR Plug-in Management → visionOS*: without an active
   loader Unity leaves the VR shader variants out, as on Quest (R12). Windows and Android build with Unity Personal.
   **Build Bundles** stops with an error, and builds nothing, when no definition has *Include In Build* ticked or the XR
   setup of a platform is incomplete (R12).
3. The bundles are written to `AssetBundles/<bundle>/AssetBundles/<Platform>/`, one `.assetbundle` file per platform.
   Upload: see the [RAUM Help Center](https://beta.raum.app/academy/help#hc-07-asset-management-upload-download-3d-media-assets).

**SDK version stamp.** Every bundle is stamped with the SDK level it was built with (a small `raum_sdk_stamp`
file in prefab bundles, an empty inactive object `raum_sdk_stamp:<level>` in scenes — leave both alone). A RAUM app
older than that level does not know the newest components and shows *"This content needs a newer RAUM version"*
instead of loading content that would silently not work (scenes still load, with that warning). Update the SDK only
together with your RAUM app, or see the [RAUM Help Center](https://beta.raum.app/academy/help) for the SDK level your app supports.

<a id="app-version"></a>**Which RAUM app version do I need?** The stamp knows only the API level. The level stayed at
2 until 2026-10-10 while components and fixes were added, was **3** from the release of Value Formula, Feedback,
Record Store Part 2 and Group Ranking, was **4** from the release of Position Value (2026-10-12), was **5** since Interactive Slide *Keep Grab When
Moved* (2026-10-13), and is **6** since the additive wave of 2026-10-16 (Hold Action and Ride Area as sources, `HasState` and
`ResetToStart()` on every synced component, Synced Timer On Done / On Not Done, Ride Area On Departed, the aliases `Lowest` /
`Highest` and `SetLockedForEveryone`, the `SdkFacts` attributes, and the endless Interactive Hinge, Group Ranking *Keep When Left*, Player Badge `GiveBalancedToMe()`, Bot `PlayText(int)`, Record Store `CompleteAll()` and Synced Delay of SDK-167), was **7** since 2026-10-20 ([Vote](#vote), [Sync Status](#sync-status), Synced Timer *Auto Reset* / `AddTime()`, Hit Source *Burst* / *Ammo* / `Reload()`, the Vote's gate and formula sources — SDK-101), and is **8** since 2026-11-24 (Snap Drop Zone *Snap Placed Model At Origin* and *Push Out Refused Parts*, with the behaviour changes listed below): content built
with a level shows the warning above in an app that only knows a lower one. Within one level an app older than your SDK copy loads the bundle **without** the warning, and whatever it
does not know silently does nothing: a component it does not know is a missing script (no effect, its events never
fire), a fix it does not have behaves the old way. Current cases:

| Added | What | In an older app |
|---|---|---|
| 2026-11-26 | [Grabbable Spawner](#grabbable-spawner) and every grabbable RAUM object: taking it out of someone's hand ends their grab, *held by anyone* ([Grab Events](#grab-events)) stays true; two grabs at once leave one holder, the same for everyone (SDK-89) | The first person keeps the object in their hand on their own device until they let go (the others see it in the new holder's hand); On Held Changed reports false when either of the two lets go. |
| 2026-11-24 (API level 8) | [Snap Drop Zone](#snap-drop-zone) *Snap Placed Model At Origin* (on by default) and *Push Out Refused Parts* (SDK-95, SDK-93). **Behaviour change:** a placed model now lands with its prefab's origin instead of its bounds centre ([details](#snap-drop-zone-origin-change)) | Both settings are ignored: a placed model lands with its bounds centre, a refused part stays inside. A placeholder placed for the origin then sits off by the bounds centre. |
| 2026-11-24 (API level 8) | [Interactive Hinge](#interactive-hinge) and [Interactive Slide](#interactive-slide) at rest: open / closed and At Min / At Max follow the threshold or the 1 mm tolerance alone, the same on every device and for late joiners (SDK-132). **Behaviour change:** a hinge left between half its *Open Threshold* and the threshold after it was open now reads closed once it stops; a slide left 1–2 mm from an edge it had reached now reads off the edge once it stops | A part let go inside that band keeps the state it had on the devices that saw it move; a late joiner can read the other one. |
| 2026-11-24 (API level 8) | [Event Gate](#event-gate) *Fire Once*: shared calls from On Satisfied act once, from the person whose action met the inputs (SDK-90). **Behaviour change:** per-person calls from it (`SetMine`, `AddMine`, `GiveToMe`, an *On Call* formula with a Group Value *Target*, One Per Person Record Store calls) now act for that person only, no longer for every person present ([details](#event-gate-fire-once-change)) | Every device makes the calls: an `Increment()` from On Satisfied counts once per device, a `SetMine()` from it sets every present person's value. |
| 2026-11-04 | Trigger Event: a pure trigger object (all colliders triggers, no mesh on it) moves itself to the *Ignore Raycast* layer, like a Presence Zone (SDK-180) | The box stays on Default and stops the teleport pointer where people walk: set the layer yourself (the trigger still fires there). |
| 2026-10-20 (API level 7) | [Vote](#vote) and [Sync Status](#sync-status); Synced Timer *Auto Reset* and `AddTime()`; Hit Source *Burst*, *Ammo*, *Reload Seconds*, `Reload()`, On Empty / On Reload Started / On Reloaded; Event Gate sources *Closed*, *Option N leads alone*, *This person has voted*; Value Formula members of the Vote (SDK-101) | Missing script: no vote and no status lamp, their events never fire; those gate sources read off and those formula rows have no value. The new fields are unknown: an *Auto Reset* countdown stops at Completed, a blaster shoots single, unlimited shots. `AddTime()` and `Reload()` do not compile against the older app, so the bundle does not load there (the level 7 warning). |
| 2026-10-12 (API level 4) | [Position Value](#position-value); Value Formula sources *X / Y / Z value*, *Distance value* and *Someone inside (0/1)* (SDK-138) | Missing script: no value, its events never fire; a Value Formula row reading it has no value to read (the formula reports an error or stays at its error value). |
| 2026-10-16 (API level 6) | [Hold Action](#hold-action) and [Ride Area](#ride-area) as Event Gate / Step Sequence / Value Formula sources (*Hold done / running*, *Shuttle at stop N / moving*, hold progress, current / target stop); Ride Area On Departed; Synced Timer On Done / On Not Done; `HasState` and `ResetToStart()` on every synced component ([3](#hasstate-and-resettostart)); Group Value `Lowest` / `Highest`; Snap Drop Zone `SetLockedForEveryone` (SDK-162); `SdkFacts` attributes on every member (SDK-158); [Interactive Hinge](#interactive-hinge) *Endless* / *Snap To Closed*; [Group Ranking](#group-ranking) *Keep When Left*; [Player Badge](#player-badge) `GiveBalancedToMe()` / On Holder Names Changed; [Bot](#bot) `PlayText(int)`; [Record Store](#record-store) `CompleteAll()`; [Synced Delay](#synced-delay) (SDK-167) as an Event Gate / Step Sequence / Value Formula source (*Waiting*, *Remaining s*) | Those gate sources read off and those formula rows have no value (the formula reports an error or stays at its error value); the new events never fire; a script calling the new members does not compile against the older app, so the bundle does not load there (the level 6 warning); the attributes change nothing at runtime. The four new fields are unknown: a hinge with *Endless* keeps its hard stops, *Snap To Closed* off still snaps, the ranking's *Keep When Left* does nothing, and a Group Value entry carries no badges; the new calls, events and the Synced Delay do not exist there (the level 6 warning). |
| 2026-10-13 (API level 5) | [Interactive Slide](#interactive-slide) *Keep Grab When Moved* | The field is unknown: the grab ends as soon as the slide moves (a bow string held in a held bow cannot be drawn). |
| 2026-10-10 (API level 3) | [Value Formula](#value-formula); Event Gate sources *Formula value is at least / at most*; Synced Value *Networked* (SDK-120) | Missing script: the formula computes nothing and its events never fire; those gate sources read off. A Synced Value with *Networked* off is **shared** (the field is unknown there). |
| 2026-10-10 (API level 3) | [Record Store](#record-store) *Computed At Complete*, *Rounds* (`StartNewRound()`, On Round Changed), record queries; [Record Table](#record-table) *Rows* Best Per Person, *Rounds*, Round column, *Mine Row Prefix / Suffix*, *Show My Row When Cut*; Value Formula sources *Query* / *Current round* of a Record Store (SDK-121). Also SDK-115: a Record Store in *One At A Time* mode that drops a change as "conflict" or "full" now also drops the changes queued behind it | No computed values on records completed there (empty cells; aggregates skip them); `StartNewRound()` does nothing; Best Per Person lists every attempt like *All*; the new table settings are ignored. **When an older app writes to the records (any change), it drops the round numbers: every attempt and the store fall back to round 0, `CurrentRound` reads 0 and tables with Rounds = Current show everything. No record is lost.** SDK-115: a queued `Complete()` can land without its values. |
| 2026-10-10 (API level 3) | [Feedback](#feedback) (SDK-122) | Missing script: no sound, no flash; its events never fire. |
| 2026-10-10 (API level 3) | [Snap Drop Zone](#snap-drop-zone) *Accept Wrong Parts*, On Snapped Wrong, Event Gate source *Holds a wrong part* (SDK-123) | A wrong part is refused and floats as before. A zone holding a wrong part looks **empty** there: On Snapped Wrong never fires, the gate input reads off, and that app may let a right part snap into the occupied zone. Newer apps then show the right part; once it is taken out the wrong one shows again. |
| 2026-10-10 (API level 3) | [Group Ranking](#group-ranking); Event Gate sources *Leader is team N* and *Top value at least* (SDK-124) | Missing script: no ranking, its events never fire; those gate sources read off. |
| 2026-10-19 | [Grabbable Spawner](#grabbable-spawner) *Physics* and *Max Fall Distance* (SDK-79) | The object has no physics: it hangs where it is let go, nothing falls or can be thrown, the fall distance does nothing. |
| 2026-10-10 | [Hit Target and Hit Source](#hit-target), Event Gate source *Hit at least N times*, Teleport Destination `TeleportMe()` (SDK-118) | Missing script: nothing can be hit, its events never fire; Teleport Me does nothing. |
| 2026-10-10 | [Group Value](#group-value); Event Gate sources of a Group Value; Record Store `RecordValue(Group Value)` (SDK-116) | Missing script: no values, its events never fire; those gate sources read off; the record call does nothing. |
| 2026-10-10 | [Attach To Player](#attach-to-player) (SDK-117) | Missing script: the object stays where it was built, visible to everyone; nothing is attached. |
| 2026-10-09 | [Record Store](#record-store) *Concurrent Attempts*, On Local Attempt events, `RecordValue(SyncedSelector)`, `AbortAll()`; [Record Table](#record-table) *Rows*; Event Gate source *This person's attempt is running* (SDK-113) | One attempt at a time (a second person's Begin is denied), the local events never fire, `RecordValue` with a Synced Selector and `AbortAll` do nothing, the table shows all rows, the gate input stays off. |
| 2026-10-09 | [Step Sequence](#step-sequence); Event Gate sources *At step N or later* / *Completed* of a Step Sequence; Interaction Scope conditions *Sequence At Step* / *Sequence Completed* (SDK-114) | Missing script: the steps do nothing, its events never fire; those gate sources read off; those scope conditions never hold — the controls below stay locked. |
| 2026-10-08 | [Interactive Button](#interactive-button) *Trigger Tags*, *Hands Press* (SDK-111) | Trigger Tags press nothing; hands press although Hands Press is off. Set Trigger Object Names as well so the sensor still reacts in an older app (with hands). |
| 2026-10-08 | [Ignore Grab Collider](#ignore-grab-collider) | Missing component: every collider of the model is a grab handle again, hands collide with them. |
| 2026-10-08 | Model assets: a failed or cancelled load is retried, cache files are written atomically (SDK-110) | A model whose download broke off once stays invisible on that device until the app restarts. |
| 2026-10-08 | [Player Badge](#player-badge) with Max Holders: Take From Me also cancels a Give To Me still on its way (SDK-109) | Someone who leaves a "one person at a time" station in the second their claim is answered keeps the station while outside; the next person waiting inside does not get it. |
| 2026-10-07 | [Tool Vibration](#tool-vibration) | Missing script: no vibration. |
| 2026-10-07 | [Interactive Hinge](#interactive-hinge) *Return On Release*, *Momentum*, On Local Grabbed / Released / Cancelled (SDK-107) | The lever stays where it was let go; the local grab events never fire. A `Close()` right after a release may stop a few degrees short. |
| 2026-10-07 | [Snap Drop Zone](#snap-drop-zone) in a Spawnable Object (core fix SDK-95) | The box keeps the size it got at the model's small menu size: scaled up to 1:1 it is several times too large ([placed scale](#snap-drop-zone-placed-scale)). |
| 2026-10-06 | [Debug Visibility](#debug-visibility) | The content is shown to **everyone**, also outside debug workspaces. |
| 2026-10-06 | [Snap Drop Zone](#snap-drop-zone) *Allowed / Excluded Tags* with a placed model as the part (core fix SDK-97) | The tag filter never matches a placed model: it never snaps into a zone with *Allowed Tags* ([own object](#snap-drop-zone-own-object)). |
| 2026-10-05 | [Interaction Scope](#interaction-scope) | No restriction: everyone can use the controls (UNVERIFIED in an app). |
| 2026-10-05 | Snap Drop Zone *Carry Snapped Object* | The snapped part stays where it is when the zone moves (UNVERIFIED in an app). |
| 2026-10-01 | [Ride Area](#ride-area) | Platforms and lifts move without carrying the player (seen in a core stand of 2026-09-23 without the component; UNVERIFIED in a released app). |
| 2026-10-01 | [Badge Visibility](#badge-visibility) | Everyone sees the content (same core stand; UNVERIFIED in a released app). |

Find out which app version your visitors use (see the [RAUM Help Center](https://beta.raum.app/academy/help)), test in that app, and build so that a missing component
fails harmlessly (debug controls that do nothing important, a visible fallback for a filter).

<a id="when-nothing-happens"></a>

### 8.1 When nothing happens

Go through this list before asking for help:

- [ ] **Scene saved** before building (R3) — unsaved copies of synced components mirror each other.
- [ ] **Check tab clean:** RAUM → Building Blocks, tab Check lists no errors for the open scenes (a prefab only
      through an instance in a scene).
- [ ] **Collider there:** the button, zone or snap target has a collider; zones (Presence Zone, Speak Aloud Zone) need
      *Is Trigger* on, buttons should have it on.
- [ ] **Role allowed:** your role is in the button's *Allowed Roles* and in every Role Visibility above it. In the
      editor everything counts as allowed, in RAUM it does not.
- [ ] **Event wired to the right thing:** the object in the event slot is the one that carries the component, and
      the function is the one you meant. A function picked under *Static Parameters* always uses the value typed
      in the Inspector; under *Dynamic …* it uses the event's value.
- [ ] **Networked as intended:** a button with *Networked* off runs its events only on the presser's device — the
      others see only what synced components show. A Voice Zone, Music Speaker Group or `SetInteractable` called
      from it changes only for that person (R7).
- [ ] **Step calls from state events:** `SelectNext()`, `Toggle()`, `Add()` … from a toggle, zone or arrival event
      run once per device and again for late joiners — move them to On Clicked (R4).
- [ ] **Bundle up to date:** built from the saved scene, for **Windows and Android**, and uploaded again after the
      last change.
- [ ] **RAUM app new enough:** *"This content needs a newer RAUM version"* means the app is older than your SDK
      (see *SDK version stamp* above). No warning does not prove it: newer components are silently missing in older
      apps ([which app version](#app-version)).
- [ ] **Bot silent?** It speaks only in the RAUM app, not in Unity's Play mode ([§4.32](#bot)).

**Still stuck?** See the [RAUM Help Center](https://beta.raum.app/academy/help). Have ready: the SDK stand (first line of this README), the Unity version, the device
and build platform, the steps to see the problem, what you expected and what happened, the Check codes and the lines of
`build-report.txt`. No passwords and no personal data of other people.

---

<a id="check-findings"></a>

### 8.2 Check findings

Every finding of the Check tab has a short code (shown small below the message, and in the `SdkCheck` output) that
names the problem and never changes, even when the message text is reworded. Location codes come first, then content
codes.

| Code | Severity | What it means | Fix | Fine to leave when |
|---|---|---|---|---|
| `no-spawn-point` | Warning | The location has no Spawner_SpawnPoint: people start at the scene origin. | Add a Spawner_SpawnPoint. | The scene is an add-on. |
| `spawn-no-floor` | Warning | A Spawner_SpawnPoint has no floor: no collider from 0.5 m above to 3 m below it. Trigger zones do not count. | Put the spawn point on a floor with a collider. | The floor is in another scene that is not open. |
| `camera-in-location` | Warning | A location scene contains an active camera, usually the *Main Camera* of a new scene. RAUM brings its own camera and can take this one for it. Cameras that draw into a Render Texture are not reported. | Delete the camera. | — |
| `event-system-in-location` | Warning | A location scene contains an active EventSystem. RAUM brings its own; a second one can disturb pointing and clicking. | Delete the EventSystem object. | — |
| `no-voice-zone` | Warning | The location has no Voice Zone: nobody hears anybody (R6). | Add a Voice Zone covering the walkable area. | The scene is an add-on. |
| `voice-zone-no-level` | Error | A Voice Zone has *Voice Levels* = Nothing: it is never used. | **Use in all levels**, or tick its levels. | — |
| `voice-level-empty` | Warning | Some zones are limited to voice levels, and one level has no zone at all: in that workspace setting nobody hears anybody. | Add the zones of that level ([Voice Levels](#voice-levels)). | — |
| `voice-level-gap` | Warning | Level *Floors Or Areas* or *Sectors* leaves part of the space the *Whole Location* zones cover without a zone (sampled 1.6 m above every floor, doors closed). | Close the gap; find it with RAUM/Voice Check. | The place is not walkable (a roof, a wall) — under 2 % is not reported. |
| `voice-levels-suggested` | Info | A location over 40 m uses the same zones in every voice level: with many people (Sectors) everyone still shares one channel. | Add a *Floors Or Areas* and a *Sectors* set ([Voice Levels](#voice-levels)). | A small or one-room location; few people at once. |
| `door-zone-large` | Info | An Interactive Hinge's *Voice Zone When Open* is more than 4× its *Voice Zone When Closed*: the open door joins the room with far more than the door's region. | Room + ~1 m to the sides + 3–4 m in front of the door. | A hall that should carry into the corridor on purpose. |
| `snap-point-outside-box` | Warning | A part this zone takes (its Start Snapped spawner, or a Grabbable Spawner whose collider carries an allowed tag) would not touch the zone's trigger box once snapped: it is pulled out of the box and unsnapped at once ([pitfall](#snap-drop-zone-touch-box)). Zones without *Apply Rotation* are not checked. | Keep the snap point inside the box: move the zone, not only *Trigger Offset*. | — |
| `snap-zones-overlap` | Warning | The trigger boxes of two Snap Drop Zones overlap. A part held in both is handed to one zone only and may never snap (seen: upper crests whose boxes were moved onto the lower ones — the gate never opened). | Make the boxes smaller or move them apart (*Size*, *Trigger Offset*). | — |
| `spawners-overlap` | Warning | Two spawners stand at the same spot. | Move or delete one. | — |
| `teleport-no-floor` | Warning | A teleport destination has no floor at its landing point (*Teleport Destination*): no collider from 0.5 m above to 3 m below it — people would land in the air. Trigger zones do not count. | Move the landing point onto a walkable surface with a collider. | — |
| `teleport-area-stretched` | Warning | A teleport destination's pointer area (*Teleport Collider*) is scaled unevenly. RAUM makes it a sphere as wide as the largest scale, so a box-shaped scale (an arch opening) becomes a big ball that also catches pointing at the floor beside the target. | Scale *Teleport Collider* evenly, as wide as the target should be. | — |
| `tool-selector-duplicate-id` | Error | Several tool selection panels share one Id, so they get the same tools. | **Make unique**, or type different Ids. | — |
| `tool-selector-no-id` | Error | A tool selection panel has no Id; RAUM configures its tools by Id. | **Use name**, or type an Id. | — |
| `animation-binding-missing-object` | Warning | A clip animates an object that does not exist below the Animator. | Fix the path in the clip, or rename the object back. | — |
| `animation-binding-missing-script` | Warning | A clip animates a value of a missing script. | Remove that track from the clip. | — |
| `animator-no-animator` | Warning | A Synced Animator with no Animator in *Animator* and none on its own object: it syncs nothing. | Drag the Animator into *Animator*, or put the Synced Animator on the object that has it. | — |
| `attach-colliders-off` | Info | An Attach To Player has colliders below it (the message gives the number). They are switched off on the copies, so nothing on a person can press, grab or block. | Nothing to do; fine for a hat or a torch. | The colliders are only there for the editor or for building. |
| `attach-has-interaction` | Error | An Attach To Player has interactive parts below it (button, hinge, slide, Grabbable Spawner, Grab Events, Hold Action or tool spawner; the message names them): every person gets a copy and the copies cannot be pressed or grabbed. | Move the interactive parts out of the attached object. | — |
| `attach-has-synced` | Error | An Attach To Player has other synced components below it (the message names them): the copies would share one sync id. | Move the synced components out of the attached object. | — |
| `attach-nested` | Error | An Attach To Player sits below another Attach To Player: the inner one is removed from the copies and never shows. | Move it out, or merge the two. | — |
| `audio-heard-everywhere` | Info | A 2D Audio Source (Spatial Blend 0) is heard everywhere alike, not from a place in the room; Spatialize has no effect at Spatial Blend 0. | Set *Spatial Blend* 1 and *Spatialize* on. | The sound is meant to be heard everywhere alike (an announcement, an ambient bed) — on purpose, not by default. |
| `audio-not-spatialized` | Warning | A 3D Audio Source (Spatial Blend above 0) has Spatialize off: in RAUM its sound would not come from its place in the room. The checkbox is greyed out in the SDK project; the setting is kept and read by the app ([Sounds](#sounds)). | **Spatialize**. | — |
| `badge-balanced-no-group` | Info | An event calls `GiveBalancedToMe()` on a Player Badge without a *Group*: the call balances between the badges of the group, so without one it is the same as `GiveToMe()`. One finding per badge. | Put the team badges into one *Group* (e.g. `team`) so the call can balance between them. | One badge, no balancing meant. |
| `badge-below-own-filter` | Warning | A Player Badge sits below the Badge Visibility (Deactivate Children) that uses it, so it can be switched off before it starts. | Move the badge outside. | — |
| `badge-visibility-no-badge` | Warning | Badge Visibility without a Player Badge: nobody sees the content (Holders), or it hides nothing (Everyone Else). | Drag the badge(s) into *Badges*. | — |
| `bot-autoplay-not-networked` | Info | Autoplay Presence Zone with *Networked* off: every device starts its own playback, slightly out of step. | Turn *Networked* on. | Each person should hear it on their own. |
| `bot-below-visibility-filter` | Warning | The Bot is below a Role/Badge Visibility (Deactivate Children): people who are not allowed neither see nor hear it. | Move the Bot out. | Only allowed people should hear it. |
| `bot-body-blendshape-out-of-range` | Warning | *Viseme Blend Shapes* uses an index the mouth mesh does not have; those mouth shapes stay closed. | Pick existing blendshapes (**Auto-map**). | — |
| `bot-body-contains-bot` | Error | The Custom Body is the Bot's own object or a parent of it: Disappear switches the Bot off too. | Put the Bot Body on a separate child model. | — |
| `bot-body-few-mouth-shapes` | Info | Only one or two blendshapes are mapped: the mouth just opens and closes. | Map 5–8 shapes. | The model has no more shapes. |
| `bot-body-mouth-unmapped` | Warning | The mouth has no mapped blendshapes and no *Mouth Material Property*: it does not move. | Map the mouth shapes, or set the property. | — |
| `bot-body-no-mouth` | Info | No *Mouth Renderer*: the mouth does not move while the Bot speaks. | Set *Mouth Renderer*. | The body has no mouth. |
| `bot-body-no-states` | Warning | The Animator has none of the states Appear, Idle, Thinking, Talking, Disappear on layer 0: the body is only shown and hidden. | Name the states exactly. | A still body is wanted. |
| `bot-body-no-talking-state` | Info | The Animator has no *Talking* state: the body does not change while the Bot speaks. | Add a *Talking* state. | The moving mouth is enough. |
| `bot-body-state-misnamed` | Warning | An Animator state is spelled almost like a Bot state and is therefore not used. | Rename it exactly (layer 0). | — |
| `bot-body-unused` | Info | No Bot or Bot Conversation uses this Bot Body. | Set *Body* Custom and *Custom Body* to it. | It is kept for later. |
| `bot-empty-text` | Warning | One text in the Bot's list is empty; the Bot passes over it in silence. | Fill it or remove it. | — |
| `bot-fixed-language-invalid` | Warning | *Translate* is Fixed but *Fixed Language* is empty or not a language code: nothing is translated. | Enter a code like en-US. | — |
| `bot-infobot-scale` | Warning | The Infobot inherits a scale far from 1 from its anchor. | Put the Bot / Body Anchor below an object with scale 1. | — |
| `bot-language-invalid` | Warning | *Language* is empty or not a language code: the texts are read as de-DE. | Enter the code of the texts, e.g. en-US. | — |
| `bot-long-text` | Info | A text is very long (over 600 characters): it takes longer to prepare. | Split it. | The wait is acceptable. |
| `bot-never-starts` | Warning | Autoplay is None and no event starts the Bot. | Set Autoplay Presence Zone, or wire a button to Play, TogglePause or PlayText. | — |
| `bot-no-autoplay-zone` | Warning | Autoplay Presence Zone but no zone is set: only Play starts the Bot. | Set the Presence Zone. | — |
| `bot-no-custom-body` | Warning | *Body* is Custom but no Bot Body is set: the Bot speaks without a body. | Set *Custom Body*, or use Infobot. | A voice without a body is wanted. |
| `bot-no-texts` | Warning | The Bot's list of texts is empty: nobody hears anything. | Add texts. | — |
| `bot-no-voice-for-language` | Warning | RAUM has no own voice for this language; a multilingual voice reads it. | Check the pronunciation in RAUM. | The pronunciation is fine. |
| `bot-voice-name-with-translation` | Warning | *Voice Name* is set and translation is on: this voice also reads languages it does not speak. | Clear *Voice Name*. | — |
| `bot-zone-below-anchor` | Warning | The Presence Zone is below the Body Anchor and moves with the body. | Put the zone next to the anchor. | — |
| `bot-zone-in-body` | Error | The Presence Zone is below the Custom Body: it is switched off with the hidden body, so the Bot never starts. | Move the zone out of the body. | — |
| `button-collider-disabled` | Error | The button's trigger collider is disabled: it cannot be pressed. | **Enable**. | — |
| `button-no-collider` | Error | The button has no enabled collider: it cannot be pressed. | Add a collider. | — |
| `button-up-not-allowed` | Warning | The button's trigger box is flat on top, so hands press it from above (*Up*), but *Allowed Press Directions* leaves *Up* out: every press by hand is refused (mouse clicks still work). | **Allow Up**, or all sides. | The flat box is really pressed from the side or from below. |
| `check-failed` | Info | One check rule failed itself; its problems are not listed. | Run the checks again; if it stays, see the [RAUM Help Center](https://beta.raum.app/academy/help). | — |
| `custom-script` | Warning | A script that is not part of the SDK: it shows as Missing Script in RAUM (R1). | Remove it; use SDK components and events. | — |
| `duplicate-sync-id` | Error | Several synced objects share one ID: copies mirror each other in RAUM (R3). | **New IDs**, then save the scene. | — |
| `event-gate-local-input` | Warning | An Event Gate input comes from an event that runs on one device only: the result differs between people. | Use a shared event as input. | — |
| `event-gate-local-source` | Warning | An Event Gate input follows a state of this device only ("this person holds the badge", "this person is inside", Grab Events "this person holds it", Record Store "this person's attempt is running") or a button / selector / timer with Networked off: the gate's result differs between people. | Use a shared state (Anyone holds it, At least N people inside, Networked on). | The gate only drives things this person sees or does (their hint, their controls). |
| `event-gate-source-missing` | Error | An Event Gate input has a State but its Source is empty or the wrong component (deleted, replaced): the input stays off. | Drag the object into Source again, or clear it. | — |
| `event-gate-source-never-on` | Warning | An Event Gate input's source can never turn on as set up: a button in Button mode (no state), *Completed* on a timer that is not a Countdown, an option that does not exist, a value limit beyond Min/Max, a Ride Area *Stands at stop N* for a stop that does not exist or for a Ride Area that plays a clip. | Fix the source (Toggle/Hold, Countdown, Stops motion) or the Option / Limit / Stop. | — |
| `event-gate-source-unused` | Info | An Event Gate has a source after its last input: it is ignored. | Add the input, or remove the source (the Inspector keeps them aligned). | — |
| `event-gate-source-wired` | Warning | An Event Gate input has a Source and also gets `SetInputOn/Off` wired to it (or with a dynamic index): those calls are ignored — one writer per input. | Remove the wiring, or the source. | — |
| `feedback-heard-everywhere` | Info | A [Feedback](#feedback) has *Heard Everywhere* on: the sound is equally loud in the whole location. | Switch it off for anything that belongs to an object. | An announcement for everyone. |
| `feedback-never-quiet` | Info | A Feedback's *Quiet Seconds* is 0: people who join, and everyone after a reset, hear a burst of start events. | Leave it at 1. | The calls come only from moments (buttons). |
| `feedback-no-renderers` | Warning / Info | Flash is on, *Flash Renderers* is empty and there is no renderer on the object or below it (Warning). On a Snap Drop Zone (Info): the outline is hidden while a part is in, so success flashes nothing ([pitfall](#feedback-pitfalls)). | Set *Flash Renderers* to the place's visible geometry, or move the Feedback there. | — |
| `feedback-not-wired` | Info | No event calls `PlaySuccess`, `PlayFail` or `PlayResult` of this Feedback: it never plays. | Wire it from an event. | It is called from a script of the app. |
| `feedback-nothing-to-show` | Warning | Both sounds are None without clips, Flash is off and no Vibrate is set: a call does nothing. | Pick a sound or switch Flash on. | — |
| `formula-cycle` | Error | [Value Formulas](#value-formula) and Event Gates read each other in a circle (`F_A` → gate → `F_A`), or a Continuous formula's events change one of its own sources (On Value Changed → `SetValue`, a selector `Select`, `SetInputOn`, a button `SetOn` …): it never settles. | Break the circle; use an *On Call* formula with a Target for "old value → new value". | — |
| `formula-decimal-comma` | Info | A formula (also a Record Store's *Computed At Complete*) has a decimal comma (`round(1,5)`): the comma separates arguments, so it is read as two. | **Use decimal points** in the Inspector, or type `1.5`. | The commas are argument separators (`pick(i,0,1,2)` is not flagged). |
| `formula-div-zero` | Warning | A formula (also a Record Store's *Computed At Complete*) divides by a literal 0 (`/ 0`, `% 0`): an error whenever that part is computed. | Remove the division, or divide by the variable. | — |
| `formula-evaluate-from-state` | Warning | `Evaluate()` of a formula **with a Target** is wired to an event that runs on every device (a toggle, a gate's On Satisfied, a Synced Value / Group Value / Selector state event, another formula's Continuous event): the Target is written several times, again for late joiners. | Call it from a button's On Clicked or an On Local event. | The formula has no Target, or the event is a Synced Timer's On Started / On Completed (then `formula-from-timer-moment` only notes it). |
| `formula-from-timer-moment` | Info | A Value Formula with a Target gets `Evaluate()` from a Synced Timer's *On Started* or *On Completed*, a moment every device sees. With a Group Value as Target each device writes its own entry; with a Synced Value or Selector every device writes the same number, once per device and again for late joiners. A formula with this-device-only values and a shared Target still gets `formula-evaluate-from-state`. | For one shared result nothing to do; for a result per person use a Group Value as Target. | It is the planned way to take a result at that moment. |
| `formula-inactive-at-start` | Info | The formula's object is inactive in the open scene: it starts computing only when the object is first shown; until then what reads it has "no value". | Put the formula on an object that is always active (the station root). | The object is switched on before anything reads the formula. |
| `formula-local-in-shared` | Warning | The formula mixes shared and this-device-only sources, or a this-device-only formula feeds something shared (a networked setter, an Event Gate with *Fire Once*): people get different results. | Use shared sources, or keep the result on this person's own texts and lamps. | Each person should see their own result (a score sheet, their own price). |
| `formula-never-evaluated` | Info | An *On Call* formula that no event calls with `Evaluate()` in the open scenes: it never computes. | Wire a button's On Clicked to `Evaluate()`, or use Continuous. | A script of the app calls it. |
| `formula-pick-short` | Warning | A `pick` over a Synced Selector (more options than values), over *Last hit part* (fewer than five values) or over a Step Sequence's *Current step* (fewer than steps + 1 values): some choices are an error. | Add a value for every option. | The missing options are never chosen. |
| `formula-syntax` | Error | The formula cannot be read; the message names the position with an excerpt. | Fix the formula (the Inspector shows the error under the field). | — |
| `formula-target-ignored` | Warning | A *Continuous* formula has a Target, or the Target is not a Synced Value, Synced Selector or Group Value: nothing is written. | Switch to *On Call*, or clear / change the Target. | — |
| `formula-ride-clip-stop` | Warning | A row reads *Current stop* or *Target stop* of a Ride Area that plays a clip: a clip has no stops, the value is always -1. | Read *Moving* for a clip, or switch the Ride Area to Stops. | — |
| `formula-timer-unrounded` | Info | A timer, slide or Hold Action *Progress* source with Round Digits *Off* or more than 0, and *On Text Changed* is wired: the text changes every frame. | Round Digits 0 (seconds) or 1–2. | The text is meant to run smoothly. |
| `formula-unbound` | Error / Info | Error: a name of the formula has no binding, its source is missing or of the wrong kind, or the member is not available in this SDK version. Info: a row whose name is no longer in the formula. | Bind the row (drag the object in, or **Bind** under it); remove unused rows. | — |
| `grab-events-no-item` | Warning | A Grab Events in a location that is neither below a Grabbable Spawner nor in the spawner's *Target*: nothing there is a grabbable item, so none of its events ever fires. | Put it on the spawner's model; on its own it belongs on the root of a model people place from the library. | The scene is a model or an add-on (the rule runs only in a location). |
| `grab-physics-mesh-unreadable` | Warning | A Grabbable Spawner with *Physics* has a Mesh Collider whose mesh is not readable: it cannot be a physics collider, only the box around the model carries the physics. | Enable Read/Write in the mesh's import settings, or give the part a Box or Sphere Collider. | A box around the model is what you want. |
| `grab-physics-no-solid-collider` | Info | A Grabbable Spawner with *Physics* has only trigger colliders (or none) on its model: a solid box around the model is used, so a round ball rolls like a box. | Give the model a solid collider that matches its shape (a Sphere Collider on a ball). | The box is fine (a crate, a book). |
| `grab-physics-on-mover` | Warning | A Grabbable Spawner with *Physics* sits below a Ride Area, Synced Mover or Synced Animator: physics objects are not carried along and come to rest in the air when the platform leaves. | Put the spawner on still ground, or switch *Physics* off for an object that rides along. | The moving part never moves while the object lies on it. |
| `grabbable-inactive-parent` | Info | A grabbable object is below an inactive parent: it appears when the parent is first shown. | — | That is intended. |
| `grabbable-no-collider` | Info | A grabbable object without a collider: a box around the model is used for grabbing. | Add colliders for an exact shape. | The box is good enough. |
| `group-addmine-from-state` | Warning | `AddMine`, `IncrementMine` or `DecrementMine` of a Group Value is called from a shared state event (also an event of a [Group Ranking](#group-ranking)) or a sensor button: every device adds to its own person once per event, and late joiners again. | Use a button's On Clicked or an "On Local …" event, or a call with a fixed result (`SetMine(n)`). | — |
| `group-keep-budget` | Info / Warning | Info for each Group Value with *Keep When Left*: up to 100 people ≈ 8.5 KB live of the room's 32 KB, plus ≈ 55 B for every person who ever left (until the room closes) only in rooms made by a RAUM app older than 2026-10-10 (newer apps delete emptied room state). Warning when the *Keep When Left* Group Values together would take more than half of the room's 32 KB (more than 16 KB live; the Record Stores can take up to 32 KB each on top). | Keep fewer values, or turn *Keep When Left* off where hit points or progress need not outlive a visit. | Few people, short sessions. |
| `group-keep-with-badge` | Info | *Keep When Left* together with a *Badge*: people who left do not count, only present holders of the badge do. | Turn *Keep When Left* off, or remove the *Badge* if the departed should still count. | That is intended. |
| `group-ranking-keep-without-value-keep` | Warning | A [Group Ranking](#group-ranking) has *Keep When Left* on, but its Group Value does not keep the values of people who left (*Keep When Left* off) or counts only present holders of its *Badge*: nobody who left is ranked. | Turn *Keep When Left* on at the Group Value and clear its *Badge*, or turn it off at the ranking. | — |
| `group-reset-from-state` | Warning | `ResetAll` of a Group Value is called from a shared state event (also an event of a Group Ranking): a late joiner resets everyone's values. | Call it from On Clicked, an "On Local …" event or a Reset Area. | — |
| `group-save-without-keep` | Warning | *Save With Session* is on but *Keep When Left* is off: only kept values are saved, so nothing is. | Turn *Keep When Left* on, or *Save With Session* off. | — |
| `group-setmine-from-state` | Info | `SetMine` or `ResetMine` of a Group Value is called from a shared state event (also an event of a Group Ranking): every person present sets their own value, and every late joiner again. | Fine when the result is the same for everyone (`SetMine(n)`); for a personal choice use On Clicked or an "On Local …" event. | Everyone should start with the same value on purpose. |
| `group-step-from-aggregate` | Warning | A shared event of a Group Value (On Sum Changed, On Count Changed …) calls a step call other than the Mine methods — a Synced Value `Add` / `Increment` / `Decrement`, a Synced Selector `SelectNext` / `SelectPrevious` / `SelectRandom`, a hinge or mover `Toggle`, a button `ToggleState`, a Synced Animator `SetTrigger`, a Step Sequence `Step` / `SkipToStep`: it runs on every device. | Use a set call (`SetValue(5)`, `Select(2)`). | — |
| `group-team-filter-conflict` | Warning | A [Group Ranking](#group-ranking)'s Group Value has a *Badge* that is one of the team badges or in the same *Group* as a team badge: only that one team can have members, every other team stays empty. | Clear the Group Value's *Badge*, or filter with a badge outside the team group. | — |
| `group-team-keep-departed` | Info | *Teams* with a Group Value that has *Keep When Left*, and *Keep When Left* off at the Group Ranking: people who left still count in the Group Value's total, but in no team — the team numbers do not add up to the total. | Turn *Keep When Left* on at the Group Ranking too (a leaver stays in the team they last held), turn it off at the Group Value, or count team points in a Synced Value per team. | The total and the teams are meant to differ. |
| `group-team-names` | Info | *Persons* with *Names*: the board shows people's names, which are personal data. | Use *You Only* on a public sign, or show the board only to the people who agreed (Role Visibility / Badge Visibility). | The people at the station agreed. |
| `group-team-no-badge` | Warning | *Teams*: a team has no *Badge*, or the same badge is listed twice: that team stays empty (or shows the same people). | Drag a Player Badge into every team; use each badge once. | — |
| `group-team-no-value` | Error | A Group Ranking has no *Group Value*: there is nothing to compare. | Drag the Group Value into *Group Value*. | — |
| `group-team-one-team` | Info | *Teams* with fewer than 2 teams: nothing to compare. | Add the other team, or use a Group Value with a *Badge* for a single team. | One team is meant (its own number and rank). |
| `group-team-overlap` | Info | The team badges do not all share one non-empty *Group*: a person can hold two of them and is then counted in both teams. | Put the team badges into one *Group* (for example `team`). | Counting in both teams is wanted. |
| `group-team-reset-not-ordered` | Warning | A *Fire Once* Event Gate follows a Group Ranking (*Leader is team N* / *Top value at least*) and is reset by a Reset Area without *Ordered Reset*: right after a reset the gate decides before the reset has reached the device — also on the device that pressed Reset — and the winner fires again. | Turn *Ordered Reset* on in the Reset Area. | Never for a "first to N" winner. |
| `group-team-row-events` | Info | *On Row Text Changed* has more elements than *Max Rows*: the extra ones stay empty. | Remove the extra elements or raise *Max Rows*. | — |
| `group-team-step-from-state` | Warning | An event of a Group Ranking (shared or per team) calls a step call — a Synced Value `Add` / `Increment` / `Decrement`, a Synced Selector `SelectNext` / `SelectPrevious` / `SelectRandom`, a hinge or mover `Toggle`, a button `ToggleState`, a Synced Animator `SetTrigger`, a Step Sequence `Step` / `SkipToStep`: it runs on every device and again for everyone who joins. (A Group Value `AddMine` from these events is reported by `group-addmine-from-state`.) | Use a set call (`Select(2)`, `SetActive`, `SetValue(5)`). | — |
| `group-team-too-many` | Warning | *Teams* lists more than 8 teams: only the first 8 are read. | Remove the extra teams, or use a second Group Ranking. | — |
| `hinge-limits-wrap` | Info | An Interactive Hinge with *Min Angle* / *Max Angle* beyond ±180°, or 360° or more apart: the hinge stops at its limits, so it cannot turn endlessly. Not reported with *Endless* on. | Switch *Endless* on for a dial or turntable; or keep the limits within ±180° and let a [Synced Timer](#synced-timer) drive an Animator clip for a constant spin. | The wide limits are meant. |
| `hinge-no-button` | Warning / Info | A hinge operated by Button (Info: Grab Or Button) has no *Open/Close Button*: only calls from other events (or grabbing) move it. | Set *Open/Close Button*. | Other events drive it (e.g. lift doors on On Arrived). |
| `hinge-toggle-button` | Warning | The hinge's *Open/Close Button* is in Toggle mode. | Set it to Button mode. | — |
| `hit-damage-from-hit` | Warning | A Hit Target's On Hit or On Hit Effect calls `DecrementMine()`, `AddMine()` with a negative number, `GiveToMe()`, `TakeFromMe()` or `TeleportMe()`: those run on the **shooter**, not on the person hit. | Put damage, badges and teleports on On Local Hit (On Hit Effect acts on each device's own person, so it cannot hurt the person hit either). | The shooter is meant to be affected. |
| `hit-local-hit-on-object` | Warning | A Hit Target with *Targets* = This Object has listeners on On Local Hit: it never fires for objects. | Use On Hit, or switch *Targets* to People. | — |
| `hit-people-hidden` | Info | A People Hit Target is hidden or below something that is hidden for some people: hidden people get no On Local Hit (the score counts, the damage does not). | Keep the target active everywhere. | The score without damage is wanted. |
| `hit-score-from-local-hit` | Warning | A Hit Target's On Local Hit calls `IncrementMine()`, `AddMine()` with a positive number, a Synced Value `Increment()` / `Add()` or a Record Store method: it runs on the person who was **hit**. | Score from On Hit. | The person hit is meant to get the point. |
| `hit-reload-from-state` | Warning | `Reload()` is called from a shared state event: every device present reloads the magazine, and late joiners again. | Call it from a reload button's On Clicked or an "On Local …" event (Grab Events On Released). | — |
| `hit-shoot-from-state` | Warning | `Shoot()` is called from a shared state event: every device present shoots. | Call it from the On Clicked of one (networked) button. | — |
| `hit-source-ammo` | Error / Warning / Info | Error: the Synced Value in *Ammo* has *Max* below 1 — the magazine holds nothing, the source never shoots. Warning: it is not *Integer*, has *Min* above 0 (never empty) or glides (*Smooth Seconds*). Info: its *Start Value* is below *Max* (starts half-empty), or *Ammo* is set on a Particles / Contact source (Ray only). | *Integer* on, *Min* 0, *Max* = the magazine size, *Start Value* = *Max*, *Smooth Seconds* 0. | The Info cases, when meant. |
| `hit-source-no-collider` | Error | A Hit Source in Contact mode has no Collider below it, or no Rigidbody on it or above it (and is not below a Grabbable Spawner or the root of a prefab placed from the library, outside a location scene): trigger and contact messages need a Rigidbody on one side. | Add a Collider and a Rigidbody (any grabbable or placed model has one). | — |
| `hit-source-no-particles` | Error | A Hit Source in Particles mode has no particle system set or below it. | Set *Particles*. | — |
| `hit-source-no-use` | Warning | A Ray Hit Source with *Shoot On Use* has no Grab Events or Grabbable Spawner with *Enable Use* on or above it, and nothing calls `Shoot()`. | Add *Enable Use*, or call `Shoot()` from On Clicked. | — |
| `hit-source-on-spawner` | Error | A Hit Source sits on the same object as a Grabbable Spawner: the spawner stays where it was built, its model moves. | Put the Hit Source on the model below the spawner. | — |
| `hit-source-unowned` | Info | A Particles or Contact Hit Source is not below a Grabbable Spawner and has no networked object above it: the host decides (a hidden host means no hits). | Fine for a scene turret. A model placed from the library is decided by the person who holds or moved it. | The host decides on purpose. |
| `hit-step-from-effect` | Warning | A step call (`Add()`, `Increment()`, `SelectNext()`, `Toggle()`, `SetTrigger()`, `Step()` …) from On Hit Effect or On Hit Count Changed: it runs on every device (R4). | Use a set call, or score from On Hit. | — |
| `hit-target-no-collider` | Error | A Hit Target with *Targets* = This Object has no Collider below it: nothing can be hit. | Add a Collider, or set *Targets* to People. | — |
| `hold-button-toggle` | Warning | A Hold Action's Button is in Toggle mode: every press flips it, holding it means nothing to the button. | Switch the button to Hold (or Button) mode. | — |
| `hold-no-result` | Info | No event of the Hold Action is wired (On Completed, On Done, On Not Done, On State Changed, On Progress Changed, On Remaining Changed, On Started, On Interrupted): holding it changes and shows nothing. | Wire the result (a mark, the next step) or a progress display. | Scripts read `State` / `Progress` themselves. |
| `hold-no-source` | Error | A Hold Action's Source is Button, Tool or Presence Zone, but that field is empty — nothing can hold it. | Set the Button / Tool / Presence Zone, or Source *Calls* when your events call `SetHolding`. | — |
| `hold-tool-not-grabbable` | Error | A Hold Action's Tool has neither a Grabbable Spawner nor Grab Events. | Drag the Grabbable Spawner's object (or the model root with Grab Events) into *Tool*. | — |
| `hold-tool-use-off` | Warning | *Tool Needs Use* is on but the tool's *Enable Use* is off: it never counts. | Switch *Enable Use* on at the tool, or *Tool Needs Use* off to count while it is held. | Something calls `SetUseEnabled(true)` on the tool. |
| `hold-work-zone-no-tags` | Info | The Work Zone has no Allowed Tags: any object held into it counts as the tool being there. | Give the tool a Tag Component and list its tag under *Allowed Tags*. | The tool is the only thing people can hold there. |
| `hold-work-zone-setup` | Warning | The Work Zone has *Snap Enabled* on (the tool snaps in and leaves the hand) or *Report While Snap Off* off (never reported inside). | Snap Enabled off, Report While Snap Off on. | — |
| `hold-work-zone-unused` | Warning | A Work Zone is set, but the Source is not Tool — it is ignored. | Clear *Work Zone*, or Source Tool. | — |
| `ktx2-package-missing` | Error | A model uses KTX2 textures but the KTX package (com.unity.cloud.ktx) is not installed: its textures stay empty. | Install the package. | — |
| `missing-asset` | Warning | Missing mesh, material or prefab (R9). TextMeshPro texts are not counted: they build their mesh at run time. | Copy the model again with its `.meta` file, or reassign. | — |
| `missing-script` | Error | A component's script is missing. | **Remove**. | — |
| `more-findings` | Info | More findings of one kind than the list shows. | Fix the listed ones and run the checks again. | — |
| `music-group-no-speakers` | Warning | A Music Speaker Group has no speakers. | List Spawner_MusicSpeaker placeholders, or put them below the group. | — |
| `music-speaker-wrong-station` | Error | A music speaker's *Station* is not a music station: it never plays. | Point *Station* at a Spawner_MusicStation / MusicStationDouble. | — |
| `no-sync-id` | Warning / Error | A synced object has no ID yet (Error for a networked Bot, which then plays on each device on its own). | **Save scene**. | — |
| `path-display-lines-thin` | Warning | On its anchor the path lines are under 2 mm wide. | Raise *Line Width* (1:10 model: about 0.03). | — |
| `path-display-material` | Info | The *Line Material*'s shader may ignore vertex colours: head and hands look alike, old paths do not fade. | Use a Sprites or Particles unlit shader. | The shader uses vertex colours. |
| `path-display-no-recorder` | Error | A Motion Path Display without a Motion Recorder. | Drag the recorder in. | — |
| `position-value-no-source` | Error | A Position Value has *Source* Object but *Target* is empty: nothing is measured. | Drag the object (or the model below a Grabbable Spawner) into *Target*. | — |
| `position-value-zero-size` | Error | A Box has no size on an axis (nobody can be inside), or a Distance has *Max Distance* not greater than *Min Distance* (or a negative one). | Give every side a size; make *Max Distance* greater than *Min Distance*. | — |
| `position-value-exp-nonpositive` | Error | An axis is Exponential but *Value At Start* or *Value At End* is 0 or less: it falls back to Linear. | Use e.g. 0.01 instead of 0, or switch to Linear. | — |
| `position-value-source-asset` | Error | *Target* is a prefab or asset in the project, not an object in the scene: nothing moves it. | Drag the object from the Hierarchy. | — |
| `position-value-object-spawner` | Warning | *Target* is a Grabbable Spawner (it stays at the spawn spot while the model moves), or part of a RAUM placeholder that RAUM replaces. | Drag the model below the spawner into *Target*; measure your own object. | — |
| `position-value-to-synced-value` | Warning | A value event calls a networked component (Synced Value, Group Value, Synced Animator …): the value changes many times a second and every change goes over the network. | Drive local things (Audio Source, Animator Set Float, a light), or use *Only Me* and a set call from a moment. | The target has *Networked* off. |
| `position-value-entered-step` | Warning | On Entered / On Exited calls a step call (`SelectNext`, `Toggle`, `Increment`, `AddMine` …) into a networked component. The events are state events: they run on every device and for people joining later, so each adds a step. | Use a call with a fixed result (`Select(n)`, `Open()` / `Close()`, `SetValue(n)`, `SetMine(n)`). | — |
| `position-value-not-wired` | Info | No event is wired and no Value Formula reads the Position Value: it measures but changes nothing. | Wire On X Changed / On Distance Changed to e.g. an Audio Source's pitch (*Dynamic float*). | A script reads it. |
| `position-value-wrong-axis` | Error | A Value Formula row reads *X / Y / Z value* of a Position Value that is a Distance, or *Distance value* of a Box: the row has no value. | Read the member that fits the shape. | — |
| `record-begin-from-shared-event` | Warning | Record Store (One At A Time; One Per Person has its own codes) `Begin()` from an event that runs on every device — also a sensor button (Trigger Objects / Tags): the attempt belongs to whoever wins. | Start it from a local event: a button's On Clicked (networked or not) or On Local Entered — not from a toggle state event. | — |
| `record-begin-with-badge-claim` | Warning | `Begin()` and Give To Me of the store's limited *Required Badge* sit in one event: Begin is always denied. | Wire `Begin()` to the badge's On Local Gained. | — |
| `record-budget` | Warning above 100 %, Info from 80 % | A Record Store's *Max Records* does not fit in its 32 KB with the marks and value keys you use (an estimate: about 250 bytes per attempt, 32 per mark name, 26 per value key, 26 + the key's length per *Computed At Complete* key, and 10 for the round). | Lower *Max Records* or record less (repeated marks such as laps add 32 bytes each). | The attempts really stay shorter than the estimate. |
| `record-delete-from-shared-event` | Warning | `DeleteOldest()` from an event that runs on every device (also a sensor button): one record deleted per person. | Use a local event, or `ClearAll()`. | — |
| `record-formula-key-collision` | Warning | A *Computed At Complete* key equals a recorded key, another computed key, or `duration` / `attempt` / `round`; or a key holds both quote kinds (a formula cannot read it). | Rename the computed key. | — |
| `record-formula-no-key` | Error (Warning when the key is longer than 32 characters) | A *Computed At Complete* entry has an expression but no *Key*: the result has nowhere to go. A key longer than 32 characters is cut. | Type the value key. | — |
| `record-formula-order` | Error | A *Computed At Complete* entry uses a computed key that is defined **below** it, or its own. Entries run top to bottom. | Move the entry down, or the used one up. | — |
| `record-formula-query-empty-error` | Info | A Value Formula's Record Store *Query* with Last / Average / Min / Max and without *Use Empty Value*: until the first record the formula shows its error value. | Nothing, or tick *Use Empty Value*. | You want the error state (a "no result yet" display, gate off). |
| `record-formula-query-no-key` | Error | A Value Formula's Record Store *Query* whose Field is Value or Mark Time has no *Key*: the source is always empty. | Type the key. | — |
| `record-formula-query-unknown-key` | Warning | That query's key or mark name is written by nothing wired in the store (Mark / Mark Once, Record Value, Record At Complete, Computed At Complete). | Check the spelling. | The key is written by a script. |
| `record-formula-syntax` | Error | A *Computed At Complete* expression does not compile (the message gives the reason and the position). | Fix the expression at the position shown. | — |
| `record-formula-unknown-mark` | Warning (`mark`) / Info (`marks`) | `mark("m")` names a mark no wired `Mark` / `MarkOnce` sets (it fails); `marks("m")` does (it counts 0). | Check the spelling, or give `mark` a fallback. | The mark is set by a script. |
| `record-formula-unknown-value` | Warning | A *Computed At Complete* expression reads a value key (a bare word or `value("k")` without a fallback) that no wired `RecordValue`, *Record At Complete* entry or earlier entry writes: the key will be missing and the result with it. | Check the spelling, record the value, or add a fallback: `value("k", 0)`. | The value is set by a script the scan cannot see. |
| `record-formula-unused` | Info | A computed key is read by no Record Table column or Sort Key and by no Value Formula query: it is stored but shown nowhere. | Show it in a Value column, or delete the entry. | A script or an export reads it. |
| `record-formula-value-limit` | Warning | Recorded plus computed keys together are more than the 20 values an attempt holds: later keys are refused at Complete (`key: limit` in On Compute Failed). | Remove keys. | — |
| `record-mark-from-shared-event` | Warning | Record Store (One At A Time; One Per Person has its own codes) `Mark()` / `RecordValue()` from an event that runs on every device — also a sensor button: one mark per person. | Use a local event, `MarkOnce()` for a mark that counts once per attempt, or set a *Required Badge*. | — |
| `record-per-person-begin-state` | Warning | A One Per Person Record Store gets `Begin()` from an event that runs on every device (a toggle state, a zone count, a gate, a timer, a sensor button): everyone present — and every late joiner — starts their own attempt. | Start from a local event: a button's On Clicked, On Local Entered, On Local Gained. | — |
| `record-per-person-mark-state` | Warning (Info for a timer) | A One Per Person store gets `Mark()` / `MarkOnce()` / `RecordValue()` / `Complete()` / `Abort()` from a gate, Snap Zone Group, zone count, toggle state or sensor button: it acts on every running attempt, also of people who did nothing here. From a timer: `Complete()` is a Warning (On Change Denied fires on every device without an attempt); `Abort()`, `AbortAll()`, `Mark()`, `MarkOnce()` and `RecordValue()` are an Info (they end or mark everyone's attempt). | Drive it from the person's own button or a local event. For "time's up" use `CompleteAll()` (with a score) or `AbortAll()`. | A timer ending or marking everyone's attempt is the plan. |
| `record-per-person-networked-button` | Warning | A *networked* button's On Clicked / On Press Started calls a One Per Person store and, in the same event, a Synced Selector with Networked off or `SetActive`: the store acts once, for the presser, the other target on every device. | Turn *Networked* off on the learners' buttons. | — |
| `record-per-person-shared-input` | Info | A One Per Person store records shared numbers (Record At Complete, a Synced Value or Synced Selector with *Networked* on): every person's record gets the same value. | For per-person inputs use a Synced Selector or Synced Value with *Networked* off: Record At Complete then snapshots each person's own value, or call `RecordValue` from the person's button. | The shared value is meant. |
| `record-rank-no-person` | Info | A Record Table with *Rows* Best Per Person has no Person column: the rows do not say whose they are. | Add a Person column. | A podium of numbers only. |
| `record-rank-no-ranking-sort` | Info | A Record Table with *Rows* Best Per Person and Sort Newest / Oldest First: the row per person is their newest / oldest attempt, not their best. | Use Fastest First or a value sort. | You want the latest attempt per person. |
| `record-round-filter-unused` | Info | A Record Table or a Record Store *Query* uses *Rounds* = Current on a store nothing calls `StartNewRound()` on: every attempt is round 0, the filter shows everything. | Add a trainer's `StartNewRound()` button, or set Rounds to All. | A script starts the round. |
| `record-round-from-state` | Warning | `StartNewRound()` is called from an event that runs on every device (a toggle state, a zone count, a gate, a timer): it steps on every device, and again for late joiners — several rounds at once. | Use a button's On Clicked or another local event. | — |
| `record-table-column-no-key` | Warning | A Record Table column Mark Time, Value or Text has no *Key*: it stays empty. | Type the mark name or value key. | — |
| `record-table-no-columns` | Warning | A Record Table without columns: every row is empty. | Add columns (e.g. Attempt and Duration). | — |
| `record-table-no-store` | Error | A Record Table without a Record Store. | Drag the station's Record Store in. | — |
| `record-table-not-wired` | Warning | Nothing is wired to the table's On Text Changed or row events: the table is shown nowhere. | Wire On Text Changed to a TextMeshPro → `text` (*Dynamic string*). | — |
| `record-table-shows-names` | Info | The Person column shows names (*Person* = Names) and the table is not below a Role Visibility or Badge Visibility: everyone in the location sees them. | Use *You Only*, or put the sign below a visibility filter. | The people at the station agreed to show their names. |
| `record-table-sort-no-key` | Warning | Sort Highest / Lowest Value First without a *Sort Key*: the rows keep their order. | Type the value key. | — |
| `record-table-unknown-key` | Info | A Mark Time / Mark Count column names a mark no wired `Mark` / `MarkOnce` call to that store sets, or a Value column / Sort Key names a value no *Record At Complete* entry or wired `RecordValue` call writes — the column stays empty unless a script writes it (scripts, and `SetValue` / `AddValue`, which cannot be wired, are invisible to the check). Skipped when such a call takes its name from the event. | Check the spelling (case-sensitive; Synced Values: the object name). | The key is written by a script or from another scene. |
| `recorder-below-filter` | Info | A Motion Recorder below a Deactivate Children filter records nothing while it is off for a person. | Move it out. | Only allowed people should be recorded. |
| `recorder-keep-paths-over-max` | Info | *Keep Paths* is more than the store's *Max Records*: only that many paths are kept. | Lower *Keep Paths*. | Fewer paths are fine. |
| `recorder-no-source` | Error | A Motion Recorder with nothing to record. | Tick Head, Left Hand or Right Hand. | — |
| `recorder-no-store` | Error | A Motion Recorder without a Record Store. | Drag the station's Record Store in. | — |
| `recorder-over-size-limit` | Warning | *Max Seconds* is longer than the 64 KB limit usually allows (about 6 minutes): paths are cut short. | Lower *Max Seconds*. | Attempts are shorter in practice. |
| `recorder-paths-not-saved` | Info | The Record Store is saved with the session: records come back after a reload, motion paths do not. | — | Always (paths are never saved, R11). |
| `recorder-store-below-filter` | Info | The Record Store is below a Deactivate Children filter: people who do not see it cannot start an attempt. | Move the store out. | Only allowed people use the station. |
| `recorder-store-shared` | Warning | Two Motion Recorders follow one Record Store: every attempt is recorded twice. | Keep one. | — |
| `reset-call-duplicate` | Info | An event calls the same reset method (Unsnap, ResetPosition, ResetGate …) of the same object twice. | Remove the extra call. | — |
| `reset-call-not-needed` | Info | An event that calls `ResetAll()` (or a Reset Area's On Reset) also calls Unsnap / ResetPosition / ResetGate / ResetTimer / ResetAction / ResetValue / ClearAll / TakeFromEveryone / ClearPaths on an object the same area resets. | Remove the call; if it is there for the order, turn on *Ordered Reset*. | The object is kept (then the call is not reported) or must be reset before the others. |
| `reset-gate-outside-area` | Info | An Event Gate follows sources below a Reset Area with *Ordered Reset* but is not below it: the reset does not hold it. | Move the gate below the area. | It should react to the reset's steps. |
| `reset-keep-no-area` | Warning | A Keep On Reset has no Reset Area above it, or sits on the area's own object: it keeps nothing. | Move it onto the object to keep, below the area. | — |
| `reset-not-covered` | Info | An interactive object is not below any Reset Area (only listed when the scene has one). | Move it below a Reset Area. | It should keep its state on reset. |
| `ride-clip-no-motion` | Warning | The clip has no position or rotation curves on the Ride Area itself. | Make the clip on the Ride Area object. | — |
| `ride-clip-tilts` | Info | The clip tilts more than 10°: riders are carried level. | — | Always. |
| `ride-clip-unused` | Info | A clip is set but *Motion* is Stops: the clip is not used. | Remove the clip, or set *Motion* to Clip. | It is kept for later. |
| `ride-loop-jumps` | Warning | Loop clip does not end where it starts: it jumps back every loop. | Use Ping Pong, or close the path. | — |
| `ride-loose-physics` | Warning | A loose physics object on the ride is not carried and falls off differently for everyone. | Make it kinematic, or move it off. | — |
| `ride-marker-moves-along` | Error | A stop marker is below the Ride Area and would move along. | Move the marker out. | — |
| `ride-moved-twice` | Warning | Something else on the object moves it too (Animator, Animation, Synced Mover, Synced Animator). | Remove it. | — |
| `ride-moves-and-turns` | Info | Between two stops the ride moves and turns: riders turn slowly the whole way. | Give the markers the same rotation, or add a stop that only turns. | The slow turn is wanted. |
| `ride-no-clip` | Error | *Motion* is Clip but no Animation Clip is set. | Set the clip. | — |
| `ride-no-floor` | Error | No floor collider and no boarding box: nobody can get on. | Add a floor collider or a boarding box. | — |
| `ride-not-at-start-stop` | Warning | The ride stands somewhere else than its start stop: it jumps onto the marker at session start. | Move it onto the start marker. | The jump at start is fine. |
| `ride-once-play-on-start` | Warning | Once + Play On Start: it rides once with nobody on board. | Turn *Play On Start* off; start it with a button (PlayClip). | — |
| `ride-rigidbody-not-kinematic` | Warning | The ride's Rigidbody is not kinematic; it is made kinematic at runtime. | Tick *Is Kinematic*, or remove it. | Always (it is fixed at runtime). |
| `ride-spawn-point` | Warning | A spawn point on a ride: people may start where it is not. | Move the spawn point off the ride. | — |
| `ride-stop-no-marker` | Warning | A stop has no marker: it counts as where the ride stands in the editor. | Set a marker. | That place is meant as the stop. |
| `ride-stops-same-place` | Warning | Two neighbouring stops are at the same place. | Move or remove one. | — |
| `ride-too-fast` | Warning | Speed (or the clip) is above 1.5 m/s: riders look shifted to others, uncomfortable. | Slow it down. | — |
| `ride-too-few-stops` | Error | Fewer than two stops with a marker: the ride cannot move. | Right-click the Ride Area → Add Stop Here. | — |
| `room-label-no-id` | Warning | Room Label without *Room Id*: it only shows the *Fallback Name*. | Enter the *Room Id*. | The fixed name is wanted. |
| `room-label-not-wired` | Warning | Room Label events are not wired: it shows nothing. | Wire On Name Changed or On Label Text Changed to a text. | — |
| `runtime-not-shared` | Info | Play mode only: this device is not in a session, or has no person id — per-person components (Group Value, Vote, Record Store, Hit Target counts; the message names them) work on this device only. | Test in a session with two accounts; a [Sync Status](#sync-status) lamp shows it in the scene. | Testing alone on purpose. |
| `runtime-not-saved` | Info | Play mode only: this session has no saved state (the editor): *Save With Session* has no effect here. | Test saving in the RAUM app. | Always in a test session. |
| `scope-badge-missing` | Warning | An Interaction Scope has an empty entry in *Badges*: it counts as never held (*Holders*: nobody gets it from that entry). | Drag the Player Badge in or remove the entry. | — |
| `scope-button-never-on` | Warning | A condition *Button On* reads a button in Button mode, which is never On. | Use Toggle (or Hold) mode, or a Synced Selector. | — |
| `scope-condition-hidden` | Warning | The object a condition reads is inactive in the scene, switched by Active When On/Off or Active When Selected, or below a Role/Badge Visibility in *Deactivate Children* mode. Where it has not started yet, it reads its start value. | Keep it always active, outside switched areas. | It is active whenever the controls matter. |
| `scope-condition-missing` | Error | A condition has no Event Gate / Selector / Button / Step Sequence (also a Sequence At Step / Sequence Completed condition without a sequence): it never holds, so nobody can use the controls below. | Drag the object in or remove the condition. | — |
| `scope-condition-not-shared` | Warning | A condition marked *Shared* reads a one-device source (Networked off, or a gate with an input from On Grabbed, On Local Entered …): the controls are usable for different people at different times. | Make the source shared, or set *Reach* to *This Person*. | Per person is intended — then set Reach to This Person. |
| `scope-control-also-locked` | Info | A control below an Interaction Scope also gets Set Interactable / Set Locked from an event. Both apply: either blocks, neither unblocks the other. | Make it a condition of the scope. | Intended (e.g. a lock while a part is moving). |
| `scope-decides-nothing` | Warning | An Interaction Scope without conditions, badges or role restriction: everyone may always use the controls. | Add a condition, roles or badges — or remove it. | — |
| `scope-locks-itself` | Warning | The toggle button of a *Button On* condition sits below its own scope: once Off (with *Invert*: once On), nobody can switch it back. | Move the button outside the scope. | It should lock itself for good (then use a Fire Once gate instead). |
| `scope-no-control` | Warning | An Interaction Scope without an Interactive Button, Interactive Hinge, Interactive Slide or Grabbable Spawner below it blocks nothing. | Put it on the parent of the controls. | — |
| `scope-option-out-of-range` | Error | A *Selector Option* condition names an option the selector does not have. | Use an existing index (first = 0). | — |
| `selector-toggle-button` | Warning | A selector option uses a Toggle button. | **Set Button mode**. | — |
| `sequence-hidden` | Warning | A Step Sequence, or the object a step's source reads, is inactive in the scene, switched by Active When On/Off or Active When Selected, or below a visibility filter: on some devices it has not started and reads its start value, so the order is judged differently. | Keep the sequence and its sources always active, outside switched areas. | — |
| `sequence-local-source` | Warning | A step of a networked Step Sequence follows a state of this device only (a button with Networked off, "this person holds it" …): one person's view decides for everyone. | Use a shared source, or turn *Networked* off. | One person's view is meant. |
| `sequence-no-steps` | Warning | A Step Sequence without steps: it is complete from the start. | Add a step or remove the sequence. | — |
| `sequence-self-source` | Error | A step follows the sequence itself, or a chain of sequences (*At step N or later*, *Completed*) leads back to it: it can never advance. | Choose another source. | — |
| `sequence-source-missing` | Error | A step has a State but its Source is empty or of the wrong component type. | Drag the right component into the Source, or clear the State. | — |
| `sequence-source-never-on` | Warning | A step's source can never turn on (for example a Synced Selector option that does not exist, or *At step N or later* beyond the other sequence's step count): the sequence stops there. | Fix the number or the source. | — |
| `sequence-step-from-sensor` | Warning | `Step()` is wired from a button with Trigger Tags or Trigger Object Names: a sensor presses on every device, so a step counts several times. | Wire `Step()` from a button pressed by hand, or use `SetStepDone(i)` from a state event. | — |
| `shared-setter-from-local-event` | Warning | A call that acts for everyone is wired from an event that runs on this device only (an Interaction Scope's usable, a Group Value *Mine* event, a Role / Badge Visibility's allowed …): that event differs per person, so the shared result follows whoever's device changed last. | Drive it from a shared state (a Toggle, a door, an Event Gate with shared inputs), or use the per-person control (an Interaction Scope, or the *Mine* / *ToMe* sibling of the call, which the message names). | Only one person ever changes it (an operator's own control). |
| `slide-grab-collider-interactive` | Warning | A grab collider sits on an object with its own interaction (button, grabbable, hinge, slide): one touch starts both. | Give the slide its own handle collider. | — |
| `slide-grab-collider-outside` | Warning | A collider in *Grab Colliders* is not part of the moving part (children or Target): it cannot start a grab. | Use a collider of the moving part. | — |
| `slide-moves-spawner` | Warning | A Grabbable Spawner or other RAUM placeholder (not a Snap Drop Zone) is below a slide: RAUM places those objects outside your hierarchy, so they do not ride along. | Keep spawners off the moving part. | Their objects may stay where they are. |
| `slide-no-range` | Warning | Min and Max Position of an Interactive Slide are less than 5 mm apart. | Set the travel, e.g. Min 0 / Max 0.3 for a drawer. | — |
| `slide-scale-not-uniform` | Warning | An Interactive Slide (or a parent) is scaled unevenly or mirrored: Min/Max Position are local units, so the travel in metres differs from what you entered, a mirrored axis runs backwards. | Keep the slide object at an even, positive scale; scale the model below it. | — |
| `slide-snap-zone-not-carrying` | Info | A Snap Drop Zone below a slide without *Carry Snapped Object*: the zone rides along, the object snapped in it stays where it snapped. | Tick *Carry Snapped Object*. | The object should stay behind. |
| `slide-whole-part-handle` | Info | A slide without *Grab Colliders* carries interactive objects: every other collider of the moving part grabs the slide. | Put the handle colliders into *Grab Colliders*. | The whole part is meant to be the handle. |
| `snap-highlight-not-mesh` | Warning | The *Highlight Prefab* has more than meshes and materials; the rest is removed at runtime. | Use a plain mesh. | — |
| `snap-lock-no-reset` | Info | *Lock Snapped Object* without a Reset Area: the object may stay locked for the session. | Add a Reset Area, or call `SetLocked(false)` / `Unsnap()`. | Something else unlocks it. |
| `snap-start-object-twice` | Warning | One object is the *Start Snapped* object of two zones. | Keep it in one zone. | — |
| `snap-tag-allowed-and-excluded` | Warning | A tag is in *Allowed Tags* and *Excluded Tags*: objects with it never snap. | Remove it from one list. | — |
| `snap-wrong-no-allowed-tags` | Warning | A Snap Drop Zone has *Accept Wrong Parts* on, but *Allowed Tags* is empty: no part is ever wrong. | Set *Allowed Tags*. | — |
| `snap-wrong-not-reported` | Info | *Accept Wrong Parts* is on, but nothing listens to On Snapped Wrong and no Event Gate input uses *Holds a wrong part* for this zone: a wrong part looks right. | Wire On Snapped Wrong (e.g. a Feedback `PlayFail()`). | — |
| `snap-wrong-start-object` | Warning | The *Start Snapped* part carries none of the *Allowed Tags* (*Accept Wrong Parts* on): the zone starts with a wrong part. | Tag the part, or pick another Start Snapped part. | — |
| `sound-group-no-sources` | Warning | A Sound Group without an Audio Source (none listed, none below it). | List sources in *Sources* or put them below the group. | — |
| `sound-source-two-groups` | Warning | An Audio Source belongs to two Sound Groups: both write its volume, the last one wins. | Keep each source in one group (list a nested group's sources in its *Sources*). | — |
| `sound-volume-from-event` | Warning | An event sets the volume of a source of a Sound Group: it plays at that volume unscaled until the group changes next ([pitfall](#sound-zones-pitfalls)). | Call the group's `SetLevel` / `FadeTo` instead. | — |
| `sound-zone-below-head-height` | Info | Every collider of a Sound Zone ends lower than a standing person's head (about 1.6 m) above the floor under it: nobody standing is ever inside. | Make the collider at least 2 m tall from the floor up. | The zone is meant for people who sit or crouch. |
| `sound-zone-concave` | Info | A concave Mesh Collider in a Sound Zone's area counts by its bounds box, not its shape. | Use boxes, or set *Convex*. | The bounds box is the area you want. |
| `sound-zone-no-area` | Error | A Sound Zone without a collider (on it, below it, or with its *Shape Tag* in this scene): it holds nobody. In placed content tagged colliders count only inside the same content. | Add a trigger collider to the zone or below it. | — |
| `sound-zone-no-groups` | Warning | A Sound Zone changes no Sound Group (*Group Levels* empty). | Add a row: group + its level inside. | — |
| `sound-zone-solid-collider` | Warning | A solid (non-trigger) collider in a Sound Zone's area: people would bump into it. | **Is Trigger on**. | — |
| `speak-aloud-too-large` | Warning | A Speak Aloud Zone covers more than 100 m² (a stage is a few m²). Inside it voices hardly fade any more: over a large area everybody sounds equally loud from everywhere. | Make it the size of the stage. "Everyone hears everyone" is a Voice Zone. | A real stage of that size, e.g. an arena floor. |
| `speak-aloud-zone-renderer` | Warning | Speak Aloud Zone on an object with a renderer: the voice layer may hide it. | Put the zone on an empty object. | — |
| `step-call-from-state-event` | Warning | A step call (`Add()`, `SelectNext()`, `Toggle()`, `ToggleState()`, `SetTrigger()`, `Step()`, `SkipToStep()` …) from a toggle event: each device adds a step (R4). | Use On Clicked, or a call with a fixed result (`SetStepDone(i)` instead of `Step()`; `SkipToStep()` is operator help — On Clicked only). | — |
| `teleport-me-from-state` | Warning | `TeleportMe()` is called from a shared state event: everyone present is teleported, and late joiners again. | Call it from On Clicked or an "On Local …" event (Hit Target On Local Hit, Group Value On Mine Reached Min). | — |
| `timer-display-no-timer` | Warning | A Timer Display with no Synced Timer in *Timer* and no event that calls its `SetSeconds()`: it shows nothing. | Drag a Synced Timer into *Timer*, or wire a seconds event to `SetSeconds`. | — |
| `tmp-resources-missing` | Warning | TextMeshPro Essential Resources are not imported: texts have no font. | **Import**. | — |
| `trigger-blocks-teleport` | Warning | A trigger collider on the Default layer where people walk (at least 1 m² and 1 m high, a floor below it): the teleport pointer lands on it or stops at it. Presence Zones, Sound Zones and Trigger Events on a pure object move themselves; this one does not. | **Move to Ignore Raycast** (Trigger Event, tags and sensors still fire there), or put a mesh you want seen on a child. | The box is meant to stop teleporting there (a fence); say so in the allow file. |
| `value-display-no-feed` | Warning | A Value Display with no Synced Value in *Value* and no event that calls its `SetNumber()`: it shows nothing. | Drag a Synced Value into *Value*, or wire a number event to `SetNumber`. | — |
| `visibility-child-also-switched` | Warning | A direct child of a Deactivate Children filter is also switched by a selector, button or toggle: it comes back ON when the person is allowed again. | Put it one level deeper, or use Hide And Disable Colliders. | — |
| `vote-correct-option` | Error | A Vote's *Correct Option* names no option (the options are numbered from 0): nobody can be right. | Set it to an existing option, or -1 for no quiz. | — |
| `vote-for-from-state` | Warning | `VoteFor(n)` or `WithdrawMyVote()` is called from a shared state event: every person present votes the same, and every late joiner too. | Call it from On Clicked of a networked button, or an "On Local …" event. | — |
| `vote-for-unknown-option` | Error | An event calls `VoteFor(n)` with a number that names no option of that Vote. | Use 0 … options − 1. | — |
| `vote-options` | Error | A Vote has fewer than two options. | Add options. | — |
| `vote-reset-from-state` | Warning | `ResetVotes()` is called from a shared state event: a late joiner clears everyone's votes. | Call it from On Clicked, an "On Local …" event or a Reset Area. | — |
| `vote-save-without-keep` | Warning | A Vote has *Save With Session* on but *Keep When Left* off: nothing is saved. | Turn *Keep When Left* on, or *Save With Session* off. | — |
| `xr-setup-missing` | Error | The project lacks the OpenXR or XR Plug-in Management package, OpenXR is not ticked for Android or Windows (Project Settings → XR Plug-in Management), or its *Render Mode* there is not *Single Pass Instanced*. Bundles built there miss the VR shader variants: on Quest the content shows on one eye only; the build itself reports nothing (R12). | Restore the packages and the `Assets/XR` folder as delivered with the SDK project, or install both packages, tick OpenXR for Android and Windows and set *Render Mode* to *Single Pass Instanced*. **Build Bundles** stops on the same problems. | — |
| `zone-below-visibility-filter` | Warning | A Presence Zone below a Role/Badge Visibility: people would count differently. | Move it out. | — |
| `zone-mesh-blocks-teleport` | Warning | A Presence Zone shares its object with a visible mesh: nobody can teleport into it. | Move the mesh to a child object. | — |
| `zone-mesh-collider-not-convex` | Error | A Presence Zone with a non-convex Mesh Collider cannot tell inside from outside. | Tick *Convex*, or use a Box Collider. | — |
| `zone-no-collider` | Error | A Presence Zone or Speak Aloud Zone without a (trigger) collider on the same object. | Add a Box/Sphere/Capsule Collider, *Is Trigger* on. | — |
| `zone-solid-collider` | Warning | A Presence Zone or Speak Aloud Zone has a solid collider: people bump into it. | Turn *Is Trigger* on. | — |

<a id="scene-audit"></a>

### 8.4 Scene audit

**RAUM → Scene Audit** measures the open scene and writes the numbers to `Logs/scene_audit.json` in your project folder:
for a report, a comparison of two versions, or an AI agent that works on the scene. Save the scene first. The audit
changes nothing. It also gives no verdict: errors are the job of the **Check** tab ([§8.2](#check-findings)).

| Part of the file | Content |
|---|---|
| `szene`, `szene_sha256`, `zeit` | Scene path, checksum of the saved scene file, time: they show which version was measured |
| `counts` | Skybox, water, reflection probes, light probes, Sound Zones, speakers, interactive parts, event entries without a target |
| `rooms` | One entry per Voice Zone (zones with the same *Voice Group* are one room, zones with *Priority* Low are left out), with its doors, tools and speakers. An entry is not yet a closed room: only `breakout_room: true` (*Private Room* on) is |
| `tools` | Every RAUM placeholder; for a [tool selection panel](#tool-selection-panel) the tools it offers |
| `render` | Triangles of all visible objects (LOD 0) and the editor memory of their textures, meshes and lightmaps |
| `materials`, `meshes`, `renderers` | Maps and shader per material; UV channels and overlaps per mesh; size of one texture tile, texture size, static flags and lightmap density per renderer |
| `not_measured` | What could not be measured, with the reason |

- **Draw calls are not in the file:** the editor cannot measure them without a drawn Game view.
- Rooms, doors and water are found by component type and object name, so check these counts against your scene.
- *Memory* is the editor's value, not the headset's.
- After 60 seconds the slow parts stop. The file then says `"complete": false`.

For scripts and batch mode see [B](#script-scene-audit).

<a id="rules"></a>

## 9. Rules

| # | Rule |
|---|---|
| R1 | No custom scripts in your content — they show up as "Missing Script" in RAUM. Use SDK components and events. |
| R2 | Don't edit, move or wrap SDK files in an Assembly Definition; the SDK folder is replaced on update. |
| R3 | Save scenes and prefabs before building: copies of a synced component (Ctrl+D, prefab instances) tell themselves apart only after a save — unsaved copies mirror each other in RAUM. |
| R4 | A button's **On Clicked** may call anything: a networked press counts once for everyone. **State events** (On Toggle On / Off, On Opened / On Closed, On Snapped, On Count Reached, On Arrived, On Satisfied …) run on every device and again for people who join later — from them only call things with a fixed result (`SetOn(true)`, `Open()`, `Select(2)`, `MoveToDestination()`, `SetValue(5)` …), never step calls (`ToggleState()`, `Toggle()`, `SelectNext()`, `Add()`, `AddMine()`, `SetTrigger()`, `Step()` …). |
| R5 | Anything that should still be visible for late joiners belongs to **state**: Active When On/Off, Toggle events, selector options, mover position, hinge On Opened/On Closed, snap zone On Snapped/On Unsnapped, Synced Animator values, Ride Area On Arrived / On Stop Reached / a stop's On Arrived. |
| R6 | Every location needs a Voice Zone covering the whole walkable area, otherwise nobody hears anybody. |
| R7 | Voice Zone `SetZoneActive`, Interactive Button `SetInteractable` and Interactive Hinge `SetLocked` act for the calling person only — drive them from shared state (doors, Toggle events). (Snap Drop Zone `SetLocked` is shared.) The Methods tables say this per method in the *Acts for* column. An Interaction Scope ([§4.7](#interaction-scope)) is the declarative alternative: it decides per person from shared state, no calls needed. |
| R8 | Unity 6000.3.x, same major version as the RAUM app. |
| R9 | Models: FBX, or GLB/glTF through the glTFast package (`com.unity.cloud.gltfast`, installed in the SDK project). Keep a copied model's `.meta` file so references stay intact. Other formats: convert them with the RAUM converter at **https://converter.raum.app**. |
| R10 | Per-person things — Player Badge `GiveToMe()`/`TakeFromMe()`, every "On Local …" event — act for the person whose device runs them; from a networked button only the person who pressed. What everyone should see goes through shared state (counts, records) or synced components. Attach To Player shows things per person from shared state (who is here, the badge) — nothing to call. Group Value `SetMine()` / `AddMine()` / `ResetMine()` act for the person whose device runs them as well ([4.38](#group-value)). Hit Target On Local Hit and Teleport Destination `TeleportMe()` are per-person too. |
| R11 | Motion paths (Motion Recorder) are personal data: they stay in memory on the recorded person's device and are not shared or saved. Tell people at the station that their movement is recorded for their own review. |
| R12 | Keep the packages OpenXR (`com.unity.xr.openxr`) and XR Plug-in Management (`com.unity.xr.management`) and the `Assets/XR` folder of the SDK project, with OpenXR ticked for Android and Windows and its *Render Mode* on *Single Pass Instanced*. Without them Unity leaves the VR shader variants out of your bundles: on Quest the content shows on one eye only. The Check reports it (`xr-setup-missing`), and **Build Bundles** stops before it builds anything. |

---

<a id="glossary"></a>

## 10. Glossary

- **Session:** one gathering in a workspace — it starts when the first person enters and ends when the last one
  leaves.
- **Workspace:** the RAUM space your content is loaded into: its location and add-ons, its people and their roles,
  and its saved state.
- **Saved state:** what RAUM keeps of a workspace between sessions (only where saving is on in RAUM): the state of
  components with *Save With Session* on (toggles, doors, selectors, movers, animator values, timers, values, records,
  Ride Areas, Fire Once gates), saved about every minute and when the last person leaves. Player Badges, positions
  of grabbable objects, snap zone contents and motion paths are never saved ([§1](#how-content-works)).
- **Device:** one person's headset, computer or phone running RAUM. Every device runs your content on its own.
- **Networked / synced:** *Networked* is the setting on a component: on, it shares with everyone. *Synced* describes
  the result: the same for everyone in the session.
- **State / event:** state is how something *is* (a lamp is on): kept for the session, shown to late joiners, and
  saved with the workspace when *Save With Session* is on (Player Badges only last for the session). An event is
  something that *happens* (a click): only the people present see it.
- **State event:** an event that reports state — it runs at start, on every device and again for late joiners
  (On Toggle On / Off, On Opened, On Snapped, On Count Reached, On Arrived, On Satisfied …).
- **Late joiner:** someone who enters the session after something happened — also someone who comes back after
  losing the connection.
- **Set call / step call:** a set call has a fixed result (`Select(2)`, `SetOn(true)`); a step call changes something
  relative to how it is now (`SelectNext()`, `Add()`). See [§1](#how-content-works) and R4.
- **"On Local …" / this person only:** events that run only on the device of the person concerned (who entered, who
  got the badge, who holds the object). Shared things called from them still reach everyone, but every person does
  it (R10).
- **Holder:** a person who holds a Player Badge ([§4.23](#player-badge)).
- **Mine:** a person's own value in a [Group Value](#group-value); only they change it, everyone sees the results.
- **Place:** a row's position in a [Group Ranking](#group-ranking); equal numbers share a place and the next place is
  skipped ("1, 1, 3").
- **Leader:** the team (or person) alone at place 1 of a Group Ranking; with a tie there is none.
- **Reach** (of a formula): *shared* when every source is the same on every device, *this device only* when a source is
  a "this person" value or has *Networked* off — then the result differs between people
  ([4.41](#value-formula-multiplayer)).
- **First report:** the moment a Continuous Value Formula (or an Event Gate) has the real value of every source; its
  events fire only from then on.
- **Round:** a number a [Record Store](#record-store) counts for the whole station (`StartNewRound()`); every attempt
  carries the round it began in ([Rounds](#record-store-rounds)). A round resets nothing — only this meaning is a
  "round" in this README: putting a station back is a *reset* (Reset Area), clearing everyone's points is *starting
  over* (Group Value Reset All, Hit Target Reset Count).
- **Anchor:** a point on a person (Root, Head, Gaze, Hand Left, Hand Right) that Attach To Player hangs content on
  ([4.39](#attach-to-player)).
- **Hit box:** an invisible sphere or capsule on a person's head, torso or hand that a People Hit Target uses
  ([4.40](#hit-target)).
- **Position Value:** a box or a distance around your object that turns where a hand, head or object is into a number
  ([4.44](#position-value)). Pure maths — it has no collider.
- **`_TRACK`:** a child of an object named exactly `_TRACK`. A [Position Value](#position-value) with *Source* Object
  measures it instead of the object itself — for a fingertip, the tip of a tool or the middle of a ball. Without it, the
  object is measured.
- **Shooter-authoritative:** the device that shoots decides whether it hit; the others accept it
  ([4.40](#hit-source)).
- **Placeholder / Grabbable Spawner:** a *placeholder* is a `Spawner_…` prefab that marks where RAUM puts one of its
  own tools ([§6](#placeholders)). A *Grabbable Spawner* is a component that makes
  your own model grabbable ([§4.4](#grabbable-spawner)) — it creates no RAUM tool.
- **Check tab:** RAUM → Building Blocks, tab Check — lists problems in your open scenes, with a Fix button where possible.
- **Static / Dynamic parameter:** in a Unity Event, a function under *Static Parameters* uses the value you type in
  the Inspector; under *Dynamic …* it uses the value the event hands over.
- **Role:** the person's role in the RAUM workspace: guest, user, host, admin, owner, support, superadmin (plus
  billinguser). Use the [role presets](#roles); restricted role lists always
  include support and superadmin, otherwise RAUM support cannot help in your location.
- **Location / Location Add-on / Spawnable Object / Display Scene:** the kinds of content, see [§0](#what-you-can-build).

---

<a id="for-developers"></a>

## A. For developers and AI agents

Content never contains scripts (R1). This appendix is for editor tools, tests and AI agents that reason about a
scene: what a component exposes beyond its Inspector. Class names are the component names without spaces (namespace
`Raum.Sdk`); events and settings appear in code without spaces as well (*On Toggle On* = `OnToggleOn`).

<a id="facts-by-reflection"></a>**Facts by reflection.** From API level 6 ([app version](#app-version)) every member of the
SDK says in code what the tables of this README say in words. `[RunsOn]` on an event: where it runs and whether it is a
state or a moment. `[ActsFor]` on a call: for whom it acts, with `[SetCall]` or `[StepCall]` when it is a set or a step
call. `[SdkComponent]` on a component: its reach, its role and what it saves. The method names follow the same words:

| Name | Acts for |
|---|---|
| no suffix, or `ForEveryone` (`SetOn`, `SetLockedForEveryone`) | everyone |
| `Mine`, `ToMe`, `FromMe`, `OnMe` (`SetMine`, `GiveToMe`) | this person |
| `OnLocal…`, `OnMy…` (events: `OnLocalGrabbed`, `OnMyPlaceChanged`) | this device, or one device (the person acting) |

`SdkFacts.Dump()` reads all of it by reflection and writes one line per component, event, method and gate / formula
state, sorted, the same on every run. RAUM keeps a committed copy of that dump in its source project (the SDK ships `SdkFacts.Dump()`, not the file); the Check tab, the
Inspector headers and the tables here are checked against it. The attributes change nothing at runtime.

**Readable values** (properties), one line per component:

| Component | Readable |
|---|---|
| Interactive Button | `IsOn`, `IsInteractable` |
| Interactive Hinge | `CurrentAngle`, `IsOpen` |
| Grabbable Spawner | `IsHeldLocally`, `IsUsingLocally` (whether *this* person holds / uses it) |
| Synced Selector | `SelectedIndex` |
| Synced Mover | `IsAtDestination` |
| Synced Timer | `State`, `IsRunning`, `ElapsedSeconds`, `RemainingSeconds` |
| Synced Delay | `IsWaiting`, `RemainingSeconds`, `HasState` |
| Timer Display · Value Display | `Text` (the text shown now), `Format(float)` (formats a number the way the display does) |
| Snap Zone Group | `OccupiedCount`, `AllOccupied`, `RequiredReached` |
| Room Label | `RoomName`, `Description` |
| Presence Zone | `Count`, `IsAnyoneInside`, `IsLocalInside` |
| Event Gate | `IsSatisfied`, `ActiveCount`, `GetInput(index)`, `GetSource(index)` (null = no source), `HasState` |
| Hold Action | `State`, `Progress`, `IsDone`, `IsRunning`, `IsLocalRunning`, `IsAllowed`, `HasState` |
| Interaction Scope | `IsUsable` |
| Reset Area | `IsResetting` (*Ordered Reset*: true while the reset settles) |
| Player Badge | `IsLocalHolder`, `HolderCount`, `IsFull`, `IsLimited` |
| Synced Value | `Value`, `Normalized`, `IsAtMax`, `IsAtMin` |
| Badge Visibility | `IsAllowed` |
| Role Visibility | `IsAllowed` |
| Debug Visibility | `IsShown` |
| Voice Zone | `IsZoneActive` |
| Ride Area | `IsMoving` (also during the departure delay), `CurrentStop`, `TargetStop`, `IsLocalPlayerOnBoard`, `HasState` |
| Bot | `IsPlaying` (true from Play until the Bot stops or finishes — also while the voice is prepared, while paused and in the gap between two texts), `IsPaused`, `IsVisible`, `CurrentIndex`, `TextCount`, `CurrentText` |
| Motion Recorder | `IsRecording`, `RecordingSeconds`, `PathCount`, `LastPathCutShort`; `ExportJson()` returns the paths as text |
| Snap Drop Zone | `IsSnapped` (with *Accept Wrong Parts*: a right part), `IsSnappedWrong`, `IsOccupied` (right or wrong part), `IsSnapEnabled`, `IsLocked` |
| Step Sequence | `CurrentStep`, `StepCount`, `ErrorCount`, `IsCompleted`, `Progress`, `LastWrongStep`, `IsStepDone(index)`, `GetSource(index)` |
| Group Value | `Mine`, `MineNormalized`, `IsMineCounted`, `Count`, `Sum`, `Average`, `AverageNormalized`, `Min`, `Max`, `CountAtThreshold`, `AllAtThreshold` |
| Attach To Player | `AttachedCount`, `IsOnMe` |
| Hit Target · Hit Source | `HitCount`, `LastHitPart`, `LastHitPoint`, `WasLastHitMine` · `IsCoolingDown` |
| Value Formula | `Value`, `HasError`, `ErrorMessage`, `IsLocal` |
| Position Value | `X`, `Y`, `Z`, `Distance`, `IsInside`, `IsMine`, `ControllerActor`, `HasState`, `IsLocal` |
| Feedback | `SuccessCount`, `FailCount`, `IsQuiet`, `IsMuted` |
| Group Ranking | `LeaderNumber`, `IsTie`, `TopValue`, `RowCount`, `RankedCount`, `TeamCount`, `Text`, `MyPlace`, `MyTeamNumber`, `GetTeamValue(number)`, `GetTeamMembers(number)`, `GetRowText(row)` |
| Music speaker placeholder (the `MusicSpeakerSpawner` component on Spawner_MusicSpeaker, outside `Raum.Sdk`) | `Level`, `IsMuted` |
| Record Store | see below |
| Record Table | `Text` (the whole table shown now), `RowCount`, `GetRowText(row)` (0 = the top row, `""` when none) |

**Methods that need a script** (two parameters, so the Inspector cannot wire them):
- Event Gate: `SetInput(index, on)` — sets one input; the wireable versions are `SetInputOn(index)` / `SetInputOff(index)`.
- Music Speaker Group and Spawner_MusicSpeaker: `FadeTo(level, seconds)` — fade to a level over the given seconds,
  for the person whose device runs it. On the Music Speaker Group `FadeIn()` / `FadeOut()` are the wireable versions;
  the placeholder has only `FadeTo` (wire `SetLevel` or group the speakers).
- Record Store: `SetValue(key, float)` / `AddValue(key, float)` / `SetText(key, string)` — measured values and texts
  on the running attempt; the same key overwrites, Add starts at 0. Limits: 20 texts per attempt, texts 200
  characters; a text takes its length plus about 25 bytes of the 32 KB.

**Record Store readers.** `RecordCount`, `IsAttemptOpen`, `IsMyAttemptOpen`, `IsFull`, `LastDurationSeconds`,
`OpenAttemptSeconds`, `CurrentRound` (0 until the first `StartNewRound()`, 0 again after Clear All), and
per finished attempt (index 0 = oldest): `GetDuration(i)` (completed only, 0 for an aborted one), `GetElapsed(i)`
(Begin to the end — completed or aborted), `GetStatus(i)`, `GetParticipantName(i)`, `GetMarkCount(i)`,
`GetMarkCount(i, name)`, `GetMarkName(i, m)`, `GetMarkSeconds(i, m)`, `GetMarkSeconds(i, name)` (the first mark of that
name), `GetAttemptNumber(i)`, `GetValue(i, key)`, `GetText(i, key)`. `TryGetAggregate(query, out value, out error)`
answers a [record query](#record-store-queries) without a Value Formula (false with the reason in `error`).
`GetParticipantName` returns the person's name while they are in the session, otherwise the label *Participant* (in RAUM
shown as *Teilnehmer*) with four characters of their key (the label cannot be changed). The 32 KB limit counts UTF-8 bytes (an umlaut counts 2, "€" 3).
`ExportJson()` returns the whole store as text: the layout the workspace's saved state holds, with two fields in front
(`v`, `names`) that exist only in the export:

```json
{ "v": 2, "names": { "9f3a1c2e": "Anna" },
  "format": 2, "schemaVersion": 1, "gen": 3, "lastNumber": 3, "round": 1, "rev": 12, "writer": 1,
  "attempts": [
    { "id": "…-3-1234567", "participant": "9f3a1c2e", "scope": "account",
      "status": "completed", "startedAtMs": 1234567, "duration": 83.4, "generation": 2, "number": 3, "note": "",
      "schemaVersion": 1, "round": 1,
      "marks":  [ { "name": "lap", "seconds": 41.0 }, { "name": "wrong_part", "seconds": 60.2 } ],
      "values": [ { "key": "errors", "value": 1 } ],
      "texts":  [ { "key": "variant", "text": "B" } ] } ] }
```

`format` is the SDK's layout number, `schemaVersion` the creator's — the store carries the current one, every attempt
the one it was recorded with. `status` is `open`, `completed` or `aborted`; `duration` is the time from Begin to the
end — for an aborted attempt until the abort (until the save for `restored`; records from older SDK versions have 0),
so read it together with `status`. With *Concurrent Attempts* One Per Person several attempts can be `open` at once; finished attempts are kept in the order they finished. An aborted attempt has a `note` (`abort` — also for Abort All —, `badge-lost`, `left`, `restored`).
`v` is the export layout's version (2; earlier SDKs returned the saved state alone, without `v` and `names`). `names` maps a
person's key to their display name for the people in the session at the moment of the call — resolved then, never
stored; a person who left is not in it, so look names up with a fallback. `participant` is the person's key: a short hash
of their RAUM account, the same for that account in every session and every Record Store, never the account id itself.
Two accounts can in theory share a key; the odds are tiny for the people of one workspace. `scope` is `account` (the
attempt holds a key) or `session` (a pseudonym `actor:<n>` when nobody was logged in; such records are nobody's own in a
later session). A saved state from an earlier SDK holds the account id instead of the key; it is read as the same
person and rewritten with keys the first time it is changed. `gen`, `rev`, `writer` and
`generation` are internal bookkeeping. `number` is the attempt's number as people see it (1 after a clear, counting
on), `lastNumber` the number of the last attempt begun; records from older SDK versions have 0 there (readers count
them by position). `round` is the store's current round and, on an attempt, the round it began in; 0 = records from
before rounds (or before the first `StartNewRound()`). Nobody reads the export in RAUM yet; a later web view will read it from the
workspace's saved state.

<a id="building-by-script"></a>

## B. Building content by script (AI agents and editor tools)

Everything a person does in the Inspector can be done by an editor script — this is how an AI agent builds a location,
an add-on or a model set from a description. Work in the SDK project, in editor code (an `Editor` folder or the Unity
console of your agent), never in content scripts (R1: content contains no scripts).

<a id="script-conventions"></a>**Conventions.** Unity units are metres; Y is up, +Z is forward (a component's "blue arrow"); rotations are degrees
around the vertical (Y) unless a field says otherwise. Exception: the front of Spawner_Billboard,
Spawner_WorkspacePoster, Spawner_MediaMenu, Spawner_CameraPanel and Spawner_BuildVersion is −Z. On a wall whose normal
(into the room) is `n` use `Quaternion.LookRotation(-n)` for these and `Quaternion.LookRotation(n)` for a wall [tool selection panel](#tool-selection-panel-position). A placeholder's pivot is where the RAUM tool stands (on the
floor) unless its section says otherwise (Teleport Destination: [§6.2](#teleport-destination)).
A location scene contains no camera, no player and no EventSystem — RAUM brings them; remove the default Main Camera
and Directional Light only if your lighting does not need them (lights are content).

<a id="script-finding-things"></a>**Finding things**

| What | How |
|---|---|
| A RAUM component | `Undo.AddComponent<Raum.Sdk.InteractiveButton>(go)` — every component of §4 is in namespace `Raum.Sdk`, class name = component name without spaces. |
| A placeholder (§6) | `AssetDatabase.FindAssets("Spawner_TeleportDestination t:Prefab")`, then `PrefabUtility.InstantiatePrefab(prefab, parent)`. The placeholder scripts are in namespace `_App.AppAssets.Tools.ToolFactory` (e.g. `SnapDropZoneSpawner`, `TeleportDestinationSpawner`, `MusicSpeakerSpawner`). |
| Animator helpers (§5) | namespace `_App.Scripts.Animations.Animator` (`AnimatorSetBool`, `AnimatorSetInt`, `AnimatorSetFloat`, `AnimatorSetLayerWeight`, `AnimatorSetBoolGeneric`); fields `animator` and `parameterName` (Layer Weight: `layerIndex`), Float and Layer Weight also `animationDuration`. There is no trigger helper: fire triggers through Synced Animator `SetTrigger`. |
| Other helpers (§5) | `_App.Networking.AssetToggleState`, `_App.Scripts.VR.Interaction.UserRoleToggle`, `_BLX.Lib.Tools.TriggerEvent`, `_BLX.Lib.Tools.ParentConstraint`. |
| Tag Component | `_BLX.Lib.Util.TagComponent`, serialized fields `tags` (list of strings, compared exactly — case matters) and `tagChildren` (default true: also tags the colliders of child objects). Put it on the object with the collider (or a parent of it). |
| Ignore Colorization / Ignore Bound Calculation | namespace `_App.AppAssets.Tools.CoverFlow.Scripts.Spawnables`. |

<a id="script-setting-values"></a>**Setting values.** Through `SerializedObject` — never through reflection on private fields:

```csharp
var so = new SerializedObject(timer);
so.FindProperty("mode").intValue = (int)Raum.Sdk.SyncedTimerMode.Countdown;   // the enum's number, see the table below
so.FindProperty("duration").floatValue = 300f;
so.ApplyModifiedProperties();   // records Undo, marks the scene dirty
```

The exact field names, types, defaults and enum numbers are in the generated table at the end of this appendix.
Set enums through `intValue` (the number in the table), not `enumValueIndex` (the position in the list — wrong for
`VoicePriority.Low = -1` and for flags such as `PressDirections`, which combine with `|`).

Event Gate sources: `sources` is parallel to `inputs` (same index); `number` is the option index for
`SelectorAtOption`, the limit for `ValueAtLeast/AtMost`, `GroupAverageAtLeast`, `GroupSumAtLeast`, `GroupMineAtLeast`,
`FormulaAtLeast/AtMost` and `RankingTopAtLeast`, the step for `SequenceAtStep`, the count (≥ 1) for `ZoneCountAtLeast`,
`GroupCountAtLeast`, `GroupCountAtThresholdAtLeast` and `HitCountAtLeast`, the team number for `RankingLeaderIs`;
unused by the sources without a number. `component` must be the type of the state (`EventGateSource.ComponentTypeOf(state)`).

**Never use `??`, `??=` or `?.` on a GameObject, a component or an asset.** A missing one is often not a real C# `null`:
only `==` and `if (obj)` see that, so `go.GetComponent<T>() ?? go.AddComponent<T>()` can skip the `AddComponent`. Write:

```csharp
if (!go.TryGetComponent<BoxCollider>(out var box)) box = go.AddComponent<BoxCollider>();
```

<a id="script-wiring-events"></a>**Wiring events.** Persistent listeners (what the Inspector creates) with `UnityEditor.Events.UnityEventTools`.
A fixed argument = *Static* in the Inspector; passing the event's own value = *Dynamic*:

```csharp
using UnityEditor.Events;
button.OnClicked ??= new UnityEngine.Events.UnityEvent();                         // needed only for SDKs before 2026-10-04 (events were null on a new component)
UnityEventTools.AddVoidPersistentListener(button.OnClicked, rideArea.Next);          // no argument
UnityEventTools.AddIntPersistentListener(button.OnClicked, rideArea.GoToStop, 1);    // static int
UnityEventTools.AddStringPersistentListener(zone.OnWrongObjectReleased, store.Mark, "wrong_part"); // static string
UnityEventTools.AddBoolPersistentListener(store.OnFull, lamp.SetActive, true);       // static bool (GameObject.SetActive)
UnityEventTools.AddPersistentListener(timer.OnProgressChanged, setFloat.SetValue);   // dynamic: passes the float on
EditorUtility.SetDirty(button);
```

Listeners of one event run in the order of the list. Methods with two parameters cannot be wired (Appendix A lists
the script-only ones). After building, save the scene (`EditorSceneManager.SaveScene`) — saving assigns the sync ids
of copied objects (R3). Saving a **prefab** (`PrefabUtility.SaveAsPrefabAsset`, Spawnable Objects) does not: every
synced Spawner prefab you instantiate inside it (Spawner_SnapDropZone — Spawner_TeleportDestination has no sync id) keeps
the prefab asset's id, and the Check reports `duplicate-sync-id` as soon as there are two. This is the one case where you
set the id yourself, before saving: `so.FindProperty("syncId").stringValue = System.Guid.NewGuid().ToString("N")`.

<a id="script-texts"></a>**Texts (TextMeshPro).** Set the position **before** `AddComponent<TextMeshPro>()` (or add it while the object is
inactive). Added to an active object and moved afterwards, the text keeps its x/y position only in memory: the saved
scene has it at the parent's origin (only z survives), so every sign ends up on the floor in RAUM. Check positions,
layout and screenshots after reopening the saved scene, not in the session that built it.

```csharp
var go = new GameObject("Label");
go.transform.SetParent(sign, false);
go.transform.localPosition = new Vector3(0f, 0.68f, 0.135f);   // first
var text = go.AddComponent<TMPro.TextMeshPro>();               // then the component
```

<a id="script-repeated-things"></a>**Repeated things.** Build the first unit, make it a prefab, then place instances — never copy a finished unit with
`Instantiate` (copies keep its sync IDs and wiring is duplicated per copy).

```csharp
// 1. build one station under `root` (components, wiring inside it), then save it as a prefab of your own
var asset = PrefabUtility.SaveAsPrefabAsset(root, "Assets/MyContent/MyLocation/Prefabs/Station.prefab");
Object.DestroyImmediate(root);
// 2. one instance per place
var station = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
station.transform.SetPositionAndRotation(pos, rot);
// 3. differences: SerializedObject on the instance's component records an override
var so = new SerializedObject(station.GetComponentInChildren<Raum.Sdk.SyncedSelector>());
so.FindProperty("startSelection").intValue = 2;
so.ApplyModifiedProperties();
// 4. a variant: save a temporary instance of the base under a new path, then remove the temporary instance
var temp = (GameObject)PrefabUtility.InstantiatePrefab(asset);
var variant = PrefabUtility.SaveAsPrefabAsset(temp, variantPath);
Object.DestroyImmediate(temp);
// 5. save the scene LAST - that gives every instance its own sync IDs
EditorSceneManager.SaveScene(scene);
```

To change the prefab later: `PrefabUtility.LoadPrefabContents(path)`, edit, `SaveAsPrefabAsset`,
`UnloadPrefabContents`. After saving the scene, `SdkCheck.Run()` must report no `duplicate-sync-id`.

<a id="script-checking"></a>**Checking.** `Raum.Sdk.Editor.SdkCheck.Run()` returns the Check tab's findings for the open scenes, one line each:
`error|warning|info`, TAB, the finding's code (e.g. `hinge-no-button`, see [§8.2](#check-findings)), TAB,
`Location|Content`, TAB, the object's hierarchy path (or `-`), TAB, the message. Match on the code, not on the message:
the code never changes, the message text may be reworded. `SdkCheck.HasErrors()` answers "would it work",
`SdkCheck.Summary()` gives one line `# RAUM Check: 0 errors, 2 warnings, 1 infos` (also the first line of the batch output
file, so a check without findings still leaves a non-empty file to quote). Batch mode:
`Unity -batchmode -projectPath <project> -executeMethod Raum.Sdk.Editor.SdkCheck.RunBatch -raumCheckScene Assets/My.unity -raumCheckOutput check.txt`
— exit code 0 = no errors, 1 = errors, 2 = the check itself failed. Warnings do not fail unless you gate them: add
`-checkAllow <file>` with one allowed warning code per line (`code # reason`); then exit 0 needs no errors AND every
warning's code in that file, every other warning is printed and exits 1 (a missing file, a bad code or a code without a
reason exits 2). Without `-checkAllow` the output says that warnings were not gated.

<a id="script-scene-audit"></a>**Scene audit.** `Raum.Sdk.Editor.SdkAudit.Run()` writes the [scene audit](#scene-audit) (schema `raum-scene-audit/1`) of
the open, saved scene and returns one line that starts with `OK` (complete), `PARTIAL` (written, but not everything was
measured) or `FAILED` (nothing written, with the reason). `Run(output, declared, budgetSeconds)`: the output path is relative
to the project folder and must be outside `Assets/` (default `Logs/scene_audit.json`). The same line goes into the status log
next to it (`scene_audit.status.log`), for callers with a short time limit. Batch mode:
`Unity -batchmode -projectPath <project> -executeMethod Raum.Sdk.Editor.SdkAudit.RunBatch -raumAuditScene Assets/My.unity -raumAuditOutput Logs/scene_audit.json`
— optional `-raumAuditDeclared <file>` and `-raumAuditBudget <seconds>`; exit code 0 = complete, 1 = partial, 2 = nothing
written. The declarations file adds what the editor cannot know, every entry is optional:

```json
{
  "skipRendererPathParts": ["Preview"],
  "materials": [{ "name": "Oak", "source": "supplier data sheet", "tileSizeM": 1.2, "aoInAlbedo": false }],
  "renderers": [{ "path": "Room/Table", "headDistanceM": 0.4, "textureClass": "B", "textureClassQuote": "seen up close" }]
}
```

<a id="script-building"></a>**Building.** The bundle build is driven by two assets ([§8](#building-and-delivering)):
`_BLX.Lib.AssetBundle.Scripts.AssetBundleDefinition` (*Create → ScriptableObjects → Assetbundle Definition*; fields
`bundleName`, `includeInBuild`, and **one** content source: `sceneAsset` (the scene's **GUID**, not its path:
`AssetDatabase.AssetPathToGUID("Assets/My.unity")`), `prefabAssets` (array) or `folderAsset` (the folder's **GUID**;
every asset in it)) and `AssetBundleBuildSettings` (*Create → ScriptableObjects → Assetbundle Build Settings*;
`assetBundles` = the definitions, `buildWindows` / `buildAndroid` = platforms, `addPlatformToFilename` +
`useAssetBundleExtension` = files named `<bundle>_<platform>.assetbundle`, both on by default). A path instead of a GUID stops the build
with an error (older SDKs built an empty bundle). In the
editor call `settings.BuildBundles()`. Batch mode, one platform per run (the active build target):
`Unity -batchmode -projectPath <project> -buildTarget Android -executeMethod _BLX.Lib.AssetBundle.Scripts.AssetBundleBuildSettings.BuildBundleAssets -bundleSettings <name or path of the settings asset>`
— exit code 0 = every bundle built, 1 = a bundle failed (the log has the exception), 2 = `-bundleSettings` missing or
no such asset. `build-report.txt` in the AssetBundles root lists every bundle and platform with OK / FAILED; the output
folder is `AssetBundles/<bundle>/AssetBundles/<Platform>/`.

<a id="component-reference"></a>

### B.1 Component reference (generated)

<!-- BEGIN GENERATED: component-reference -- do not edit by hand -->

**Serialized fields per component** (set them through `SerializedObject.FindProperty("<field>")`; the Inspector label is
the field name with spaces). Default = the value a newly added component has; empty = Unity's default (0, false,
null, the first enum value). Lists and arrays: `<field>.Array.size`, elements `<field>.Array.data[i]`; fields of a list
element: `<field>.Array.data[i].<sub-field>`. Every synced component also has a hidden `syncId` that the editor fills
in (never set it yourself; copies get a new one when the scene is saved).

Listed: every component of [the interactive components](#interactive-components) and every placeholder script with
settings. A component that is not listed has no settings (Keep On Reset). The [helper components](#helper-components) are
not generated here: their fields are named in the table of that section. A type nested in a component (an entry of one of
its lists) is listed as `Component.Type`.

<a id="ref-archive-spawner"></a>

##### ArchiveSpawner

| Inspector | Field | Type | Default |
|---|---|---|---|
| Drawer Count | `drawerCount` | `int` | `21` |
| Negative Direction | `negativeDirection` | `bool` |  |
| Probe Pivot | `probePivot` | `Transform` |  |

<a id="ref-attach-to-player"></a>

##### AttachToPlayer

| Inspector | Field | Type | Default |
|---|---|---|---|
| Anchor | `anchor` | `PlayerAnchor` | `PlayerAnchor.Head` |
| Offset Position | `offsetPosition` | `Vector3` | `Vector3.zero` |
| Offset Rotation | `offsetRotation` | `Vector3` | `Vector3.zero` |
| Badge | `badge` | `PlayerBadge` |  |
| Apply To | `applyTo` | `AttachApplyTo` | `AttachApplyTo.Everyone` |
| Mirror For Left Hand | `mirrorForLeftHand` | `bool` | `true` |

<a id="ref-badge-visibility"></a>

##### BadgeVisibility

| Inspector | Field | Type | Default |
|---|---|---|---|
| Badges | `badges` | `PlayerBadge[]` | `(empty)` |
| Visible For | `visibleFor` | `BadgeAudience` | `BadgeAudience.Holders` |
| When Not Allowed | `whenNotAllowed` | `HideMode` | `HideMode.HideAndDisableColliders` |
| On Allowed | `OnAllowed` | `UnityEvent` | `(empty)` |
| On Not Allowed | `OnNotAllowed` | `UnityEvent` | `(empty)` |

<a id="ref-billboard-spawner"></a>

##### BillboardSpawner

| Inspector | Field | Type | Default |
|---|---|---|---|
| Size | `size` | `Vector2` | `new Vector2(0.6f,0.85f)` |
| Id | `id` | `string` |  |
| Enable Seated Adjustment | `enableSeatedAdjustment` | `bool` |  |
| Enable Shadow | `enableShadow` | `bool` | `true` |

<a id="ref-bot"></a>

##### Bot

| Inspector | Field | Type | Default |
|---|---|---|---|
| Texts | `texts` | `List<BotTextEntry>` | `(empty)` |
| Body | `body` | `BotBodyKind` | `BotBodyKind.Infobot` |
| Body Anchor | `bodyAnchor` | `Transform` |  |
| Hover Height | `hoverHeight` | `float` | `1.5f` |
| Custom Body | `customBody` | `BotBody` |  |
| Show Captions | `showCaptions` | `bool` | `true` |
| Language | `language` | `string` | `"de-DE"` |
| Voice Gender | `voiceGender` | `BotVoiceGender` | `BotVoiceGender.Female` |
| Voice Name | `voiceName` | `string` | `""` |
| Speaking Rate | `speakingRate` | `float` | `1f` |
| Translate | `translate` | `BotTranslate` | `BotTranslate.None` |
| Fixed Language | `fixedLanguage` | `string` | `""` |
| Volume | `volume` | `float` | `1f` |
| Hearing Distance | `hearingDistance` | `float` | `8f` |
| Play Order | `playOrder` | `BotPlayOrder` | `BotPlayOrder.Sequence` |
| Gap Seconds | `gapSeconds` | `float` | `1f` |
| Autoplay | `autoplay` | `BotAutoplay` | `BotAutoplay.None` |
| Presence Zone | `presenceZone` | `PresenceZone` |  |
| Networked | `networked` | `bool` | `true` |
| Save With Session | `saveWithSession` | `bool` | `false` |
| On Playing Changed | `OnPlayingChanged` | `UnityEvent<bool>` | `(empty)` |
| On Paused Changed | `OnPausedChanged` | `UnityEvent<bool>` | `(empty)` |
| On Mood Changed | `OnMoodChanged` | `UnityEvent<int>` | `(empty)` |
| On Full Text Changed | `OnFullTextChanged` | `UnityEvent<string>` | `(empty)` |
| On Caption Changed | `OnCaptionChanged` | `UnityEvent<string>` | `(empty)` |
| On Appeared | `OnAppeared` | `UnityEvent` | `(empty)` |
| On Disappeared | `OnDisappeared` | `UnityEvent` | `(empty)` |
| On Started | `OnStarted` | `UnityEvent` | `(empty)` |
| On Finished | `OnFinished` | `UnityEvent` | `(empty)` |
| On Text Started | `OnTextStarted` | `UnityEvent<int>` | `(empty)` |
| On Text Finished | `OnTextFinished` | `UnityEvent<int>` | `(empty)` |
| On Cue | `OnCue` | `UnityEvent<string>` | `(empty)` |
| On Loading Changed | `OnLoadingChanged` | `UnityEvent<bool>` | `(empty)` |
| On Failed | `OnFailed` | `UnityEvent<string>` | `(empty)` |

<a id="ref-bot-body"></a>

##### BotBody

| Inspector | Field | Type | Default |
|---|---|---|---|
| Animator | `animator` | `Animator` |  |
| Mouth Renderer | `mouthRenderer` | `SkinnedMeshRenderer` |  |
| Viseme Blend Shapes | `visemeBlendShapes` | `int[]` | `NewVisemeTable()` |
| Mouth Material Property | `mouthMaterialProperty` | `string` | `""` |
| Mouth Strength | `mouthStrength` | `float` | `1f` |
| Mouth Blend Seconds | `mouthBlendSeconds` | `float` | `0.07f` |
| Look At Bone | `lookAtBone` | `Transform` |  |

<a id="ref-bot-text-entry"></a>

##### BotTextEntry

| Inspector | Field | Type | Default |
|---|---|---|---|
| Text | `text` | `string` |  |
| Mood | `mood` | `BotMood` |  |
| Cues | `cues` | `string[]` | `(empty)` |

<a id="ref-branding-logo-spawner"></a>

##### BrandingLogoSpawner

| Inspector | Field | Type | Default |
|---|---|---|---|
| Use Scale | `useScale` | `bool` | `true` |
| Probe Pivot | `probePivot` | `Transform` |  |

<a id="ref-debug-visibility"></a>

##### DebugVisibility

| Inspector | Field | Type | Default |
|---|---|---|---|
| When Hidden | `whenHidden` | `HideMode` | `HideMode.HideAndDisableColliders` |
| On Debug On | `OnDebugOn` | `UnityEvent` | `(empty)` |
| On Debug Off | `OnDebugOff` | `UnityEvent` | `(empty)` |

<a id="ref-event-gate"></a>

##### EventGate

| Inspector | Field | Type | Default |
|---|---|---|---|
| Inputs | `inputs` | `string[]` | `{ "A", "B" }` |
| Sources | `sources` | `EventGateSource[]` | `(empty)` |
| Mode | `mode` | `EventGateMode` | `EventGateMode.AllOf` |
| Required Count | `requiredCount` | `int` | `1` |
| Fire Once | `fireOnce` | `bool` |  |
| Save With Session | `saveWithSession` | `bool` | `true` |
| On Satisfied | `OnSatisfied` | `UnityEvent` | `(empty)` |
| On Unsatisfied | `OnUnsatisfied` | `UnityEvent` | `(empty)` |

<a id="ref-event-gate-source"></a>

##### EventGateSource

| Inspector | Field | Type | Default |
|---|---|---|---|
| Component | `component` | `Component` |  |
| State | `state` | `EventGateSourceState` | `EventGateSourceState.None` |
| Number | `number` | `float` |  |
| Invert | `invert` | `bool` |  |

<a id="ref-feedback"></a>

##### Feedback

| Inspector | Field | Type | Default |
|---|---|---|---|
| Success Sound | `successSound` | `FeedbackSound` | `FeedbackSound.Chime` |
| Fail Sound | `failSound` | `FeedbackSound` | `FeedbackSound.Buzz` |
| Success Clip | `successClip` | `AudioClip` |  |
| Fail Clip | `failClip` | `AudioClip` |  |
| Volume | `volume` | `float` | `0.6f` |
| Heard Everywhere | `heardEverywhere` | `bool` |  |
| Flash | `flash` | `bool` | `true` |
| Flash Renderers | `flashRenderers` | `Renderer[]` | `(empty)` |
| Success Color | `successColor` | `Color` | `new Color(0x3C / 255f, 0xE0 / 255f, 0x7A / 255f, 1f)` |
| Fail Color | `failColor` | `Color` | `new Color(1f, 0x4B / 255f, 0x4B / 255f, 1f)` |
| Flash Seconds | `flashSeconds` | `float` | `0.35f` |
| Vibrate | `vibrate` | `ToolVibration` |  |
| Min Interval | `minInterval` | `float` | `0.15f` |
| Quiet Seconds | `quietSeconds` | `float` | `1f` |
| On Success Played | `OnSuccessPlayed` | `UnityEvent` | `(empty)` |
| On Fail Played | `OnFailPlayed` | `UnityEvent` | `(empty)` |

<a id="ref-formula-variable"></a>

##### FormulaVariable

| Inspector | Field | Type | Default |
|---|---|---|---|
| Name | `name` | `string` | `""` |
| Source | `source` | `Component` |  |
| Member | `member` | `FormulaSourceMember` |  |
| Constant | `constant` | `double` |  |
| Number | `number` | `int` | `1` |
| Record | `record` | `RecordQuery` | `(empty)` |

<a id="ref-grabbable-spawner"></a>

##### GrabbableSpawner

| Inspector | Field | Type | Default |
|---|---|---|---|
| Allow Scaling | `allowScaling` | `bool` | `true` |
| Target | `target` | `GameObject` |  |
| Enable Use | `enableUse` | `bool` |  |
| Physics | `physics` | `GrabbablePhysics` | `GrabbablePhysics.Off` |
| Max Fall Distance | `maxFallDistance` | `float` |  |
| On Grabbed | `OnGrabbed` | `UnityEvent` | `(empty)` |
| On Released | `OnReleased` | `UnityEvent` | `(empty)` |
| On Use Started | `OnUseStarted` | `UnityEvent` | `(empty)` |
| On Use Stopped | `OnUseStopped` | `UnityEvent` | `(empty)` |

<a id="ref-grab-events"></a>

##### GrabEvents

| Inspector | Field | Type | Default |
|---|---|---|---|
| Enable Use | `enableUse` | `bool` |  |
| On Grabbed | `OnGrabbed` | `UnityEvent` | `(empty)` |
| On Released | `OnReleased` | `UnityEvent` | `(empty)` |
| On Use Started | `OnUseStarted` | `UnityEvent` | `(empty)` |
| On Use Stopped | `OnUseStopped` | `UnityEvent` | `(empty)` |
| On Held Changed | `OnHeldChanged` | `UnityEvent<bool>` | `(empty)` |

<a id="ref-group-ranking"></a>

##### GroupRanking

| Inspector | Field | Type | Default |
|---|---|---|---|
| Group Value | `groupValue` | `GroupValue` |  |
| Rows | `rows` | `GroupRankingRows` | `GroupRankingRows.Teams` |
| Teams | `teams` | `GroupRankingTeam[]` | `(), () (2 entries)` |
| Team Value | `teamValue` | `GroupRankingMeasure` | `GroupRankingMeasure.Sum` |
| Keep When Left | `keepWhenLeft` | `bool` |  |
| Lowest First | `lowestFirst` | `bool` |  |
| Order | `order` | `GroupRankingOrder` | `GroupRankingOrder.BestFirst` |
| Hide Empty | `hideEmpty` | `bool` | `true` |
| Hide Zero | `hideZero` | `bool` |  |
| Max Rows | `maxRows` | `int` | `5` |
| Row Format | `rowFormat` | `string` | `"{place} {name}  {value}"` |
| Value Format | `valueFormat` | `string` | `"0"` |
| Place Texts | `placeTexts` | `string[]` | `{ "1.", "2.", "3." }` |
| Person | `person` | `RecordTablePerson` | `RecordTablePerson.YouOnly` |
| You Text | `youText` | `string` | `"You"` |
| Empty Cell | `emptyCell` | `string` | `"-"` |
| No Rows Text | `noRowsText` | `string` | `""` |
| On Leader Changed | `OnLeaderChanged` | `UnityEvent<int>` | `(empty)` |
| On Tie | `OnTie` | `UnityEvent` | `(empty)` |
| On No Tie | `OnNoTie` | `UnityEvent` | `(empty)` |
| On Top Value Changed | `OnTopValueChanged` | `UnityEvent<float>` | `(empty)` |
| On Text Changed | `OnTextChanged` | `UnityEvent<string>` | `(empty)` |
| On Row Count Changed | `OnRowCountChanged` | `UnityEvent<int>` | `(empty)` |
| On Row Text Changed | `OnRowTextChanged` | `UnityEvent<string>[]` | `(empty)` |
| On My Place Changed | `OnMyPlaceChanged` | `UnityEvent<int>` | `(empty)` |
| On My Team Changed | `OnMyTeamChanged` | `UnityEvent<int>` | `(empty)` |

<a id="ref-group-ranking-team"></a>

##### GroupRankingTeam

| Inspector | Field | Type | Default |
|---|---|---|---|
| Badge | `badge` | `PlayerBadge` |  |
| Label | `label` | `string` | `""` |
| On Value Changed | `OnValueChanged` | `UnityEvent<float>` | `(empty)` |
| On Members Changed | `OnMembersChanged` | `UnityEvent<int>` | `(empty)` |
| On Leading | `OnLeading` | `UnityEvent` | `(empty)` |
| On Not Leading | `OnNotLeading` | `UnityEvent` | `(empty)` |

<a id="ref-group-value"></a>

##### GroupValue

| Inspector | Field | Type | Default |
|---|---|---|---|
| Start Value | `startValue` | `float` | `0f` |
| Min | `min` | `float` | `0f` |
| Max | `max` | `float` | `1f` |
| Step | `step` | `float` | `1f` |
| Integer | `integer` | `bool` |  |
| Badge | `badge` | `PlayerBadge` |  |
| Who Counts | `whoCounts` | `GroupValueWhoCounts` | `GroupValueWhoCounts.WhoSetAValue` |
| Keep When Left | `keepWhenLeft` | `bool` |  |
| Count Threshold | `countThreshold` | `float` | `0f` |
| Save With Session | `saveWithSession` | `bool` |  |
| On Mine Changed | `OnMineChanged` | `UnityEvent<float>` | `(empty)` |
| On Mine Normalized Changed | `OnMineNormalizedChanged` | `UnityEvent<float>` | `(empty)` |
| On Mine Reached Max | `OnMineReachedMax` | `UnityEvent` | `(empty)` |
| On Mine Left Max | `OnMineLeftMax` | `UnityEvent` | `(empty)` |
| On Mine Reached Min | `OnMineReachedMin` | `UnityEvent` | `(empty)` |
| On Mine Left Min | `OnMineLeftMin` | `UnityEvent` | `(empty)` |
| On Count Changed | `OnCountChanged` | `UnityEvent<int>` | `(empty)` |
| On Sum Changed | `OnSumChanged` | `UnityEvent<float>` | `(empty)` |
| On Average Changed | `OnAverageChanged` | `UnityEvent<float>` | `(empty)` |
| On Average Normalized Changed | `OnAverageNormalizedChanged` | `UnityEvent<float>` | `(empty)` |
| On Min Changed | `OnMinChanged` | `UnityEvent<float>` | `(empty)` |
| On Max Changed | `OnMaxChanged` | `UnityEvent<float>` | `(empty)` |
| On Count At Threshold Changed | `OnCountAtThresholdChanged` | `UnityEvent<int>` | `(empty)` |
| On All At Threshold | `OnAllAtThreshold` | `UnityEvent` | `(empty)` |
| On Not All At Threshold | `OnNotAllAtThreshold` | `UnityEvent` | `(empty)` |

<a id="ref-hit-source"></a>

##### HitSource

| Inspector | Field | Type | Default |
|---|---|---|---|
| Mode | `mode` | `HitSourceMode` | `HitSourceMode.Ray` |
| Shoot On Use | `shootOnUse` | `bool` | `true` |
| Automatic | `automatic` | `bool` |  |
| Muzzle | `muzzle` | `Transform` |  |
| Range | `range` | `float` | `50f` |
| Radius | `radius` | `float` |  |
| Spread | `spread` | `float` |  |
| Cooldown | `cooldown` | `float` | `0.2f` |
| Burst | `burst` | `int` | `1` |
| Ammo | `ammo` | `SyncedValue` |  |
| Reload Seconds | `reloadSeconds` | `float` | `1.5f` |
| Hit Interval | `hitInterval` | `float` | `0.2f` |
| Particles | `particles` | `ParticleSystem` |  |
| Min Speed | `minSpeed` | `float` | `0.5f` |
| On Shot | `OnShot` | `UnityEvent` | `(empty)` |
| On Scored | `OnScored` | `UnityEvent` | `(empty)` |
| On Missed | `OnMissed` | `UnityEvent` | `(empty)` |
| On Empty | `OnEmpty` | `UnityEvent` | `(empty)` |
| On Reload Started | `OnReloadStarted` | `UnityEvent` | `(empty)` |
| On Reloaded | `OnReloaded` | `UnityEvent` | `(empty)` |

<a id="ref-hit-target"></a>

##### HitTarget

| Inspector | Field | Type | Default |
|---|---|---|---|
| Targets | `targets` | `HitTargetKind` | `HitTargetKind.ThisObject` |
| Badge | `badge` | `PlayerBadge` |  |
| Body Parts | `bodyParts` | `HitBodyParts` | `HitBodyParts.All` |
| Ignore Shooter Badges | `ignoreShooterBadges` | `PlayerBadge[]` | `(empty)` |
| Direction Check | `directionCheck` | `HitDirection` | `HitDirection.Any` |
| Effect Point | `effectPoint` | `Transform` |  |
| Save With Session | `saveWithSession` | `bool` |  |
| On Hit | `OnHit` | `UnityEvent` | `(empty)` |
| On Local Hit | `OnLocalHit` | `UnityEvent` | `(empty)` |
| On Hit Effect | `OnHitEffect` | `UnityEvent` | `(empty)` |
| On Hit Count Changed | `OnHitCountChanged` | `UnityEvent<int>` | `(empty)` |

<a id="ref-hold-action"></a>

##### HoldAction

| Inspector | Field | Type | Default |
|---|---|---|---|
| Source | `source` | `HoldActionSource` | `HoldActionSource.Button` |
| Button | `button` | `InteractiveButton` |  |
| Tool | `tool` | `GameObject` |  |
| Tool Needs Use | `toolNeedsUse` | `bool` | `true` |
| Work Zone | `workZone` | `SnapDropZoneSpawner` |  |
| Presence Zone | `presenceZone` | `PresenceZone` |  |
| Required Seconds | `requiredSeconds` | `float` | `3f` |
| When Interrupted | `whenInterrupted` | `HoldActionInterruption` | `HoldActionInterruption.KeepProgress` |
| Repeatable | `repeatable` | `bool` |  |
| Networked | `networked` | `bool` | `true` |
| Save With Session | `saveWithSession` | `bool` |  |
| On Progress Changed | `OnProgressChanged` | `UnityEvent<float>` | `(empty)` |
| On Remaining Changed | `OnRemainingChanged` | `UnityEvent<float>` | `(empty)` |
| On State Changed | `OnStateChanged` | `UnityEvent<int>` | `(empty)` |
| On Done | `OnDone` | `UnityEvent` | `(empty)` |
| On Not Done | `OnNotDone` | `UnityEvent` | `(empty)` |
| On Started | `OnStarted` | `UnityEvent` | `(empty)` |
| On Interrupted | `OnInterrupted` | `UnityEvent` | `(empty)` |
| On Completed | `OnCompleted` | `UnityEvent` | `(empty)` |

<a id="ref-ignore-grab-collider"></a>

##### IgnoreGrabCollider

| Inspector | Field | Type | Default |
|---|---|---|---|
| Ignored Objects | `ignoredObjects` | `GameObject[]` | `(empty)` |

<a id="ref-interaction-scope"></a>

##### InteractionScope

| Inspector | Field | Type | Default |
|---|---|---|---|
| Conditions | `conditions` | `ScopeCondition[]` | `(empty)` |
| Allowed Roles | `allowedRoles` | `UserRoleFlags` | `UserRoleFlags.all` |
| Badges | `badges` | `PlayerBadge[]` | `(empty)` |
| Usable For | `usableFor` | `BadgeAudience` | `BadgeAudience.Holders` |
| End When Not Usable | `endWhenNotUsable` | `bool` | `true` |
| On Usable | `OnUsable` | `UnityEvent` | `(empty)` |
| On Not Usable | `OnNotUsable` | `UnityEvent` | `(empty)` |
| On Usable Changed | `OnUsableChanged` | `UnityEvent<bool>` | `(empty)` |

<a id="ref-interactive-button"></a>

##### InteractiveButton

| Inspector | Field | Type | Default |
|---|---|---|---|
| Mode | `mode` | `InteractiveButtonMode` | `InteractiveButtonMode.Button` |
| Start On | `startOn` | `bool` |  |
| Networked | `networked` | `bool` | `true` |
| Save With Session | `saveWithSession` | `bool` | `true` |
| Allowed Roles | `allowedRoles` | `UserRoleFlags` | `UserRoleFlags.all` |
| When Role Not Allowed | `whenRoleNotAllowed` | `RoleDeniedBehavior` | `RoleDeniedBehavior.Hide` |
| Trigger Collider | `triggerCollider` | `Collider` |  |
| Allowed Press Directions | `allowedPressDirections` | `PressDirections` | `(PressDirections)~0` |
| Trigger Object Names | `triggerObjectNames` | `string[]` | `(empty)` |
| Trigger Tags | `triggerTags` | `string[]` | `(empty)` |
| Hands Press | `handsPress` | `bool` | `true` |
| Haptics | `haptics` | `bool` | `true` |
| Active When On | `activeWhenOn` | `GameObject[]` | `(empty)` |
| Active When Off | `activeWhenOff` | `GameObject[]` | `(empty)` |
| On Clicked | `OnClicked` | `UnityEvent` | `(empty)` |
| On Press Started | `OnPressStarted` | `UnityEvent` | `(empty)` |
| On Press Cancelled | `OnPressCancelled` | `UnityEvent` | `(empty)` |
| On Toggle On | `OnToggleOn` | `UnityEvent` | `(empty)` |
| On Toggle Off | `OnToggleOff` | `UnityEvent` | `(empty)` |
| On Changed | `OnChanged` | `UnityEvent<bool>` | `(empty)` |

<a id="ref-interactive-hinge"></a>

##### InteractiveHinge

| Inspector | Field | Type | Default |
|---|---|---|---|
| Axis | `axis` | `HingeAxis` | `HingeAxis.Y` |
| Min Angle | `minAngle` | `float` | `0f` |
| Max Angle | `maxAngle` | `float` | `90f` |
| Endless | `endless` | `bool` |  |
| Closed Angle | `closedAngle` | `float` | `0f` |
| Snap To Closed | `snapToClosed` | `bool` | `true` |
| Open Threshold | `openThreshold` | `float` | `5f` |
| Locked | `locked` | `bool` |  |
| Operated By | `operatedBy` | `HingeOperation` | `HingeOperation.Grab` |
| Open Close Button | `openCloseButton` | `InteractiveButton` |  |
| Swing Speed | `swingSpeed` | `float` | `90f` |
| Return On Release | `returnOnRelease` | `bool` |  |
| Momentum | `momentum` | `bool` | `true` |
| Save With Session | `saveWithSession` | `bool` | `true` |
| Target | `target` | `GameObject` |  |
| Voice Zone When Open | `voiceZoneWhenOpen` | `VoiceZone` |  |
| Voice Zone When Closed | `voiceZoneWhenClosed` | `VoiceZone` |  |
| On Opened | `OnOpened` | `UnityEvent` | `(empty)` |
| On Closed | `OnClosed` | `UnityEvent` | `(empty)` |
| On Open Changed | `OnOpenChanged` | `UnityEvent<bool>` | `(empty)` |
| On Angle Changed | `OnAngleChanged` | `AngleEvent` | `(empty)` |
| On Local Grabbed | `OnLocalGrabbed` | `UnityEvent` | `(empty)` |
| On Local Released | `OnLocalReleased` | `UnityEvent` | `(empty)` |
| On Local Cancelled | `OnLocalCancelled` | `UnityEvent` | `(empty)` |

<a id="ref-interactive-slide"></a>

##### InteractiveSlide

| Inspector | Field | Type | Default |
|---|---|---|---|
| Axis | `axis` | `SlideAxis` | `SlideAxis.Z` |
| Min Position | `minPosition` | `float` | `0f` |
| Max Position | `maxPosition` | `float` | `0.3f` |
| Target | `target` | `GameObject` |  |
| Grab Colliders | `grabColliders` | `Collider[]` | `(empty)` |
| Locked | `locked` | `bool` |  |
| Keep Grab When Moved | `keepGrabWhenMoved` | `bool` |  |
| Move Speed | `moveSpeed` | `float` | `0.25f` |
| Save With Session | `saveWithSession` | `bool` | `true` |
| On Position Changed | `OnPositionChanged` | `UnityEvent<float>` | `(empty)` |
| On Normalized Changed | `OnNormalizedChanged` | `UnityEvent<float>` | `(empty)` |
| On At Min Changed | `OnAtMinChanged` | `UnityEvent<bool>` | `(empty)` |
| On At Max Changed | `OnAtMaxChanged` | `UnityEvent<bool>` | `(empty)` |
| On Local Grabbed | `OnLocalGrabbed` | `UnityEvent` | `(empty)` |
| On Local Released | `OnLocalReleased` | `UnityEvent` | `(empty)` |
| On Local Cancelled | `OnLocalCancelled` | `UnityEvent` | `(empty)` |

<a id="ref-motion-path-display"></a>

##### MotionPathDisplay

| Inspector | Field | Type | Default |
|---|---|---|---|
| Recorder | `recorder` | `MotionRecorder` |  |
| Show | `show` | `MotionPathShow` | `MotionPathShow.Last` |
| Show While Recording | `showWhileRecording` | `bool` |  |
| Fade Older Paths | `fadeOlderPaths` | `bool` | `true` |
| Anchor | `anchor` | `Transform` |  |
| Head Color | `headColor` | `Color` | `new Color(0.2f, 0.85f, 1f)` |
| Left Hand Color | `leftHandColor` | `Color` | `new Color(1f, 0.55f, 0.1f)` |
| Right Hand Color | `rightHandColor` | `Color` | `new Color(0.95f, 0.25f, 0.85f)` |
| Line Width | `lineWidth` | `float` | `0.006f` |
| Line Material | `lineMaterial` | `Material` |  |
| Start And End Markers | `startAndEndMarkers` | `bool` | `true` |
| On Shown Count Changed | `OnShownCountChanged` | `UnityEvent<int>` | `(empty)` |
| On Shown Record Changed | `OnShownRecordChanged` | `UnityEvent<int>` | `(empty)` |

<a id="ref-motion-recorder"></a>

##### MotionRecorder

| Inspector | Field | Type | Default |
|---|---|---|---|
| Record Store | `recordStore` | `RecordStore` |  |
| Head | `head` | `bool` | `true` |
| Left Hand | `leftHand` | `bool` | `true` |
| Right Hand | `rightHand` | `bool` | `true` |
| Record Head Rotation | `recordHeadRotation` | `bool` | `true` |
| Sample Rate | `sampleRate` | `int` | `20` |
| Simplify Mm | `simplifyMm` | `float` | `5f` |
| Max Seconds | `maxSeconds` | `float` | `300f` |
| Keep Paths | `keepPaths` | `int` | `5` |
| On Recording Started | `OnRecordingStarted` | `UnityEvent` | `(empty)` |
| On Recording Stopped | `OnRecordingStopped` | `UnityEvent` | `(empty)` |
| On Limit Reached | `OnLimitReached` | `UnityEvent` | `(empty)` |
| On No Hand Source | `OnNoHandSource` | `UnityEvent` | `(empty)` |
| On Path Count Changed | `OnPathCountChanged` | `UnityEvent<int>` | `(empty)` |

<a id="ref-music-speaker-group"></a>

##### MusicSpeakerGroup

| Inspector | Field | Type | Default |
|---|---|---|---|
| Speakers | `speakers` | `MusicSpeakerSpawner[]` | `(empty)` |
| Fade Seconds | `fadeSeconds` | `float` | `1f` |

<a id="ref-music-speaker-spawner"></a>

##### MusicSpeakerSpawner

| Inspector | Field | Type | Default |
|---|---|---|---|
| Is Directional | `isDirectional` | `bool` | `false` |
| Behind Distance | `behindDistance` | `float` | `0` |
| Forward Distance | `forwardDistance` | `float` | `4.8f` |
| Is Visible | `isVisible` | `bool` | `true` |
| Probe Pivot | `probePivot` | `Transform` |  |
| Range | `range` | `float` | `0f` |
| Start Level | `startLevel` | `float` | `1f` |
| Start Muted | `startMuted` | `bool` | `false` |
| Station | `station` | `ToolSpawnerBase` |  |

<a id="ref-player-badge"></a>

##### PlayerBadge

| Inspector | Field | Type | Default |
|---|---|---|---|
| Badge Name | `badgeName` | `string` | `"badge"` |
| Group | `group` | `string` | `""` |
| Max Holders | `maxHolders` | `int` | `0` |
| On Local Gained | `OnLocalGained` | `UnityEvent` | `(empty)` |
| On Local Lost | `OnLocalLost` | `UnityEvent` | `(empty)` |
| On Local Denied | `OnLocalDenied` | `UnityEvent` | `(empty)` |
| On Holder Count Changed | `OnHolderCountChanged` | `UnityEvent<int>` | `(empty)` |
| On Anyone Holds | `OnAnyoneHolds` | `UnityEvent` | `(empty)` |
| On Nobody Holds | `OnNobodyHolds` | `UnityEvent` | `(empty)` |
| On Full | `OnFull` | `UnityEvent` | `(empty)` |
| On Not Full | `OnNotFull` | `UnityEvent` | `(empty)` |
| On Holder Names Changed | `OnHolderNamesChanged` | `UnityEvent<string>` | `(empty)` |

<a id="ref-position-axis"></a>

##### PositionAxis

| Inspector | Field | Type | Default |
|---|---|---|---|
| Value At Start | `valueAtStart` | `float` | `0f` |
| Value At End | `valueAtEnd` | `float` | `1f` |
| Curve | `curve` | `PositionCurve` | `PositionCurve.Linear` |
| Dead Zone | `deadZone` | `float` | `0f` |
| On Exit | `onExit` | `PositionExit` | `PositionExit.Hold` |
| Rest Value | `restValue` | `float` | `0f` |

<a id="ref-position-value"></a>

##### PositionValue

| Inspector | Field | Type | Default |
|---|---|---|---|
| Shape | `shape` | `PositionShape` | `PositionShape.Box` |
| Center | `center` | `Vector3` | `Vector3.zero` |
| Size | `size` | `Vector3` | `new Vector3(0.5f, 0.5f, 0.5f)` |
| Distance To | `distanceTo` | `PositionDistanceTo` | `PositionDistanceTo.Point` |
| Line Length | `lineLength` | `float` | `0.5f` |
| Min Distance | `minDistance` | `float` | `0.05f` |
| Max Distance | `maxDistance` | `float` | `0.6f` |
| Source | `source` | `PositionSource` | `PositionSource.Person` |
| Anchor | `anchor` | `PlayerAnchor` | `PlayerAnchor.HandRight` |
| Who | `who` | `PositionWho` | `PositionWho.WhoeverIsInside` |
| Target | `target` | `Transform` |  |
| Offset | `offset` | `Vector3` | `Vector3.zero` |
| X | `x` | `PositionAxis` | `(empty)` |
| Y | `y` | `PositionAxis` | `(empty)` |
| Z | `z` | `PositionAxis` | `(empty)` |
| Distance | `distance` | `PositionAxis` | `(empty)` |
| Smooth Seconds | `smoothSeconds` | `float` | `0.05f` |
| Round Digits | `roundDigits` | `int` | `3` |
| On X Changed | `OnXChanged` | `UnityEvent<float>` | `(empty)` |
| On Y Changed | `OnYChanged` | `UnityEvent<float>` | `(empty)` |
| On Z Changed | `OnZChanged` | `UnityEvent<float>` | `(empty)` |
| On Distance Changed | `OnDistanceChanged` | `UnityEvent<float>` | `(empty)` |
| On Entered | `OnEntered` | `UnityEvent` | `(empty)` |
| On Exited | `OnExited` | `UnityEvent` | `(empty)` |

<a id="ref-presence-zone"></a>

##### PresenceZone

| Inspector | Field | Type | Default |
|---|---|---|---|
| Min Dwell Seconds | `minDwellSeconds` | `float` | `1f` |
| Required Count | `requiredCount` | `int` | `1` |
| On Count Changed | `OnCountChanged` | `UnityEvent<int>` | `(empty)` |
| On Count Reached | `OnCountReached` | `UnityEvent` | `(empty)` |
| On Count Dropped | `OnCountDropped` | `UnityEvent` | `(empty)` |
| On First Entered | `OnFirstEntered` | `UnityEvent` | `(empty)` |
| On All Left | `OnAllLeft` | `UnityEvent` | `(empty)` |
| On Local Entered | `OnLocalEntered` | `UnityEvent` | `(empty)` |
| On Local Exited | `OnLocalExited` | `UnityEvent` | `(empty)` |

<a id="ref-record-computed-value"></a>

##### RecordComputedValue

| Inspector | Field | Type | Default |
|---|---|---|---|
| Key | `key` | `string` | `""` |
| Expression | `expression` | `string` | `""` |

<a id="ref-record-query"></a>

##### RecordQuery

| Inspector | Field | Type | Default |
|---|---|---|---|
| Aggregate | `aggregate` | `RecordAggregate` | `RecordAggregate.Last` |
| Field | `field` | `RecordField` | `RecordField.Value` |
| Key | `key` | `string` | `""` |
| Who | `who` | `RecordWho` | `RecordWho.Everyone` |
| Rounds | `rounds` | `RecordTableRounds` | `RecordTableRounds.All` |
| Completed Only | `completedOnly` | `bool` | `true` |
| Use Empty Value | `useEmptyValue` | `bool` |  |
| Empty Value | `emptyValue` | `float` |  |

<a id="ref-record-store"></a>

##### RecordStore

| Inspector | Field | Type | Default |
|---|---|---|---|
| Max Records | `maxRecords` | `int` | `5` |
| Concurrent Attempts | `concurrentAttempts` | `RecordStoreConcurrency` | `RecordStoreConcurrency.OneAtATime` |
| Save With Session | `saveWithSession` | `bool` | `true` |
| Required Badge | `requiredBadge` | `PlayerBadge` |  |
| Record At Complete | `recordAtComplete` | `SyncedValue[]` |  |
| Computed At Complete | `computedAtComplete` | `RecordComputedValue[]` | `(empty)` |
| Schema Version | `schemaVersion` | `int` | `1` |
| On Record Count Changed | `OnRecordCountChanged` | `UnityEvent<int>` | `(empty)` |
| On Attempt Running | `OnAttemptRunning` | `UnityEvent` | `(empty)` |
| On No Attempt Running | `OnNoAttemptRunning` | `UnityEvent` | `(empty)` |
| On Last Duration Changed | `OnLastDurationChanged` | `UnityEvent<float>` | `(empty)` |
| On Full | `OnFull` | `UnityEvent` | `(empty)` |
| On Not Full | `OnNotFull` | `UnityEvent` | `(empty)` |
| On Round Changed | `OnRoundChanged` | `UnityEvent<int>` | `(empty)` |
| On Attempt Started | `OnAttemptStarted` | `UnityEvent` | `(empty)` |
| On Attempt Completed | `OnAttemptCompleted` | `UnityEvent` | `(empty)` |
| On Attempt Aborted | `OnAttemptAborted` | `UnityEvent` | `(empty)` |
| On Marked | `OnMarked` | `UnityEvent<string>` | `(empty)` |
| On Begin Denied | `OnBeginDenied` | `UnityEvent` | `(empty)` |
| On Change Denied | `OnChangeDenied` | `UnityEvent<string>` | `(empty)` |
| On Compute Failed | `OnComputeFailed` | `UnityEvent<string>` | `(empty)` |
| On Local Attempt Started | `OnLocalAttemptStarted` | `UnityEvent` | `(empty)` |
| On Local Attempt Completed | `OnLocalAttemptCompleted` | `UnityEvent` | `(empty)` |
| On Local Attempt Aborted | `OnLocalAttemptAborted` | `UnityEvent` | `(empty)` |

<a id="ref-record-table"></a>

##### RecordTable

| Inspector | Field | Type | Default |
|---|---|---|---|
| Record Store | `recordStore` | `RecordStore` |  |
| Columns | `columns` | `RecordTableColumn[]` | `{ show = RecordTableColumnKind.Attempt }, { show = RecordTableColumnKind.Duration } (2 entries)` |
| Sort | `sort` | `RecordTableSort` | `RecordTableSort.NewestFirst` |
| Sort Key | `sortKey` | `string` | `""` |
| Completed Only | `completedOnly` | `bool` |  |
| Rows | `rows` | `RecordTableRows` | `RecordTableRows.All` |
| Rounds | `rounds` | `RecordTableRounds` | `RecordTableRounds.All` |
| Mine Row Prefix | `mineRowPrefix` | `string` | `""` |
| Mine Row Suffix | `mineRowSuffix` | `string` | `""` |
| Show My Row When Cut | `showMyRowWhenCut` | `bool` |  |
| Max Rows | `maxRows` | `int` | `10` |
| Time Format | `timeFormat` | `TimerDisplayFormat` | `TimerDisplayFormat.MinutesSecondsTenths` |
| Person | `person` | `RecordTablePerson` | `RecordTablePerson.YouOnly` |
| You Text | `youText` | `string` | `"You"` |
| Separator | `separator` | `string` | `"   "` |
| Empty Cell | `emptyCell` | `string` | `"-"` |
| Completed Text | `completedText` | `string` | `"done"` |
| Aborted Text | `abortedText` | `string` | `"aborted"` |
| No Rows Text | `noRowsText` | `string` | `""` |
| On Text Changed | `OnTextChanged` | `UnityEvent<string>` | `(empty)` |
| On Row Count Changed | `OnRowCountChanged` | `UnityEvent<int>` | `(empty)` |
| On Row Text Changed | `OnRowTextChanged` | `UnityEvent<string>[]` | `(empty)` |

<a id="ref-record-table-column"></a>

##### RecordTableColumn

| Inspector | Field | Type | Default |
|---|---|---|---|
| Show | `show` | `RecordTableColumnKind` | `RecordTableColumnKind.Duration` |
| Key | `key` | `string` | `""` |
| Header | `header` | `string` | `""` |
| Format | `format` | `string` | `""` |
| Position | `position` | `float` |  |

<a id="ref-reset-area"></a>

##### ResetArea

| Inspector | Field | Type | Default |
|---|---|---|---|
| Ordered Reset | `orderedReset` | `bool` |  |
| Settle Seconds | `settleSeconds` | `float` | `1f` |
| Keep Record Stores | `keepRecordStores` | `bool` |  |
| Keep Player Badges | `keepPlayerBadges` | `bool` |  |
| On Reset | `OnReset` | `UnityEvent` | `(empty)` |

<a id="ref-ride-area"></a>

##### RideArea

| Inspector | Field | Type | Default |
|---|---|---|---|
| Motion | `motion` | `RideMotion` | `RideMotion.Stops` |
| Stops | `stops` | `RideStop[]` | `(empty)` |
| Start Stop | `startStop` | `int` |  |
| Speed | `speed` | `float` | `1f` |
| Acceleration | `acceleration` | `float` | `0.5f` |
| Departure Delay | `departureDelay` | `float` | `1f` |
| Remember Calls | `rememberCalls` | `bool` | `true` |
| Wait At Stop | `waitAtStop` | `float` | `3f` |
| Wrap Around | `wrapAround` | `bool` | `true` |
| Clip | `clip` | `AnimationClip` |  |
| Playback | `playback` | `RideClipPlayback` | `RideClipPlayback.Loop` |
| Play On Start | `playOnStart` | `bool` | `true` |
| Carry Rotation | `carryRotation` | `RideRotation` | `RideRotation.YawOnly` |
| Boarding Size | `boardingSize` | `Vector3` | `Vector3.zero` |
| Boarding Center | `boardingCenter` | `Vector3` | `Vector3.zero` |
| Networked | `networked` | `bool` | `true` |
| Save With Session | `saveWithSession` | `bool` | `true` |
| On Arrived | `OnArrived` | `UnityEvent` | `(empty)` |
| On Stop Reached | `OnStopReached` | `UnityEvent<int>` | `(empty)` |
| On Started | `OnStarted` | `UnityEvent` | `(empty)` |
| On Departed | `OnDeparted` | `UnityEvent` | `(empty)` |
| On Ride Finished | `OnRideFinished` | `UnityEvent` | `(empty)` |
| On Local Boarded | `OnLocalBoarded` | `UnityEvent` | `(empty)` |
| On Local Left | `OnLocalLeft` | `UnityEvent` | `(empty)` |

<a id="ref-ride-stop"></a>

##### RideStop

| Inspector | Field | Type | Default |
|---|---|---|---|
| Marker | `marker` | `Transform` |  |
| On Arrived | `OnArrived` | `UnityEvent` | `(empty)` |
| On Leaving | `OnLeaving` | `UnityEvent` | `(empty)` |

<a id="ref-role-visibility"></a>

##### RoleVisibility

| Inspector | Field | Type | Default |
|---|---|---|---|
| Visible For Roles | `visibleForRoles` | `UserRoleFlags` | `UserRoleFlags.all` |
| When Not Allowed | `whenNotAllowed` | `HideMode` | `HideMode.HideAndDisableColliders` |
| On Allowed | `OnAllowed` | `UnityEvent` | `(empty)` |
| On Not Allowed | `OnNotAllowed` | `UnityEvent` | `(empty)` |

<a id="ref-room-label"></a>

##### RoomLabel

| Inspector | Field | Type | Default |
|---|---|---|---|
| Room Id | `roomId` | `string` |  |
| Fallback Name | `fallbackName` | `string` |  |
| On Name Changed | `OnNameChanged` | `UnityEvent<string>` | `(empty)` |
| On Description Changed | `OnDescriptionChanged` | `UnityEvent<string>` | `(empty)` |
| On Label Text Changed | `OnLabelTextChanged` | `UnityEvent<string>` | `(empty)` |
| On Has Name Changed | `OnHasNameChanged` | `UnityEvent<bool>` | `(empty)` |

<a id="ref-scope-condition"></a>

##### ScopeCondition

| Inspector | Field | Type | Default |
|---|---|---|---|
| Kind | `kind` | `ScopeConditionKind` | `ScopeConditionKind.EventGateSatisfied` |
| Event Gate | `eventGate` | `EventGate` |  |
| Selector | `selector` | `SyncedSelector` |  |
| Option | `option` | `int` |  |
| Button | `button` | `InteractiveButton` |  |
| Sequence | `sequence` | `StepSequence` |  |
| Step | `step` | `int` |  |
| Or Later | `orLater` | `bool` |  |
| Invert | `invert` | `bool` |  |
| Reach | `reach` | `ScopeConditionReach` | `ScopeConditionReach.Shared` |

<a id="ref-selector-option"></a>

##### SelectorOption

| Inspector | Field | Type | Default |
|---|---|---|---|
| Label | `label` | `string` |  |
| Button | `button` | `InteractiveButton` |  |
| Active When Selected | `activeWhenSelected` | `GameObject[]` | `(empty)` |
| Include In Random | `includeInRandom` | `bool` | `true` |
| On Selected | `OnSelected` | `UnityEvent` | `(empty)` |
| On Deselected | `OnDeselected` | `UnityEvent` | `(empty)` |

<a id="ref-sequence-step"></a>

##### SequenceStep

| Inspector | Field | Type | Default |
|---|---|---|---|
| Name | `name` | `string` |  |
| Source | `source` | `EventGateSource` | `(empty)` |
| Id | `id` | `int` |  |

<a id="ref-snap-drop-zone-spawner"></a>

##### SnapDropZoneSpawner

| Inspector | Field | Type | Default |
|---|---|---|---|
| Size | `size` | `Vector3` | `new Vector3(0.3f, 0.3f, 0.3f)` |
| Allowed Tags | `allowedTags` | `string[]` | `(empty)` |
| Excluded Tags | `excludedTags` | `string[]` | `(empty)` |
| Accept Wrong Parts | `acceptWrongParts` | `bool` | `false` |
| Snap Duration | `snapDuration` | `float` | `0f` |
| Snap Enabled | `snapEnabled` | `bool` | `true` |
| Report While Snap Off | `reportWhileSnapOff` | `bool` | `false` |
| Lock Snapped Object | `lockSnappedObject` | `bool` | `false` |
| Apply Rotation | `applyRotation` | `bool` | `true` |
| Snap Placed Model At Origin | `snapPlacedModelAtOrigin` | `bool` | `true` |
| Push Out Refused Parts | `pushOutRefusedParts` | `bool` | `false` |
| Carry Snapped Object | `carrySnappedObject` | `bool` | `false` |
| Trigger Offset | `triggerOffset` | `Vector3` | `Vector3.zero` |
| Start Snapped | `startSnapped` | `GrabbableSpawner` |  |
| Highlight Prefab | `highlightPrefab` | `GameObject` |  |
| Highlight Color | `highlightColor` | `Color` | `Color.clear` |
| Always Show Highlight | `alwaysShowHighlight` | `bool` | `false` |
| On Snapped | `OnSnapped` | `UnityEvent` | `(empty)` |
| On Unsnapped | `OnUnsnapped` | `UnityEvent` | `(empty)` |
| On Snapped Wrong | `OnSnappedWrong` | `UnityEvent` | `(empty)` |
| On Object Entered | `OnObjectEntered` | `UnityEvent` | `(empty)` |
| On Object Exited | `OnObjectExited` | `UnityEvent` | `(empty)` |
| On Wrong Object Entered | `OnWrongObjectEntered` | `UnityEvent` | `(empty)` |
| On Wrong Object Released | `OnWrongObjectReleased` | `UnityEvent` | `(empty)` |

<a id="ref-snap-zone-group"></a>

##### SnapZoneGroup

| Inspector | Field | Type | Default |
|---|---|---|---|
| Zones | `zones` | `SnapDropZoneSpawner[]` | `(empty)` |
| Required Count | `requiredCount` | `int` | `0` |
| On Count Changed | `OnCountChanged` | `UnityEvent<int>` | `(empty)` |
| On All Occupied | `OnAllOccupied` | `UnityEvent` | `(empty)` |
| On Not All Occupied | `OnNotAllOccupied` | `UnityEvent` | `(empty)` |
| On Required Reached | `OnRequiredReached` | `UnityEvent` | `(empty)` |
| On Required Lost | `OnRequiredLost` | `UnityEvent` | `(empty)` |

<a id="ref-sound-group"></a>

##### SoundGroup

| Inspector | Field | Type | Default |
|---|---|---|---|
| Sources | `sources` | `AudioSource[]` | `(empty)` |
| Category | `category` | `SoundCategory` | `SoundCategory.Ambience` |
| Start Level | `startLevel` | `float` | `1f` |
| Fade Seconds | `fadeSeconds` | `float` | `1f` |
| Pause When Silent | `pauseWhenSilent` | `bool` | `true` |

<a id="ref-sound-group-level"></a>

##### SoundGroupLevel

| Inspector | Field | Type | Default |
|---|---|---|---|
| Group | `group` | `SoundGroup` |  |
| Level | `level` | `float` | `0.3f` |

<a id="ref-sound-zone"></a>

##### SoundZone

| Inspector | Field | Type | Default |
|---|---|---|---|
| Group Levels | `groupLevels` | `SoundGroupLevel[]` | `(empty)` |
| Priority | `priority` | `int` |  |
| Fade Seconds | `fadeSeconds` | `float` | `1.5f` |
| Shape Tag | `shapeTag` | `string` |  |
| Start Active | `startActive` | `bool` | `true` |

<a id="ref-speak-aloud-zone"></a>

##### SpeakAloudZone

| Inspector | Field | Type | Default |
|---|---|---|---|
| Hearing Distance | `hearingDistance` | `float` | `500f` |
| Unmute On Enter | `unmuteOnEnter` | `bool` | `true` |
| Mute On Exit | `muteOnExit` | `bool` |  |

<a id="ref-step-sequence"></a>

##### StepSequence

| Inspector | Field | Type | Default |
|---|---|---|---|
| Steps | `steps` | `SequenceStep[]` | `{ name = "Step 1", id = 0 }, { name = "Step 2", id = 1 }, { name = "Step 3", id = 2 } (3 entries)` |
| On Wrong Step | `onWrongStep` | `WrongStepAction` | `WrongStepAction.CountOnly` |
| Regression | `regression` | `bool` | `true` |
| Fire Once | `fireOnce` | `bool` |  |
| Networked | `networked` | `bool` | `true` |
| Save With Session | `saveWithSession` | `bool` | `true` |
| On Step Reached | `OnStepReached` | `UnityEvent<int>` | `(empty)` |
| On Progress Changed | `OnProgressChanged` | `UnityEvent<float>` | `(empty)` |
| On Error Count Changed | `OnErrorCountChanged` | `UnityEvent<int>` | `(empty)` |
| On Completed | `OnCompleted` | `UnityEvent` | `(empty)` |
| On Uncompleted | `OnUncompleted` | `UnityEvent` | `(empty)` |
| On Wrong Step | `OnWrongStep` | `UnityEvent<int>` | `(empty)` |
| On Regressed | `OnRegressed` | `UnityEvent<int>` | `(empty)` |

<a id="ref-synced-animator"></a>

##### SyncedAnimator

| Inspector | Field | Type | Default |
|---|---|---|---|
| Animator | `animator` | `Animator` |  |
| Parameters | `parameters` | `string[]` | `(empty)` |
| Sync Layer Weights | `syncLayerWeights` | `bool` |  |
| Save With Session | `saveWithSession` | `bool` | `true` |

<a id="ref-synced-delay"></a>

##### SyncedDelay

| Inspector | Field | Type | Default |
|---|---|---|---|
| Seconds | `seconds` | `float` | `3f` |
| Auto Start | `autoStart` | `bool` |  |
| Networked | `networked` | `bool` | `true` |
| On Started | `OnStarted` | `UnityEvent` | `(empty)` |
| On Elapsed | `OnElapsed` | `UnityEvent` | `(empty)` |
| On Waiting Changed | `OnWaitingChanged` | `UnityEvent<bool>` | `(empty)` |

<a id="ref-synced-mover"></a>

##### SyncedMover

| Inspector | Field | Type | Default |
|---|---|---|---|
| Target | `target` | `Transform` |  |
| Destination | `destination` | `Transform` |  |
| Position Offset | `positionOffset` | `Vector3` |  |
| Rotation Offset | `rotationOffset` | `Vector3` |  |
| Scale Factor | `scaleFactor` | `Vector3` | `Vector3.one` |
| Duration | `duration` | `float` | `0.5f` |
| Easing | `easing` | `MoverEasing` | `MoverEasing.EaseOut` |
| Start At Destination | `startAtDestination` | `bool` |  |
| Networked | `networked` | `bool` | `true` |
| Save With Session | `saveWithSession` | `bool` | `true` |
| On Reached Destination | `OnReachedDestination` | `UnityEvent` | `(empty)` |
| On Reached Rest | `OnReachedRest` | `UnityEvent` | `(empty)` |
| On At Destination Changed | `OnAtDestinationChanged` | `UnityEvent<bool>` | `(empty)` |

<a id="ref-synced-selector"></a>

##### SyncedSelector

| Inspector | Field | Type | Default |
|---|---|---|---|
| Options | `options` | `SelectorOption[]` | `(empty)` |
| Start Selection | `startSelection` | `int` |  |
| Press Again To Deselect | `pressAgainToDeselect` | `bool` |  |
| Networked | `networked` | `bool` | `true` |
| Save With Session | `saveWithSession` | `bool` | `true` |
| Min Interval | `minInterval` | `float` |  |
| On Selection Changed | `OnSelectionChanged` | `UnityEvent<int>` | `(empty)` |

<a id="ref-synced-timer"></a>

##### SyncedTimer

| Inspector | Field | Type | Default |
|---|---|---|---|
| Mode | `mode` | `SyncedTimerMode` | `SyncedTimerMode.Countdown` |
| Duration | `duration` | `float` | `60f` |
| Auto Start | `autoStart` | `bool` |  |
| Auto Reset | `autoReset` | `bool` |  |
| Networked | `networked` | `bool` | `true` |
| Save With Session | `saveWithSession` | `bool` | `true` |
| On Started | `OnStarted` | `UnityEvent` | `(empty)` |
| On Completed | `OnCompleted` | `UnityEvent` | `(empty)` |
| On Elapsed Changed | `OnElapsedChanged` | `UnityEvent<float>` | `(empty)` |
| On Remaining Changed | `OnRemainingChanged` | `UnityEvent<float>` | `(empty)` |
| On Progress Changed | `OnProgressChanged` | `UnityEvent<float>` | `(empty)` |
| On State Changed | `OnStateChanged` | `UnityEvent<int>` | `(empty)` |
| On Done | `OnDone` | `UnityEvent` | `(empty)` |
| On Not Done | `OnNotDone` | `UnityEvent` | `(empty)` |
| On Paused Changed | `OnPausedChanged` | `UnityEvent<bool>` | `(empty)` |

<a id="ref-synced-value"></a>

##### SyncedValue

| Inspector | Field | Type | Default |
|---|---|---|---|
| Start Value | `startValue` | `float` | `0f` |
| Min | `min` | `float` | `0f` |
| Max | `max` | `float` | `1f` |
| Step | `step` | `float` | `1f` |
| Integer | `integer` | `bool` |  |
| Networked | `networked` | `bool` | `true` |
| Save With Session | `saveWithSession` | `bool` | `true` |
| Smooth Seconds | `smoothSeconds` | `float` | `0f` |
| On Value Changed | `OnValueChanged` | `UnityEvent<float>` | `(empty)` |
| On Normalized Changed | `OnNormalizedChanged` | `UnityEvent<float>` | `(empty)` |
| On Integer Changed | `OnIntegerChanged` | `UnityEvent<int>` | `(empty)` |
| On Reached Max | `OnReachedMax` | `UnityEvent` | `(empty)` |
| On Left Max | `OnLeftMax` | `UnityEvent` | `(empty)` |
| On Reached Min | `OnReachedMin` | `UnityEvent` | `(empty)` |
| On Left Min | `OnLeftMin` | `UnityEvent` | `(empty)` |

<a id="ref-sync-status"></a>

##### SyncStatus

| Inspector | Field | Type | Default |
|---|---|---|---|
| On Problems Changed | `OnProblemsChanged` | `UnityEvent<string>` | `(empty)` |
| On Shared | `OnShared` | `UnityEvent` | `(empty)` |
| On Not Shared | `OnNotShared` | `UnityEvent` | `(empty)` |
| On Saved | `OnSaved` | `UnityEvent` | `(empty)` |
| On Not Saved | `OnNotSaved` | `UnityEvent` | `(empty)` |

<a id="ref-teleport-destination-spawner"></a>

##### TeleportDestinationSpawner

| Inspector | Field | Type | Default |
|---|---|---|---|
| Teleport Destination | `teleportDestination` | `Transform` |  |
| Teleport Collider | `teleportCollider` | `Transform` |  |
| Teleport Visual | `teleportVisual` | `Transform` |  |
| Adjust To Seated | `adjustToSeated` | `bool` |  |

<a id="ref-timer-display"></a>

##### TimerDisplay

| Inspector | Field | Type | Default |
|---|---|---|---|
| Timer | `timer` | `SyncedTimer` |  |
| Show | `show` | `TimerDisplayValue` | `TimerDisplayValue.Elapsed` |
| Format | `format` | `TimerDisplayFormat` | `TimerDisplayFormat.MinutesSeconds` |
| Prefix | `prefix` | `string` | `""` |
| Suffix | `suffix` | `string` | `""` |
| On Text Changed | `OnTextChanged` | `UnityEvent<string>` | `(empty)` |

<a id="ref-tool-box-spawner"></a>

##### ToolBoxSpawner

| Inspector | Field | Type | Default |
|---|---|---|---|
| Add Media Spawner | `addMediaSpawner` | `bool` |  |
| Probe Pivot | `probePivot` | `Transform` |  |

<a id="ref-tool-selector-spawner"></a>

##### ToolSelectorSpawner

| Inspector | Field | Type | Default |
|---|---|---|---|
| Id | `id` | `string` |  |
| Selector Offset | `selectorOffset` | `Vector3` |  |
| Probe Pivot | `probePivot` | `Transform` |  |
| Override Tool Config | `overrideToolConfig` | `bool` | `false` |
| Tool List | `toolList` | `Tool[]` | `{ toolType = ToolEnum.Canvas }, { toolType = ToolEnum.Blox }, { toolType = ToolEnum.Display }, ... (21 entries)` |

<a id="ref-tool-selector-spawner-tool"></a>

##### ToolSelectorSpawner.Tool

| Inspector | Field | Type | Default |
|---|---|---|---|
| Tool Type | `toolType` | `ToolEnum` |  |
| Is Active | `isActive` | `bool` |  |

<a id="ref-tool-vibration"></a>

##### ToolVibration

| Inspector | Field | Type | Default |
|---|---|---|---|
| Tool | `tool` | `GameObject` |  |
| While Using | `whileUsing` | `bool` | `true` |
| Only While Running | `onlyWhileRunning` | `HoldAction` |  |
| Start Active | `startActive` | `bool` | `true` |
| Strength | `strength` | `float` | `0.5f` |
| Pulse Interval | `pulseInterval` | `float` | `0.08f` |

<a id="ref-value-display"></a>

##### ValueDisplay

| Inspector | Field | Type | Default |
|---|---|---|---|
| Value | `value` | `SyncedValue` |  |
| Format | `format` | `string` | `"0"` |
| Prefix | `prefix` | `string` | `""` |
| Suffix | `suffix` | `string` | `""` |
| Normalized | `normalized` | `bool` |  |
| On Text Changed | `OnTextChanged` | `UnityEvent<string>` | `(empty)` |

<a id="ref-value-formula"></a>

##### ValueFormula

| Inspector | Field | Type | Default |
|---|---|---|---|
| Expression | `expression` | `string` | `""` |
| Variables | `variables` | `FormulaVariable[]` | `(empty)` |
| Mode | `mode` | `ValueFormulaMode` | `ValueFormulaMode.Continuous` |
| Target | `target` | `Component` |  |
| Round Digits | `roundDigits` | `int` | `2` |
| Clamp | `clamp` | `bool` |  |
| Clamp Min | `clampMin` | `double` | `0d` |
| Clamp Max | `clampMax` | `double` | `100d` |
| Compare Tolerance | `compareTolerance` | `double` | `FormulaDefaults.CompareTolerance` |
| On Error Value | `onErrorValue` | `float` | `0f` |
| Format | `format` | `string` | `"0.0"` |
| Prefix | `prefix` | `string` | `""` |
| Suffix | `suffix` | `string` | `""` |
| On Value Changed | `OnValueChanged` | `UnityEvent<float>` | `(empty)` |
| On Integer Changed | `OnIntegerChanged` | `UnityEvent<int>` | `(empty)` |
| On Text Changed | `OnTextChanged` | `UnityEvent<string>` | `(empty)` |
| On Error | `OnError` | `UnityEvent<string>` | `(empty)` |
| On Error Cleared | `OnErrorCleared` | `UnityEvent` | `(empty)` |

<a id="ref-voice-zone"></a>

##### VoiceZone

| Inspector | Field | Type | Default |
|---|---|---|---|
| Size | `size` | `Vector3` | `new Vector3(5f, 3f, 5f)` |
| Center | `center` | `Vector3` | `new Vector3(0f, 1.5f, 0f)` |
| Voice Group | `voiceGroup` | `string` |  |
| Start Active | `startActive` | `bool` | `true` |
| Priority | `priority` | `VoicePriority` | `VoicePriority.Medium` |
| Private Room | `privateRoom` | `bool` |  |
| Voice Levels | `voiceLevels` | `VoiceLevels` | `VoiceLevels.WholeLocation \| VoiceLevels.FloorsOrAreas \| VoiceLevels.Sectors` |

<a id="ref-vote"></a>

##### Vote

| Inspector | Field | Type | Default |
|---|---|---|---|
| Options | `options` | `VoteOption[]` | `{ name = "Yes" }, { name = "No" } (2 entries)` |
| Change Vote | `changeVote` | `bool` | `true` |
| Close When | `closeWhen` | `VoteCloseWhen` | `VoteCloseWhen.Manual` |
| Required Votes | `requiredVotes` | `int` | `1` |
| Badge | `badge` | `PlayerBadge` |  |
| Secret | `secret` | `bool` |  |
| Correct Option | `correctOption` | `int` | `-1` |
| Keep When Left | `keepWhenLeft` | `bool` | `true` |
| Save With Session | `saveWithSession` | `bool` |  |
| On My Vote Changed | `OnMyVoteChanged` | `UnityEvent<int>` | `(empty)` |
| On My Vote Correct | `OnMyVoteCorrect` | `UnityEvent` | `(empty)` |
| On My Vote Wrong | `OnMyVoteWrong` | `UnityEvent` | `(empty)` |
| On My Vote Undecided | `OnMyVoteUndecided` | `UnityEvent` | `(empty)` |
| On Total Votes Changed | `OnTotalVotesChanged` | `UnityEvent<int>` | `(empty)` |
| On Leader Changed | `OnLeaderChanged` | `UnityEvent<int>` | `(empty)` |
| On Vote Open | `OnVoteOpen` | `UnityEvent` | `(empty)` |
| On Vote Closed | `OnVoteClosed` | `UnityEvent` | `(empty)` |
| On Correct Count Changed | `OnCorrectCountChanged` | `UnityEvent<int>` | `(empty)` |

<a id="ref-vote-option"></a>

##### VoteOption

| Inspector | Field | Type | Default |
|---|---|---|---|
| Name | `name` | `string` | `""` |
| On Count Changed | `OnCountChanged` | `UnityEvent<int>` | `(empty)` |
| On Leading | `OnLeading` | `UnityEvent` | `(empty)` |
| On Not Leading | `OnNotLeading` | `UnityEvent` | `(empty)` |

<a id="ref-workspace-poster-spawner"></a>

##### WorkspacePosterSpawner

| Inspector | Field | Type | Default |
|---|---|---|---|
| Size | `size` | `Vector2` | `new Vector2(1.35f,1f)` |

**Enums** (stored as the number):

| Enum | Values |
|---|---|
| `AttachApplyTo` | `Everyone = 0`, `OthersOnly = 1`, `OnlyMe = 2` |
| `BadgeAudience` | `Holders = 0`, `EveryoneElse = 1` |
| `BotAutoplay` | `None = 0`, `PresenceZone = 1` |
| `BotBodyKind` | `Infobot = 0`, `Custom = 1` |
| `BotMood` | `Neutral = 0`, `Friendly = 1`, `Sad = 2`, `Annoyed = 3`, `Excited = 4` |
| `BotPlayOrder` | `Single = 0`, `Sequence = 1` |
| `BotSource` | `Inline = 0`, `Backend = 1` |
| `BotTranslate` | `None = 0`, `WorkspaceLanguage = 1`, `Fixed = 2` |
| `BotVoiceGender` | `Female = 0`, `Male = 1` |
| `EventGateMode` | `AllOf = 0`, `AnyOf = 1`, `AtLeast = 2` |
| `EventGateSourceState` | `None = 0`, `SnapZoneOccupied = 1`, `SnapGroupAllOccupied = 2`, `SnapGroupRequiredReached = 3`, `ButtonOn = 4`, `SelectorAtOption = 5`, `ValueAtLeast = 6`, `ValueAtMost = 7`, `BadgeHeldByMe = 8`, `BadgeHeldByAnyone = 9`, `ZoneCountAtLeast = 10`, `ZoneLocalInside = 11`, `AttemptRunning = 12`, `GrabHeldByAnyone = 13`, `GrabHeldByMe = 14`, `HingeOpen = 15`, `TimerCompleted = 16`, `TimerRunning = 17`, `SequenceAtStep = 19`, `SequenceCompleted = 20`, `MyAttemptRunning = 21`, `GroupAverageAtLeast = 22`, `GroupSumAtLeast = 23`, `GroupCountAtLeast = 24`, `GroupCountAtThresholdAtLeast = 25`, `GroupAllAtThreshold = 26`, `GroupMineAtLeast = 27`, `GroupMineCounted = 28`, `HitCountAtLeast = 30`, `FormulaAtLeast = 31`, `FormulaAtMost = 32`, `RankingLeaderIs = 35`, `RankingTopAtLeast = 36`, `SnapZoneWrong = 37`, `HoldDone = 38`, `HoldRunning = 39`, `RideAtStop = 40`, `RideMoving = 41`, `DelayWaiting = 42`, `VoteClosed = 43`, `VoteOptionLeads = 44`, `VoteMineCast = 45` |
| `FeedbackSound` | `None = 0`, `Chime = 1`, `Ding = 2`, `Coin = 3`, `Buzz = 4`, `Thud = 5`, `Click = 6` |
| `FormulaSourceMember` | `Unbound = 0`, `Constant = 1`, `SyncedValueValue = 2`, `SyncedValueNormalized = 3`, `SelectorIndex = 4`, `SlidePosition = 5`, `SlideNormalized = 6`, `HingeAngle = 7`, `HingeOpen = 8`, `TimerElapsed = 9`, `TimerRemaining = 10`, `TimerRunning = 11`, `ZoneCount = 12`, `ZoneLocalInside = 13`, `SnapGroupOccupiedCount = 14`, `SnapZoneOccupied = 15`, `BadgeHolderCount = 16`, `BadgeHeldByMe = 17`, `RecordCount = 18`, `RecordLastDuration = 19`, `GroupMine = 20`, `GroupSum = 21`, `GroupAverage = 22`, `GroupMin = 23`, `GroupMax = 24`, `GroupCount = 25`, `GroupCountAtThreshold = 26`, `SequenceStep = 27`, `SequenceErrors = 28`, `SequenceCompleted = 29`, `HitCount = 30`, `HitLastPart = 31`, `FormulaValue = 32`, `GateSatisfied = 33`, `ButtonOn = 34`, `GroupMineNormalized = 35`, `PositionX = 36`, `PositionY = 37`, `PositionZ = 38`, `PositionDistance = 39`, `RankingLeader = 40`, `RankingTie = 41`, `RankingTopValue = 42`, `RankingMargin = 43`, `RankingRowCount = 44`, `RankingTeamCount = 45`, `RankingTeamValue = 46`, `RankingTeamMembers = 47`, `RankingMyPlace = 48`, `RankingMyTeam = 49`, `RecordQuery = 50`, `RecordCurrentRound = 51`, `HoldDone = 52`, `HoldRunning = 53`, `HoldProgress = 54`, `RideMoving = 55`, `RideCurrentStop = 56`, `RideTargetStop = 57`, `DelayWaiting = 58`, `DelayRemaining = 59`, `PositionInside = 64`, `VoteTotal = 65`, `VoteLeader = 66`, `VoteMine = 67`, `VoteClosed = 68`, `VoteCorrectCount = 69`, `VoteOptionCount = 70` |
| `GrabbablePhysics` | `Off = 0`, `AfterFirstGrab = 1`, `Always = 2` |
| `GroupRankingMeasure` | `Sum = 0`, `Average = 1`, `Max = 2`, `Min = 3`, `Count = 4`, `CountAtThreshold = 5` |
| `GroupRankingOrder` | `BestFirst = 0`, `TeamOrder = 1` |
| `GroupRankingRows` | `Teams = 0`, `Persons = 1` |
| `GroupValueWhoCounts` | `WhoSetAValue = 0`, `EveryonePresent = 1` |
| `HideMode` | `HideAndDisableColliders = 0`, `DeactivateChildren = 1` |
| `HingeAxis` | `X = 0`, `Y = 1`, `Z = 2` |
| `HingeOperation` | `Grab = 0`, `Button = 1`, `GrabOrButton = 2` |
| `HitBodyParts` |  |
| `HitDirection` | `Any = 0`, `FromAbove = 1`, `FromFront = 2` |
| `HitSourceMode` | `Ray = 0`, `Particles = 1`, `Contact = 2` |
| `HitTargetKind` | `ThisObject = 0`, `People = 1` |
| `HoldActionInterruption` | `KeepProgress = 0`, `StartOver = 1` |
| `HoldActionSource` | `Button = 0`, `Tool = 1`, `PresenceZone = 2`, `Calls = 3` |
| `HoldActionState` | `Waiting = 0`, `Running = 1`, `Interrupted = 2`, `Done = 3` |
| `InteractiveButtonMode` | `Button = 0`, `Toggle = 1`, `Hold = 2` |
| `MotionPathShow` | `None = 0`, `Last = 1`, `All = 2` |
| `MoverEasing` | `EaseOut = 0`, `Linear = 1`, `EaseInOut = 2` |
| `PlayerAnchor` | `Root = 0`, `Head = 1`, `Gaze = 2`, `HandLeft = 3`, `HandRight = 4` |
| `PositionCurve` | `Linear = 0`, `Exponential = 1` |
| `PositionDistanceTo` | `Point = 0`, `Line = 1` |
| `PositionExit` | `Hold = 0`, `GoToRest = 1` |
| `PositionShape` | `Box = 0`, `Distance = 1` |
| `PositionSource` | `Person = 0`, `Object = 1` |
| `PositionWho` | `WhoeverIsInside = 0`, `OnlyMe = 1` |
| `PressDirections` | `Front = 1`, `Back = 2`, `Up = 4`, `Down = 8`, `Left = 16`, `Right = 32` |
| `RecordAggregate` | `Last = 0`, `Count = 1`, `Sum = 2`, `Average = 3`, `Min = 4`, `Max = 5`, `Exists = 6` |
| `RecordField` | `Record = 0`, `Value = 1`, `Duration = 2`, `Elapsed = 3`, `MarkCount = 4`, `MarkTime = 5`, `AttemptNumber = 6`, `Round = 7` |
| `RecordStoreConcurrency` | `OneAtATime = 0`, `OnePerPerson = 1` |
| `RecordTableColumnKind` | `Place = 0`, `Attempt = 1`, `Person = 2`, `Duration = 3`, `Elapsed = 4`, `MarkTime = 5`, `MarkCount = 6`, `Value = 7`, `Text = 8`, `Status = 9`, `Round = 10` |
| `RecordTablePerson` | `YouOnly = 0`, `Names = 1` |
| `RecordTableRounds` | `All = 0`, `Current = 1` |
| `RecordTableRows` | `All = 0`, `Mine = 1`, `BestPerPerson = 2` |
| `RecordTableSort` | `NewestFirst = 0`, `OldestFirst = 1`, `FastestFirst = 2`, `HighestValueFirst = 3`, `LowestValueFirst = 4` |
| `RecordWho` | `Everyone = 0`, `Mine = 1` |
| `RideClipPlayback` | `Loop = 0`, `PingPong = 1`, `Once = 2` |
| `RideMotion` | `Stops = 0`, `Clip = 1` |
| `RideRotation` | `YawOnly = 0`, `None = 1` |
| `RoleDeniedBehavior` | `Hide = 0`, `Disable = 1` |
| `ScopeConditionKind` | `EventGateSatisfied = 0`, `SelectorOption = 1`, `ButtonOn = 2`, `SequenceAtStep = 3`, `SequenceCompleted = 4` |
| `ScopeConditionReach` | `Shared = 0`, `ThisPerson = 1` |
| `SdkKind` |  |
| `SdkPersist` | `None = 0`, `Saved = 1`, `Never = 2`, `Follows = 3` |
| `SdkReach` | `Everyone = 0`, `ThisPerson = 1`, `ThisDevice = 2`, `OneDevice = 3` |
| `SdkRole` |  |
| `SlideAxis` | `X = 0`, `Y = 1`, `Z = 2` |
| `SoundCategory` | `Ambience = 0`, `Music = 1`, `Effects = 2` |
| `SyncedTimerMode` | `Countdown = 0`, `Stopwatch = 1`, `Loop = 2` |
| `SyncedTimerState` | `Ready = 0`, `Running = 1`, `Paused = 2`, `Completed = 3` |
| `TimerDisplayFormat` | `MinutesSeconds = 0`, `MinutesSecondsTenths = 1`, `Seconds = 2`, `SecondsTenths = 3`, `HoursMinutesSeconds = 4` |
| `TimerDisplayValue` | `Elapsed = 0`, `Remaining = 1` |
| `ToolEnum` | `None = 999`, `Canvas = 0`, `Blox = 1`, `Whiteboard = 2`, `Poster = 3`, `Display = 4`, `Tablesmall = 5`, `Tablemedium = 6`, `Tablelarge = 7`, `Taskdesk = 8`, `Worldmap = 9`, `Shelf = 10`, `Deskremote = 11`, `Musicstation = 12`, `Stage3d = 13`, `Persona = 14`, `LearnPod = 15`, `PlateauFull = 16`, `PlateauHalf = 17`, `PlateauThird = 18`, `PlateauQuad = 19`, `PlateauSix = 20`, `PlateauThree = 21`, `ViewingPlatform = 22` |
| `ValueFormulaMode` | `Continuous = 0`, `OnCall = 1` |
| `VoiceLevels` | `WholeLocation = 1`, `FloorsOrAreas = 2`, `Sectors = 4` |
| `VoicePriority` | `Low = -1`, `Normal = 0`, `Medium = 1`, `High = 2` |
| `VoteCloseWhen` | `Manual = 0`, `RequiredVotes = 1`, `EveryonePresent = 2` |
| `WrongStepAction` | `CountOnly = 0`, `BackOneStep = 1`, `ResetAll = 2` |

<!-- END GENERATED -->
