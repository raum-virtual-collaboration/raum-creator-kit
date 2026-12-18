using System.Collections.Generic;
using _App.Scripts.Animations.Animator;
using _App.Scripts.VR.Interaction;
using Raum.Sdk;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RaumSdkTest.Showroom
{
    public static partial class ShowroomCatalog
    {
        private static readonly Color Blue = new Color(0.3f, 0.6f, 1f);
        private static readonly Color Warm = new Color(1f, 0.85f, 0.5f);
        private static readonly Color Red = new Color(0.95f, 0.35f, 0.3f);
        private static readonly Color Green = new Color(0.35f, 0.85f, 0.45f);
        private static readonly Color White = new Color(0.92f, 0.92f, 0.95f);

        private const UserRoleFlags Presenters = UserRoleFlags.host | UserRoleFlags.admin | UserRoleFlags.owner | UserRoleFlags.support | UserRoleFlags.superadmin;

        [ShowroomZone(ShowroomZone.Basics)]
        private static IEnumerable<ExhibitSpec> Basics()
        {
            // --- A light switch everyone sees
            var lightSwitch = new ExhibitSpec
            {
                Id = "light-switch",
                Title = "A light switch everyone sees",
                Try = "Press the switch.",
                Expect = "The lamp turns on for everyone — also for people who join later. Press again: off.",
                BuiltWith = "Interactive Button (Toggle) · Active When On = the lamp's light",
                Footprint = ExhibitFootprint.Small,
                Build = ctx =>
                {
                    var lamp = ctx.Group("Lamp", ctx.OnTop(0f, 0.3f));
                    ctx.Shape("Stand", PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(0.02f, 0.2f, 0.02f), new Color(0.3f, 0.3f, 0.32f), lamp);
                    ctx.Shape("Shade", PrimitiveType.Cylinder, new Vector3(0f, 0.42f, 0f), new Vector3(0.16f, 0.04f, 0.16f), new Color(0.25f, 0.25f, 0.28f), lamp);
                    var light = ctx.Light("Light", new Vector3(0f, 0.33f, 0f), Warm, size: 0.13f, parent: lamp);

                    var button = ctx.Button("Switch", ctx.OnTop(-0.15f, 0.12f), InteractiveButtonMode.Toggle, White, "Switch");
                    button.activeWhenOn = new[] { light };
                },
            };
            lightSwitch.Check("press: on for everyone, again: off")
                .Do(Who.A, "press", "Switch").Expect(Who.Everyone, "Lamp/Light", "on")
                .Do(Who.B, "press", "Switch").Expect(Who.Everyone, "Lamp/Light", "off");
            lightSwitch.Check("left on for the late joiner")
                .Do(Who.A, "press", "Switch").Expect(Who.Everyone, "Lamp/Light", "on");
            yield return lightSwitch;

            // --- Choose one of several variants
            var variants = new ExhibitSpec
            {
                Id = "variants",
                Title = "Choose one of several variants",
                Try = "Press one of the three buttons.",
                Expect = "The product shows that variant for everyone; the other two disappear.",
                BuiltWith = "Synced Selector · one option per variant: button (Button mode) + Active When Selected",
                Footprint = ExhibitFootprint.Medium,
                Build = ctx =>
                {
                    var product = ctx.Group("Product", ctx.OnTop(0.15f, 0.32f));
                    var selector = ctx.Add<SyncedSelector>(product.gameObject);
                    var options = new List<SelectorOption>();
                    var x = -0.45f;
                    foreach (var (name, shape, color) in new[] { ("Round", PrimitiveType.Sphere, Red), ("Square", PrimitiveType.Cube, Green), ("Tall", PrimitiveType.Capsule, Blue) })
                    {
                        var variant = ctx.Shape("Variant " + name, shape, new Vector3(0f, 0.1f, 0f), shape == PrimitiveType.Capsule ? new Vector3(0.1f, 0.1f, 0.1f) : Vector3.one * 0.16f, color, product);
                        var button = ctx.Button(name, ctx.OnTop(x, 0.12f), InteractiveButtonMode.Button, color, name);
                        x += 0.14f;
                        var option = new SelectorOption { label = name, button = button, activeWhenSelected = new[] { variant } };
                        ShowroomKit.InitEvents(option);
                        options.Add(option);
                    }

                    selector.options = options.ToArray();
                    selector.startSelection = 0;
                },
            };
            variants.Check("pick a variant for everyone")
                .Do(Who.A, "press", "Square").Expect(Who.Everyone, "Product/Variant Square", "on").Expect(Who.Everyone, "Product/Variant Round", "off")
                .Do(Who.B, "press", "Tall").Expect(Who.Everyone, "Product/Variant Tall", "on").Expect(Who.Everyone, "Product/Variant Square", "off");
            yield return variants;

            // --- Tutorial steps with a Next button
            var steps = new ExhibitSpec
            {
                Id = "tutorial-steps",
                Title = "Tutorial steps with a Next button",
                Try = "Press Next a few times, then Back.",
                Expect = "The panel shows step 1, 2, 3 and then 1 again — the same step for everyone.",
                BuiltWith = "Synced Selector (one option per step, Active When Selected) · buttons with Networked off → SelectNext / SelectPrevious",
                Footprint = ExhibitFootprint.Medium,
                Build = ctx =>
                {
                    var panel = ctx.Group("Panel", ctx.OnTop(0.1f, 0.42f, 0.2f));
                    ctx.Shape("Frame", PrimitiveType.Cube, Vector3.zero, new Vector3(0.5f, 0.3f, 0.02f), new Color(0.1f, 0.1f, 0.12f), panel);
                    var selector = ctx.Add<SyncedSelector>(panel.gameObject);
                    var options = new List<SelectorOption>();
                    for (var i = 1; i <= 3; i++)
                    {
                        var page = ctx.Text("Step " + i, new Vector3(0f, 0f, -0.015f), $"Step {i} of 3", 0.008f, panel).gameObject;
                        var option = new SelectorOption { label = "Step " + i, activeWhenSelected = new[] { page } };
                        ShowroomKit.InitEvents(option);
                        options.Add(option);
                    }

                    selector.options = options.ToArray();
                    selector.startSelection = 0;

                    // Networked off: the relative call runs once, on the presser's device (the selector shares the result)
                    var next = ctx.Button("Next", ctx.OnTop(0.05f, 0.12f), InteractiveButtonMode.Button, Green, "Next");
                    next.networked = false;
                    Wire.Call(next.OnClicked, selector.SelectNext);
                    var back = ctx.Button("Back", ctx.OnTop(-0.15f, 0.12f), InteractiveButtonMode.Button, White, "Back");
                    back.networked = false;
                    Wire.Call(back.OnClicked, selector.SelectPrevious);
                },
            };
            steps.Check("next and back, the same step for everyone")
                .Expect(Who.Everyone, "Panel/Step 1", "on")
                .Do(Who.A, "press", "Next").Expect(Who.Everyone, "Panel/Step 2", "on").Expect(Who.Everyone, "Panel/Step 1", "off")
                .Do(Who.B, "press", "Next").Expect(Who.Everyone, "Panel/Step 3", "on")
                .Do(Who.A, "press", "Back").Expect(Who.Everyone, "Panel/Step 2", "on");
            yield return steps;

            // --- A product demo animation
            var demo = new ExhibitSpec
            {
                Id = "product-demo-animation",
                Title = "A product demo animation",
                Try = "Switch Spin on and off; press Jump.",
                Expect = "The product spins and jumps for everyone, in step.",
                BuiltWith = "Animator (your controller) · Synced Animator · buttons (Networked off) → Animator Set Bool / Synced Animator Set Trigger",
                Footprint = ExhibitFootprint.Medium,
                Build = ctx =>
                {
                    var product = ctx.Group("Product", ctx.OnTop(0.15f, 0.32f, 0.05f));
                    ctx.Shape("Visual", PrimitiveType.Cube, Vector3.zero, Vector3.one * 0.16f, new Color(0.6f, 0.3f, 1f), product);
                    var animator = product.gameObject.AddComponent<Animator>();
                    animator.runtimeAnimatorController = _demoController();

                    var setBool = product.gameObject.AddComponent<AnimatorSetBool>();
                    var so = new SerializedObject(setBool);
                    so.FindProperty("parameterName").stringValue = "spin";
                    so.FindProperty("animator").objectReferenceValue = animator;
                    so.ApplyModifiedPropertiesWithoutUndo();

                    var synced = ctx.Add<SyncedAnimator>(product.gameObject);
                    synced.animator = animator;

                    var spin = ctx.Button("Spin", ctx.OnTop(-0.4f, 0.12f), InteractiveButtonMode.Toggle, new Color(0.6f, 0.3f, 1f), "Spin");
                    spin.networked = false;
                    Wire.Call(spin.OnToggleOn, setBool.SetValue, true);
                    Wire.Call(spin.OnToggleOff, setBool.SetValue, false);

                    var jump = ctx.Button("Jump", ctx.OnTop(-0.25f, 0.12f), InteractiveButtonMode.Button, Warm, "Jump");
                    jump.networked = false;
                    Wire.Call(jump.OnClicked, synced.SetTrigger, "jump");
                },
            };
            demo.Check("spin for everyone")
                .Do(Who.A, "press", "Spin").Expect(Who.Everyone, "Product", "param:spin=true")
                .Do(Who.A, "press", "Spin").Expect(Who.Everyone, "Product", "param:spin=false");
            yield return demo;

            // --- A door sign with the room's name
            var doorSign = new ExhibitSpec
            {
                Id = "door-sign",
                Title = "A door sign with the room's name",
                Try = "Look at the sign; rename the room 'showroom-room' in the location's room list.",
                Expect = "The sign shows the room's name from the location info (here the fallback name, until the location has the room).",
                BuiltWith = "Room Label (Room Id, Fallback Name) → On Label Text Changed → the sign's text",
                ManualCheck = "renaming the room in the workspace updates the sign",
                Footprint = ExhibitFootprint.Small,
                Build = ctx =>
                {
                    var plate = ctx.Group("Door sign", ctx.OnTop(0f, 0.3f, 0.25f));
                    ctx.Shape("Plate", PrimitiveType.Cube, new Vector3(0f, 0f, 0.012f), new Vector3(0.42f, 0.14f, 0.02f), new Color(0.15f, 0.2f, 0.3f), plate);
                    var label = ctx.Add<RoomLabel>(plate.gameObject);
                    label.roomId = "showroom-room";
                    label.fallbackName = "Meeting Room";
                    var text = ctx.Text("Name", Vector3.zero, "", 0.006f, plate);
                    Wire.Text(label.OnLabelTextChanged, text);
                },
            };
            doorSign.Check("shows the name")
                .Expect(Who.Everyone, "Door sign/Name", "text:Meeting Room");
            yield return doorSign;
        }

        /// <summary>Animator controller of the product demo: spin (bool, loops) and jump (trigger, once).</summary>
        private static RuntimeAnimatorController _demoController()
        {
            var folder = ShowroomKit.GeneratedDir + "/Animation";
            System.IO.Directory.CreateDirectory(folder);
            var path = folder + "/ProductDemo.controller";
            AssetDatabase.DeleteAsset(path);

            AnimationClip Clip(string name, System.Action<AnimationClip> curves, bool loop)
            {
                var clip = new AnimationClip { name = name };
                curves(clip);
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = loop;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                var clipPath = $"{folder}/ProductDemo_{name}.anim";
                AssetDatabase.DeleteAsset(clipPath);
                AssetDatabase.CreateAsset(clip, clipPath);
                return clip;
            }

            var spinClip = Clip("Spin", c => c.SetCurve("Visual", typeof(Transform), "localEulerAnglesRaw.y", AnimationCurve.Linear(0f, 0f, 2f, 360f)), true);
            var jumpClip = Clip("Jump", c => c.SetCurve("Visual", typeof(Transform), "m_LocalPosition.y",
                new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.3f, 0.3f), new Keyframe(0.6f, 0f))), false);
            var idleClip = Clip("Idle", c => c.SetCurve("Visual", typeof(Transform), "m_LocalPosition.y", AnimationCurve.Constant(0f, 0.1f, 0f)), false);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("spin", AnimatorControllerParameterType.Bool);
            controller.AddParameter("jump", AnimatorControllerParameterType.Trigger);
            var sm = controller.layers[0].stateMachine;
            var idle = sm.AddState("Idle");
            idle.motion = idleClip;
            var spin = sm.AddState("Spin");
            spin.motion = spinClip;
            var jump = sm.AddState("Jump");
            jump.motion = jumpClip;
            sm.defaultState = idle;

            void Transition(AnimatorStateTransition t, AnimatorConditionMode mode, string parameter)
            {
                t.AddCondition(mode, 0f, parameter);
                t.hasExitTime = false;
                t.duration = 0f;
            }

            Transition(idle.AddTransition(spin), AnimatorConditionMode.If, "spin");
            Transition(spin.AddTransition(idle), AnimatorConditionMode.IfNot, "spin");
            Transition(sm.AddAnyStateTransition(jump), AnimatorConditionMode.If, "jump");
            var back = jump.AddTransition(idle);
            back.hasExitTime = true;
            back.exitTime = 1f;
            back.duration = 0f;
            AssetDatabase.SaveAssets();
            return controller;
        }
    }
}
