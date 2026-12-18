using System.Collections.Generic;
using _App.Scripts.VR.Interaction;
using _BLX.Lib.Tools;
using Raum.Sdk;
using UnityEditor;
using UnityEngine;

namespace RaumSdkTest.Demo
{
    public static partial class DemoCatalog
    {
        // Chunk C8 owns this file (L-23 … L-26): User Role Toggle, Trigger Event, Parent Constraint, Optimize Performance.
        [DemoGroup(DemoArea.Location, "Helpers in the room", 6)]
        private static IEnumerable<DemoSpec> HelpersInRoom()
        {
            // --- L-23 User Role Toggle
            var roleToggle = new DemoSpec
            {
                Id = "l-user-role-toggle",
                Feature = "User Role Toggle",
                WhatItDoes = "A User Role Toggle runs events depending on your role in the workspace. To only show or hide things, use Role Visibility instead. This helper is for other reactions.",
                Try = "1. Look at the two lights. 2. Join once as a host. 3. Join once as a guest.",
                Expect = "A host sees You are a presenter, a guest sees You are a guest. Each person sees their own light.",
                BuiltWith = "User Role Toggle (Selected Roles host, admin, owner, support, superadmin; Stage Start); On Enable / On Disable → the lights · no session counts as \"does not match\"",
                AlsoIn = "location, add-on, placed model, display scene",
                ManualCheck = "two roles: join once as a host, once as a guest",
                Footprint = Footprint.Small,
                Build = ctx =>
                {
                    var presenter = ctx.Light("You are a presenter light", ctx.OnTop(-0.15f, 0.25f, 0.05f), Green);
                    presenter.SetActive(false);
                    var guest = ctx.Light("You are a guest light", ctx.OnTop(0.15f, 0.25f, 0.05f), Blue);
                    guest.SetActive(true);

                    var toggleObject = ctx.Group("Role toggle", ctx.OnTop(0f, 0.25f));
                    var toggle = DemoKit.Add<UserRoleToggle>(toggleObject.gameObject);
                    toggle.selectedRoles = LPresenters;
                    toggle.stage = UserRoleToggle.StageEnum.Start;
                    Wire.SetActive(toggle.onEnable, presenter, true);
                    Wire.SetActive(toggle.onEnable, guest, false);
                    Wire.SetActive(toggle.onDisable, presenter, false);
                    Wire.SetActive(toggle.onDisable, guest, true);
                },
            };
            roleToggle.LocalIndicators.Add("You are a presenter light");
            roleToggle.LocalIndicators.Add("You are a guest light");
            yield return roleToggle;

            // --- L-24 Trigger Event
            var trigger = new DemoSpec
            {
                Id = "l-trigger-event",
                Feature = "Trigger Event",
                WhatItDoes = "A Trigger Event does something when a person's head enters or leaves an area. It runs on each device separately. Use a Presence Zone when everyone should see the same count.",
                Try = "1. Walk onto the pad. 2. Walk off. 3. Walk onto the Once pad and wait one second. 4. Walk off and on again.",
                Expect = "The pad lamp is on while you stand there — only on your device. The Once pad lights once and does not react again.",
                BuiltWith = "Trigger Event ×2 (Box Collider Is Trigger; Trigger Name `Head`; Pad: Delay 0; Once pad: Trigger Once, Delay 1); Job List / Job List Exit → the lamps · leave Trigger Tag Name empty · the same helper switches the area dressing of this hall per device (§4.6)",
                AlsoIn = "location, add-on, placed model, display scene",
                ManualCheck = "walk onto the pad: the lamp lights on your device only (the runner has no Head collider)",
                Footprint = Footprint.Floor,
                FloorWidth = 3f,
                FloorDepth = 3f,
                Build = ctx =>
                {
                    // Pad: on while the head is inside
                    var pad = _lTriggerPad(ctx, "Pad", new Vector3(-0.6f, 0f, 1.5f), Green);
                    var padLamp = _lPillarLamp(ctx, "Pad lamp", new Vector3(-0.6f, 0f, 2.35f), Green);
                    var padTrigger = DemoKit.Add<TriggerEvent>(pad.gameObject);
                    padTrigger.triggerName = "Head";
                    padTrigger.triggerOnce = false;
                    padTrigger.delay = 0f;
                    Wire.SetActive(padTrigger.jobList, padLamp, true);
                    Wire.SetActive(padTrigger.jobListExit, padLamp, false);

                    // Once pad: fires once, after one second
                    var oncePad = _lTriggerPad(ctx, "Once pad", new Vector3(0.75f, 0f, 1.5f), Amber);
                    var onceLamp = _lPillarLamp(ctx, "Once lamp", new Vector3(0.75f, 0f, 2.35f), Amber);
                    var onceTrigger = DemoKit.Add<TriggerEvent>(oncePad.gameObject);
                    onceTrigger.triggerName = "Head";
                    onceTrigger.triggerOnce = true;
                    onceTrigger.delay = 1f;
                    Wire.SetActive(onceTrigger.jobList, onceLamp, true);
                },
            };
            trigger.LocalIndicators.Add("Pad lamp");
            trigger.LocalIndicators.Add("Once lamp");
            yield return trigger;

            // --- L-25 Parent Constraint
            var constraint = new DemoSpec
            {
                Id = "l-parent-constraint",
                Feature = "Parent Constraint",
                WhatItDoes = "A Parent Constraint moves objects under this object when the session starts. The objects then follow it. Use it for parts that must stay separate in the editor but move together in RAUM.",
                Try = "1. Watch the plate and the two cubes.",
                Expect = "In the editor the cubes stand apart. In RAUM they turn with the plate.",
                BuiltWith = "Parent Constraint (Childs: the two cubes) on the turning plate",
                AlsoIn = "location, add-on, placed model, display scene",
                ManualCheck = "the cubes follow the plate",
                Footprint = Footprint.Small,
                Build = ctx =>
                {
                    var turntable = ctx.Group("Turntable", ctx.OnTop(0f, 0.28f));
                    var plate = ctx.Group("Plate", Vector3.zero, turntable);
                    ctx.Shape("Plate shape", PrimitiveType.Cylinder, new Vector3(0f, 0.01f, 0f), new Vector3(0.3f, 0.01f, 0.3f), ObjectAccent, plate);
                    ctx.Shape("Plate marker", PrimitiveType.Cube, new Vector3(0.1f, 0.025f, 0f), new Vector3(0.08f, 0.02f, 0.03f), White, plate);
                    var animator = turntable.gameObject.AddComponent<Animator>();
                    animator.runtimeAnimatorController = DemoAnimators.Controller("DemoTurntable", new (string, AnimatorControllerParameterType)[0],
                        new[] { ("Turn", DemoAnimators.Spin("Plate", 6f)) });

                    // Two loose cubes beside the plate: they stand apart until the session starts
                    var cubeA = ctx.Shape("Cube A", PrimitiveType.Cube, ctx.OnTop(-0.24f, 0.28f, 0.04f), Vector3.one * 0.07f, Blue);
                    var cubeB = ctx.Shape("Cube B", PrimitiveType.Cube, ctx.OnTop(0.24f, 0.28f, 0.04f), Vector3.one * 0.07f, Green);
                    var follow = plate.gameObject.AddComponent<ParentConstraint>();
                    follow.childs = new List<GameObject> { cubeA, cubeB };
                },
            };
            yield return constraint;

            // --- L-26 Optimize Performance
            var optimize = new DemoSpec
            {
                Id = "l-optimize-performance",
                Feature = "Optimize Performance",
                WhatItDoes = "An Optimize Performance makes mirror-like surfaces cheaper on headsets. The object takes its reflection from one point instead of mixing several. You see no difference here. The headset works less.",
                Try = "1. Compare the two spheres.",
                Expect = "Both look the same. The left one costs less on a Quest.",
                BuiltWith = "Optimize Performance (Probe Anchor) on the left sphere",
                AlsoIn = "location, add-on, placed model, display scene",
                Footprint = Footprint.Small,
                Build = ctx =>
                {
                    var chrome = DemoKit.Material("Paint_Chrome", new Color(0.82f, 0.84f, 0.88f));
                    chrome.SetFloat("_Metallic", 1f);
                    chrome.SetFloat("_Smoothness", 0.9f);
                    EditorUtility.SetDirty(chrome);

                    var optimized = ctx.Group("Optimized sphere", ctx.OnTop(-0.15f, 0.25f, 0.1f));
                    _lChromeSphere(optimized, chrome);
                    var anchor = ctx.Group("Probe anchor", ctx.OnTop(-0.15f, 0.25f, 0.3f));
                    var helper = optimized.gameObject.AddComponent<OptimizePerformance>();
                    helper.probeAnchor = anchor;
                    var plain = ctx.Group("Plain sphere", ctx.OnTop(0.15f, 0.25f, 0.1f));
                    _lChromeSphere(plain, chrome);
                },
            };
            yield return optimize;
        }

        /// <summary>A shiny sphere (0.16 m, no collider) below <paramref name="parent"/>.</summary>
        private static GameObject _lChromeSphere(Transform parent, Material material)
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Sphere";
            sphere.transform.SetParent(parent, false);
            sphere.transform.localScale = Vector3.one * 0.16f;
            UnityEngine.Object.DestroyImmediate(sphere.GetComponent<Collider>());
            sphere.GetComponent<Renderer>().sharedMaterial = material;
            return sphere;
        }

        /// <summary>A trigger box 1.2 x 1.2 m on the floor (empty object, mark as a child) for a Trigger Event.</summary>
        private static Transform _lTriggerPad(DemoStationBuilder ctx, string name, Vector3 position, Color color)
        {
            var pad = ctx.Group(name, position);
            var box = pad.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.2f, 2.4f, 1.2f);
            box.center = new Vector3(0f, 1.2f, 0f);
            ctx.Shape(name + " mark", PrimitiveType.Cube, new Vector3(0f, 0.006f, 0f), new Vector3(1.2f, 0.01f, 1.2f), color * 0.7f, pad);
            return pad;
        }

        /// <summary>A lamp on a thin pillar behind a pad (the pillar is static dressing; the lamp is off at start).</summary>
        private static GameObject _lPillarLamp(DemoStationBuilder ctx, string name, Vector3 floorPosition, Color color)
        {
            ctx.Decor(name + " pillar", PrimitiveType.Cube, floorPosition + new Vector3(0f, 0.5f, 0f), new Vector3(0.06f, 1f, 0.06f), new Color(0.42f, 0.43f, 0.46f));
            return ctx.Lamp(name, floorPosition + new Vector3(0f, 1.05f, 0f), color);
        }
    }
}
