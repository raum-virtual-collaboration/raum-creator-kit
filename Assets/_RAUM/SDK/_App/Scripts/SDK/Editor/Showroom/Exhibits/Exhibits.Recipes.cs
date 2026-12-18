using System.Collections.Generic;
using _App.AppAssets.Tools.ToolFactory;
using _App.Scripts.Animations.Animator;
using Raum.Sdk;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RaumSdkTest.Showroom
{
    /// <summary>
    /// The composed stations, each in the zone of its main components. Built exactly as designed, so a customer can
    /// read the wiring off the prefab.
    /// </summary>
    public static partial class ShowroomCatalog
    {
        private static readonly Color RecipeGold = new Color(1f, 0.8f, 0.2f);
        private static readonly Color RecipeStone = new Color(0.45f, 0.46f, 0.5f);

        [ShowroomZone(ShowroomZone.LogicAndValues)]
        private static IEnumerable<ExhibitSpec> RecipesLogic()
        {
            // --- 7.4 A quiz with several questions and a result
            var quiz = new ExhibitSpec
            {
                Id = "quiz",
                Title = "A quiz with questions and a result",
                Try = "Press Start. Answer both questions (Q1: B, Q2: A are right), press Next until the result shows. Start again and answer one wrong.",
                Expect = "The chosen answer is marked for everyone. Both right: the Passed light is on; with a wrong answer the result shows Failed. The result ends the round: a row with the number of correct answers — once per question, however often you changed.",
                BuiltWith = "Synced Selector 'Questions' (one option per question + Result, Next → SelectNext) · one Synced Selector per question (answers as Button-mode options, Active When Selected = the mark) · the right option's On Selected → Record Store MarkOnce(\"q1\") · Event Gate At Least 2 with sources 'Option is selected' → Passed light · Event Gate Failed: source 'Questions at Result' + an input set by Passed's On Unsatisfied / On Satisfied · Result option On Selected → Complete() · Record Table (Mark Count = Correct) · Reset Area (Keep Record Stores)",
                Footprint = ExhibitFootprint.Large,
                HasReset = false,
                Build = ctx =>
                {
                    // 1 Station root: a reset that keeps the records
                    var area = ctx.Add<ResetArea>(ctx.Root.gameObject);
                    area.keepRecordStores = true;
                    var store = _trainingStore(ctx, "Quiz store", 10);
                    var open = ctx.Light("Round open light", ctx.OnTop(-0.9f, 0.3f, 0.08f), Green, size: 0.05f);
                    Wire.SetActive(store.OnAttemptRunning, open, true);
                    Wire.SetActive(store.OnNoAttemptRunning, open, false);
                    ctx.Caption(open.transform, "Round open");

                    // 2 Questions as steps: one panel per question and the result
                    var panel = ctx.Group("Panel", ctx.OnTop(-0.3f, 0.6f, 0.3f));
                    ctx.Shape("Frame", PrimitiveType.Cube, new Vector3(0f, 0f, 0.012f), new Vector3(0.9f, 0.2f, 0.02f), new Color(0.1f, 0.1f, 0.12f), panel);
                    var questions = ctx.Add<SyncedSelector>(panel.gameObject);
                    var pages = new List<SelectorOption>();
                    foreach (var (name, text) in new[]
                             {
                                 ("Question 1", "Q1: 2 + 2 = ?   A: 3   B: 4"),
                                 ("Question 2", "Q2: Capital of France?   A: Paris   B: Rome"),
                                 ("Result", "Result: see the table"),
                             })
                    {
                        var page = ctx.Text(name, new Vector3(0f, 0f, -0.015f), text, 0.006f, panel).gameObject;
                        var option = new SelectorOption { label = name, activeWhenSelected = new[] { page } };
                        ShowroomKit.InitEvents(option);
                        pages.Add(option);
                    }

                    questions.options = pages.ToArray();
                    questions.startSelection = 0;
                    var next = ctx.Button("Next", ctx.OnTop(-0.72f, 0.12f), InteractiveButtonMode.Button, White, "Next");
                    next.networked = false;
                    Wire.Call(next.OnClicked, questions.SelectNext);

                    // 3 Answers: a selector per question; the right option marks the attempt once
                    SyncedSelector Answers(string question, float x, int correct)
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
                            ShowroomKit.InitEvents(option);
                            options.Add(option);
                        }

                        selector.options = options.ToArray();
                        selector.startSelection = -1;
                        selector.pressAgainToDeselect = false;
                        // A state event, but MarkOnce lands once per attempt however often it is called
                        Wire.Call(selector.options[correct].OnSelected, store.MarkOnce, question.ToLowerInvariant());
                        return selector;
                    }

                    var answers1 = Answers("Q1", -0.45f, 1);
                    var answers2 = Answers("Q2", -0.05f, 0);

                    // 4 A round: Start begins it (and the reset puts every selector back), the result completes it
                    var start = ctx.Button("Start", ctx.OnTop(-0.9f, 0.12f), InteractiveButtonMode.Button, Green, "Start");
                    Wire.Call(start.OnClicked, store.Begin);
                    Wire.Call(store.OnAttemptStarted, area.ResetAll);
                    Wire.Call(questions.options[2].OnSelected, store.Complete);

                    // 5 Passed: both right (At Least 2 of the two question inputs)
                    var passedObject = ctx.Group("Passed gate", ctx.OnTop(0.24f, 0.45f));
                    var passedLight = ctx.Light("Passed light", new Vector3(0f, 0.12f, 0f), Green, size: 0.07f, parent: passedObject);
                    var passed = ctx.Add<EventGate>(passedObject.gameObject);
                    passed.inputs = new[] { "Q1 right", "Q2 right" };
                    passed.sources = new[]
                    {
                        new EventGateSource { component = answers1, state = EventGateSourceState.SelectorAtOption, number = 1 },
                        new EventGateSource { component = answers2, state = EventGateSourceState.SelectorAtOption, number = 0 },
                    };
                    passed.mode = EventGateMode.AtLeast;
                    passed.requiredCount = 2;
                    Wire.SetActive(passed.OnSatisfied, passedLight, true);
                    Wire.SetActive(passed.OnUnsatisfied, passedLight, false);
                    ctx.Caption(passedLight.transform, "Passed");

                    // Failed: the result is shown and Passed is not satisfied (Passed's state events set input 1 both
                    // ways, also once at start)
                    var failedObject = ctx.Group("Failed gate", ctx.OnTop(0.24f, 0.45f));
                    var failedLight = ctx.Light("Failed light", new Vector3(0f, 0.3f, 0f), Red, size: 0.07f, parent: failedObject);
                    var failed = ctx.Add<EventGate>(failedObject.gameObject);
                    failed.inputs = new[] { "Result shown", "Not passed" };
                    failed.sources = new[] { new EventGateSource { component = questions, state = EventGateSourceState.SelectorAtOption, number = 2 } };
                    failed.mode = EventGateMode.AllOf;
                    Wire.Call(passed.OnUnsatisfied, failed.SetInputOn, 1);
                    Wire.Call(passed.OnSatisfied, failed.SetInputOff, 1);
                    Wire.SetActive(failed.OnSatisfied, failedLight, true);
                    Wire.SetActive(failed.OnUnsatisfied, failedLight, false);
                    ctx.Caption(failedLight.transform, "Failed");

                    // 6 Results
                    _trainingTable(ctx, store, ctx.OnTop(0.7f, 0.6f, 0.25f), new[]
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
            quiz.Check("both right: passed, a row with 2 correct answers")
                .Do(Who.A, "press", "Start", seconds: 1.2f).Expect(Who.Everyone, "Round open light", "on")
                .Do(Who.A, "press", "Q1 B").Expect(Who.Everyone, "Q1 B light", "on").Expect(Who.Everyone, "Passed gate/Passed light", "off")
                .Do(Who.B, "press", "Q2 A").Expect(Who.Everyone, "Q2 A light", "on").Expect(Who.Everyone, "Passed gate/Passed light", "on")
                .Do(Who.A, "press", "Next").Do(Who.A, "press", "Next").Expect(Who.Everyone, "Panel/Result", "on")
                .Expect(Who.Everyone, "Results/Table", "text:1   2", 3f).Expect(Who.Everyone, "Round open light", "off")
                .Expect(Who.Everyone, "Failed gate/Failed light", "off");
            quiz.Check("an answer changed back and forth counts once; one wrong: failed")
                .Do(Who.B, "press", "Start", seconds: 1.2f).Expect(Who.Everyone, "Round open light", "on")
                .Expect(Who.Everyone, "Q1 B light", "off").Expect(Who.Everyone, "Panel/Question 1", "on")
                .Do(Who.A, "press", "Q1 B").Do(Who.A, "press", "Q1 A").Do(Who.A, "press", "Q1 B")
                .Expect(Who.Everyone, "Passed gate/Passed light", "off")
                .Do(Who.A, "press", "Next").Do(Who.A, "press", "Next").Expect(Who.Everyone, "Panel/Result", "on")
                .Expect(Who.Everyone, "Results/Table", "text:2   1", 3f).Expect(Who.Everyone, "Failed gate/Failed light", "on");
            yield return quiz;

            // --- 7.8 Something revealed once, and it stays revealed
            var reveal = new ExhibitSpec
            {
                Id = "once-only-reveal",
                Title = "Revealed once, stays revealed",
                Try = "Lay the key into the glowing frame, then take it out again. Press Reset; then ring the bell instead — a second way to reveal.",
                Expect = "The treasure appears for everyone when the key snaps in and stays even after the key is taken out — until Reset. The bell reveals it too.",
                BuiltWith = "Synced Selector 'Reveal' (option 0 hidden, 1 shown: Active When Selected = the treasure) · Snap Drop Zone On Snapped → Select(1), On Unsnapped not wired (no back edge) · Bell (Button) On Clicked → Select(1) · the Reset Area puts the selector back to 0",
                Footprint = ExhibitFootprint.Medium,
                Build = ctx =>
                {
                    var revealObject = ctx.Group("Reveal", ctx.OnTop(0.3f, 0.4f));
                    var selector = ctx.Add<SyncedSelector>(revealObject.gameObject);
                    var treasure = ctx.Shape("Treasure", PrimitiveType.Sphere, new Vector3(0f, 0.12f, 0f), Vector3.one * 0.14f, RecipeGold, revealObject, emissive: true);
                    ctx.Shape("Pedestal", PrimitiveType.Cylinder, new Vector3(0f, 0.025f, 0f), new Vector3(0.12f, 0.025f, 0.12f), RecipeStone, revealObject);
                    var hidden = new SelectorOption { label = "Hidden" };
                    ShowroomKit.InitEvents(hidden);
                    var shown = new SelectorOption { label = "Shown", activeWhenSelected = new[] { treasure } };
                    ShowroomKit.InitEvents(shown);
                    selector.options = new[] { hidden, shown };
                    selector.startSelection = 0;

                    ctx.Grabbable("Key", PrimitiveType.Cube, ctx.OnTop(-0.45f, 0.35f), new Vector3(0.03f, 0.02f, 0.1f), RecipeGold, "key");
                    var place = ctx.Place("Place", ctx.OnTop(-0.2f, 0.35f), new Vector3(0.14f, 0.1f, 0.16f), "Key place", new[] { "key" });
                    if (place != null)
                    {
                        // Only the forward edge: taking the key out hides nothing
                        Wire.Call(place.OnSnapped, selector.Select, 1);
                        ctx.Changed(place);
                    }

                    var bell = ctx.Button("Bell", ctx.OnTop(0.0f, 0.1f), InteractiveButtonMode.Button, Warm, "Bell (reveals too)");
                    Wire.Call(bell.OnClicked, selector.Select, 1);
                },
            };
            reveal.Check("snapped in: shown; taken out: still shown; reset: hidden; the bell shows it too")
                .Expect(Who.Everyone, "Reveal/Treasure", "off")
                .Do(Who.A, "snap", "Place", "Key", 0.6f).Expect(Who.Everyone, "Reveal/Treasure", "on")
                .Do(Who.B, "unsnap", "Place", null, 0.8f).Expect(Who.Everyone, "Reveal/Treasure", "on")
                .Do(Who.A, "press", "Reset", seconds: 1.2f).Expect(Who.Everyone, "Reveal/Treasure", "off")
                .Do(Who.B, "press", "Bell").Expect(Who.Everyone, "Reveal/Treasure", "on");
            yield return reveal;
        }

        [ShowroomZone(ShowroomZone.MovingParts)]
        private static IEnumerable<ExhibitSpec> RecipesMovingParts()
        {
            // --- 7.7 A fader or lever that dims the light and the music
            var fader = new ExhibitSpec
            {
                Id = "fader",
                Title = "A fader that dims a light",
                Try = "Grab the blue knob and slide it; or press Dark and Bright.",
                Expect = "The lamp brightens with the fader — the same for everyone, also after a reload. The small lights show the two ends.",
                BuiltWith = "Interactive Slide (Axis X, 0…0.3, Grab Colliders = the knob, Save With Session) · On Normalized Changed → Animator Set Float (Motion Time of a dark-to-bright clip) · buttons → SetNormalized(0 / 1) · no Synced Value",
                ManualCheck = "slide it by hand: the lamp follows the knob",
                Footprint = ExhibitFootprint.Medium,
                Build = ctx =>
                {
                    ctx.Shape("Rail", PrimitiveType.Cube, ctx.OnTop(-0.15f, 0.4f, 0.01f), new Vector3(0.44f, 0.02f, 0.05f), MovingMetal);
                    var guide = ctx.Group("Fader guide", ctx.OnTop(-0.3f, 0.4f, 0.025f));
                    var slide = ctx.Add<InteractiveSlide>(guide.gameObject);
                    slide.axis = SlideAxis.X;
                    slide.minPosition = 0f;
                    slide.maxPosition = 0.3f;
                    slide.moveSpeed = 0.5f;
                    var knob = _movingSolid(ctx, "Knob", new Vector3(0f, 0.02f, 0f), new Vector3(0.04f, 0.04f, 0.07f), MovingHandle, guide);
                    slide.grabColliders = new[] { knob.GetComponent<Collider>() };

                    // The lamp: an Animator whose single state plays dark → bright by the "level" parameter (Motion Time)
                    var lamp = ctx.Group("Lamp", ctx.OnTop(0.3f, 0.45f, 0.1f));
                    ctx.Shape("Stand", PrimitiveType.Cylinder, new Vector3(0f, 0.1f, 0f), new Vector3(0.02f, 0.1f, 0.02f), MovingMetal, lamp);
                    var bulb = ctx.Shape("Bulb", PrimitiveType.Sphere, new Vector3(0f, 0.24f, 0f), Vector3.one * 0.04f, Warm, lamp, emissive: true);
                    var animator = lamp.gameObject.AddComponent<Animator>();
                    animator.runtimeAnimatorController = _faderController(bulb.name);
                    var setFloat = lamp.gameObject.AddComponent<AnimatorSetFloat>();
                    var so = new SerializedObject(setFloat);
                    so.FindProperty("parameterName").stringValue = "level";
                    so.FindProperty("animator").objectReferenceValue = animator;
                    so.FindProperty("animationDuration").floatValue = 0f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    Wire.Call<float>(slide.OnNormalizedChanged, setFloat.SetValue);

                    var dark = ctx.Button("Dark", ctx.OnTop(-0.5f, 0.12f), InteractiveButtonMode.Button, RecipeStone, "Dark");
                    Wire.Call(dark.OnClicked, slide.SetNormalized, 0f);
                    var bright = ctx.Button("Bright", ctx.OnTop(-0.33f, 0.12f), InteractiveButtonMode.Button, Warm, "Bright");
                    Wire.Call(bright.OnClicked, slide.SetNormalized, 1f);

                    var lights = ctx.Group("Lights", ctx.OnTop(0.3f, 0.45f, 0.4f));
                    var off = ctx.Light("Off light", new Vector3(-0.06f, 0f, 0f), RecipeStone, parent: lights);
                    var full = ctx.Light("Full light", new Vector3(0.06f, 0f, 0f), Warm, parent: lights);
                    Wire.SetActive(slide.OnAtMinChanged, off);
                    Wire.SetActive(slide.OnAtMaxChanged, full);
                    ctx.Caption(off.transform, "Dark");
                    ctx.Caption(full.transform, "Bright");
                },
            };
            fader.Check("bright and dark for everyone")
                .Expect(Who.Everyone, "Lights/Off light", "on")
                .Do(Who.A, "press", "Bright", seconds: 1.2f).Expect(Who.Everyone, "Lights/Full light", "on", 3f).Expect(Who.Everyone, "Fader guide", "position:0.3")
                .Do(Who.B, "press", "Dark", seconds: 1.2f).Expect(Who.Everyone, "Lights/Off light", "on", 3f).Expect(Who.Everyone, "Fader guide", "position:0");
            fader.Check("left bright for the late joiner")
                .Do(Who.A, "press", "Bright", seconds: 1.2f).Expect(Who.Everyone, "Lights/Full light", "on", 3f);
            yield return fader;

            // --- 7.7, the music half: a volume fader for a speaker group
            var musicFader = new ExhibitSpec
            {
                Id = "music-fader",
                Title = "A volume fader for the music",
                Try = "Start a track at the music station. Slide the blue knob, or press Quiet and Loud.",
                Expect = "The speaker gets louder and quieter with the fader — the same level for everyone, also after a reload.",
                BuiltWith = "Interactive Slide (Axis X, 0…0.3, Grab Colliders = the knob, Save With Session) · On Normalized Changed → Music Speaker Group SetLevel · a Spawner_MusicStation and a Spawner_MusicSpeaker playing it in the group · buttons → SetNormalized(0 / 1)",
                ManualCheck = "start music and slide by hand: the level follows the knob",
                Footprint = ExhibitFootprint.Wide,
                Build = ctx =>
                {
                    ctx.Shape("Rail", PrimitiveType.Cube, ctx.OnTop(-0.9f, 0.4f, 0.01f), new Vector3(0.44f, 0.02f, 0.05f), MovingMetal);
                    var guide = ctx.Group("Fader guide", ctx.OnTop(-1.05f, 0.4f, 0.025f));
                    var slide = ctx.Add<InteractiveSlide>(guide.gameObject);
                    slide.axis = SlideAxis.X;
                    slide.minPosition = 0f;
                    slide.maxPosition = 0.3f;
                    slide.moveSpeed = 0.5f;
                    var knob = _movingSolid(ctx, "Knob", new Vector3(0f, 0.02f, 0f), new Vector3(0.04f, 0.04f, 0.07f), MovingHandle, guide);
                    slide.grabColliders = new[] { knob.GetComponent<Collider>() };

                    // The station plays, the speaker in the group follows the fader's level on every device
                    var station = _musicStation(ctx.Root, "Music station", ctx.OnTop(0.1f, 0.45f));
                    var music = ctx.Group("Music", ctx.OnTop(0.9f, 0.45f));
                    var group = ctx.Add<MusicSpeakerGroup>(music.gameObject);
                    var speaker = _musicSpeaker(music, "Speaker", Vector3.zero, station, 1f);
                    if (speaker != null) group.speakers = new[] { speaker };
                    Wire.Call<float>(slide.OnNormalizedChanged, group.SetLevel);

                    var quiet = ctx.Button("Quiet", ctx.OnTop(-1.35f, 0.1f), InteractiveButtonMode.Button, RecipeStone, "Quiet");
                    Wire.Call(quiet.OnClicked, slide.SetNormalized, 0f);
                    var loud = ctx.Button("Loud", ctx.OnTop(-1.18f, 0.1f), InteractiveButtonMode.Button, Warm, "Loud");
                    Wire.Call(loud.OnClicked, slide.SetNormalized, 1f);

                    var lights = ctx.Group("Lights", ctx.OnTop(-0.9f, 0.4f, 0.3f));
                    var off = ctx.Light("Quiet light", new Vector3(-0.06f, 0f, 0f), RecipeStone, parent: lights);
                    var full = ctx.Light("Loud light", new Vector3(0.06f, 0f, 0f), Warm, parent: lights);
                    Wire.SetActive(slide.OnAtMinChanged, off);
                    Wire.SetActive(slide.OnAtMaxChanged, full);
                },
            };
            musicFader.Check("quiet and loud for everyone")
                .Expect(Who.Everyone, "Lights/Quiet light", "on")
                .Do(Who.A, "press", "Loud", seconds: 1.2f).Expect(Who.Everyone, "Lights/Loud light", "on", 3f).Expect(Who.Everyone, "Fader guide", "position:0.3")
                .Do(Who.B, "press", "Quiet", seconds: 1.2f).Expect(Who.Everyone, "Lights/Quiet light", "on", 3f).Expect(Who.Everyone, "Fader guide", "position:0");
            yield return musicFader;

            // --- Unity built-ins: a slide's number straight into a Unity property (no Animator in between)
            var toneFader = new ExhibitSpec
            {
                Id = "tone-fader",
                Title = "Two faders that play a tone",
                Try = "Slide Volume up to hear the tone, then slide Pitch. Or press Low, High, Silent and Loud.",
                Expect = "The tone gets louder and higher with the knobs, the bar grows with the pitch — the same for everyone.",
                BuiltWith = "Two Interactive Slides · Pitch slide On Normalized Changed → AudioSource pitch and UI Image fillAmount (Dynamic float) · Volume slide On Normalized Changed → AudioSource volume (Dynamic float) · AudioSource Loop + Play On Awake with a tone clip · no script, no Animator",
                ManualCheck = "listen: Volume makes the tone louder, Pitch higher; the bar follows Pitch",
                Footprint = ExhibitFootprint.Medium,
                Build = ctx =>
                {
                    InteractiveSlide Fader(string name, float x, float z, float min, float max)
                    {
                        ctx.Shape(name + " rail", PrimitiveType.Cube, ctx.OnTop(x, 0.35f, 0.01f), new Vector3(0.05f, 0.02f, 0.34f), MovingMetal);
                        var guide = ctx.Group(name + " fader", ctx.OnTop(x, z, 0.025f));
                        var slide = ctx.Add<InteractiveSlide>(guide.gameObject);
                        slide.axis = SlideAxis.Z;
                        slide.minPosition = min;
                        slide.maxPosition = max;
                        slide.moveSpeed = 0.5f;
                        var knob = _movingSolid(ctx, "Knob", new Vector3(0f, 0.02f, 0f), new Vector3(0.07f, 0.04f, 0.04f), MovingHandle, guide);
                        slide.grabColliders = new[] { knob.GetComponent<Collider>() };
                        return slide;
                    }

                    // Pitch starts in the middle (built pose = 0, range -0.15…0.15), volume at the bottom (silent)
                    var pitch = Fader("Pitch", -0.35f, 0.35f, -0.15f, 0.15f);
                    var volume = Fader("Volume", -0.1f, 0.2f, 0f, 0.3f);
                    ctx.Caption(pitch.transform, "Pitch");
                    ctx.Caption(volume.transform, "Volume");

                    var speaker = ctx.Group("Speaker", ctx.OnTop(0.35f, 0.4f, 0.1f));
                    ctx.Shape("Box", PrimitiveType.Cube, Vector3.zero, new Vector3(0.16f, 0.2f, 0.12f), RecipeStone, speaker);
                    var audio = speaker.gameObject.AddComponent<AudioSource>();
                    audio.clip = _toneClip();
                    audio.loop = true;
                    audio.playOnAwake = true;
                    audio.volume = 0f;
                    audio.spatialBlend = 1f;
                    audio.spatialize = true;
                    audio.minDistance = 1f;
                    audio.maxDistance = 8f;
                    Wire.Call<float>(pitch.OnNormalizedChanged, (UnityEngine.Events.UnityAction<float>)System.Delegate.CreateDelegate(typeof(UnityEngine.Events.UnityAction<float>), audio, "set_pitch"));
                    Wire.Call<float>(volume.OnNormalizedChanged, (UnityEngine.Events.UnityAction<float>)System.Delegate.CreateDelegate(typeof(UnityEngine.Events.UnityAction<float>), audio, "set_volume"));

                    // Right behind the Pitch fader it follows (above the speaker it floated apart from both faders)
                    var bar = _fillBar(ctx, "Pitch bar", ctx.OnTop(-0.35f, 0.6f, 0.1f));
                    ctx.Text("Pitch bar caption", ctx.OnTop(-0.35f, 0.6f, 0.155f), "Pitch", 0.0042f);
                    Wire.Call<float>(pitch.OnNormalizedChanged, (UnityEngine.Events.UnityAction<float>)System.Delegate.CreateDelegate(typeof(UnityEngine.Events.UnityAction<float>), bar, "set_fillAmount"));

                    var low = ctx.Button("Low", ctx.OnTop(-0.5f, 0.1f), InteractiveButtonMode.Button, RecipeStone, "Low");
                    Wire.Call(low.OnClicked, pitch.SetNormalized, 0.2f);
                    var high = ctx.Button("High", ctx.OnTop(-0.35f, 0.1f), InteractiveButtonMode.Button, Warm, "High");
                    Wire.Call(high.OnClicked, pitch.SetNormalized, 1f);
                    var silent = ctx.Button("Silent", ctx.OnTop(-0.15f, 0.1f), InteractiveButtonMode.Button, RecipeStone, "Silent");
                    Wire.Call(silent.OnClicked, volume.SetNormalized, 0f);
                    var loud = ctx.Button("Loud", ctx.OnTop(0.0f, 0.1f), InteractiveButtonMode.Button, Warm, "Loud");
                    Wire.Call(loud.OnClicked, volume.SetNormalized, 1f);
                },
            };
            toneFader.Check("pitch and volume knobs move for everyone")
                .Do(Who.A, "press", "High", seconds: 1.2f).Expect(Who.Everyone, "Pitch fader", "position:0.15", 3f)
                .Do(Who.B, "press", "Loud", seconds: 1.2f).Expect(Who.Everyone, "Volume fader", "position:0.3", 3f);
            yield return toneFader;
        }

        /// <summary>A looping 1 s tone (220 Hz with a soft octave) written as a WAV next to the generated assets.</summary>
        private static AudioClip _toneClip()
        {
            var folder = ShowroomKit.GeneratedDir + "/Audio";
            var path = folder + "/Tone.wav";
            var existing = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (existing != null) return existing;

            System.IO.Directory.CreateDirectory(folder);
            const int rate = 22050;
            var samples = new short[rate];
            for (var i = 0; i < samples.Length; i++)
            {
                var t = (double)i / rate;
                var s = 0.7 * System.Math.Sin(2 * System.Math.PI * 220 * t) + 0.3 * System.Math.Sin(2 * System.Math.PI * 440 * t);
                samples[i] = (short)(s * 0.6 * short.MaxValue);
            }

            using (var writer = new System.IO.BinaryWriter(System.IO.File.Create(path)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + samples.Length * 2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(rate);
                writer.Write(rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(samples.Length * 2);
                foreach (var sample in samples) writer.Write(sample);
            }

            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        /// <summary>A world-space UI bar (Image, Filled horizontal) that a Dynamic float can drive through fillAmount.</summary>
        private static UnityEngine.UI.Image _fillBar(ExhibitBuilder ctx, string name, Vector3 localPosition)
        {
            var canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(ctx.Root, false);
            canvasObject.transform.localPosition = localPosition;
            canvasObject.transform.localRotation = Quaternion.identity;
            canvasObject.transform.localScale = Vector3.one * 0.002f;
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvasObject.transform).sizeDelta = new Vector2(150f, 20f);

            var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            UnityEngine.UI.Image Layer(string layerName, Color color)
            {
                var go = new GameObject(layerName, typeof(RectTransform), typeof(UnityEngine.UI.Image));
                go.transform.SetParent(canvasObject.transform, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var image = go.GetComponent<UnityEngine.UI.Image>();
                image.sprite = sprite;
                image.color = color;
                return image;
            }

            Layer("Back", new Color(0.15f, 0.15f, 0.18f));
            var fill = Layer("Fill", MovingHandle);
            fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 0.5f;
            return fill;
        }

        [ShowroomZone(ShowroomZone.PeopleAndRoles)]
        private static IEnumerable<ExhibitSpec> RecipesPeople()
        {
            // --- 7.6 Two rooms, two doors, voices and music per room
            var rooms = new ExhibitSpec
            {
                Id = "two-rooms-music",
                Title = "Two rooms, two doors, voices and music per room",
                Try = "Start music in each room. Two people, one per room, talk. Then open one door by its blue handle.",
                Expect = "Doors closed: each room hears only itself and its own music. A door open: both rooms hear each other and each other's music — the same for everyone.",
                BuiltWith = "Voice Zone whole location (Low) + one per room (Medium, Private Room) · two Interactive Hinges · Event Gate (Any Of, sources door 1 Open, door 2 Open) → On Satisfied: both room zones SetZoneActive(false), doorway group FadeIn; On Unsatisfied: SetZoneActive(true), FadeOut · a Spawner_MusicStation per room, speakers with Station · doorway speakers (Start Level 0) playing the other room",
                ManualCheck = "voices and music: closed doors separate the rooms, an open door joins them",
                Footprint = ExhibitFootprint.Floor,
                FloorWidth = 4.6f,
                FloorDepth = 3.2f,
                SignTop = 3.1f,
                Build = ctx =>
                {
                    var location = new GameObject("Voice Zone - whole location (here: this exhibit)").transform;
                    location.SetParent(ctx.Root, false);
                    var locationZone = ctx.Add<VoiceZone>(location.gameObject);
                    locationZone.size = new Vector3(ctx.Width + 1.5f, 4f, ctx.Depth + 1.5f);
                    locationZone.center = new Vector3(0f, 2f, ctx.Depth * 0.5f);
                    locationZone.voiceGroup = "showroom-location";
                    locationZone.priority = VoicePriority.Low;

                    var roomsRoot = ctx.Group("Rooms", new Vector3(0.3f, 0f, 1.7f));
                    var wallColor = new Color(0.55f, 0.56f, 0.6f);
                    _movingSolid(ctx, "Back wall", new Vector3(0f, 1.1f, 1.4f), new Vector3(4.0f, 2.2f, 0.06f), wallColor, roomsRoot);
                    _movingSolid(ctx, "Left wall", new Vector3(-2.0f, 1.1f, 0f), new Vector3(0.06f, 2.2f, 2.8f), wallColor, roomsRoot);
                    _movingSolid(ctx, "Right wall", new Vector3(2.0f, 1.1f, 0f), new Vector3(0.06f, 2.2f, 2.8f), wallColor, roomsRoot);
                    // The dividing wall with two door openings (0.8 m each): a piece before, between and behind them
                    _movingSolid(ctx, "Divider front", new Vector3(0f, 1.1f, -1.2f), new Vector3(0.06f, 2.2f, 0.4f), wallColor, roomsRoot);
                    _movingSolid(ctx, "Divider middle", new Vector3(0f, 1.1f, 0f), new Vector3(0.06f, 2.2f, 1.2f), wallColor, roomsRoot);
                    _movingSolid(ctx, "Divider back", new Vector3(0f, 1.1f, 1.2f), new Vector3(0.06f, 2.2f, 0.4f), wallColor, roomsRoot);

                    VoiceZone RoomZone(string name, float x)
                    {
                        var room = ctx.Group(name, new Vector3(x, 0f, 0f), roomsRoot);
                        var zone = ctx.Add<VoiceZone>(room.gameObject);
                        zone.size = new Vector3(1.9f, 4f, 2.8f); // floor to 4 m, like a location room zone
                        zone.center = new Vector3(0f, 2f, 0f);
                        zone.voiceGroup = "showroom-" + name.ToLowerInvariant();
                        zone.priority = VoicePriority.Medium;
                        zone.privateRoom = true; // closed: hears only itself, not the location-wide zone
                        ctx.Text(name + " sign", new Vector3(0f, 2.0f, 1.35f), name, 0.012f, room);
                        return zone;
                    }

                    var hallZone = RoomZone("Hall", -1.0f);
                    var lobbyZone = RoomZone("Lobby", 1.0f);

                    InteractiveHinge Door(string name, float z)
                    {
                        var door = ctx.Group(name, new Vector3(0f, 0f, z), roomsRoot);
                        var hinge = ctx.Add<InteractiveHinge>(door.gameObject);
                        hinge.axis = HingeAxis.Y;
                        hinge.minAngle = -110f; // swings into both rooms, like the location doors
                        hinge.maxAngle = 110f;
                        var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        leaf.name = "Leaf";
                        leaf.transform.SetParent(door, false);
                        leaf.transform.localPosition = new Vector3(0f, 1.0f, 0.4f);
                        leaf.transform.localScale = new Vector3(0.04f, 2.0f, 0.8f);
                        leaf.GetComponent<Renderer>().sharedMaterial = ShowroomKit.Material("Paint_Door", new Color(0.6f, 0.45f, 0.3f));
                        // A handle on both sides: the door has to read as a door
                        _movingSolid(ctx, "Handle", new Vector3(0f, 1.0f, 0.7f), new Vector3(0.12f, 0.03f, 0.03f), MovingHandle, door);
                        return hinge;
                    }

                    var door1 = Door("Door 1", -1.0f);
                    var door2 = Door("Door 2", 0.6f);

                    // Music: a station per room (on the floor, facing the visitor), the room's speaker high on the back
                    // wall, a doorway speaker over each door playing the other room into this one
                    var hallStation = _musicStation(roomsRoot, "Hall music station", new Vector3(-1.5f, 0f, 1.0f));
                    var lobbyStation = _musicStation(roomsRoot, "Lobby music station", new Vector3(1.5f, 0f, 1.0f));
                    _musicSpeaker(roomsRoot, "Hall speaker", new Vector3(-1.0f, 1.9f, 1.3f), hallStation, 1f);
                    _musicSpeaker(roomsRoot, "Lobby speaker", new Vector3(1.0f, 1.9f, 1.3f), lobbyStation, 1f);
                    var doorway = ctx.Group("Doorway speakers", Vector3.zero, roomsRoot);
                    var doorwayGroup = ctx.Add<MusicSpeakerGroup>(doorway.gameObject);
                    var toHall = _musicSpeaker(doorway, "Lobby music into the hall", new Vector3(-0.3f, 1.9f, -1.0f), lobbyStation, 0f, Quaternion.Euler(0f, -90f, 0f));
                    var toLobby = _musicSpeaker(doorway, "Hall music into the lobby", new Vector3(0.3f, 1.9f, 0.6f), hallStation, 0f, Quaternion.Euler(0f, 90f, 0f));
                    var doorwaySpeakers = new List<MusicSpeakerSpawner>();
                    if (toHall != null) doorwaySpeakers.Add(toHall);
                    if (toLobby != null) doorwaySpeakers.Add(toLobby);
                    doorwayGroup.speakers = doorwaySpeakers.ToArray();

                    // One gate over both doors drives the zones and the doorway music, the same for everyone
                    var gateObject = ctx.Group("Doors gate", new Vector3(0f, 0f, -0.2f), roomsRoot);
                    var gate = ctx.Add<EventGate>(gateObject.gameObject);
                    gate.inputs = new[] { "Door 1 open", "Door 2 open" };
                    gate.sources = new[]
                    {
                        new EventGateSource { component = door1, state = EventGateSourceState.HingeOpen },
                        new EventGateSource { component = door2, state = EventGateSourceState.HingeOpen },
                    };
                    gate.mode = EventGateMode.AnyOf;
                    Wire.Call(gate.OnSatisfied, hallZone.SetZoneActive, false);
                    Wire.Call(gate.OnSatisfied, lobbyZone.SetZoneActive, false);
                    Wire.Call(gate.OnSatisfied, doorwayGroup.FadeIn);
                    Wire.Call(gate.OnUnsatisfied, hallZone.SetZoneActive, true);
                    Wire.Call(gate.OnUnsatisfied, lobbyZone.SetZoneActive, true);
                    Wire.Call(gate.OnUnsatisfied, doorwayGroup.FadeOut);
                    var openLight = ctx.Light("Doors open light", new Vector3(0f, 2.35f, -0.2f), Warm, parent: roomsRoot);
                    Wire.SetActive(gate.OnSatisfied, openLight, true);
                    Wire.SetActive(gate.OnUnsatisfied, openLight, false);
                },
            };
            rooms.Check("a door open joins the rooms for everyone, both closed separates them")
                .Expect(Who.Everyone, "Rooms/Doors open light", "off")
                .Do(Who.A, "call", "Rooms/Door 1", "Open", 1.5f).Expect(Who.Everyone, "Rooms/Doors open light", "on", 3f)
                .Do(Who.B, "call", "Rooms/Door 2", "Open", 1.5f).Expect(Who.Everyone, "Rooms/Doors open light", "on")
                .Do(Who.A, "call", "Rooms/Door 1", "Close", 1.5f).Expect(Who.Everyone, "Rooms/Doors open light", "on", 3f)
                .Do(Who.B, "call", "Rooms/Door 2", "Close", 1.5f).Expect(Who.Everyone, "Rooms/Doors open light", "off", 3f);
            rooms.Check("closed rooms: inside is out of every other zone, an open door lets them back")
                .Do(Who.A, "enter", "Rooms/Hall", seconds: 0.5f)
                .Expect(Who.A, "Rooms/Hall", "voice:private", 3f)
                .Do(Who.B, "call", "Rooms/Door 1", "Open", 1.5f)
                .Expect(Who.A, "Rooms/Hall", "voice:open", 3f)
                .Do(Who.B, "call", "Rooms/Door 1", "Close", 1.5f)
                .Expect(Who.A, "Rooms/Hall", "voice:private", 3f)
                .Do(Who.A, "leave", seconds: 0.5f)
                .Expect(Who.A, "Rooms/Hall", "voice:open", 3f);
            yield return rooms;
        }

        [ShowroomZone(ShowroomZone.TrainingAndResults)]
        private static IEnumerable<ExhibitSpec> RecipesTraining()
        {
            // --- 7.5 A puzzle run: collect the parts, place them, the gate opens
            var puzzle = new ExhibitSpec
            {
                Id = "puzzle-run",
                Title = "A puzzle run: place the gems, the gate opens",
                Try = "Press Start. Put the red gem into the red slot and the blue one into the blue slot (try a wrong slot too). Press Start again for the next run.",
                Expect = "Both gems in place: the gate swings open, the treasure appears and the run is recorded with its time and the number of wrong tries — for everyone. Start resets the station for the next run.",
                BuiltWith = "Reset Area (Ordered Reset, Keep Record Stores) · Grabbable Spawners with Tag Components · Snap Drop Zones (Allowed Tags, Lock Snapped Object) below a Snap Zone Group · Event Gate (All Of, Fire Once, source All zones occupied) → Interactive Hinge Open(), Record Store Complete(), Synced Selector Select(1) · Start → Begin(); On Attempt Started → ResetAll() + Synced Timer Restart() · On Wrong Object Released → Mark(\"wrong\") · Record Table",
                Footprint = ExhibitFootprint.Wide,
                HasReset = false,
                Build = ctx =>
                {
                    // 1 Station root: ordered reset that keeps the records
                    var area = ctx.Add<ResetArea>(ctx.Root.gameObject);
                    area.orderedReset = true;
                    area.keepRecordStores = true;
                    var store = _trainingStore(ctx, "Run store", 10);
                    var open = ctx.Light("Round open light", ctx.OnTop(-1.45f, 0.3f, 0.08f), Green, size: 0.05f);
                    Wire.SetActive(store.OnAttemptRunning, open, true);
                    Wire.SetActive(store.OnNoAttemptRunning, open, false);
                    ctx.Caption(open.transform, "Run open");

                    // 2 Parts and slots
                    ctx.Grabbable("Gem red", PrimitiveType.Cylinder, ctx.OnTop(-1.1f, 0.55f), new Vector3(0.05f, 0.03f, 0.05f), Red, "gem-red");
                    ctx.Grabbable("Gem blue", PrimitiveType.Cube, ctx.OnTop(-0.9f, 0.55f), new Vector3(0.06f, 0.06f, 0.06f), Blue, "gem-blue");
                    var slots = ctx.Group("Slots", Vector3.zero);
                    var group = ctx.Add<SnapZoneGroup>(slots.gameObject);
                    var zones = new List<SnapDropZoneSpawner>();
                    foreach (var (name, tag, x) in new[] { ("Slot red", "gem-red", -0.45f), ("Slot blue", "gem-blue", -0.15f) })
                    {
                        var zone = ctx.Place(name, ctx.OnTop(x, 0.5f, 0.02f), new Vector3(0.1f, 0.08f, 0.1f), name, new[] { tag }, tag == "gem-red" ? Red : Blue);
                        if (zone == null) continue;
                        zone.transform.SetParent(slots, true);
                        zone.lockSnappedObject = true;
                        Wire.Call(zone.OnWrongObjectReleased, store.Mark, "wrong");
                        ctx.Changed(zone);
                        zones.Add(zone);
                    }

                    group.zones = zones.ToArray();

                    // 3 The gate and the treasure behind it
                    var gateFrame = ctx.Group("Gate", ctx.OnTop(0.45f, 0.5f));
                    ctx.Shape("Post left", PrimitiveType.Cube, new Vector3(-0.22f, 0.2f, 0f), new Vector3(0.04f, 0.4f, 0.04f), RecipeStone, gateFrame);
                    ctx.Shape("Post right", PrimitiveType.Cube, new Vector3(0.22f, 0.2f, 0f), new Vector3(0.04f, 0.4f, 0.04f), RecipeStone, gateFrame);
                    var door = ctx.Group("Door", new Vector3(-0.2f, 0f, 0f), gateFrame);
                    var hinge = ctx.Add<InteractiveHinge>(door.gameObject);
                    hinge.axis = HingeAxis.Y;
                    hinge.minAngle = 0f;
                    hinge.maxAngle = 100f;
                    hinge.operatedBy = HingeOperation.Button; // no Open/Close Button: the gate opens it (hinge-no-button is intended)
                    hinge.swingSpeed = 120f;
                    _movingSolid(ctx, "Leaf", new Vector3(0.2f, 0.2f, 0f), new Vector3(0.38f, 0.38f, 0.02f), MovingWood, door);
                    var openLight = ctx.Light("Open light", new Vector3(0f, 0.48f, 0f), Warm, parent: gateFrame);
                    Wire.SetActive(hinge.OnOpenChanged, openLight);

                    var revealObject = ctx.Group("Reveal", ctx.OnTop(0.45f, 0.8f));
                    var reveal = ctx.Add<SyncedSelector>(revealObject.gameObject);
                    var treasure = ctx.Shape("Treasure", PrimitiveType.Sphere, new Vector3(0f, 0.1f, 0f), Vector3.one * 0.12f, RecipeGold, revealObject, emissive: true);
                    var hidden = new SelectorOption { label = "Hidden" };
                    ShowroomKit.InitEvents(hidden);
                    var shown = new SelectorOption { label = "Shown", activeWhenSelected = new[] { treasure } };
                    ShowroomKit.InitEvents(shown);
                    reveal.options = new[] { hidden, shown };
                    reveal.startSelection = 0;

                    var solvedObject = ctx.Group("Solved gate", ctx.OnTop(0.15f, 0.8f));
                    var solved = ctx.Add<EventGate>(solvedObject.gameObject);
                    solved.inputs = new[] { "All gems placed" };
                    solved.sources = new[] { new EventGateSource { component = group, state = EventGateSourceState.SnapGroupAllOccupied } };
                    solved.mode = EventGateMode.AllOf;
                    solved.fireOnce = true;
                    Wire.Call(solved.OnSatisfied, hinge.Open);
                    Wire.Call(solved.OnSatisfied, store.Complete);
                    Wire.Call(solved.OnSatisfied, reveal.Select, 1);

                    // 4 A run: Start begins it, the ordered reset prepares the station, the stopwatch runs
                    var timerObject = ctx.Group("Stopwatch", ctx.OnTop(1.0f, 0.45f, 0.3f));
                    var timer = ctx.Add<SyncedTimer>(timerObject.gameObject);
                    timer.mode = SyncedTimerMode.Stopwatch;
                    timer.saveWithSession = false;
                    var display = ctx.Add<TimerDisplay>(timerObject.gameObject);
                    display.timer = timer;
                    display.show = TimerDisplayValue.Elapsed;
                    display.format = TimerDisplayFormat.MinutesSecondsTenths;
                    Wire.Text(display.OnTextChanged, ctx.Text("Time", Vector3.zero, "00:00.0", 0.009f, timerObject));

                    var start = ctx.Button("Start", ctx.OnTop(-1.45f, 0.12f), InteractiveButtonMode.Button, Green, "Start");
                    Wire.Call(start.OnClicked, store.Begin);
                    Wire.Call(store.OnAttemptStarted, area.ResetAll);
                    Wire.Call(store.OnAttemptStarted, timer.Restart);
                    Wire.Call(store.OnAttemptCompleted, timer.Pause);

                    _trainingTable(ctx, store, ctx.OnTop(1.0f, 0.85f, 0.25f), new[]
                    {
                        new RecordTableColumn { show = RecordTableColumnKind.Attempt, header = "#" },
                        new RecordTableColumn { show = RecordTableColumnKind.Duration, header = "Time" },
                        new RecordTableColumn { show = RecordTableColumnKind.MarkCount, key = "wrong", header = "Wrong" },
                        new RecordTableColumn { show = RecordTableColumnKind.Status, header = "Status" },
                    });

                    var reset = ctx.Button("Reset", ctx.OnTop(ctx.Width * 0.5f - 0.07f, 0.08f), InteractiveButtonMode.Button, new Color(0.55f, 0.55f, 0.6f), "Reset");
                    Wire.Call(reset.OnClicked, area.ResetAll);
                },
            };
            puzzle.Check("both gems placed: the gate opens, the treasure shows, the run is recorded")
                .Do(Who.A, "press", "Start", seconds: 1.5f).Expect(Who.Everyone, "Round open light", "on")
                .Do(Who.A, "wait", null, "1")
                .Do(Who.A, "snap", "Slots/Slot red", "Gem red", 0.8f).Expect(Who.Everyone, "Gate/Open light", "off")
                .Do(Who.B, "snap", "Slots/Slot blue", "Gem blue", 0.8f)
                .Expect(Who.Everyone, "Gate/Open light", "on", 3f).Expect(Who.Everyone, "Reveal/Treasure", "on")
                .Expect(Who.Everyone, "Results/Table", "text:done", 3f).Expect(Who.Everyone, "Round open light", "off");
            puzzle.Check("a wrong slot counts an error; Start prepares the next run")
                .Do(Who.B, "press", "Start", seconds: 1.5f).Expect(Who.Everyone, "Round open light", "on")
                .Expect(Who.Everyone, "Gate/Open light", "off", 3f).Expect(Who.Everyone, "Reveal/Treasure", "off")
                .Do(Who.A, "wait", null, "1")
                .Do(Who.A, "offer", "Slots/Slot red", "Gem blue", 0.8f).Expect(Who.Everyone, "Slots/Slot red", "snapped:none")
                .Do(Who.A, "snap", "Slots/Slot red", "Gem red", 0.8f)
                .Do(Who.A, "snap", "Slots/Slot blue", "Gem blue", 0.8f)
                .Expect(Who.Everyone, "Gate/Open light", "on", 3f)
                .Expect(Who.Everyone, "Results/Table", "text:1   done", 3f);
            yield return puzzle;
        }

        /// <summary>The fader's Animator: one state whose clip (dark → bright) is scrubbed by the float "level".</summary>
        private static RuntimeAnimatorController _faderController(string bulbName)
        {
            var folder = ShowroomKit.GeneratedDir + "/Animation";
            System.IO.Directory.CreateDirectory(folder);
            var path = folder + "/Fader.controller";
            AssetDatabase.DeleteAsset(path);
            var clipPath = folder + "/Fader_Brightness.anim";
            AssetDatabase.DeleteAsset(clipPath);

            var clip = new AnimationClip { name = "Brightness" };
            foreach (var axis in new[] { "x", "y", "z" })
                clip.SetCurve(bulbName, typeof(Transform), "m_LocalScale." + axis, AnimationCurve.Linear(0f, 0.03f, 1f, 0.14f));
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, clipPath);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("level", AnimatorControllerParameterType.Float);
            var state = controller.layers[0].stateMachine.AddState("Brightness");
            state.motion = clip;
            state.timeParameterActive = true;
            state.timeParameter = "level";
            state.speed = 0f;
            controller.layers[0].stateMachine.defaultState = state;
            AssetDatabase.SaveAssets();
            return controller;
        }

        /// <summary>The RAUM placeholders' front is their +Z; the visitor stands at -Z of every exhibit, so they turn around.</summary>
        private static readonly Quaternion FaceVisitor = Quaternion.Euler(0f, 180f, 0f);

        /// <summary>A Spawner_MusicStation placeholder facing the visitor (null when the SDK prefab is missing).</summary>
        private static ToolSpawnerBase _musicStation(Transform parent, string name, Vector3 localPosition)
        {
            var prefab = ShowroomKit.SpawnerPrefab("Spawner_MusicStation");
            if (prefab == null) return null;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = FaceVisitor;
            return instance.GetComponent<ToolSpawnerBase>();
        }

        /// <summary>A Spawner_MusicSpeaker placeholder playing <paramref name="station"/> at <paramref name="startLevel"/>, facing the visitor unless <paramref name="localRotation"/> says otherwise (null when the SDK prefab is missing).</summary>
        private static MusicSpeakerSpawner _musicSpeaker(Transform parent, string name, Vector3 localPosition, ToolSpawnerBase station, float startLevel, Quaternion? localRotation = null)
        {
            var prefab = ShowroomKit.SpawnerPrefab("Spawner_MusicSpeaker");
            if (prefab == null) return null;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = localRotation ?? FaceVisitor;
            var speaker = instance.GetComponent<MusicSpeakerSpawner>();
            if (speaker == null) return null;
            var so = new SerializedObject(speaker);
            so.FindProperty("startLevel").floatValue = startLevel;
            if (station != null) so.FindProperty("station").objectReferenceValue = station;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(speaker);
            return speaker;
        }

        [ShowroomZone(ShowroomZone.ObjectsAndPlaces)]
        private static IEnumerable<ExhibitSpec> RecipesObjects()
        {
            // --- 7.10 A tool whose trigger shows its effect to everyone
            var triggerTool = new ExhibitSpec
            {
                Id = "trigger-tool",
                Title = "A tool whose trigger shows its effect to everyone",
                Try = "Take the tool and pull the trigger. Press Reload, then pull it until the charges are gone, and once more.",
                Expect = "Empty: only Empty clicks counts. Loaded: every pull flies a ball and counts a shot for everyone; the last charge does not click empty in the same pull, the next pull does.",
                BuiltWith = "Grabbable Spawner (Enable Use) · On Use Started → Empty.Press/Release, Fire.Press/Release (networked relay buttons inside the plinth, Trigger Object Names = a name nobody has) · Synced Value Charges: On Reached Min / On Left Min → SetInteractable · Fire On Clicked → ParticleSystem.Emit(1), Charges.Decrement, Shots.Increment",
                Footprint = ExhibitFootprint.Medium,
                Build = ctx =>
                {
                    var tool = ctx.Grabbable("Tool", PrimitiveType.Cube, ctx.OnTop(-0.45f, 0.35f), new Vector3(0.04f, 0.05f, 0.16f), RecipeGold);
                    tool.enableUse = true;
                    var charges = ctx.Counter("Charges", ctx.OnTop(0.15f, 0.45f, 0.22f), "Charges ", 6f);
                    var shots = ctx.Counter("Shots", ctx.OnTop(0.15f, 0.45f, 0.15f), "Shots ");
                    var clicks = ctx.Counter("Empty clicks", ctx.OnTop(0.15f, 0.45f, 0.08f), "Empty clicks ");
                    var reload = ctx.Button("Reload", ctx.OnTop(-0.1f, 0.15f), InteractiveButtonMode.Button, Green, "Reload");
                    Wire.Call(reload.OnClicked, charges.SetValue, 6f);

                    // The flying ball: world-space particles at the tool's front, one per Emit(1) on every device
                    var muzzle = new GameObject("Muzzle");
                    muzzle.transform.SetParent(tool.transform.GetChild(0), false);
                    muzzle.transform.localPosition = new Vector3(0f, 0f, 0.55f);
                    var particles = muzzle.AddComponent<ParticleSystem>();
                    particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var main = particles.main;
                    main.playOnAwake = false;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    main.startSpeed = 3f;
                    main.startLifetime = 1.5f;
                    main.startSize = 0.03f;
                    main.gravityModifier = 1f;
                    var emission = particles.emission;
                    emission.rateOverTime = 0f;
                    var shape = particles.shape;
                    shape.enabled = false;
                    var particleRenderer = muzzle.GetComponent<ParticleSystemRenderer>();
                    particleRenderer.renderMode = ParticleSystemRenderMode.Mesh;
                    particleRenderer.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
                    particleRenderer.sharedMaterial = ShowroomKit.Material(ShowroomKit.ColorName("Part", RecipeGold), RecipeGold);

                    // Relays: pressed only by the events below, inside the plinth where no hand reaches
                    var fire = _relay(ctx, "Fire relay", ctx.OnTop(0.4f, 0.3f, -0.1f));
                    var empty = _relay(ctx, "Empty relay", ctx.OnTop(0.45f, 0.3f, -0.1f));
                    // Empty first: the last shot (1 -> 0) makes Empty pressable and must not click it in the same pull
                    Wire.Call(tool.OnUseStarted, empty.Press);
                    Wire.Call(tool.OnUseStarted, empty.Release);
                    Wire.Call(tool.OnUseStarted, fire.Press);
                    Wire.Call(tool.OnUseStarted, fire.Release);
                    Wire.Call(charges.OnReachedMin, fire.SetInteractable, false);
                    Wire.Call(charges.OnReachedMin, empty.SetInteractable, true);
                    Wire.Call(charges.OnLeftMin, fire.SetInteractable, true);
                    Wire.Call(charges.OnLeftMin, empty.SetInteractable, false);
                    Wire.Call(fire.OnClicked, particles.Emit, 1);
                    Wire.Call(fire.OnClicked, charges.Decrement);
                    Wire.Call(fire.OnClicked, shots.Increment);
                    Wire.Call(empty.OnClicked, clicks.Increment);
                },
            };
            var pull = triggerTool.Check("empty clicks, loaded shots count for everyone, the last charge does not click");
            pull.Do(Who.A, "grab", "Tool").Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool")
                .Expect(Who.Everyone, "Empty clicks", "value:1").Expect(Who.Everyone, "Shots", "value:0")
                .Do(Who.A, "press", "Reload").Expect(Who.Everyone, "Charges", "value:6");
            for (var i = 0; i < 6; i++) pull.Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool");
            pull.Expect(Who.Everyone, "Charges", "value:0").Expect(Who.Everyone, "Shots", "value:6")
                .Expect(Who.Everyone, "Empty clicks", "value:1")
                .Do(Who.A, "use", "Tool").Do(Who.A, "unuse", "Tool").Expect(Who.Everyone, "Empty clicks", "value:2")
                .Do(Who.A, "release", "Tool");
            yield return triggerTool;

            // --- 7.11 Loading or refilling from another object (the location variant: one sensor)
            var load = new ExhibitSpec
            {
                Id = "load-from-object",
                Title = "Load something from another object",
                Try = "Touch Load here with your hand. Then hold the bottle onto it. Press Use up and hold the empty bottle there again. Press Refill.",
                Expect = "Your hand fills nothing. A full bottle fills the receiver after 2 s and is empty afterwards, for everyone. An empty bottle fills nothing. Refill makes it full again.",
                BuiltWith = "Interactive Button 'Load here' (Trigger Tags = showroom-full-bottle, Hands Press off; Trigger Object Names = FullKey for older apps) · a trigger child FullKey on the bottle's model with that Tag Component tag, switched by the bottle level (On Reached Min / On Left Min → SetActive) · On Press Started → Synced Timer Transfer (2 s) → On Completed: receiver SetValue(6), bottle SetValue(0) · two Synced Values on the station",
                Footprint = ExhibitFootprint.Medium,
                Build = ctx =>
                {
                    var bottle = ctx.Grabbable("Bottle", PrimitiveType.Cylinder, ctx.OnTop(-0.45f, 0.35f), new Vector3(0.06f, 0.06f, 0.06f), Blue);
                    ctx.Group("Bottle rest", ctx.OnTop(-0.45f, 0.35f, 0.01f));
                    var key = new GameObject("FullKey");
                    key.transform.SetParent(bottle.transform.GetChild(0), false);
                    key.transform.localPosition = new Vector3(0f, -0.9f, 0f);
                    key.transform.localScale = new Vector3(0.5f, 0.2f, 0.5f);
                    key.AddComponent<BoxCollider>().isTrigger = true;
                    ShowroomKit.SetTags(key, "showroom-full-bottle");

                    var receiverLevel = ctx.Counter("Receiver level", ctx.OnTop(0.2f, 0.45f, 0.2f), "Receiver ", 6f);
                    var bottleLevel = ctx.Counter("Bottle level", ctx.OnTop(-0.45f, 0.45f, 0.2f), "Bottle ", 6f);
                    bottleLevel.startValue = 6f;
                    Wire.SetActive(bottleLevel.OnReachedMin, key, false);
                    Wire.SetActive(bottleLevel.OnLeftMin, key, true);

                    var sensor = ctx.Button("Load here", ctx.OnTop(0.2f, 0.3f), InteractiveButtonMode.Button, RecipeStone, "Load here");
                    sensor.transform.localScale = new Vector3(0.12f, 0.03f, 0.12f);
                    sensor.triggerTags = new[] { "showroom-full-bottle" };
                    sensor.handsPress = false;                          // only the bottle loads, not a hand
                    sensor.triggerObjectNames = new[] { "FullKey" };    // fallback for apps before 2026-10-08
                    ctx.Group("Bottle on sensor", ctx.OnTop(0.2f, 0.3f, 0.03f));

                    var transferObject = ctx.Group("Transfer", ctx.OnTop(0.2f, 0.45f, 0.3f));
                    var transfer = ctx.Add<SyncedTimer>(transferObject.gameObject);
                    transfer.mode = SyncedTimerMode.Countdown;
                    transfer.duration = 2f;
                    transfer.saveWithSession = false;
                    Wire.Call(sensor.OnPressStarted, transfer.StartTimer);
                    Wire.Call(transfer.OnCompleted, receiverLevel.SetValue, 6f);
                    Wire.Call(transfer.OnCompleted, bottleLevel.SetValue, 0f);
                    Wire.Call(transfer.OnCompleted, transfer.ResetTimer);

                    var useUp = ctx.Button("Use up", ctx.OnTop(0.45f, 0.15f), InteractiveButtonMode.Button, Red, "Use up");
                    Wire.Call(useUp.OnClicked, receiverLevel.SetValue, 0f);
                    var refill = ctx.Button("Refill", ctx.OnTop(-0.2f, 0.15f), InteractiveButtonMode.Button, Green, "Refill");
                    Wire.Call(refill.OnClicked, bottleLevel.SetValue, 6f);
                },
            };
            load.Check("a hand fills nothing, a full bottle fills once, an empty one fills nothing, refill")
                .Do(Who.A, "press", "Load here").Do(Who.A, "wait", null, "2.6")
                .Expect(Who.Everyone, "Receiver level", "value:0").Expect(Who.Everyone, "Bottle level", "value:6")
                .Do(Who.A, "move", "Bottle", "Bottle on sensor", 0.6f).Do(Who.A, "wait", null, "2.6")
                .Expect(Who.Everyone, "Receiver level", "value:6").Expect(Who.Everyone, "Bottle level", "value:0")
                .Do(Who.A, "move", "Bottle", "Bottle rest", 0.6f)
                .Do(Who.A, "press", "Use up").Expect(Who.Everyone, "Receiver level", "value:0")
                .Do(Who.A, "move", "Bottle", "Bottle on sensor", 0.6f).Do(Who.A, "wait", null, "2.6")
                .Expect(Who.Everyone, "Receiver level", "value:0")
                .Do(Who.A, "move", "Bottle", "Bottle rest", 0.6f)
                .Do(Who.A, "press", "Refill").Expect(Who.Everyone, "Bottle level", "value:6");
            yield return load;

            // --- 7.12 A part for a place out of reach (Giannas Castle marble funnel, 0.13)
            var outOfReach = new ExhibitSpec
            {
                Id = "out-of-reach",
                Title = "A part for a place out of reach",
                Try = "Take the ball and hold it up into the glowing box below the shelf; let go.",
                Expect = "The ball snaps in where you held it; a copy rolls into the cup up on the shelf (3 s) and the light comes on — for everyone and for late joiners. Reset puts it all back.",
                BuiltWith = "Snap Drop Zone 'Zone' at hand height (Allowed Tags ball, snap point inside its box — the whole zone moved, not its Trigger Offset) · On Snapped → Synced Timer 'Arrive' (Countdown 3 s) StartTimer · On Progress Changed → Animator Set Float (Motion Time of the copy's clip up top) · On Completed → Synced Selector 'Arrived' Select(1) · the Reset Area puts zone, timer, copy and selector back",
                Footprint = ExhibitFootprint.Medium,
                Build = ctx =>
                {
                    // Up top (about 2.6 m above the floor): a shelf with a funnel and a cup nobody reaches
                    // At the right edge: in the middle, the pole and the zone stood in front of the sign text
                    ctx.Shape("Pole", PrimitiveType.Cylinder, ctx.OnTop(0.57f, 0.45f, 0.8f), new Vector3(0.04f, 0.8f, 0.04f), RecipeStone);
                    var top = ctx.Group("Up top", ctx.OnTop(0.3f, 0.45f, 1.6f));
                    ctx.Shape("Shelf", PrimitiveType.Cube, new Vector3(0.05f, 0f, 0f), new Vector3(0.45f, 0.02f, 0.16f), RecipeStone, top);
                    ctx.Shape("Funnel", PrimitiveType.Cylinder, new Vector3(-0.12f, 0.12f, 0f), new Vector3(0.12f, 0.06f, 0.12f), RecipeStone, top);
                    ctx.Shape("Cup", PrimitiveType.Cylinder, new Vector3(0.2f, 0.03f, 0f), new Vector3(0.1f, 0.02f, 0.1f), RecipeGold, top);
                    var copy = ctx.Shape("Ball copy", PrimitiveType.Sphere, new Vector3(-0.12f, 0.2f, 0f), Vector3.zero, RecipeGold, top);
                    var copyCollider = copy.GetComponent<Collider>();
                    if (copyCollider != null) UnityEngine.Object.DestroyImmediate(copyCollider);
                    var animator = top.gameObject.AddComponent<Animator>();
                    animator.runtimeAnimatorController = _arriveController(copy.name);
                    var setFloat = top.gameObject.AddComponent<AnimatorSetFloat>();
                    var so = new SerializedObject(setFloat);
                    so.FindProperty("parameterName").stringValue = "arrive";
                    so.FindProperty("animator").objectReferenceValue = animator;
                    so.FindProperty("animationDuration").floatValue = 0f;
                    so.ApplyModifiedPropertiesWithoutUndo();

                    // At hand height below the shelf: the zone. Its snap point is the zone itself, inside its box
                    ctx.Grabbable("Ball", PrimitiveType.Sphere, ctx.OnTop(-0.45f, 0.35f), Vector3.one * 0.07f, RecipeGold, "ball");
                    // Hand height below the sign (1.45 m): still above the plinth, out of the way of the text
                    var zone = ctx.Place("Zone", ctx.OnTop(0.2f, 0.45f, 0.5f), new Vector3(0.16f, 0.16f, 0.16f), "Hold the ball in here", new[] { "ball" });

                    var arriveObject = ctx.Group("Arrive", ctx.OnTop(0.45f, 0.2f, 0.3f));
                    var arrive = ctx.Add<SyncedTimer>(arriveObject.gameObject);
                    arrive.mode = SyncedTimerMode.Countdown;
                    arrive.duration = 3f;
                    arrive.saveWithSession = false;
                    Wire.Call<float>(arrive.OnProgressChanged, setFloat.SetValue);
                    if (zone != null)
                    {
                        Wire.Call(zone.OnSnapped, arrive.StartTimer);
                        ctx.Changed(zone);
                    }

                    var arrived = ctx.Group("Arrived", ctx.OnTop(0.3f, 0.45f, 1.75f));
                    var selector = ctx.Add<SyncedSelector>(arrived.gameObject);
                    var light = ctx.Light("Light", Vector3.zero, Warm, parent: arrived);
                    var waiting = new SelectorOption { label = "Waiting" };
                    ShowroomKit.InitEvents(waiting);
                    var done = new SelectorOption { label = "Arrived", activeWhenSelected = new[] { light } };
                    ShowroomKit.InitEvents(done);
                    selector.options = new[] { waiting, done };
                    selector.startSelection = 0;
                    Wire.Call(arrive.OnCompleted, selector.Select, 1);
                },
            };
            outOfReach.Check("held up into the zone: it arrives up top for everyone; reset puts it back")
                .Expect(Who.Everyone, "Arrived/Light", "off")
                .Do(Who.A, "snap", "Zone", "Ball", 0.6f).Expect(Who.Everyone, "Arrived/Light", "on", 5f)
                .Do(Who.A, "press", "Reset", seconds: 1.2f).Expect(Who.Everyone, "Arrived/Light", "off");
            yield return outOfReach;
        }

        /// <summary>
        /// The copy up top: one state whose clip is scrubbed by the float "arrive" (Motion Time, driven by the timer's
        /// progress): invisible at 0, appears at the funnel, rolls down into the cup. Progress 0 (a reset) hides it again.
        /// </summary>
        private static RuntimeAnimatorController _arriveController(string copyName)
        {
            var folder = ShowroomKit.GeneratedDir + "/Animation";
            System.IO.Directory.CreateDirectory(folder);
            var path = folder + "/OutOfReach.controller";
            AssetDatabase.DeleteAsset(path);
            var clipPath = folder + "/OutOfReach_Arrive.anim";
            AssetDatabase.DeleteAsset(clipPath);

            var clip = new AnimationClip { name = "Arrive" };
            foreach (var axis in new[] { "x", "y", "z" })
                clip.SetCurve(copyName, typeof(Transform), "m_LocalScale." + axis,
                    new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.05f, 0.07f), new Keyframe(1f, 0.07f)));
            clip.SetCurve(copyName, typeof(Transform), "m_LocalPosition.x", AnimationCurve.Linear(0f, -0.12f, 1f, 0.2f));
            clip.SetCurve(copyName, typeof(Transform), "m_LocalPosition.y",
                new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(0.3f, 0.05f), new Keyframe(1f, 0.07f)));
            clip.SetCurve(copyName, typeof(Transform), "m_LocalPosition.z", AnimationCurve.Constant(0f, 1f, 0f));
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, clipPath);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("arrive", AnimatorControllerParameterType.Float);
            var state = controller.layers[0].stateMachine.AddState("Arrive");
            state.motion = clip;
            state.timeParameterActive = true;
            state.timeParameter = "arrive";
            state.speed = 0f;
            controller.layers[0].stateMachine.defaultState = state;
            AssetDatabase.SaveAssets();
            return controller;
        }

        /// <summary>A networked button that only events press (Press / Release): a small trigger inside the plinth, a trigger name no object has.</summary>
        private static InteractiveButton _relay(ExhibitBuilder ctx, string name, Vector3 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(ctx.Root, false);
            go.transform.localPosition = localPosition;
            go.layer = 2;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.02f, 0.02f, 0.02f);
            var button = ctx.Add<InteractiveButton>(go);
            button.mode = InteractiveButtonMode.Button;
            button.triggerObjectNames = new[] { "Relay - pressed by events only" };
            button.handsPress = false;   // a hand reaching into the plinth must not press it (apps from 2026-10-08)
            return button;
        }
    }
}
