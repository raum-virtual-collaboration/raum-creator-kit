using _App.Scripts.VR.Interaction;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>What Role Visibility and Badge Visibility do for people who may not see the content.</summary>
    public enum HideMode
    {
        /// <summary>Renderers, colliders and canvases below this object are switched off; everything keeps running
        /// (state changes made by others still apply). Safe default.</summary>
        HideAndDisableColliders,
        /// <summary>The children of this object are deactivated.</summary>
        DeactivateChildren
    }

    /// <summary>
    /// Shows everything below this object only to people with one of the chosen roles — e.g. presenter controls,
    /// host-only panels. Set it once on a parent instead of on every button. Local to each person, nothing is synced.
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Output, SdkPersist.Follows, Group = "People & Zones", Order = 4,
        Description = "Shows a whole area only to certain roles.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/People & Zones/Role Visibility")]
    public partial class RoleVisibility : MonoBehaviour
    {
        [Tooltip("Roles that see and use the content below this object.")]
        public UserRoleFlags visibleForRoles = UserRoleFlags.all;

        [Tooltip("What happens for everyone else.")]
        public HideMode whenNotAllowed = HideMode.HideAndDisableColliders;

        [Header(SdkHeaders.ThisPerson)]
        [Tooltip("Fires when the local person is allowed — once at start and whenever their role changes.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnAllowed = new UnityEvent();

        [Tooltip("Fires when the local person is not allowed — once at start and whenever their role changes.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnNotAllowed = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _allowed = true;
#pragma warning restore CS0649

        /// <summary>Whether the local person has one of the roles (true outside a session, so content stays testable).</summary>
        public bool IsAllowed => _allowed;
    }
}
