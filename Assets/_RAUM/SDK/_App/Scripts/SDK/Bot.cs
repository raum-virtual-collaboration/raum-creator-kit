using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace Raum.Sdk
{
    /// <summary>Where a Bot's texts come from.</summary>
    public enum BotSource
    {
        /// <summary>The texts in the Bot's own list.</summary>
        Inline = 0,

        /// <summary>A script edited in RAUM Manage (not available yet).</summary>
        Backend = 1
    }

    /// <summary>Who presents what a Bot says.</summary>
    public enum BotBodyKind
    {
        /// <summary>The RAUM Infobot character, placed by RAUM at the Body Anchor.</summary>
        Infobot = 0,

        /// <summary>Your own model with a Bot Body component.</summary>
        Custom = 1
    }

    /// <summary>The voice a Bot speaks with.</summary>
    public enum BotVoiceGender
    {
        Female = 0,
        Male = 1
    }

    /// <summary>Whether a Bot translates its texts before it speaks them.</summary>
    public enum BotTranslate
    {
        /// <summary>Speak the texts as written.</summary>
        None = 0,

        /// <summary>Translate into the language of the workspace.</summary>
        WorkspaceLanguage = 1,

        /// <summary>Translate into the Fixed Language.</summary>
        Fixed = 2
    }

    /// <summary>How a Bot goes through its texts.</summary>
    public enum BotPlayOrder
    {
        /// <summary>Play speaks one text; Next/Previous choose which.</summary>
        Single = 0,

        /// <summary>Play speaks all texts in a row from the current one.</summary>
        Sequence = 1
    }

    /// <summary>When a Bot starts by itself.</summary>
    public enum BotAutoplay
    {
        /// <summary>Only when Play is called.</summary>
        None = 0,

        /// <summary>When the first person enters the Presence Zone; it stops and disappears when the last one leaves.</summary>
        PresenceZone = 1
    }

    /// <summary>One text a Bot speaks.</summary>
    [Serializable]
    public class BotTextEntry
    {
        [Tooltip("What the Bot says, in the Bot's Language. No length limit; long texts take longer to prepare. An " +
                 "empty text is passed over in silence (its On Text Started / On Text Finished still fire).")]
        [TextArea(2, 6)]
        public string text;

        [Tooltip("The mood while the Bot says this text (On Mood Changed, and the Mood parameter of a custom Bot Body).")]
        public BotMood mood;

        [Tooltip("Cues: optional words sent to On Cue when the Bot starts this text — e.g. \"lamp_on\" to switch " +
                 "something on while it talks about it.")]
        [FormerlySerializedAs("triggers")]
        public string[] cues = new string[0];
    }

    /// <summary>
    /// A character that speaks texts to the people at a station — with a generated voice, mouth movement and a caption
    /// card. The texts are in the list below (Source Inline); the voice is generated on each device the first time a
    /// text is played and kept there. With Networked on everyone hears the same text at the same time, also people who
    /// join in the middle of it. Wire Interactive Buttons to Play, TogglePause, Replay and Next, or let a Presence Zone
    /// start it.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Output, SdkPersist.Saved, Group = "Bot", Order = 0,
        Description = "A character that speaks texts with a generated voice, mouth movement and captions.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Bot/Bot")]
    public partial class Bot : SyncedBehaviour
    {
        // Stage 2 (scripts from RAUM Manage): hidden until the backend exists
        [Tooltip("Inline: the texts in the list below. Backend: a script edited in RAUM Manage (not available yet).")]
        [HideInInspector]
        public BotSource source = BotSource.Inline;

        [Tooltip("Source Backend only: the id of the script in RAUM Manage. Not available yet — use Inline.")]
        [HideInInspector]
        public string contentId = "";

        [Header("Content")]
        [Tooltip("The texts the Bot speaks, in order.")]
        [FormerlySerializedAs("utterances")]
        public List<BotTextEntry> texts = new List<BotTextEntry>();

        [Header("Body")]
        [Tooltip("Infobot: RAUM places its Infobot character. Custom: your own model with a Bot Body component.")]
        public BotBodyKind body = BotBodyKind.Infobot;

        [Tooltip("Optional: where the body stands — a point on the floor. Empty = this object.")]
        public Transform bodyAnchor;

        [Tooltip("Infobot only: how high it floats above the Body Anchor, in metres (default 1.5 = eye level). 0 = right at " +
                 "the anchor, e.g. an anchor you placed in the air yourself.")]
        [Min(0f)]
        public float hoverHeight = 1.5f;

        [Tooltip("Body Custom only: your model with a Bot Body component. Empty = the Bot speaks without a body.")]
        public BotBody customBody;

        [Tooltip("Show what the Bot says on the Infobot's caption card. Off = only via On Full Text Changed / On Caption " +
                 "Changed.")]
        public bool showCaptions = true;

        [Header("Voice")]
        [Tooltip("The language the texts are written in, e.g. de-DE, en-US, en-GB, fr-FR, es-ES, it-IT.")]
        public string language = "de-DE";

        [Tooltip("Female or male voice; RAUM picks a matching voice for the language.")]
        public BotVoiceGender voiceGender = BotVoiceGender.Female;

        [Tooltip("Optional: an exact voice name (e.g. de-DE-KatjaNeural) instead of the one RAUM picks.")]
        public string voiceName = "";

        [Tooltip("How fast the Bot speaks (0.5–2, 1 = normal).")]
        [Range(0.5f, 2f)]
        [FormerlySerializedAs("speed")]
        public float speakingRate = 1f;

        [Tooltip("None: speak the texts as written. Workspace Language: translate into the workspace's language. " +
                 "Fixed: translate into the Fixed Language.")]
        public BotTranslate translate = BotTranslate.None;

        [Tooltip("Translate Fixed only: the language to translate into, e.g. en-US.")]
        public string fixedLanguage = "";

        [Tooltip("Loudness on this device (0–1). Set at runtime with Set Volume.")]
        [Range(0f, 1f)]
        public float volume = 1f;

        [Tooltip("Metres from the Bot at which it falls silent. People farther away hear nothing — several Bots in one " +
                 "hall stay apart.")]
        [Range(2f, 30f)]
        public float hearingDistance = 8f;

        [Header("Order")]
        [Tooltip("Single: Play speaks one text; Next/Previous choose which. Sequence: Play speaks all texts in a row " +
                 "from the current one.")]
        [FormerlySerializedAs("tour")]
        public BotPlayOrder playOrder = BotPlayOrder.Sequence;

        [Tooltip("Sequence only: seconds between two texts (0–30).")]
        [Range(0f, 30f)]
        public float gapSeconds = 1f;

        [Header("Start")]
        [Tooltip("None: only Play starts the Bot. Presence Zone: it appears and starts when the first person enters " +
                 "the zone and stops and disappears when the last one leaves.")]
        public BotAutoplay autoplay = BotAutoplay.None;

        [Tooltip("Autoplay Presence Zone only: the zone that starts the Bot. Do not put it below the Body Anchor.")]
        public PresenceZone presenceZone;

        [Header("Multiplayer")]
        [Tooltip("On: everyone sees and hears the same text at the same time, also people joining later. " +
                 "Off: each person plays the Bot on their own.")]
        public bool networked = true;

        [Tooltip("Keep which text the Bot is at, saved with the workspace; the next session starts from it. Off by " +
                 "default: a Bot usually greets each new session from its first text.")]
        public bool saveWithSession = false;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("true from Play until the Bot stops or finishes (also while it prepares the voice, while paused and " +
                 "between two texts), then false. Reported once at start and on every change; people joining later get " +
                 "the current value once. E.g. for the look of a Play/Pause button.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<bool> OnPlayingChanged = new UnityEvent<bool>();

        [Tooltip("true while the Bot is paused, false otherwise. Reported once at start and on every change; people " +
                 "joining later get the current value once.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<bool> OnPausedChanged = new UnityEvent<bool>();

        [Tooltip("The mood of the current text — as a number (Neutral = 0, Friendly = 1, Sad = 2, Annoyed = 3, Excited = 4).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnMoodChanged = new UnityEvent<int>();

        [Tooltip("The whole text being spoken now (translated) — for your own text field.")]
        [FormerlySerializedAs("OnTextReady")]
        [FormerlySerializedAs("OnFullText")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<string> OnFullTextChanged = new UnityEvent<string>();

        [Tooltip("The few words being spoken right now — for subtitles.")]
        [FormerlySerializedAs("OnCaption")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<string> OnCaptionChanged = new UnityEvent<string>();

        [Tooltip("The Bot appeared — also for people joining later while it is shown.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnAppeared = new UnityEvent();

        [Tooltip("The Bot disappeared.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnDisappeared = new UnityEvent();

        [Header(SdkHeaders.Moments)]
        [Tooltip("The Bot started speaking (Play, Replay, or Autoplay).")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnStarted = new UnityEvent();

        [Tooltip("The Bot finished: the last text of a Sequence, or the one text in Single. Not after Stop.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnFinished = new UnityEvent();

        [Tooltip("A text started — with its number in the list (0 = first).")]
        [FormerlySerializedAs("OnUtteranceStarted")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent<int> OnTextStarted = new UnityEvent<int>();

        [Tooltip("A text was spoken to the end — with its number in the list (0 = first).")]
        [FormerlySerializedAs("OnUtteranceFinished")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent<int> OnTextFinished = new UnityEvent<int>();

        [Tooltip("A cue of the current text (its Cues list), sent when the text starts.")]
        [FormerlySerializedAs("OnTrigger")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent<string> OnCue = new UnityEvent<string>();

        [Header(SdkHeaders.ThisPerson)]
        [Tooltip("true while this device prepares the voice of a text (the first play of a text takes one to two " +
                 "seconds), false when done.")]
        [FormerlySerializedAs("OnLoading")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent<bool> OnLoadingChanged = new UnityEvent<bool>();

        [Tooltip("This device could not prepare the voice — with the reason. With Show Captions on (Infobot) or On Full " +
                 "Text Changed wired, the text is shown instead and the Bot goes on; otherwise it stays idle and Play " +
                 "works again.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent<string> OnFailed = new UnityEvent<string>();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _isPlaying;
        private bool _isPaused;
        private bool _isVisible;
        private int _currentIndex;
        private string _currentText;
#pragma warning restore CS0649

#pragma warning disable CS0169, CS0649 // written and read by the internal part only (BotScript JSON, see DESIGN §6)
        [SerializeField, HideInInspector] private string scriptJson;
#pragma warning restore CS0169, CS0649

        /// <summary>
        /// Whether the Bot is in a playback: true from Play until it stops or finishes — also while it prepares the voice,
        /// while paused and in the gap between two texts.
        /// </summary>
        public bool IsPlaying => _isPlaying;

        /// <summary>Whether the Bot is paused in the middle of a text.</summary>
        public bool IsPaused => _isPaused;

        /// <summary>Whether the Bot's body is shown.</summary>
        public bool IsVisible => _isVisible;

        /// <summary>Number of the current text in the list (0 = first).</summary>
        public int CurrentIndex => _currentIndex;

        /// <summary>Number of texts in the list.</summary>
        public int TextCount => texts?.Count ?? 0;

        /// <summary>The current text as spoken (translated, if Translate is on); "" before the first play.</summary>
        public string CurrentText => _currentText ?? "";

        /// <summary>Starts speaking the current text (Sequence: from the current text on). Shows the Bot if hidden.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void Play() => PlayImpl();

        /// <summary>
        /// Pauses in the middle of the text — Resume continues there. While the voice is prepared or between two texts it
        /// pauses before the coming text; Resume or Play then starts that text.
        /// </summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void Pause() => PauseImpl();

        /// <summary>Continues a paused text where it was paused.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void Resume() => ResumeImpl();

        /// <summary>
        /// One button for play and pause: pauses a playing Bot (also while it prepares the voice or between two texts),
        /// continues a paused one, and otherwise starts it like Play.
        /// </summary>
        [ActsFor(SdkReach.Everyone), StepCall("Pause() / Resume()")]
        public void TogglePause() => TogglePauseImpl();

        /// <summary>Stops speaking. The current text stays; Play starts it from the beginning.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void Stop() => StopImpl();

        /// <summary>Speaks the current text again from the beginning.</summary>
        [ActsFor(SdkReach.Everyone), StepCall("GoTo(i)")]
        public void Replay() => ReplayImpl();

        /// <summary>Goes to the next text (and speaks it if the Bot was speaking).</summary>
        [ActsFor(SdkReach.Everyone), StepCall("GoTo(i)")]
        public void Next() => NextImpl();

        /// <summary>Goes to the previous text (and speaks it if the Bot was speaking).</summary>
        [ActsFor(SdkReach.Everyone), StepCall("GoTo(i)")]
        public void Previous() => PreviousImpl();

        /// <summary>Goes to the text with this number (0 = first) and speaks it if the Bot was speaking.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void GoTo(int index) => GoToImpl(index);

        /// <summary>
        /// Goes to the text with this number (0 = first) and speaks it from the beginning, also while another text
        /// plays; with Sequence the run goes on from there. Shows the Bot if it is hidden. The result is the same
        /// however often it is called, so it is fine from a Presence Zone's On Local Entered: every entrant restarts the
        /// greeting, for everyone with Networked on, on their own device with it off.
        /// </summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void PlayText(int index) => PlayTextImpl(index);

        /// <summary>Shows the Bot's body.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void Appear() => AppearImpl();

        /// <summary>Stops speaking and hides the Bot's body.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void Disappear() => DisappearImpl();
        /// <summary>Stops the Bot for everyone and puts it back at its first text (hidden again with Autoplay Presence Zone) — what a Reset Area does to this component; Keep On Reset does not apply to a direct call.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();
        partial void ResetToStartImpl();

        /// <summary>Sets the loudness on THIS device (0–1).</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void SetVolume(float value)
        {
            volume = Mathf.Clamp01(value);
            SetVolumeImpl(volume);
        }

        // Classic partial hooks only (no C# 9 extended partials — the SDK-only build has no implementation)
        partial void PlayImpl();
        partial void PauseImpl();
        partial void ResumeImpl();
        partial void TogglePauseImpl();
        partial void StopImpl();
        partial void ReplayImpl();
        partial void NextImpl();
        partial void PreviousImpl();
        partial void GoToImpl(int index);
        partial void PlayTextImpl(int index);
        partial void AppearImpl();
        partial void DisappearImpl();
        partial void SetVolumeImpl(float value);
        partial void OnValidateImpl();

        protected override void OnValidate()
        {
            base.OnValidate();
            speakingRate = Mathf.Clamp(speakingRate, 0.5f, 2f);
            volume = Mathf.Clamp01(volume);
            hearingDistance = Mathf.Clamp(hearingDistance, 2f, 30f);
            gapSeconds = Mathf.Clamp(gapSeconds, 0f, 30f);
            OnValidateImpl();
        }
    }
}
