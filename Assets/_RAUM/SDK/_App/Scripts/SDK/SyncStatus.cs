using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>
    /// Tells, on this device, whether what people do here is shared and saved. In a session with a person id, per-person
    /// state (Group Value, Vote, Record Store, Hit Target counts) reaches everyone and the saved state; testing alone, in
    /// a session without a person id, or in a session without a saved state it stays on this device — silently. A lamp
    /// or a text below a Debug Visibility shows the team when a test session is not what it seems. Local: nothing is
    /// synced; the Check tab reads the same facts in play mode.
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Output, SdkPersist.None, Group = "People & Zones", Order = 9,
        Description = "Shows on this device whether per-person state is shared and saved in this session — a lamp for test sessions.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/People & Zones/Sync Status")]
    public partial class SyncStatus : MonoBehaviour
    {
        [Header(SdkHeaders.ThisDevice)]
        [Tooltip("What is not shared or not saved on this device — one reason per line, once at start and on every " +
                 "change. Empty when everything is fine. Wire it to a TextMeshPro / Text → text (Dynamic string).")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent<string> OnProblemsChanged = new UnityEvent<string>();

        [Tooltip("This device shares with the session: in a room, with a person id — per-person values reach everyone. " +
                 "Once at start if so, and when it becomes so.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnShared = new UnityEvent();

        [Tooltip("This device does not share: not in a session, or no person id yet — per-person values stay here. " +
                 "Once at start if so, and when it becomes so.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnNotShared = new UnityEvent();

        [Tooltip("The session keeps a saved state: components with Save With Session are saved. Once at start if so, " +
                 "and when it becomes so.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnSaved = new UnityEvent();

        [Tooltip("Nothing is saved: not in a session, or a test session without a saved state (the editor, the " +
                 "Showroom). Once at start if so, and when it becomes so.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnNotSaved = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _shared;
        private bool _saved;
        private string _problems = "";
#pragma warning restore CS0649

        /// <summary>This device shares with the session (in a room, with a person id).</summary>
        public bool IsShared => _shared;

        /// <summary>The session keeps a saved state on this device's session.</summary>
        public bool IsSaved => _saved;

        /// <summary>The reasons, one per line; empty when everything is shared and saved.</summary>
        public string Problems => _problems;

        /// <summary>The same facts for the whole device, without a component in the scene (the Check tab reads them in play mode).</summary>
        public static bool SharedNow { get { var v = false; SharedNowImpl(ref v); return v; } }

        /// <summary>The same facts for the whole device, without a component in the scene.</summary>
        public static bool SavedNow { get { var v = false; SavedNowImpl(ref v); return v; } }

        /// <summary>The reasons for the whole device, one per line; empty when everything is shared and saved.</summary>
        public static string ProblemsNow { get { var v = ""; ProblemsNowImpl(ref v); return v; } }

        static partial void SharedNowImpl(ref bool value);
        static partial void SavedNowImpl(ref bool value);
        static partial void ProblemsNowImpl(ref string value);
    }
}
