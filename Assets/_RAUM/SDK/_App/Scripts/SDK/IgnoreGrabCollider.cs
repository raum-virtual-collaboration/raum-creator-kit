using UnityEngine;

namespace Raum.Sdk
{
    /// <summary>
    /// Hands ignore the colliders of the listed objects (and of their children): they cannot grab the object there and
    /// pass through them. For a placed model (or a Grabbable Spawner's model) whose sensors, corridors or decoration have
    /// colliders that must not work as a grab handle — e.g. only the base plate of a game board should pick it up.
    /// Pressing is not affected: a hand presses Interactive Buttons with its fingertip, not with the grab collider, so a
    /// button may be listed too. Objects, tools and other models still touch them (keys, sensors, physics).
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Helper, SdkPersist.None, Group = "Interact", Order = 12,
        Description = "Hands ignore the colliders of the listed objects: only the base plate of a model works as a grab handle.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Interact/Ignore Grab Collider")]
    public partial class IgnoreGrabCollider : MonoBehaviour
    {
        [Tooltip("Objects whose colliders hands ignore — their children's colliders too. Empty = this object and its " +
                 "children.")]
        public GameObject[] ignoredObjects = new GameObject[0];
    }
}
