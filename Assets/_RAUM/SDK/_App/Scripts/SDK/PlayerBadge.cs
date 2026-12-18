using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace Raum.Sdk
{
    /// <summary>
    /// A label a person picks up or is given by your content — "Team Red", "Operator", "Player 2" — visible to everyone,
    /// also to people joining later. The person who presses a button or steps into a Presence Zone gets it; your
    /// content decides what holders see or may do. With Max Holders it is a limited place: when all places are taken,
    /// Give To Me is denied. Badges live in the session; they are not roles (those come from the workspace).
    /// </summary>
    [SdkComponent(SdkReach.ThisPerson, SdkRole.Store, SdkPersist.Never, Group = "People & Zones", Order = 6,
        Description = "Makes a person \"someone\" (team, operator, player 2), with limited places.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/People & Zones/Player Badge")]
    public partial class PlayerBadge : SyncedBehaviour
    {
        [Tooltip("Name of the badge, e.g. \"red\" or \"operator\" — not shown to people. Within a Group it tells the " +
                 "badges apart: two badges of the same group with the same name count as one badge. Without a group " +
                 "each Player Badge is its own badge, whatever its name.")]
        [FormerlySerializedAs("badge")]
        public string badgeName = "badge";

        [Tooltip("Optional group: a person holds at most ONE badge of a group (\"team\": red or blue) — taking one " +
                 "replaces the other. Empty = this badge stands alone.")]
        public string group = "";

        [Tooltip("0 = everyone may hold it. 1 or more = limited places: when all are taken, Give To Me is denied " +
                 "(On Local Denied). Places are freed by Take From Me, Take From Everyone, a Reset Area, or when the " +
                 "holder loses the connection.")]
        public int maxHolders = 0;

        [Header(SdkHeaders.ThisPerson)]
        [Tooltip("This person now holds the badge (after Give To Me, or given by someone else).")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent OnLocalGained = new UnityEvent();

        [Tooltip("This person no longer holds it (Take From Me, replaced by another badge of the group, cleared).")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent OnLocalLost = new UnityEvent();

        [Tooltip("Give To Me was refused: all places are taken (Max Holders).")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent OnLocalDenied = new UnityEvent();

        [Header(SdkHeaders.SharedState)]
        [Tooltip("Number of people holding the badge — on every change, and once at start.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnHolderCountChanged = new UnityEvent<int>();

        [Tooltip("At least one person holds it. Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnAnyoneHolds = new UnityEvent();

        [Tooltip("Nobody holds it. Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnNobodyHolds = new UnityEvent();

        [Tooltip("Limited badge: every place is taken. Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnFull = new UnityEvent();

        [Tooltip("Limited badge: a place is free (again). Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnNotFull = new UnityEvent();

        [Tooltip("The names of the people holding it, \", \"-joined in the order they joined; empty while nobody holds it. " +
                 "On every change and once at start. With Max Holders 1 this is the name of the person on the seat. " +
                 "Names are personal data: show them only where the people at the station agree.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<string> OnHolderNamesChanged = new UnityEvent<string>();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _iHaveIt;
        private int _holderCount;
        private bool _isFull;
        private string _holderNames;
#pragma warning restore CS0649

        /// <summary>Whether THIS person holds the badge.</summary>
        public bool IsLocalHolder => _iHaveIt;

        /// <summary>Number of people holding the badge (same for everyone).</summary>
        public int HolderCount => _holderCount;

        /// <summary>Limited badge: every place is taken.</summary>
        public bool IsFull => _isFull;

        /// <summary>Whether this is a limited badge (Max Holders above 0).</summary>
        public bool IsLimited => maxHolders > 0;

        /// <summary>The names of the people holding the badge, ", "-joined in the order they joined; empty while nobody holds it. Names are personal data.</summary>
        public string HolderNames => _holderNames ?? "";
        /// <summary>True once this copy has reported its shared state — its own at start, the room's for people joining later. Before that, readings are the editor values.</summary>
        public bool HasState { get { var v = false; HasStateImpl(ref v); return v; } }
        partial void HasStateImpl(ref bool value);

        /// <summary>
        /// Gives the badge to THIS person. From a networked button only the person who pressed gets it; from a
        /// Presence Zone's On Local Entered the person who entered. Limited badge: denied when full (On Local Denied).
        /// </summary>
        [ActsFor(SdkReach.ThisPerson), SetCall]
        public void GiveToMe() => GiveToMeImpl();

        /// <summary>Takes the badge from THIS person (frees their place).</summary>
        [ActsFor(SdkReach.ThisPerson), SetCall]
        public void TakeFromMe() => TakeFromMeImpl();

        /// <summary>Give To Me when this person does not hold it, Take From Me when they do.</summary>
        [ActsFor(SdkReach.ThisPerson), StepCall("GiveToMe() / TakeFromMe()")]
        public void ToggleOnMe()
        {
            if (_iHaveIt) TakeFromMeImpl();
            else GiveToMeImpl();
        }

        /// <summary>
        /// Of the active badges in this badge's Group, gives THIS person the one with the fewest holders (ties: at
        /// random) — balanced teams on boarding. Nothing happens when the person already holds a badge of the group.
        /// Without a Group it is the same as Give To Me. Two people boarding at the very same moment may land on the
        /// same team.
        /// </summary>
        [ActsFor(SdkReach.ThisPerson), SetCall]
        public void GiveBalancedToMe() => GiveBalancedToMeImpl();

        /// <summary>Takes the badge from everyone and frees all places — for everyone (also done by a Reset Area).</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void TakeFromEveryone() => TakeFromEveryoneImpl();
        /// <summary>Back to the start state — what a Reset Area does to this component. The start state is written for everyone; Keep On Reset does not apply to a direct call. Same as TakeFromEveryone.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();
        partial void ResetToStartImpl();

        partial void GiveToMeImpl();
        partial void GiveBalancedToMeImpl();
        partial void TakeFromMeImpl();
        partial void TakeFromEveryoneImpl();

        protected override void OnValidate()
        {
            base.OnValidate();
            maxHolders = Mathf.Max(0, maxHolders);
            if (string.IsNullOrWhiteSpace(badgeName)) badgeName = "badge";
            badgeName = badgeName.Trim();
            group = group == null ? "" : group.Trim();
        }
    }
}
