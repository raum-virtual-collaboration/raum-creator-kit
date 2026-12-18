using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>
    /// Shows everything below this object only while the workspace's debug setting is on (RAUM backend, workspace
    /// configuration "debug") — e.g. diagnostic lamps, test buttons and readouts only the team should see. Set it once
    /// on a parent. Local to each device, nothing is synced; follows the setting when it changes during a session.
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Output, SdkPersist.None, Group = "People & Zones", Order = 5,
        Description = "Shows diagnostics and test controls only while the workspace's debug setting is on.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/People & Zones/Debug Visibility")]
    public partial class DebugVisibility : MonoBehaviour
    {
        [Tooltip("What happens while the workspace's debug setting is off.")]
        public HideMode whenHidden = HideMode.HideAndDisableColliders;

        [Header(SdkHeaders.ThisDevice)]
        [Tooltip("Fires when the content is shown — once at start and whenever the workspace's debug setting is switched on.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnDebugOn = new UnityEvent();

        [Tooltip("Fires when the content is hidden — once at start and whenever the workspace's debug setting is switched off.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnDebugOff = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _shown = true;
#pragma warning restore CS0649

        /// <summary>Whether the content is shown (true outside a session, so content stays testable).</summary>
        public bool IsShown => _shown;
    }
}
