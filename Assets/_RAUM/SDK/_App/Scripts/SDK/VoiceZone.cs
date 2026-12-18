using UnityEngine;
using UnityEngine.Serialization;

namespace Raum.Sdk
{
    /// <summary>How strongly a zone's voices win over overlapping zones (lower ones are muted while higher ones speak).</summary>
    public enum VoicePriority
    {
        /// <summary>Muted by every other voice — e.g. a location-wide zone.</summary>
        Low = -1,
        /// <summary>The same as ordinary voice chat outside zones.</summary>
        Normal = 0,
        /// <summary>Mutes ordinary voice chat and Low zones (the usual choice for a room).</summary>
        Medium = 1,
        /// <summary>Mutes everything below it — e.g. a stage inside a room.</summary>
        High = 2
    }

    /// <summary>
    /// The voice levels of a workspace. A workspace runs one of them; a big location describes itself once per level,
    /// each time finer, and every zone says in which levels it is used. Several can be set (e.g. stairs that join two
    /// floors in Floors Or Areas and in Sectors).
    /// </summary>
    [System.Flags]
    public enum VoiceLevels
    {
        /// <summary>The workspace setting Global: one zone over the whole location — everyone hears everyone.</summary>
        WholeLocation = 1,
        /// <summary>The workspace setting Levels (the app's default): one zone per floor or area.</summary>
        FloorsOrAreas = 2,
        /// <summary>The workspace setting Sectors (also when the workspace's features are switched off): small,
        /// overlapping cells — you hear the people near you, not the whole building.</summary>
        Sectors = 4
    }

    /// <summary>
    /// A voice area: people inside the box hear each other; people outside do not. Zones with the same Voice Group form
    /// one room (e.g. an L-shaped room from two boxes). Zones can be switched on/off, e.g. by an InteractiveHinge door
    /// (a room zone active while the door is closed, a larger shared zone while it is open).
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Output, SdkPersist.Follows, Group = "People & Zones", Order = 1,
        Description = "An area in which people hear each other.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/People & Zones/Voice Zone")]
    public partial class VoiceZone : SyncedBehaviour
    {
        [Tooltip("Size of the zone box in local units.")]
        public Vector3 size = new Vector3(5f, 3f, 5f);

        [Tooltip("Center of the zone box in local units (default: box stands on the object's position).")]
        public Vector3 center = new Vector3(0f, 1.5f, 0f);

        [Tooltip("Zones with the same Voice Group are one room (e.g. an L-shaped room from two boxes). Empty = a room " +
                 "of its own.")]
        [FormerlySerializedAs("roomName")]
        public string voiceGroup;

        [Tooltip("Active at the start. Doors (InteractiveHinge) and SetZoneActive() can switch it later.")]
        public bool startActive = true;

        [Tooltip("Voices of higher-priority zones mute lower-priority ones for listeners in both. Low: muted by every " +
                 "other voice. Normal: like ordinary voice chat. Medium (default): mutes ordinary voice chat and Low " +
                 "zones. High: mutes everything below it.")]
        public VoicePriority priority = VoicePriority.Medium;

        [Tooltip("People inside hear only the people inside this zone (and its Voice Group): they leave every other " +
                 "zone, also a location-wide one, and nobody outside hears them. Use it for a meeting room; with a " +
                 "door, set it as the hinge's Voice Zone When Closed. Off: the zone only wins by Priority while " +
                 "someone in it speaks.")]
        public bool privateRoom;

        [Tooltip("In which voice levels of the workspace this zone is used (default: all). A big location describes " +
                 "itself once per level: one zone over everything (Whole Location), one per floor or area (Floors Or " +
                 "Areas), small overlapping cells (Sectors). Rooms, door zones and stages: keep all. Check it offline " +
                 "with RAUM/Voice Check.")]
        public VoiceLevels voiceLevels = VoiceLevels.WholeLocation | VoiceLevels.FloorsOrAreas | VoiceLevels.Sectors;

        private bool _hasRequestedState;
        private bool _requestedActive;

        /// <summary>Whether the zone is (requested to be) active for this person. The workspace's voice level is applied
        /// on top of it (see Voice Levels).</summary>
        public bool IsZoneActive => _hasRequestedState ? _requestedActive : startActive;

        /// <summary>Switches the zone on/off locally. Drive it from synchronized state (a door, a Toggle) so everyone agrees.</summary>
        [ActsFor(SdkReach.ThisPerson)]
        public void SetZoneActive(bool active)
        {
            _hasRequestedState = true;
            _requestedActive = active;
            SetZoneActiveImpl(active);
        }

        /// <summary>Whether this zone is used in the given voice level(s) of the workspace.</summary>
        public bool IsUsedIn(VoiceLevels level) => (voiceLevels & level) != 0;

        partial void SetZoneActiveImpl(bool active);

        private void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = startActive ? new Color(0.3f, 0.6f, 1f, 0.8f) : new Color(0.5f, 0.5f, 0.5f, 0.6f);
            Gizmos.DrawWireCube(center, size);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.08f);
            Gizmos.DrawCube(center, size);
        }
    }
}
