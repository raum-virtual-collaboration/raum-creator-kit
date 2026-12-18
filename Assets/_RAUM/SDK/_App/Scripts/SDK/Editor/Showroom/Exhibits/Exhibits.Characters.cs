using System.Collections.Generic;
using Raum.Sdk;
using UnityEngine;

namespace RaumSdkTest.Showroom
{
    public static partial class ShowroomCatalog
    {
        private static readonly Color CharactersGreen = new Color(0.55f, 0.85f, 0.3f);

        /// <summary>
        /// Where a character appears: a low pedestal with a ghost outline and a note — the character itself is only
        /// there while someone stands on its field (and the speech service answers).
        /// </summary>
        private static Transform _characterSpot(ExhibitBuilder ctx, string name, Vector3 localPosition, string note)
        {
            var spot = ctx.Group(name, localPosition);
            spot.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            ctx.Shape("Pedestal", PrimitiveType.Cylinder, new Vector3(localPosition.x, 0.03f, localPosition.z), new Vector3(0.6f, 0.03f, 0.6f), new Color(0.3f, 0.32f, 0.36f));
            ctx.Shape("Outline light", PrimitiveType.Cylinder, new Vector3(localPosition.x, 0.065f, localPosition.z), new Vector3(0.64f, 0.004f, 0.64f), CharactersGreen, emissive: true);
            // In front of the pedestal, low: it must not cover the character once it stands there
            ctx.Text(name + " note", new Vector3(localPosition.x, 0.25f, localPosition.z - 0.45f), note, 0.0075f);
            return spot;
        }

        [ShowroomZone(ShowroomZone.Characters)]
        private static IEnumerable<ExhibitSpec> Characters()
        {
            // --- A talking character that speaks to visitors (Bot). SDK-148: the answering character (Bot Conversation)
            // is not in the SDK release and left this exhibit; its station is in the core demo only
            var character = new ExhibitSpec
            {
                Id = "talking-character",
                Title = "A talking character: it speaks to visitors",
                Try = "Step onto the green field; use Play/Pause and Next.",
                Expect = "The character appears and speaks its texts with captions, for everyone nearby; the cue lamp lights on its second sentence.",
                BuiltWith = "Presence Zone · Bot (Infobot body, Autoplay = Presence Zone, texts inline) · buttons → Toggle Pause, Next + Play · On Cue → the cue lamp",
                ManualCheck = "needs the RAUM speech service: the character appears, speaks and shows captions",
                Footprint = ExhibitFootprint.Floor,
                FloorWidth = 5.2f,
                FloorDepth = 2.6f,
                Build = ctx =>
                {
                    // Left: the info point. The zone stands next to the anchor, never below it (a zone below the Body
                    // Anchor moves with the body)
                    var infoArea = ctx.Area("Info point area", new Vector3(-1.0f, 0f, 0.9f), new Vector3(1.4f, 2.4f, 1.2f), CharactersGreen);
                    var infoZone = ctx.Add<PresenceZone>(infoArea);
                    var visitor = ctx.Light("Visitor light", new Vector3(-1.75f, 1.2f, 1.6f), CharactersGreen);
                    ctx.Caption(visitor.transform, "Someone is here");
                    Wire.SetActive(infoZone.OnCountReached, visitor, true);
                    Wire.SetActive(infoZone.OnCountDropped, visitor, false);

                    // The Infobot faces the anchor's forward (−Z, toward the visitors)
                    var speaking = _characterSpot(ctx, "Speaking character", new Vector3(-1.0f, 0f, 2.1f), "Speaks to you: appears here\nwhen you step onto the field");
                    var bot = ctx.Add<Bot>(speaking.gameObject);
                    bot.body = BotBodyKind.Infobot;
                    bot.autoplay = BotAutoplay.PresenceZone;
                    bot.presenceZone = infoZone;
                    bot.playOrder = BotPlayOrder.Sequence;
                    bot.language = "en-US";
                    bot.showCaptions = true;
                    bot.texts = new List<BotTextEntry>
                    {
                        new BotTextEntry { text = "Welcome to the info point. I am the RAUM Infobot.", mood = BotMood.Friendly },
                        new BotTextEntry { text = "With this sentence I send the cue lamp_on: the lamp next to me lights up.", mood = BotMood.Excited, cues = new[] { "lamp_on" } },
                        new BotTextEntry { text = "That is all. When you leave the field, I disappear again.", mood = BotMood.Neutral },
                    };

                    var cueLight = ctx.Light("Cue light", new Vector3(-0.45f, 1.2f, 2.1f), Warm);
                    ctx.Caption(cueLight.transform, "Cue");
                    // On Cue (string): a fixed-argument listener ignores the cue name
                    UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(bot.OnCue, cueLight.SetActive, true);
                    Wire.SetActive(bot.OnStarted, cueLight, false);

                    var playPause = ctx.Button("Play-Pause", ctx.OnPost(-0.3f), InteractiveButtonMode.Button, CharactersGreen, "Play/Pause");
                    Wire.Call(playPause.OnClicked, bot.TogglePause);
                    var playing = ctx.Light("Playing light", ctx.OnPost(-0.3f) + new Vector3(0f, 0.2f, 0.05f), CharactersGreen, size: 0.05f);
                    Wire.SetActive(bot.OnPlayingChanged, playing);
                    var next = ctx.Button("Next", ctx.OnPost(-0.1f), InteractiveButtonMode.Button, White, "Next");
                    Wire.Call(next.OnClicked, bot.Next);
                    Wire.Call(next.OnClicked, bot.Play);
                },
            };
            // Playing / cue follow the speech service, which the editor test may not reach
            character.LocalIndicators.Add("Playing light");
            character.LocalIndicators.Add("Cue light");
            character.Check("someone at the info point")
                .Do(Who.A, "enter", "Info point area", seconds: 0.2f)
                .Expect(Who.Everyone, "Visitor light", "on", 3f)
                .Do(Who.A, "leave", seconds: 0.2f)
                .Expect(Who.Everyone, "Visitor light", "off", 3f);
            yield return character;
        }
    }
}
