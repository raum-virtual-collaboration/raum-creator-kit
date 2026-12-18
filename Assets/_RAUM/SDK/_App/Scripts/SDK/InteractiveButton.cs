using _App.Scripts.Utils;
using _App.Scripts.VR.Interaction;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    public enum InteractiveButtonMode
    {
        /// <summary>Fires OnPressStarted / OnClicked. No state.</summary>
        Button,
        /// <summary>Each press flips IsOn. The state is kept for everyone, including people who join later.</summary>
        Toggle,
        /// <summary>IsOn while held: on at press, off at release. Not kept for people who join later.</summary>
        Hold
    }

    public enum RoleDeniedBehavior
    {
        /// <summary>Renderers of the button are switched off and it cannot be pressed.</summary>
        Hide,
        /// <summary>The button stays visible but cannot be pressed.</summary>
        Disable
    }

    /// <summary>Local side of the button a hand may press from. Front = the object's local +Z (blue axis).</summary>
    [System.Flags]
    public enum PressDirections
    {
        Front = 1 << 0,
        Back = 1 << 1,
        Up = 1 << 2,
        Down = 1 << 3,
        Left = 1 << 4,
        Right = 1 << 5,
    }

    /// <summary>
    /// A pressable button or toggle for RAUM locations. Put it on your own object with a collider; hands (unless Hands
    /// Press is off) and the objects in Trigger Object Names / Trigger Tags press it. Pressing, releasing and the
    /// toggle state are synchronized for everyone in the session.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Input, SdkPersist.Saved, Group = "Interact", Order = 0,
        Description = "Button, switch or hold-button on your own object.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Interact/Interactive Button")]
    public partial class InteractiveButton : SyncedBehaviour
    {
        [Tooltip("Button: press/click events only. Toggle: each press flips On/Off and the state is kept for everyone, " +
                 "including people who join later. Hold: On while pressed.")]
        public InteractiveButtonMode mode = InteractiveButtonMode.Button;

        [Tooltip("Toggle: state at session start, used until someone presses the button.")]
        public bool startOn;

        [Tooltip("Synchronize the press with everyone: the button's events run on every device, each press counts " +
                 "once. Off: the events run only on the presser's device — synced components they call still change " +
                 "for everyone.")]
        public bool networked = true;

        [Tooltip("Toggle mode: keep the state, saved with the workspace; the next session starts from it. Off = every " +
                 "session starts from the editor values.")]
        public bool saveWithSession = true;

        [Header("Access")]
        [Tooltip("Roles that may press the button.")]
        public UserRoleFlags allowedRoles = UserRoleFlags.all;

        [Tooltip("What people without an allowed role see. The button's effects still reach them either way.")]
        public RoleDeniedBehavior whenRoleNotAllowed = RoleDeniedBehavior.Hide;

        [Header("Input")]
        [Tooltip("Collider that detects the press. Empty = the first collider on this object or its children.")]
        public Collider triggerCollider;

        [Tooltip("Sides the button may be pressed from. Front = local +Z (blue axis).")]
        public PressDirections allowedPressDirections = (PressDirections)~0;

        [Tooltip("Names of objects that also press the button when they touch it (e.g. a phone placed on it). Hands do " +
                 "too, unless Hands Press is off. Prefer Trigger Tags: a name changes when the object is renamed or spawned.")]
        public string[] triggerObjectNames = new string[0];

        [Tooltip("Tag Component tags: colliders carrying one of them also press the button (e.g. 'hotwire-ring' on the " +
                 "loop of a tool, not on its handle). A tag marks a role and survives renaming and spawning.")]
        public string[] triggerTags = new string[0];

        [Tooltip("Hands press the button (default). Off: only the objects named above or carrying a Trigger Tag press " +
                 "it — for sensors a tool must touch, not a hand.")]
        public bool handsPress = true;

        [Tooltip("Vibrate the controller of the pressing hand.")]
        public bool haptics = true;

        [Header("State objects (Toggle/Hold)")]
        [Tooltip("Active while the button is On, inactive while Off — for everyone, including people who join later. " +
                 "Replaces SetActive calls in OnToggleOn/OnToggleOff.")]
        public GameObject[] activeWhenOn = new GameObject[0];

        [Tooltip("Active while the button is Off, inactive while On.")]
        public GameObject[] activeWhenOff = new GameObject[0];

        [Header(SdkHeaders.Moments)]
        [Tooltip("Fires when the button is released after a press — the usual 'click'. Runs for everyone.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnClicked = new UnityEvent();

        [Tooltip("Fires the moment the button is pressed. Runs for everyone.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnPressStarted = new UnityEvent();

        [Tooltip("Fires when a press ends WITHOUT a click: the button was hidden, disabled (Set Interactable false), " +
                 "reset or its role was taken away while held, or the person pressing left. Runs for everyone — undo " +
                 "what On Press Started did (press-down animation, hold effects). Hold mode turns off by itself.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnPressCancelled = new UnityEvent();

        [Header(SdkHeaders.SharedState)]
        [Tooltip("Toggle/Hold: fires when the state becomes On — also once at start and for people who join later, " +
                 "so wire things that should BE on (show a panel), not one-off actions.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnToggleOn = new UnityEvent();

        [Tooltip("Toggle/Hold: fires when the state becomes Off — also once at start and for people who join later.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnToggleOff = new UnityEvent();

        [Tooltip("Toggle/Hold: the new state (true = On), same timing as On Toggle On / On Toggle Off — e.g. → " +
                 "GameObject Set Active, Synced Mover Set At Destination (Dynamic bool).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<bool> OnChanged = new UnityEvent<bool>();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _isOn;
#pragma warning restore CS0649
        private bool _interactable = true;

        /// <summary>Current toggle/hold state.</summary>
        public bool IsOn => _isOn;

        /// <summary>False while SetInteractable(false) is in effect (local to this person).</summary>
        public bool IsInteractable => _interactable;
        /// <summary>True once this copy has reported its shared state — its own at start, the room's for people joining later. Before that, readings are the editor values.</summary>
        public bool HasState { get { var v = false; HasStateImpl(ref v); return v; } }
        partial void HasStateImpl(ref bool value);

        /// <summary>Presses the button as if touched (synchronized). Pair with Release().</summary>
        [ActsFor(SdkReach.Everyone)]
        public void Press() => PressImpl();

        /// <summary>Releases a press started with Press() (synchronized).</summary>
        [ActsFor(SdkReach.Everyone)]
        public void Release() => ReleaseImpl();

        /// <summary>Toggle mode: sets the state for everyone. Fires OnToggleOn/Off if it changes.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void SetOn(bool on) => SetOnImpl(on);

        /// <summary>Toggle mode: flips the state for everyone.</summary>
        [ActsFor(SdkReach.Everyone), StepCall("SetOn(true) / SetOn(false)")]
        public void ToggleState() => ToggleStateImpl();
        /// <summary>Back to the start state — what a Reset Area does to this component. The start state is written for everyone; Keep On Reset does not apply to a direct call. Toggle: back to Start On; Hold: released.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();
        partial void ResetToStartImpl();

        /// <summary>Enables/disables pressing for this person only (not synchronized).</summary>
        [ActsFor(SdkReach.ThisPerson)]
        public void SetInteractable(bool interactable)
        {
            _interactable = interactable;
            if (!interactable) CancelPressImpl();
        }

        partial void PressImpl();
        partial void ReleaseImpl();
        partial void CancelPressImpl();
        partial void SetOnImpl(bool on);
        partial void ToggleStateImpl();

        /// <summary>Same resolution as at runtime: explicit collider, else own, else first in children.</summary>
        private Collider ResolveTriggerCollider()
        {
            if (triggerCollider != null) return triggerCollider;

            var own = GetComponent<Collider>();
            return own != null ? own : GetComponentInChildren<Collider>(true);
        }

        private void OnDrawGizmosSelected()
        {
            var col = ResolveTriggerCollider();
            if (col != null)
            {
                Gizmos.color = Color.green;
                Gizmos.matrix = Matrix4x4.identity;
                Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
            }

            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            var all = (allowedPressDirections & (PressDirections)63) == (PressDirections)63;
            if (all || (allowedPressDirections & PressDirections.Front) != 0)
                GizmoHelper.DrawArrow(Vector3.zero, Vector3.forward, 0.1f, Color.green);
        }
    }
}
