using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>
    /// A room sign: shows the name and description of a room from the location info that is maintained in RAUM (per
    /// location, editable without rebuilding the bundle). The texts arrive as string events — wire them to a
    /// TextMeshPro / Text component's text (under Dynamic string).
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Output, SdkPersist.None, Group = "People & Zones", Order = 3,
        Description = "Room sign with name and description from the location info in RAUM.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/People & Zones/Room Label")]
    public partial class RoomLabel : MonoBehaviour
    {
        [Tooltip("Id of the room in the location info of RAUM (ask RAUM for the room ids of your location).")]
        public string roomId;

        [Tooltip("Shown while RAUM has no room with this id, e.g. in the editor. Empty = nothing.")]
        public string fallbackName;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("The room name — fires once at start and whenever it changes.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<string> OnNameChanged = new UnityEvent<string>();

        [Tooltip("The room description (may be empty) — fires once at start and whenever it changes.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<string> OnDescriptionChanged = new UnityEvent<string>();

        [Tooltip("Name and, below it in smaller type, the description as one rich text — for a sign with a single text.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<string> OnLabelTextChanged = new UnityEvent<string>();

        [Tooltip("True while there is a name to show — e.g. wire to GameObject.SetActive of the sign's backplate.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<bool> OnHasNameChanged = new UnityEvent<bool>();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private string _roomName = string.Empty;
        private string _description = string.Empty;
#pragma warning restore CS0649

        /// <summary>The name shown (room name, else Fallback Name, else empty).</summary>
        public string RoomName => _roomName;

        /// <summary>The room description, empty if there is none.</summary>
        public string Description => _description;
    }
}
