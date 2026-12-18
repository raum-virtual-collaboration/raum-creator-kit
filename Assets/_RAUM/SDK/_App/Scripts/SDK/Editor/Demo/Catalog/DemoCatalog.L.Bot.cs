using System.Collections.Generic;
using Raum.Sdk;
using UnityEditor.Animations;
using UnityEngine;

namespace RaumSdkTest.Demo
{
    public static partial class DemoCatalog
    {
        private static readonly Color LBotGreen = new Color(0.55f, 0.85f, 0.3f);

        // Chunk C8 owns this file (L-18 … L-20): Bot, Bot Body, Bot Conversation.
        [DemoGroup(DemoArea.Location, "Bot", 4)]
        private static IEnumerable<DemoSpec> BotStations()
        {
            // --- L-18 Bot
            var bot = new DemoSpec
            {
                Id = "l-bot",
                Feature = "Bot",
                WhatItDoes = "A Bot is a character that speaks texts you write. It has a voice, a moving mouth and captions. Everyone hears the same text at the same time. People who come in later hear the rest.",
                Try = "1. Press Play. 2. Press Play again to pause. 3. Press Play again to go on. 4. Press Next. 5. Press Stop.",
                Expect = "The character appears and speaks three texts in a row. The captions show the words. Playing and Paused show its state, for everyone. The first text takes a moment to prepare.",
                BuiltWith = "Bot (Body Infobot; Texts ×3; Play Order Sequence; Gap Seconds 1; Language en-US; Show Captions; Autoplay None) · `TogglePause()`, `Next()` + `Play()`, `Replay()`, `Stop()` from On Clicked · On Playing / Paused Changed → the lights, On Text Started → Value Display, On Failed → the Voice failed text",
                Needed = "Interactive Button ×4, Value Display",
                AlsoIn = "add-on, placed model, display scene",
                ManualCheck = "speaks only in the RAUM app with the voice service",
                Footprint = Footprint.Floor,
                FloorWidth = 4f,
                FloorDepth = 4f,
                SyncedBudget = 5,
                Build = ctx =>
                {
                    var spot = _lBotSpot(ctx, "Bot spot", new Vector3(0.6f, 0f, 2.2f), "The character appears here\nwhen it speaks");
                    var botComponent = ctx.Add<Bot>(spot.gameObject);
                    botComponent.body = BotBodyKind.Infobot;
                    botComponent.playOrder = BotPlayOrder.Sequence;
                    botComponent.gapSeconds = 1f;
                    botComponent.language = "en-US";
                    botComponent.showCaptions = true;
                    botComponent.hearingDistance = 8f;
                    botComponent.autoplay = BotAutoplay.None;
                    botComponent.texts = new List<BotTextEntry>
                    {
                        new BotTextEntry { text = "Hello. I am the Infobot of this demo.", mood = BotMood.Friendly },
                        new BotTextEntry { text = "I speak the texts that you write for me.", mood = BotMood.Neutral },
                        new BotTextEntry { text = "Press Next to hear this again.", mood = BotMood.Excited },
                    };

                    Wire.Call(ctx.Button("Play-Pause", ctx.OnPost(-0.38f), InteractiveButtonMode.Button, LBotGreen, "Play").OnClicked, botComponent.TogglePause);
                    var next = ctx.Button("Next", ctx.OnPost(-0.2f), InteractiveButtonMode.Button, DriverGrey, "Next");
                    Wire.Call(next.OnClicked, botComponent.Next);
                    Wire.Call(next.OnClicked, botComponent.Play);
                    Wire.Call(ctx.Button("Replay", ctx.OnPost(-0.02f), InteractiveButtonMode.Button, DriverGrey, "Replay").OnClicked, botComponent.Replay);
                    Wire.Call(ctx.Button("Stop", ctx.OnPost(0.16f), InteractiveButtonMode.Button, Red, "Stop").OnClicked, botComponent.Stop);

                    var playing = ctx.Light("Playing light", ctx.OnPost(-0.2f) + new Vector3(0f, 0.04f, 0.1f), Green, size: 0.05f);
                    Wire.SetActive(botComponent.OnPlayingChanged, playing);
                    var paused = ctx.Light("Paused light", ctx.OnPost(0.0f) + new Vector3(0f, 0.04f, 0.1f), Amber, size: 0.05f);
                    Wire.SetActive(botComponent.OnPausedChanged, paused);

                    var index = ctx.Readout("Text", ctx.OnPost(0.02f) + new Vector3(0f, 0.3f, 0f), "Text: ");
                    Wire.Call<int>(botComponent.OnTextStarted, index.SetNumber);
                    var failed = ctx.Text("Voice failed", ctx.OnPost(0.02f) + new Vector3(0f, 0.42f, 0f), "", 0.0045f);
                    failed.color = Red;
                    Wire.Text(botComponent.OnFailed, failed);
                },
            };
            // The state follows the speech service, which the editor test may not reach
            bot.LocalIndicators.Add("Playing light");
            bot.LocalIndicators.Add("Paused light");
            bot.LocalIndicators.Add("Text");
            bot.LocalIndicators.Add("Voice failed");
            bot.Check("Play starts the Bot for everyone, Stop ends it")
                .Do(Who.A, "press", "Play-Pause")
                .Expect(Who.Everyone, "Playing light", "on", 4f)
                .Do(Who.A, "press", "Stop")
                .Expect(Who.Everyone, "Playing light", "off", 4f);
            yield return bot;

            // --- L-19 Bot Body
            var body = new DemoSpec
            {
                Id = "l-bot-body",
                Feature = "Bot Body",
                WhatItDoes = "A Bot Body makes your own model the body of a Bot. Your Animator plays Appear, Idle, Thinking, Talking and Disappear. The mouth follows the voice. The head can turn to each viewer.",
                Try = "1. Press Play. 2. Walk around the robot while it speaks. 3. Wait until it finishes.",
                Expect = "The robot appears, thinks for a moment, then talks. Its grille lights with every sound. Its head turns to you on your device, and to each other person on theirs.",
                BuiltWith = "Bot Body on the robot's root (Animator with states Appear / Idle / Thinking / Talking / Disappear; Mouth Material Property `_Metallic`; Look At Bone = LookAt pivot, +Z out of the face) · Bot (Body Custom, Custom Body = this; On Caption Changed → the caption)",
                Needed = "Bot (partner, Body Custom, one text) with Interactive Button (Play)",
                AlsoIn = "add-on, placed model, display scene",
                ManualCheck = "in the RAUM app",
                Footprint = Footprint.Floor,
                FloorWidth = 4f,
                FloorDepth = 4f,
                SyncedBudget = 2,
                Build = ctx =>
                {
                    _lBotSpot(ctx, "Robot spot", new Vector3(0.6f, 0f, 2.2f), "The robot appears here\nwhen it speaks");

                    // The robot, facing the visitors (-Z): its local +Z is out of the face
                    var robot = ctx.Group("Robot", new Vector3(0.6f, 0f, 2.2f));
                    robot.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
                    var visual = ctx.Group("Visual", Vector3.zero, robot);
                    ctx.Shape("Robot body", PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), new Vector3(0.5f, 0.8f, 0.35f), LWallColor, visual);
                    var pivot = ctx.Group("LookAt pivot", new Vector3(0f, 1.15f, 0f), visual);
                    ctx.Shape("Robot head", PrimitiveType.Cube, Vector3.zero, new Vector3(0.36f, 0.28f, 0.3f), LPanelColor, pivot);
                    ctx.Shape("Robot eye left", PrimitiveType.Sphere, new Vector3(-0.08f, 0.05f, 0.152f), Vector3.one * 0.05f, Blue, pivot, emissive: true);
                    ctx.Shape("Robot eye right", PrimitiveType.Sphere, new Vector3(0.08f, 0.05f, 0.152f), Vector3.one * 0.05f, Blue, pivot, emissive: true);

                    // The grille: a skinned mesh renderer (Bot Body wants one) whose _Metallic opens with the voice
                    var grille = new GameObject("Speaker grille");
                    grille.transform.SetParent(pivot, false);
                    grille.transform.localPosition = new Vector3(0f, -0.07f, 0.155f);
                    grille.transform.localScale = new Vector3(0.18f, 0.06f, 0.02f);
                    var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    var cubeMesh = cube.GetComponent<MeshFilter>().sharedMesh;
                    UnityEngine.Object.DestroyImmediate(cube);
                    var skinned = grille.AddComponent<SkinnedMeshRenderer>();
                    skinned.sharedMesh = cubeMesh;
                    skinned.sharedMaterial = DemoKit.Material("Paint_Bot grille", new Color(0.9f, 0.9f, 0.6f));
                    skinned.rootBone = grille.transform;

                    var animator = robot.gameObject.AddComponent<Animator>();
                    animator.runtimeAnimatorController = DemoAnimators.Controller("DemoBotRobot", new (string, AnimatorControllerParameterType)[0],
                        new[]
                        {
                            ("Idle", DemoAnimators.Hold("Visual")),
                            ("Appear", DemoAnimators.Scale("Visual", 0.05f, 1f, 0.6f)),
                            ("Thinking", DemoAnimators.Clip("Thinking", true, c => c.SetCurve("Visual", typeof(Transform), "localEulerAnglesRaw.z",
                                new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.4f, 4f), new Keyframe(0.8f, -4f), new Keyframe(1.2f, 0f))))),
                            ("Talking", DemoAnimators.Clip("Talking", true, c => c.SetCurve("Visual", typeof(Transform), "m_LocalPosition.y",
                                new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.25f, 0.03f), new Keyframe(0.5f, 0f))))),
                            ("Disappear", DemoAnimators.Scale("Visual", 1f, 0.05f, 0.6f)),
                        },
                        DemoAnimators.Transition.After("Appear", "Idle"));

                    var botBody = ctx.Add<BotBody>(robot.gameObject);
                    botBody.animator = animator;
                    botBody.mouthRenderer = skinned;
                    botBody.mouthMaterialProperty = "_Metallic";
                    botBody.lookAtBone = pivot;

                    var botComponent = ctx.Add<Bot>(ctx.Group("Bot", new Vector3(0.6f, 0f, 2.2f)).gameObject);
                    botComponent.body = BotBodyKind.Custom;
                    botComponent.customBody = botBody;
                    botComponent.language = "en-US";
                    botComponent.showCaptions = true;
                    botComponent.autoplay = BotAutoplay.None;
                    botComponent.texts = new List<BotTextEntry>
                    {
                        new BotTextEntry { text = "Hello. This robot is a Bot Body. Watch my grille light up while I talk.", mood = BotMood.Friendly },
                    };

                    Wire.Call(ctx.Button("Play", ctx.OnPost(-0.2f), InteractiveButtonMode.Button, LBotGreen, "Play").OnClicked, botComponent.Play);
                    var caption = ctx.Text("Robot caption text", new Vector3(0.6f, 1.95f, 2.2f), "", 0.0055f);
                    Wire.Text(botComponent.OnCaptionChanged, caption);
                },
            };
            body.LocalIndicators.Add("Robot caption text");
            body.Check("Play runs without error")
                .Do(Who.A, "press", "Play")
                .Do(Who.A, "wait", null, "1", 0f)
                .Expect(Who.Everyone, "Robot", "on");
            yield return body;

            // SDK-148: L-20 Bot Conversation lives in Editor/Core/DemoCatalog.L.BotConversation.cs (core only) until the relay ships
        }

        /// <summary>
        /// Where a character appears: a low pedestal with a glowing outline and a note. The character itself is there only
        /// while it speaks. The returned anchor faces -Z (toward the visitors); put the Bot component on it.
        /// </summary>
        private static Transform _lBotSpot(DemoStationBuilder ctx, string name, Vector3 position, string note)
        {
            var spot = ctx.Group(name, position);
            spot.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            ctx.Decor(name + " pedestal", PrimitiveType.Cylinder, new Vector3(position.x, 0.03f, position.z), new Vector3(0.6f, 0.03f, 0.6f), LPanelColor);
            var outline = ctx.Shape(name + " outline light", PrimitiveType.Cylinder, new Vector3(position.x, 0.065f, position.z), new Vector3(0.64f, 0.004f, 0.64f), LBotGreen, ctx.Dressing, emissive: true);
            DemoKit.MarkStatic(outline);
            // In front of the pedestal and low: it must not cover the character
            ctx.Text(name + " caption", new Vector3(position.x, 0.25f, position.z - 0.5f), note, 0.0045f);
            return spot;
        }
    }
}
