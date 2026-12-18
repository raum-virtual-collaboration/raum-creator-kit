using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>
    /// Events of an object people already grab in RAUM without a Grabbable Spawner — above all a RAUM Model (an object
    /// someone places from the library): its root gets this component, and RAUM's grabbable item it is spawned into
    /// reports grabbing, letting go and the trigger use. Also works below a Grabbable Spawner's model.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Input, SdkPersist.Follows, Group = "Interact", Order = 4,
        Description = "Grab and use events of a RAUM Model (an object placed from the library).")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Interact/Grab Events")]
    public partial class GrabEvents : MonoBehaviour
    {
        [Header("Use (tools)")]
        [Tooltip("Lets the person holding the object use it with the trigger (index finger; a pinch with tracked " +
                 "hands) — a screwdriver, lamp, scanner. Off (default): the trigger does nothing on this object. Below a " +
                 "Grabbable Spawner, its own Enable Use decides instead.")]
        public bool enableUse;

        [Header(SdkHeaders.OneDevice)]
        [Tooltip("Fires on the device of the person who picks the object up (first hand). Call synced things from " +
                 "here (Synced Selector, Interactive Button SetOn, ...): they reach everyone.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnGrabbed = new UnityEvent();

        [Tooltip("Fires on the device of the person who lets go (last hand), also when a reset or a snap zone takes " +
                 "the object out of the hand, or the object is hidden.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnReleased = new UnityEvent();

        [Tooltip("Fires on the device of the person holding the object when they press the trigger (Enable Use on).")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnUseStarted = new UnityEvent();

        [Tooltip("Fires exactly once when that use ends: trigger released, object let go, reset, hidden, or use " +
                 "switched off. Never fires for people joining later.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnUseStopped = new UnityEvent();

        [Header(SdkHeaders.SharedState)]
        [Tooltip("Whether anyone holds the object: true when someone picks it up, false when they let go or leave the " +
                 "session. Fires on every device, once at start and for people joining later — wire set calls " +
                 "(SetOn, Select, SetActive) for a lamp that is on while the object is held.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<bool> OnHeldChanged = new UnityEvent<bool>();

        [System.NonSerialized] private bool _isHeldLocally;
        [System.NonSerialized] private bool _isUsingLocally;
        [System.NonSerialized] private bool _isHeld;
        [System.NonSerialized] private bool _useOverridden;
        [System.NonSerialized] private bool _useOverride;

        /// <summary>True while the object is in a hand of THIS person.</summary>
        public bool IsHeldLocally => _isHeldLocally;

        /// <summary>True while THIS person holds the object and uses it (trigger pressed, Enable Use on).</summary>
        public bool IsUsingLocally => _isUsingLocally;

        /// <summary>True while anyone holds the object (the same on every device).</summary>
        public bool IsHeld => _isHeld;

        /// <summary>Whether use is currently allowed on this device (Enable Use, or the last SetUseEnabled).</summary>
        internal bool IsUseEnabled => _useOverridden ? _useOverride : enableUse;

        /// <summary>
        /// Allows/forbids using the object for THIS person (local), e.g. only while a workpiece is in place. Off ends
        /// a running use (On Use Stopped); on again needs a new trigger press.
        /// </summary>
        [ActsFor(SdkReach.ThisPerson)]
        public void SetUseEnabled(bool useEnabled)
        {
            _useOverridden = true;
            _useOverride = useEnabled;
            SetUseEnabledImpl(useEnabled);
        }

        partial void SetUseEnabledImpl(bool useEnabled);
    }
}
