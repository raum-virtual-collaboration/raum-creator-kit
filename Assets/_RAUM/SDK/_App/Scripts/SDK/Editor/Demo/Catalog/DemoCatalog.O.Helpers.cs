using System.Collections.Generic;
using _App.Scripts.Animations.Animator;
using Raum.Sdk;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RaumSdkTest.Demo
{
    public static partial class DemoCatalog
    {
        // Chunk C5 owns this file (O-26 … O-35). O-26 is C0's sample station (kept). The helpers named Hp… serve this file.

        /// <summary>Points a helper component (Animator Set …) at its Animator and sets its serialized settings.</summary>
        private static void HpSetup(Component helper, Animator animator, string parameterName = null, float? duration = null, int? layer = null)
        {
            var so = new SerializedObject(helper);
            so.FindProperty("animator").objectReferenceValue = animator;
            if (parameterName != null) so.FindProperty("parameterName").stringValue = parameterName;
            if (duration.HasValue) so.FindProperty("animationDuration").floatValue = duration.Value;
            if (layer.HasValue) so.FindProperty("layerIndex").intValue = layer.Value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A clip that keeps a child at one x position (a slot of the marker).</summary>
        private static AnimationClip HpAtX(string name, string path, float x) =>
            DemoAnimators.Clip(name, false, c => c.SetCurve(path, typeof(Transform), "m_LocalPosition.x", AnimationCurve.Constant(0f, 0.1f, x)));

        /// <summary>A clip that turns a child around its local X from one angle to another (a lid).</summary>
        private static AnimationClip HpLid(string name, string path, float from, float to, float seconds) =>
            DemoAnimators.Clip(name, false, c => c.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.x",
                seconds > 0f ? AnimationCurve.EaseInOut(0f, from, seconds, to) : AnimationCurve.Constant(0f, 0.1f, from)));

        [DemoGroup(DemoArea.Object, "Helpers on an object", 3)]
        private static IEnumerable<DemoSpec> HelpersOnObject()
        {
            // --- O-26 Animator Set Bool
            var setBool = new DemoSpec
            {
                Id = "o-animator-set-bool",
                Feature = "Animator Set Bool",
                WhatItDoes = "An Animator Set Bool sets an on/off value of an Animator from an event. The helper itself is not shared. A shared button click reaches everyone present. People who come in later do not get the click.",
                Try = "1. Press Spin on. 2. Press Spin off.",
                Expect = "The cube spins for everyone who is here now. People who come in later see it standing still. For a state they also see, add a Synced Animator (O-11).",
                BuiltWith = "Animator Set Bool (Parameter Name `spin`); Spin on / off (Button mode) → `SetValue(true / false)` from On Clicked",
                Needed = "Interactive Button ×2",
                AlsoIn = Everywhere,
                Footprint = Footprint.Small,
                SyncedBudget = 2,
                Build = ctx =>
                {
                    var cube = ctx.Group("Cube", ctx.OnTop(0.06f, 0.33f, 0.02f));
                    ctx.Shape("Visual", PrimitiveType.Cube, new Vector3(0f, 0.07f, 0f), Vector3.one * 0.14f, ObjectAccent, cube);
                    var animator = cube.gameObject.AddComponent<Animator>();
                    animator.runtimeAnimatorController = DemoAnimators.Controller("SetBool",
                        new[] { ("spin", AnimatorControllerParameterType.Bool) },
                        new[] { ("Idle", (AnimationClip)null), ("Spin", DemoAnimators.Spin("Visual")) },
                        DemoAnimators.Transition.When("Idle", "Spin", "spin"),
                        DemoAnimators.Transition.When("Spin", "Idle", "spin", false));

                    var helper = cube.gameObject.AddComponent<AnimatorSetBool>();
                    var so = new SerializedObject(helper);
                    so.FindProperty("parameterName").stringValue = "spin";
                    so.FindProperty("animator").objectReferenceValue = animator;
                    so.ApplyModifiedPropertiesWithoutUndo();

                    var on = ctx.Button("Spin on", ctx.OnTop(-0.2f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Spin on");
                    Wire.Call(on.OnClicked, helper.SetValue, true);
                    var off = ctx.Button("Spin off", ctx.OnTop(-0.02f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Spin off");
                    Wire.Call(off.OnClicked, helper.SetValue, false);
                },
            };
            setBool.Check("a click sets the bool for everyone present")
                .Do(Who.A, "press", "Spin on")
                .Expect(Who.Everyone, "Cube", "param:spin=true")
                .Do(Who.B, "press", "Spin off")
                .Expect(Who.Everyone, "Cube", "param:spin=false");
            yield return setBool;

            // --- O-27 Animator Set Int
            var setInt = new DemoSpec
            {
                Id = "o-animator-set-int",
                Feature = "Animator Set Int",
                WhatItDoes = "An Animator Set Int sets a whole number of an Animator from an event. Use it for several states: a slot, a colour number, a floor.",
                Try = "1. Press 0. 2. Press 1. 3. Press 2.",
                Expect = "The marker moves to slot 0, 1 or 2 for everyone present.",
                BuiltWith = "Animator Set Int (Parameter Name `slot`); buttons → `SetValue(0 / 1 / 2)`",
                Needed = "Interactive Button ×3",
                AlsoIn = Everywhere,
                Footprint = Footprint.Small,
                SyncedBudget = 3,
                Build = ctx =>
                {
                    var marker = ctx.Group("Marker", ctx.OnTop(0f, 0.33f, 0.03f));
                    ctx.Shape("Visual", PrimitiveType.Cube, new Vector3(0f, 0.035f, 0f), Vector3.one * 0.07f, ObjectAccent, marker);
                    var animator = marker.gameObject.AddComponent<Animator>();
                    var transitions = new List<DemoAnimators.Transition>();
                    for (var from = 0; from < 3; from++)
                    for (var to = 0; to < 3; to++)
                        if (from != to) transitions.Add(DemoAnimators.Transition.WhenEquals("Slot" + from, "Slot" + to, "slot", to));
                    animator.runtimeAnimatorController = DemoAnimators.Controller("SetInt",
                        new[] { ("slot", AnimatorControllerParameterType.Int) },
                        new[] { ("Slot0", HpAtX("Slot0", "Visual", -0.15f)), ("Slot1", HpAtX("Slot1", "Visual", 0f)), ("Slot2", HpAtX("Slot2", "Visual", 0.15f)) },
                        transitions.ToArray());

                    var helper = marker.gameObject.AddComponent<AnimatorSetInt>();
                    HpSetup(helper, animator, "slot");
                    for (var slot = 0; slot < 3; slot++)
                    {
                        ctx.Decor("Slot " + slot + " mark", PrimitiveType.Cube, ctx.OnTop(-0.15f + slot * 0.15f, 0.33f, 0.002f), new Vector3(0.09f, 0.004f, 0.09f), White);
                        var button = ctx.Button("Slot " + slot, ctx.OnTop(-0.2f + slot * 0.15f, 0.1f), InteractiveButtonMode.Button, DriverGrey, slot.ToString());
                        Wire.Call(button.OnClicked, helper.SetValue, slot);
                    }
                },
            };
            setInt.Check("a number moves the marker for everyone present")
                .Do(Who.A, "press", "Slot 2").Expect(Who.Everyone, "Marker", "param:slot=2")
                .Do(Who.A, "press", "Slot 0").Expect(Who.Everyone, "Marker", "param:slot=0");
            yield return setInt;

            // --- O-28 Animator Set Float
            var setFloat = new DemoSpec
            {
                Id = "o-animator-set-float",
                Feature = "Animator Set Float",
                WhatItDoes = "An Animator Set Float sets a decimal number of an Animator from an event. It can glide to the new number over some seconds.",
                Try = "1. Press 1. 2. Press 0. 3. Press ½.",
                Expect = "The bar grows and shrinks smoothly over one second, for everyone present.",
                BuiltWith = "Animator Set Float (Parameter Name `height`, Animation Duration 1); buttons → `SetValue(…)` · a live value (a slide, a Position Value) goes into `SetValue` as a Dynamic float",
                Needed = "Interactive Button ×3",
                AlsoIn = Everywhere,
                Footprint = Footprint.Small,
                SyncedBudget = 3,
                Build = ctx =>
                {
                    ctx.Decor("Gauge", PrimitiveType.Cube, ctx.OnTop(0.1f, 0.38f, 0.16f), new Vector3(0.012f, 0.32f, 0.012f), White);
                    var bar = ctx.Group("Bar", ctx.OnTop(0f, 0.33f));
                    ctx.Shape("Visual", PrimitiveType.Cube, new Vector3(0f, 0.015f, 0f), new Vector3(0.08f, 0.03f, 0.08f), ObjectAccent, bar);
                    var animator = bar.gameObject.AddComponent<Animator>();
                    var grow = DemoAnimators.Clip("Height", false, c =>
                    {
                        c.SetCurve("Visual", typeof(Transform), "m_LocalScale.y", AnimationCurve.Linear(0f, 0.03f, 1f, 0.3f));
                        c.SetCurve("Visual", typeof(Transform), "m_LocalPosition.y", AnimationCurve.Linear(0f, 0.015f, 1f, 0.15f));
                    });
                    animator.runtimeAnimatorController = DemoAnimators.Scrub("SetFloat", "height", grow);

                    var helper = bar.gameObject.AddComponent<AnimatorSetFloat>();
                    HpSetup(helper, animator, "height", duration: 1f);
                    var values = new[] { ("Height 0", "0", 0f), ("Height half", "1/2", 0.5f), ("Height 1", "1", 1f) };
                    for (var i = 0; i < values.Length; i++)
                    {
                        var button = ctx.Button(values[i].Item1, ctx.OnTop(-0.2f + i * 0.15f, 0.1f), InteractiveButtonMode.Button, DriverGrey, values[i].Item2);
                        Wire.Call(button.OnClicked, helper.SetValue, values[i].Item3);
                    }
                },
            };
            setFloat.Check("a number glides the bar for everyone present")
                .Do(Who.A, "press", "Height 1").Expect(Who.Everyone, "Bar", "param:height=1", 4f)
                .Do(Who.A, "press", "Height 0").Expect(Who.Everyone, "Bar", "param:height=0", 4f);
            yield return setFloat;

            // --- O-29 Animator Set Layer Weight
            var setLayer = new DemoSpec
            {
                Id = "o-animator-set-layer-weight",
                Feature = "Animator Set Layer Weight",
                WhatItDoes = "An Animator Set Layer Weight fades an Animator layer in or out. A second layer adds a motion on top of the first, like a wobble on top of standing.",
                Try = "1. Press Wobble on. 2. Press Wobble off.",
                Expect = "The figure starts to wobble over one second and stops the same way.",
                BuiltWith = "Animator Set Layer Weight (Layer Index 1, Animation Duration 1); buttons → `SetValue(1 / 0)`",
                Needed = "Interactive Button ×2",
                ManualCheck = "press Wobble on: the figure wobbles after about one second; press Wobble off: it stops (the runner cannot read layer weights)",
                AlsoIn = Everywhere,
                Footprint = Footprint.Small,
                SyncedBudget = 2,
                Build = ctx =>
                {
                    var figure = ctx.Group("Figure", ctx.OnTop(0.06f, 0.33f, 0.02f));
                    var visual = ctx.Group("Visual", Vector3.zero, figure);
                    ctx.Shape("Body", PrimitiveType.Capsule, new Vector3(0f, 0.1f, 0f), new Vector3(0.1f, 0.1f, 0.1f), ObjectAccent, visual);
                    ctx.Shape("Head", PrimitiveType.Sphere, new Vector3(0f, 0.24f, 0f), Vector3.one * 0.08f, White, visual);
                    var animator = figure.gameObject.AddComponent<Animator>();
                    var controller = DemoAnimators.Controller("LayerWeight", new (string, AnimatorControllerParameterType)[0], new[] { ("Stand", (AnimationClip)null) });
                    var wobble = DemoAnimators.Clip("Wobble", true, c => c.SetCurve("Visual", typeof(Transform), "localEulerAnglesRaw.z",
                        new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.25f, 12f), new Keyframe(0.75f, -12f), new Keyframe(1f, 0f))));
                    var layer = DemoAnimators.AddLayer(controller, "Wobble", new[] { ("Wobble", wobble) });
                    animator.runtimeAnimatorController = controller;

                    var helper = figure.gameObject.AddComponent<AnimatorSetLayerWeight>();
                    HpSetup(helper, animator, duration: 1f, layer: layer);
                    var on = ctx.Button("Wobble on", ctx.OnTop(-0.2f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Wobble on");
                    Wire.Call(on.OnClicked, helper.SetValue, 1f);
                    var off = ctx.Button("Wobble off", ctx.OnTop(-0.02f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Wobble off");
                    Wire.Call(off.OnClicked, helper.SetValue, 0f);
                },
            };
            yield return setLayer;

            // --- O-30 Animator Set Bool Generic
            var setGeneric = new DemoSpec
            {
                Id = "o-animator-set-bool-generic",
                Feature = "Animator Set Bool Generic",
                WhatItDoes = "An Animator Set Bool Generic sets any on/off value of an Animator by its name. You give the name in the event, so one helper serves several values.",
                Try = "1. Press Open. 2. Press Close.",
                Expect = "The lid opens and closes for everyone present.",
                BuiltWith = "Animator Set Bool Generic; Open → `ActivateBoolParameter(\"open\")`, Close → `DeactivateBoolParameter(\"open\")`",
                Needed = "Interactive Button ×2",
                AlsoIn = Everywhere,
                Footprint = Footprint.Small,
                SyncedBudget = 2,
                Build = ctx =>
                {
                    var box = ctx.Group("Box", ctx.OnTop(0.06f, 0.33f));
                    ctx.Shape("Body", PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), new Vector3(0.2f, 0.1f, 0.14f), ObjectAccent, box);
                    var lid = ctx.Group("Lid", new Vector3(0f, 0.1f, 0.07f), box);
                    ctx.Shape("Lid plate", PrimitiveType.Cube, new Vector3(0f, 0.01f, -0.07f), new Vector3(0.2f, 0.02f, 0.14f), White, lid);
                    var animator = box.gameObject.AddComponent<Animator>();
                    animator.runtimeAnimatorController = DemoAnimators.Controller("SetBoolGeneric",
                        new[] { ("open", AnimatorControllerParameterType.Bool) },
                        new[]
                        {
                            ("Closed", HpLid("Closed", "Lid", 0f, 0f, 0f)),
                            ("Opening", HpLid("Opening", "Lid", 0f, 100f, 0.4f)),
                            ("Open", HpLid("Open", "Lid", 100f, 100f, 0f)),
                            ("Closing", HpLid("Closing", "Lid", 100f, 0f, 0.4f)),
                        },
                        DemoAnimators.Transition.When("Closed", "Opening", "open"),
                        DemoAnimators.Transition.After("Opening", "Open"),
                        DemoAnimators.Transition.When("Open", "Closing", "open", false),
                        DemoAnimators.Transition.After("Closing", "Closed"),
                        DemoAnimators.Transition.When("Opening", "Closing", "open", false),
                        DemoAnimators.Transition.When("Closing", "Opening", "open"));

                    var helper = box.gameObject.AddComponent<AnimatorSetBoolGeneric>();
                    HpSetup(helper, animator);
                    Wire.Call(ctx.Button("Open", ctx.OnTop(-0.2f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Open").OnClicked, helper.ActivateBoolParameter, "open");
                    Wire.Call(ctx.Button("Close", ctx.OnTop(-0.02f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Close").OnClicked, helper.DeactivateBoolParameter, "open");
                },
            };
            setGeneric.Check("a name opens and closes the lid for everyone present")
                .Do(Who.A, "press", "Open").Expect(Who.Everyone, "Box", "param:open=true")
                .Do(Who.A, "press", "Close").Expect(Who.Everyone, "Box", "param:open=false");
            yield return setGeneric;

            // --- O-31 Asset Toggle State
            var toggleState = new DemoSpec
            {
                Id = "o-asset-toggle-state",
                Feature = "Asset Toggle State",
                WhatItDoes = "An Asset Toggle State shows or hides a list of objects together. One call instead of one per object. The helper itself is not shared; the buttons here are.",
                Try = "1. Press Hide. 2. Press Show.",
                Expect = "All three objects disappear and appear together for everyone present. People who come in later see the start state.",
                BuiltWith = "Asset Toggle State (Toggle Objects: sphere, cube, text); `Show()`, `Hide()`; On Show / On Hide → the light · for a state late joiners see, use a Toggle button's Active When On / Off",
                Needed = "Interactive Button ×2",
                AlsoIn = Everywhere,
                Footprint = Footprint.Small,
                SyncedBudget = 2,
                Build = ctx =>
                {
                    var sphere = ctx.Shape("Sphere", PrimitiveType.Sphere, ctx.OnTop(-0.16f, 0.33f, 0.07f), Vector3.one * 0.12f, Red);
                    var cube = ctx.Shape("Cube", PrimitiveType.Cube, ctx.OnTop(0.02f, 0.33f, 0.06f), Vector3.one * 0.12f, Blue);
                    var label = ctx.Text("Label", ctx.OnTop(0.19f, 0.33f, 0.07f), "Text", 0.01f).gameObject;

                    var helper = ctx.Add<_App.Networking.AssetToggleState>(ctx.Group("Toggle", ctx.OnTop(0f, 0.2f)).gameObject);
                    var so = new SerializedObject(helper);
                    var list = so.FindProperty("toggleObjects");
                    var objects = new[] { sphere, cube, label };
                    list.arraySize = objects.Length;
                    for (var i = 0; i < objects.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = objects[i];
                    so.ApplyModifiedPropertiesWithoutUndo();

                    var lamp = ctx.Lamp("Shown light", ctx.OnTop(0.1f, 0.1f, 0.04f), Green, on: true);
                    Wire.SetActive(helper.OnShow, lamp, true);
                    Wire.SetActive(helper.OnHide, lamp, false);
                    Wire.Call(ctx.Button("Show", ctx.OnTop(-0.24f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Show").OnClicked, helper.Show);
                    Wire.Call(ctx.Button("Hide", ctx.OnTop(-0.08f, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Hide").OnClicked, helper.Hide);
                },
            };
            toggleState.Check("Hide and Show switch all the objects together")
                .Do(Who.A, "press", "Hide")
                .Expect(Who.Everyone, "Sphere", "off").Expect(Who.Everyone, "Cube", "off").Expect(Who.Everyone, "Label", "off").Expect(Who.Everyone, "Shown light", "off")
                .Do(Who.A, "press", "Show")
                .Expect(Who.Everyone, "Sphere", "on").Expect(Who.Everyone, "Cube", "on").Expect(Who.Everyone, "Label", "on").Expect(Who.Everyone, "Shown light", "on");
            yield return toggleState;

            // --- O-32 Tag Component
            var tagSpec = new DemoSpec
            {
                Id = "o-tag-component",
                Feature = "Tag Component",
                WhatItDoes = "A Tag Component gives a part a tag — a label like \"key\". Places and sensors read the tag to decide which parts they accept. Tag Children gives the tag to every part below.",
                Try = "1. Put the key on the marked place. 2. Take it out. 3. Try the other part. 4. Try the tray.",
                Expect = "The key snaps in. The other part does not — it floats where you let it go. The tray snaps in: its plate carries the tag from the root.",
                BuiltWith = "Tag Component ×3 — Key (`demo-key`), Other (`demo-other`), Tray (`demo-key`, Tag Children) · tags are global in the location: use a prefix · Partner: Spawner_SnapDropZone (Allowed Tags `demo-key`)",
                Needed = "Grabbable Spawner ×3",
                AlsoIn = Everywhere,
                Footprint = Footprint.Medium,
                SyncedBudget = 4,
                Build = ctx =>
                {
                    ctx.Grabbable("Key", PrimitiveType.Cube, ctx.OnTop(-0.45f, 0.35f), new Vector3(0.03f, 0.012f, 0.1f), ObjectAccent, "demo-key");
                    ctx.Grabbable("Other", PrimitiveType.Cylinder, ctx.OnTop(-0.25f, 0.35f), new Vector3(0.05f, 0.012f, 0.05f), White, "demo-other");
                    // The tray: the tag sits on the root, its plate below it takes it from there (Tag Children)
                    var tray = ctx.Grabbable("Tray", PrimitiveType.Cube, ctx.OnTop(-0.03f, 0.35f), new Vector3(0.1f, 0.012f, 0.1f), Amber, "demo-key");
                    ctx.Shape("Plate", PrimitiveType.Cube, new Vector3(0f, 1.2f, 0f), new Vector3(0.8f, 1.5f, 0.8f), Blue, tray.transform.GetChild(0), trigger: true);
                    ctx.Place("Place", ctx.OnTop(0.4f, 0.35f), LvPlaceSize, "demo-key", new[] { "demo-key" });
                },
            };
            tagSpec.Check("the key fits")
                .Do(Who.A, "offer", "Place", "Key", 0.8f).Expect(Who.Everyone, "Place", "snapped:Key")
                .Do(Who.A, "unsnap", "Place", null, 0.6f).Expect(Who.Everyone, "Place", "snapped:none");
            tagSpec.Check("the other part does not")
                .Do(Who.A, "offer", "Place", "Other", 0.8f).Expect(Who.Everyone, "Place", "snapped:none");
            tagSpec.Check("the tray fits with the tag of its root")
                .Do(Who.A, "offer", "Place", "Tray", 0.8f).Expect(Who.Everyone, "Place", "snapped:Tray")
                .Do(Who.A, "unsnap", "Place", null, 0.6f).Expect(Who.Everyone, "Place", "snapped:none");
            yield return tagSpec;

            // --- O-33 Ignore Grab Collider
            var ignoreGrab = new DemoSpec
            {
                Id = "o-ignore-grab-collider",
                Feature = "Ignore Grab Collider",
                WhatItDoes = "An Ignore Grab Collider says which parts of a model are not a handle. Hands grab the model only at the parts you left out. Other objects still touch the ignored parts.",
                Try = "1. Try to grab the board at the arch. 2. Try the big box. 3. Grab the base plate.",
                Expect = "Your hand goes through the arch and the box. Only the base plate lets you pick the board up.",
                BuiltWith = "Ignore Grab Collider on the board (Ignored Objects: Sensor box, Arch) · never list the handle of a slide or hinge inside the model · In a placed model: give the root a convex Mesh Collider as its grip",
                Needed = "Grabbable Spawner",
                ManualCheck = "in the headset: the hand goes through the arch and the box, only the base plate picks the board up",
                AlsoIn = "placed model, Grabbable Spawner model",
                Footprint = Footprint.Medium,
                SyncedBudget = 1,
                Build = ctx =>
                {
                    // A Grabbable Spawner whose model is a unit-scale object: base plate (the grip), a tall sensor box, an arch
                    var spawnerObject = new GameObject("Board");
                    spawnerObject.transform.SetParent(ctx.Root, false);
                    spawnerObject.transform.localPosition = ctx.OnTop(0f, 0.3f);
                    DemoKit.Add<GrabbableSpawner>(spawnerObject);
                    var model = ctx.Group("Board model", Vector3.zero, spawnerObject.transform);
                    ctx.Shape("Base plate", PrimitiveType.Cube, new Vector3(0f, 0.01f, 0f), new Vector3(0.34f, 0.02f, 0.22f), ObjectAccent, model, trigger: true);
                    var box = ctx.Shape("Sensor box", PrimitiveType.Cube, new Vector3(-0.1f, 0.12f, 0f), new Vector3(0.08f, 0.2f, 0.08f), Blue, model, trigger: true);
                    var arch = ctx.Group("Arch", new Vector3(0.08f, 0f, 0f), model);
                    ctx.Shape("Arch left", PrimitiveType.Cube, new Vector3(-0.06f, 0.1f, 0f), new Vector3(0.02f, 0.2f, 0.04f), White, arch, trigger: true);
                    ctx.Shape("Arch right", PrimitiveType.Cube, new Vector3(0.06f, 0.1f, 0f), new Vector3(0.02f, 0.2f, 0.04f), White, arch, trigger: true);
                    ctx.Shape("Arch top", PrimitiveType.Cube, new Vector3(0f, 0.21f, 0f), new Vector3(0.14f, 0.02f, 0.04f), White, arch, trigger: true);

                    var ignore = ctx.Add<IgnoreGrabCollider>(model.gameObject);
                    ignore.ignoredObjects = new[] { box, arch.gameObject };
                },
            };
            yield return ignoreGrab;

            // --- O-34 Ignore Colorization (a pad with a sign, the demo object follows in phase 2)
            var ignoreColor = new DemoSpec
            {
                Id = "o-ignore-colorization",
                Feature = "Ignore Colorization",
                WhatItDoes = "An Ignore Colorization keeps the colour of some parts of a placed model when people recolour it. A logo, a chain, a glass stay as they are. The rest takes the chosen colour.",
                Try = "1. Take the mug from the Archive. 2. Put it on this pad. 3. Open its menu and pick a colour.",
                Expect = "The mug changes colour. The logo and the glass keep their own colour. No mug yet: the Archive of this workspace has none.",
                BuiltWith = "Ignore Colorization on the logo plate and on the glass (on the parts to protect, not on the root with an empty list) · Only in a placed model",
                Needed = "a placed model (phase 2: demo object Obj_IgnoreColorization)",
                ManualCheck = "phase 2: place the mug from the Archive on this pad and recolour it; the logo and the glass keep their colour",
                AlsoIn = "placed model only",
                Footprint = Footprint.Medium,
                HasReset = false,
                Build = ctx =>
                {
                    ctx.Decor("Pad", PrimitiveType.Cube, ctx.OnTop(-0.3f, 0.3f, 0.003f), new Vector3(0.45f, 0.006f, 0.4f), ZoneGreen);
                    // The picture plate: what the mug will look like
                    ctx.Decor("Picture plate", PrimitiveType.Cube, ctx.OnTop(0.3f, 0.5f, 0.2f), new Vector3(0.45f, 0.3f, 0.02f), new Color(0.12f, 0.14f, 0.16f));
                    ctx.Decor("Picture mug", PrimitiveType.Cube, ctx.OnTop(0.27f, 0.485f, 0.2f), new Vector3(0.12f, 0.14f, 0.01f), ObjectAccent);
                    ctx.Decor("Picture logo", PrimitiveType.Cube, ctx.OnTop(0.27f, 0.474f, 0.2f), new Vector3(0.06f, 0.05f, 0.004f), White);
                    ctx.Decor("Picture glass", PrimitiveType.Sphere, ctx.OnTop(0.42f, 0.474f, 0.2f), new Vector3(0.07f, 0.07f, 0.007f), Blue);
                },
            };
            yield return ignoreColor;

            // --- O-35 Ignore Bound Calculation (a pad with a sign, the demo objects follow in phase 2)
            var ignoreBounds = new DemoSpec
            {
                Id = "o-ignore-bound-calculation",
                Feature = "Ignore Bound Calculation",
                WhatItDoes = "An Ignore Bound Calculation leaves parts out of a placed model's size. The size decides where the model lands and how big it shows in the library. A long light cone would make the lamp huge.",
                Try = "1. Take both lamps from the Archive. 2. Place them next to each other.",
                Expect = "The lamp with the helper lands on its base, at lamp size. The lamp without it lands off-centre and shows 3 m wide in the menu.",
                BuiltWith = "Ignore Bound Calculation on the light cone (Excluded Renderers empty = the cone) · a model's centre and size come from all renderers, inactive ones included · Only in a placed model",
                Needed = "two placed models (phase 2: demo objects Obj_IgnoreBoundCalculation and Obj_IgnoreBoundCalculation_Without)",
                ManualCheck = "phase 2: place both lamps from the Archive next to each other; the lamp with the helper lands on its base, the other one off-centre",
                AlsoIn = "placed model only",
                Footprint = Footprint.Medium,
                HasReset = false,
                Build = ctx =>
                {
                    ctx.Decor("Pad", PrimitiveType.Cube, ctx.OnTop(-0.3f, 0.3f, 0.003f), new Vector3(0.45f, 0.006f, 0.4f), ZoneGreen);
                    // The picture plate: two lamps, one with a long cone
                    ctx.Decor("Picture plate", PrimitiveType.Cube, ctx.OnTop(0.3f, 0.5f, 0.2f), new Vector3(0.45f, 0.3f, 0.02f), new Color(0.12f, 0.14f, 0.16f));
                    ctx.Decor("Picture base left", PrimitiveType.Cube, ctx.OnTop(0.2f, 0.485f, 0.08f), new Vector3(0.07f, 0.02f, 0.01f), White);
                    ctx.Decor("Picture cone left", PrimitiveType.Cube, ctx.OnTop(0.2f, 0.485f, 0.22f), new Vector3(0.03f, 0.2f, 0.01f), Amber);
                    ctx.Decor("Picture base right", PrimitiveType.Cube, ctx.OnTop(0.4f, 0.485f, 0.08f), new Vector3(0.07f, 0.02f, 0.01f), White);
                    ctx.Decor("Picture cone right", PrimitiveType.Cube, ctx.OnTop(0.4f, 0.485f, 0.14f), new Vector3(0.03f, 0.08f, 0.01f), Amber);
                },
            };
            yield return ignoreBounds;
        }
    }
}
