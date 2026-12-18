using System.Collections.Generic;
using _App.AppAssets.Tools.ToolFactory;
using Raum.Sdk;
using UnityEditor;
using UnityEngine;

namespace RaumSdkTest.Demo
{
    public static partial class DemoCatalog
    {
        private static readonly Quaternion LFaceVisitor = Quaternion.Euler(0f, 180f, 0f);

        // Chunk C8 owns this file (L-21, L-22): Music Speaker Group, Sounds.
        [DemoGroup(DemoArea.Location, "Audio", 5)]
        private static IEnumerable<DemoSpec> Audio()
        {
            // --- L-21 Music Speaker Group
            var speakerGroup = new DemoSpec
            {
                Id = "l-music-speaker-group",
                Feature = "Music Speaker Group",
                WhatItDoes = "A Music Speaker Group controls a set of music speakers together: level, mute and fades. The music comes from the RAUM Music Box. Each device sets its own speakers, so you drive it from a shared switch.",
                Try = "1. Start music at this Music Box. 2. Press 50 %. 3. Press Fade out. 4. Press Fade in. 5. Switch Mute on.",
                Expect = "The music gets quieter and louder on both speakers. Fades take 2 seconds. Mute is a shared switch, so everyone's speakers go quiet together. People who come in later hear the start level.",
                BuiltWith = "Music Speaker Group (Speakers empty; Fade Seconds 2) · `SetLevel`, `FadeIn()`, `FadeOut()` from On Clicked act for the calling person only: a level set by a click does not reach late joiners — they hear the speakers' Start Level; Mute from the Toggle's state does · speakers: Range 6 m, Station = this station's Music Box, so no music bleeds into other stations",
                Needed = "Spawner_MusicStation + Spawner_MusicSpeaker ×2 (partners, Range 6 m, Station = this box), Interactive Button ×6",
                AlsoIn = "add-on, placed model, display scene",
                ManualCheck = "music in the RAUM app (the Music Box needs the workspace setting)",
                Footprint = Footprint.Floor,
                FloorWidth = 5f,
                FloorDepth = 4f,
                SyncedBudget = 9,
                Build = ctx =>
                {
                    // The station's own Music Box and two speakers below the group (Speakers empty = every speaker below it)
                    var boxObject = ctx.Spawner("Spawner_MusicStation", "Music Box", new Vector3(1.0f, 0f, 2.3f), LFaceVisitor);
                    var group = ctx.Group("Speaker group", new Vector3(1.0f, 0f, 3.2f));
                    var component = ctx.Add<MusicSpeakerGroup>(group.gameObject);
                    component.fadeSeconds = 2f;
                    var box = boxObject != null ? boxObject.GetComponent<ToolSpawnerBase>() : null;
                    _lSpeaker(ctx, group, "Speaker left", new Vector3(-0.8f, 1.2f, 0f), box);
                    _lSpeaker(ctx, group, "Speaker right", new Vector3(0.8f, 1.2f, 0f), box);

                    // A stand with the six controls (the Floor post carries only Reset)
                    var stand = ctx.Group("Control stand", new Vector3(-1.1f, 0f, 1.0f));
                    ctx.Decor("Control stand body", PrimitiveType.Cube, new Vector3(-1.1f, (DemoStationBuilder.TopHeight - 0.01f) * 0.5f, 1.0f),
                        new Vector3(2.0f, DemoStationBuilder.TopHeight - 0.01f, 0.3f), new Color(0.42f, 0.43f, 0.46f), solid: true);
                    var level100 = _lStandButton(ctx, stand, "Level 100", -0.75f, InteractiveButtonMode.Button, "100 %");
                    Wire.Call(level100.OnClicked, component.SetLevel, 1f);
                    var level50 = _lStandButton(ctx, stand, "Level 50", -0.45f, InteractiveButtonMode.Button, "50 %");
                    Wire.Call(level50.OnClicked, component.SetLevel, 0.5f);
                    var level0 = _lStandButton(ctx, stand, "Level 0", -0.15f, InteractiveButtonMode.Button, "0");
                    Wire.Call(level0.OnClicked, component.SetLevel, 0f);
                    Wire.Call(_lStandButton(ctx, stand, "Fade in", 0.15f, InteractiveButtonMode.Button, "Fade in").OnClicked, component.FadeIn);
                    Wire.Call(_lStandButton(ctx, stand, "Fade out", 0.45f, InteractiveButtonMode.Button, "Fade out").OnClicked, component.FadeOut);
                    var mute = _lStandButton(ctx, stand, "Mute", 0.75f, InteractiveButtonMode.Toggle, "Mute");
                    Wire.Call<bool>(mute.OnChanged, component.SetMuted);
                },
            };
            yield return speakerGroup;

            // --- L-22 Sounds (Unity Audio Source)
            var sounds = new DemoSpec
            {
                Id = "l-sounds",
                Feature = "Sounds (Unity Audio Source)",
                WhatItDoes = "A sound in RAUM is a Unity Audio Source. A sound that belongs to an object comes from where the object is, also when you turn your head. A sound for the whole room is heard everywhere alike.",
                Try = "1. Press Play under At the object. 2. Turn your head. 3. Press Play under Left-right only. 4. Press Play under Everywhere. 5. Walk away.",
                Expect = "The first sound stays at its sphere when you turn. The second moves only between your ears. Everywhere is as loud at the far end of the hall.",
                BuiltWith = "Audio Source ×3 — Spatial Blend 1 + Spatialize on + Doppler Level 0 (the rule); Spatial Blend 1 without Spatialize; Spatial Blend 0 (2D, only for announcements) · `Play()` from On Clicked · the Check lists 2D sources (`audio-heard-everywhere`) and sets Spatialize (`audio-not-spatialized`)",
                Needed = "Interactive Button ×3",
                AlsoIn = "location, add-on, placed model, display scene",
                ManualCheck = "in the headset, by ear",
                Footprint = Footprint.Medium,
                SyncedBudget = 3,
                AudioBudget = 3,
                Build = ctx =>
                {
                    var modes = new[]
                    {
                        (name: "At the object", x: -0.4f, hz: 520, blend: 1f, spatialize: true, color: ObjectAccent),
                        (name: "Left-right only", x: 0f, hz: 660, blend: 1f, spatialize: false, color: Blue),
                        (name: "Everywhere", x: 0.4f, hz: 880, blend: 0f, spatialize: false, color: Green),
                    };
                    foreach (var mode in modes)
                    {
                        var position = ctx.OnTop(mode.x, 0.35f, 0.12f);
                        ctx.Shape(mode.name + " sphere", PrimitiveType.Sphere, position, Vector3.one * 0.12f, mode.color);
                        var source = ctx.AudioTone(mode.name, position, mode.hz, 1f);
                        source.spatialBlend = mode.blend;
                        source.spatialize = mode.spatialize;
                        source.dopplerLevel = 0f;
                        ctx.Text(mode.name + " caption", position + new Vector3(0f, 0.12f, 0f), mode.name, 0.0038f);
                        var play = ctx.Button("Play " + mode.name, ctx.OnTop(mode.x, 0.1f), InteractiveButtonMode.Button, DriverGrey, "Play");
                        Wire.Call(play.OnClicked, source.Play);
                    }
                },
            };
            yield return sounds;

            // --- L-23 Sound Group + Sound Zone
            var soundZones = new DemoSpec
            {
                Id = "l-sound-zones",
                Feature = "Sound Group + Sound Zone",
                WhatItDoes = "A Sound Group makes a set of sounds louder or quieter together. A Sound Zone sets that loudness for the person inside it. Each person hears it by where they stand.",
                Try = "1. Press Play. 2. Walk from the yard into the hut. 3. Walk into the booth. 4. Walk out again.",
                Expect = "In the hut the outside hum gets quiet and the hut music gets loud. In the booth the hum stops. Outside, all comes back.",
                BuiltWith = "Sound Group ×2 (Outside: Ambience; Hut music: Music; Sources empty = the Audio Source below) · Sound Zone Yard (Priority 0: Hut music 0.2) · Hut, two trigger boxes as one L-shaped area (Priority 1: Outside 0.25, Hut music 1) · Booth (Priority 2: Outside 0, Hut music 0.4) · the higher Priority wins where zones overlap · Mute = the group's `SetMuted` · offline: RAUM/Sound Check",
                Needed = "Interactive Button ×3",
                AlsoIn = "location, add-on, placed model, display scene",
                ManualCheck = "in the headset, by ear",
                Footprint = Footprint.Floor,
                FloorWidth = 4.9f,
                FloorDepth = 4f,
                SyncedBudget = 3,
                AudioBudget = 2,
                Build = ctx =>
                {
                    // Two looping hums, 3D, heard within 8 m: the outside one in the yard, the music in the hut
                    AudioSource Loop(string group, Vector3 at, int hz, SoundCategory category, out SoundGroup component)
                    {
                        var holder = ctx.Group(group, at);
                        component = ctx.Add<SoundGroup>(holder.gameObject);
                        component.category = category;
                        var source = ctx.AudioTone(group + " source", Vector3.zero, hz, 1f, holder);
                        source.loop = true;
                        source.spatialize = true;
                        source.dopplerLevel = 0f;
                        source.maxDistance = 8f;
                        source.volume = 0.6f;
                        ctx.Shape(group + " sphere", PrimitiveType.Sphere, at, Vector3.one * 0.14f, category == SoundCategory.Music ? Blue : Green);
                        ctx.Text(group + " caption", at + new Vector3(0f, 0.16f, 0f), group, 0.0038f);
                        return source;
                    }
                    var outsideSource = Loop("Outside", new Vector3(-1.8f, 1.3f, 1.4f), 392, SoundCategory.Ambience, out var outside);
                    var musicSource = Loop("Hut music", new Vector3(1.2f, 1.3f, 3.4f), 587, SoundCategory.Music, out var music);

                    // Zones: trigger boxes below each zone object (left, right, front, back in station metres), each with a floor marker
                    var zones = ctx.Group("Zones", Vector3.zero);
                    SoundZone Zone(string name, int priority, Color color, params (float x0, float x1, float z0, float z1)[] boxes)
                    {
                        var holder = ctx.Group(name, Vector3.zero, zones);
                        var zone = ctx.Add<SoundZone>(holder.gameObject);
                        zone.priority = priority;
                        for (var i = 0; i < boxes.Length; i++)
                        {
                            var (x0, x1, z0, z1) = boxes[i];
                            var part = new GameObject(name + " box " + (i + 1));
                            part.transform.SetParent(holder, false);
                            part.transform.localPosition = new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f);
                            var box = part.AddComponent<BoxCollider>();
                            box.isTrigger = true;
                            box.size = new Vector3(x1 - x0, 2.6f, z1 - z0);
                            box.center = new Vector3(0f, 1.3f, 0f);
                            ctx.Decor(name + " floor " + (i + 1), PrimitiveType.Cube, new Vector3((x0 + x1) * 0.5f, 0.006f + priority * 0.004f, (z0 + z1) * 0.5f),
                                new Vector3(x1 - x0 - 0.04f, 0.01f, z1 - z0 - 0.04f), color);
                        }
                        return zone;
                    }
                    var yard = Zone("Yard", 0, LPanelColor, (-2.45f, 2.45f, 0.7f, 4f));
                    yard.groupLevels = new[] { new SoundGroupLevel { group = music, level = 0.2f } };
                    var hut = Zone("Hut", 1, Amber, (0.3f, 2.4f, 1.6f, 3.8f), (-0.9f, 0.3f, 2.6f, 3.8f));
                    hut.groupLevels = new[] { new SoundGroupLevel { group = outside, level = 0.25f }, new SoundGroupLevel { group = music, level = 1f } };
                    var booth = Zone("Booth", 2, Blue, (1.6f, 2.4f, 1.6f, 2.4f));
                    booth.groupLevels = new[] { new SoundGroupLevel { group = outside, level = 0f }, new SoundGroupLevel { group = music, level = 0.4f } };
                    ctx.Text("Hut label", new Vector3(0.6f, 0.03f, 3.35f), "Hut (2 boxes, one zone)", 0.0045f).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    ctx.Text("Booth label", new Vector3(2f, 0.03f, 2f), "Booth", 0.0045f).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    ctx.Text("Yard label", new Vector3(-1.6f, 0.03f, 2.8f), "Yard", 0.0045f).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                    // A stand at the front: Play, Stop, Mute (Outside)
                    var stand = ctx.Group("Control stand", new Vector3(-1.3f, 0f, 0.35f));
                    ctx.Decor("Control stand body", PrimitiveType.Cube, new Vector3(-1.3f, (DemoStationBuilder.TopHeight - 0.01f) * 0.5f, 0.35f),
                        new Vector3(1.1f, DemoStationBuilder.TopHeight - 0.01f, 0.3f), new Color(0.42f, 0.43f, 0.46f), solid: true);
                    var play = _lStandButton(ctx, stand, "Play", -0.3f, InteractiveButtonMode.Button, "Play");
                    Wire.Call(play.OnClicked, outsideSource.Play);
                    Wire.Call(play.OnClicked, musicSource.Play);
                    var stop = _lStandButton(ctx, stand, "Stop", 0f, InteractiveButtonMode.Button, "Stop");
                    Wire.Call(stop.OnClicked, outsideSource.Stop);
                    Wire.Call(stop.OnClicked, musicSource.Stop);
                    var mute = _lStandButton(ctx, stand, "Mute outside", 0.3f, InteractiveButtonMode.Toggle, "Mute outside");
                    Wire.Call<bool>(mute.OnChanged, outside.SetMuted);

                    // Where the checks stand (the runner's head is 1.6 m above a spot)
                    var spots = ctx.Group("Spots", Vector3.zero);
                    ctx.Group("Spot yard", new Vector3(-1.6f, 0f, 1.9f), spots);
                    ctx.Group("Spot hut", new Vector3(0.9f, 0f, 3.2f), spots);
                    ctx.Group("Spot hut side", new Vector3(-0.4f, 0f, 3.2f), spots);
                    ctx.Group("Spot booth", new Vector3(2f, 0f, 2f), spots);
                },
            };
            soundZones.Check("The zone with the higher Priority sets each group's level")
                .Do(Who.A, "enter", "Spots/Spot yard", seconds: 0.1f)
                .Expect(Who.A, "Outside", "sound-level:1", 3.5f)
                .Expect(Who.A, "Hut music", "sound-level:0.2", 3.5f)
                .Do(Who.A, "enter", "Spots/Spot hut", seconds: 0.1f)
                .Expect(Who.A, "Outside", "sound-level:0.25", 3.5f)
                .Expect(Who.A, "Hut music", "sound-level:1", 3.5f)
                .Do(Who.A, "enter", "Spots/Spot hut side", seconds: 0.1f)
                .Expect(Who.A, "Outside", "sound-level:0.25", 3.5f)
                .Do(Who.A, "enter", "Spots/Spot booth", seconds: 0.1f)
                .Expect(Who.A, "Outside", "sound-level:0", 3.5f)
                .Expect(Who.A, "Hut music", "sound-level:0.4", 3.5f)
                .Do(Who.A, "enter", "Spots/Spot yard", seconds: 0.1f)
                .Expect(Who.A, "Outside", "sound-level:1", 3.5f)
                .Expect(Who.A, "Hut music", "sound-level:0.2", 3.5f)
                .Do(Who.A, "leave", seconds: 0.1f);
            soundZones.Check("The workspace factor scales one category")
                .Do(Who.A, "sound-category", null, "Ambience=0.5", seconds: 0.1f)
                .Do(Who.A, "enter", "Spots/Spot yard", seconds: 0.1f)
                .Expect(Who.A, "Outside", "sound-level:0.5", 3.5f)
                .Expect(Who.A, "Hut music", "sound-level:0.2", 3.5f)
                .Do(Who.A, "sound-category", null, "default", seconds: 0.1f)
                .Expect(Who.A, "Outside", "sound-level:1", 3.5f)
                .Do(Who.A, "leave", seconds: 0.1f);
            soundZones.Check("Mute silences the group and keeps its level")
                .Do(Who.A, "enter", "Spots/Spot yard", seconds: 0.1f)
                .Do(Who.A, "press", "Control stand/Mute outside")
                .Expect(Who.A, "Outside", "sound-level:0", 3.5f)
                .Do(Who.A, "press", "Control stand/Mute outside")
                .Expect(Who.A, "Outside", "sound-level:1", 3.5f)
                .Do(Who.A, "leave", seconds: 0.1f);
            yield return soundZones;
        }

        /// <summary>A Spawner_MusicSpeaker below a group: Range 6 m (nothing outside the station), playing the station's own Music Box.</summary>
        private static void _lSpeaker(DemoStationBuilder ctx, Transform group, string name, Vector3 localPosition, ToolSpawnerBase box)
        {
            var instance = ctx.Spawner("Spawner_MusicSpeaker", name, localPosition, LFaceVisitor, group);
            if (instance == null) return;
            var speaker = instance.GetComponent<MusicSpeakerSpawner>();
            if (speaker == null) return;
            var so = new SerializedObject(speaker);
            so.FindProperty("range").floatValue = 6f;
            so.FindProperty("startLevel").floatValue = 1f;
            if (box != null) so.FindProperty("station").objectReferenceValue = box;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(speaker);
        }

        /// <summary>A button on top of a control stand (a group on the floor, its top at the plinth height) with its caption on the stand's front face.</summary>
        private static InteractiveButton _lStandButton(DemoStationBuilder ctx, Transform stand, string name, float x, InteractiveButtonMode mode, string caption)
        {
            var button = ctx.Button(name, new Vector3(x, DemoStationBuilder.TopHeight, 0f), mode, DriverGrey, null, stand);
            ctx.Text(name + " caption", new Vector3(x, DemoStationBuilder.TopHeight - 0.03f, -0.156f), caption, 0.0042f, stand);
            return button;
        }
    }
}
