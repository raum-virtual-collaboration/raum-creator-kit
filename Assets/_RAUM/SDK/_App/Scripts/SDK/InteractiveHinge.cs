using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace Raum.Sdk
{
    public enum HingeAxis
    {
        X,
        Y,
        Z
    }

    /// <summary>How people move a hinge.</summary>
    public enum HingeOperation
    {
        /// <summary>By grabbing the moving part and swinging it by hand.</summary>
        Grab,

        /// <summary>By pressing the Open/Close Button (opens when closed, closes when open); the part cannot be grabbed.</summary>
        Button,

        /// <summary>Both: grab it, or press the Open/Close Button.</summary>
        GrabOrButton
    }

    [Serializable]
    public class AngleEvent : UnityEvent<float>
    {
    }

    /// <summary>
    /// A door or flap that people open by grabbing it, by pressing a button, or both. Put this component on an object AT
    /// THE HINGE (its pivot is the rotation point); its children are the moving part. Angle 0 is the pose you built in
    /// the editor. The angle is synchronized live for everyone; people who join later see the last position.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Input, SdkPersist.Saved, Group = "Interact", Order = 1,
        Description = "Door, flap or lid that people open by hand.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Interact/Interactive Hinge")]
    public partial class InteractiveHinge : SyncedBehaviour
    {
        [Tooltip("Local axis the part rotates around (Y = vertical, like a door).")]
        public HingeAxis axis = HingeAxis.Y;

        [Tooltip("Lower limit: the smallest angle in degrees, relative to the pose in the editor (0). A door opening " +
                 "one way: Min 0 / Max 90, or Min -90 / Max 0.")]
        public float minAngle = 0f;

        [Tooltip("Upper limit: the largest angle in degrees, relative to the pose in the editor (0). Never below Min Angle.")]
        public float maxAngle = 90f;

        [Tooltip("No limits: a dial, a turntable, a valve wheel. Min / Max Angle are ignored, the angle counts on past " +
                 "360° (two turns = 720). Closed = standing at the Closed Angle on any turn; Open() turns half a turn away.")]
        public bool endless;

        [Tooltip("Angle (degrees) that counts as closed; the part snaps there when released close to it.")]
        public float closedAngle = 0f;

        [Tooltip("Let go within 3° of the Closed Angle, the part snaps to it (default). Off: it stays where it was let go — " +
                 "a dial with no rest position.")]
        public bool snapToClosed = true;

        [Tooltip("Degrees away from the closed angle from which the part counts as open (OnOpened).")]
        [Min(0.5f)]
        public float openThreshold = 5f;

        [Tooltip("Cannot be moved by hand or by the Open/Close Button (Open/Close/SetAngle/Toggle from events still work).")]
        public bool locked;

        [Header("Operation")]
        [Tooltip("How people move it: Grab = by hand; Button = the Open/Close Button opens/closes it (no grabbing); " +
                 "Grab Or Button = both.")]
        public HingeOperation operatedBy = HingeOperation.Grab;

        [Tooltip("Button / Grab Or Button: pressing it opens the part when closed and closes it when open, for everyone. " +
                 "Use an Interactive Button in Button mode. With Grab Or Button, place it off the moving part (e.g. a " +
                 "wall switch) - touching a handle to grab it would also press it.")]
        [FormerlySerializedAs("toggleButton")]
        public InteractiveButton openCloseButton;

        [Tooltip("Degrees per second when it moves by button, Open/Close/SetAngle/Toggle (seen the same by everyone). " +
                 "0 = jumps. Moving by hand is not limited.")]
        [Min(0f)]
        public float swingSpeed = 90f;

        [Tooltip("Springs back to the Closed Angle at Swing Speed as soon as nobody holds it — after letting go, and " +
                 "when a lock, an Interaction Scope or a reset ends the grab. A lever that returns by itself; grabbing it " +
                 "again stops the return. Off (default): it stays where it was let go.")]
        public bool returnOnRelease;

        [Tooltip("Keeps swinging for a moment after letting go, like a real door (default). Off: stops where it was " +
                 "let go. Not used with Return On Release.")]
        public bool momentum = true;

        [Tooltip("Keep the state, saved with the workspace; the next session starts from it. Off = every session " +
                 "starts from the editor values.")]
        public bool saveWithSession = true;

        [Tooltip("Optional. A moving part that cannot be a child of this object (e.g. part of an imported model). " +
                 "It is moved under the hinge at runtime, keeping its placement. Children always move too.")]
        public GameObject target;

        [Header("Voice Zones")]
        [Tooltip("Optional. Active while open, e.g. a larger zone joining the room with the area outside.")]
        public VoiceZone voiceZoneWhenOpen;

        [Tooltip("Optional. Active while closed, e.g. the zone of the room behind the door.")]
        public VoiceZone voiceZoneWhenClosed;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("Fires when the part becomes open — also once at start and for people who join later (state).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnOpened = new UnityEvent();

        [Tooltip("Fires when the part becomes closed — also once at start and for people who join later (state).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnClosed = new UnityEvent();

        [Tooltip("true when the part becomes open, false when it becomes closed — same timing as On Opened / On Closed. " +
                 "E.g. → Interactive Button Set On, GameObject Set Active.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<bool> OnOpenChanged = new UnityEvent<bool>();

        [Tooltip("Current angle in degrees while it changes (for everyone).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public AngleEvent OnAngleChanged = new AngleEvent();

        [Header(SdkHeaders.OneDevice + " — the person holding it")]
        [Tooltip("This person took hold of the moving part.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnLocalGrabbed = new UnityEvent();

        [Tooltip("This person let go of the part normally. Runs before the part returns (Return On Release): a Close() " +
                 "or SetAngle() from here wins over the return and the release angle.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnLocalReleased = new UnityEvent();

        [Tooltip("This person's grab was ended by something else instead of letting go: lock, an Interaction Scope " +
                 "(End When Not Usable), reset, Button operation, or the hinge was hidden. Fires instead of On Local Released.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnLocalCancelled = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private float _angle;
        private bool _isOpen;
        private bool _heldLocally;
#pragma warning restore CS0649

        /// <summary>Current angle in degrees (0 = pose in the editor).</summary>
        public float CurrentAngle => _angle;

        /// <summary>True while the part is further than openThreshold from the closed angle.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>True while this person holds the moving part.</summary>
        public bool IsHeldLocally => _heldLocally;
        /// <summary>True once this copy has reported its shared state — its own at start, the room's for people joining later. Before that, readings are the editor values.</summary>
        public bool HasState { get { var v = false; HasStateImpl(ref v); return v; } }
        partial void HasStateImpl(ref bool value);

        /// <summary>Moves the part to the given angle for everyone.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void SetAngle(float angle) => SetAngleImpl(angle);

        /// <summary>Opens fully (to the limit farthest from the closed angle) for everyone. Endless: half a turn from the Closed Angle, the short way.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void Open() => OpenImpl();

        /// <summary>Closes for everyone. Endless: to the nearest turn of the Closed Angle.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void Close() => CloseImpl();

        /// <summary>true = Open(), false = Close(), for everyone. Fixed result — handy for a toggle button's state.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void SetOpen(bool open) => SetOpenImpl(open);

        /// <summary>
        /// Opens when closed, closes when open, for everyone. A step call: fine from a button's On Clicked (the
        /// Open/Close Button field does exactly that), never from state events such as On Toggle On.
        /// </summary>
        [ActsFor(SdkReach.Everyone), StepCall("Open() / Close()")]
        public void Toggle() => ToggleImpl();
        /// <summary>Back to the start state — what a Reset Area does to this component. The start state is written for everyone; Keep On Reset does not apply to a direct call. Back to the editor pose (angle 0); an ongoing grab is ended.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();
        partial void ResetToStartImpl();

        /// <summary>Locks/unlocks moving by hand (local to this person).</summary>
        [ActsFor(SdkReach.ThisPerson)]
        public void SetLocked(bool isLocked)
        {
            locked = isLocked;
            SetLockedImpl(isLocked);
        }

        partial void SetAngleImpl(float angle);
        partial void OpenImpl();
        partial void CloseImpl();
        partial void SetOpenImpl(bool open);
        partial void SetLockedImpl(bool isLocked);
        partial void ToggleImpl();

        protected override void OnValidate()
        {
            base.OnValidate();
            if (!endless)
            {
                if (maxAngle < minAngle) maxAngle = minAngle;
                closedAngle = Mathf.Clamp(closedAngle, minAngle, maxAngle);
            }
            openThreshold = Mathf.Max(0.5f, openThreshold);
            swingSpeed = Mathf.Max(0f, swingSpeed);
        }

        private void OnDrawGizmosSelected()
        {
            var localAxis = axis == HingeAxis.X ? Vector3.right : axis == HingeAxis.Y ? Vector3.up : Vector3.forward;
            var worldAxis = transform.TransformDirection(localAxis);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position - worldAxis * 0.5f, transform.position + worldAxis * 0.5f);

            // Arc of the allowed range, drawn on a reference direction perpendicular to the axis
            var reference = transform.TransformDirection(axis == HingeAxis.Z ? Vector3.up : Vector3.forward) * 0.3f;
            // Endless: the full circle
            var arcFrom = endless ? 0f : minAngle;
            var arcTo = endless ? 360f : maxAngle;
            var previous = transform.position + Quaternion.AngleAxis(arcFrom, worldAxis) * reference;
            const int segments = 24;
            for (var i = 1; i <= segments; i++)
            {
                var angle = Mathf.Lerp(arcFrom, arcTo, i / (float)segments);
                var point = transform.position + Quaternion.AngleAxis(angle, worldAxis) * reference;
                Gizmos.DrawLine(previous, point);
                previous = point;
            }

            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, transform.position + Quaternion.AngleAxis(closedAngle, worldAxis) * reference);
        }
    }
}
