using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    public enum BadgeAudience
    {
        /// <summary>Only people holding one of the badges see the content.</summary>
        Holders,
        /// <summary>Only people holding none of the badges see the content (e.g. the "Become operator" button).</summary>
        EveryoneElse
    }

    /// <summary>
    /// Shows everything below this object only to people holding one of the chosen Player Badges — e.g. the operator's
    /// controls, Team Red's hints, a panel for the person at the station. Like Role Visibility, but for badges your
    /// content hands out. Local to each person: it hides, it does not lock — objects keep running and stay in sync.
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Output, SdkPersist.Follows, Group = "People & Zones", Order = 7,
        Description = "Shows a whole area only to holders of a Player Badge, or only to the others.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/People & Zones/Badge Visibility")]
    public partial class BadgeVisibility : MonoBehaviour
    {
        [Tooltip("Player Badges that decide who sees the content below this object — holding any one of them counts. " +
                 "Keep the badges themselves outside this object.")]
        public PlayerBadge[] badges = new PlayerBadge[0];

        [Tooltip("Holders: only people with one of the badges see it. Everyone Else: only people without any of them.")]
        public BadgeAudience visibleFor = BadgeAudience.Holders;

        [Tooltip("What happens for everyone else.")]
        public HideMode whenNotAllowed = HideMode.HideAndDisableColliders;

        [Header(SdkHeaders.ThisPerson)]
        [Tooltip("Fires when the local person may see the content — once at start and whenever their badges change.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnAllowed = new UnityEvent();

        [Tooltip("Fires when the local person may not see the content — once at start and whenever their badges change.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnNotAllowed = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _allowed;
#pragma warning restore CS0649

        /// <summary>Whether the local person currently sees the content.</summary>
        public bool IsAllowed => _allowed;
    }
}
