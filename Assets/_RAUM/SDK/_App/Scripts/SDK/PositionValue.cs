using System;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>The shape of a Position Value's volume. Stored as the number — never renumber.</summary>
    public enum PositionShape
    {
        /// <summary>A box: X, Y and Z values along its own edges.</summary>
        Box = 0,
        /// <summary>One value: the distance to a point or to a short line (an antenna).</summary>
        Distance = 1
    }

    /// <summary>What a Distance measures to. Stored as the number — never renumber.</summary>
    public enum PositionDistanceTo
    {
        /// <summary>This object's position (a sphere).</summary>
        Point = 0,
        /// <summary>A line from this object's position along its own up direction, Line Length long (a rod).</summary>
        Line = 1
    }

    /// <summary>What a Position Value measures. Stored as the number — never renumber.</summary>
    public enum PositionSource
    {
        /// <summary>A point on a person: hand, head or feet.</summary>
        Person = 0,
        /// <summary>An object of your content (its "_TRACK" child when it has one).</summary>
        Object = 1
    }

    /// <summary>Whose point a Person source measures. Stored as the number — never renumber.</summary>
    public enum PositionWho
    {
        /// <summary>Anyone; with several people inside, the one who has been in the session longest. Same on every device.</summary>
        WhoeverIsInside = 0,
        /// <summary>Only the person on this device: everyone plays their own.</summary>
        OnlyMe = 1
    }

    /// <summary>How a value runs from start to end. Stored as the number — never renumber.</summary>
    public enum PositionCurve
    {
        Linear = 0,
        /// <summary>Equal steps feel equal (pitch, loudness). Both values must be greater than 0.</summary>
        Exponential = 1
    }

    /// <summary>What a value does when nobody is inside. Stored as the number — never renumber.</summary>
    public enum PositionExit
    {
        /// <summary>Keeps the last value (on each device).</summary>
        Hold = 0,
        /// <summary>Glides to Rest Value.</summary>
        GoToRest = 1
    }

    /// <summary>One value of a Position Value: its range, curve and what it does on exit.</summary>
    [Serializable]
    public class PositionAxis
    {
        [Tooltip("The value at the start edge: the box's -X / -Y / -Z side, or Min Distance.")]
        public float valueAtStart = 0f;

        [Tooltip("The value at the end edge: the box's +X / +Y / +Z side, or Max Distance. Swap the two values to reverse the direction.")]
        public float valueAtEnd = 1f;

        [Tooltip("Linear, or Exponential: equal steps feel equal for pitch and loudness (both values must be greater than 0).")]
        public PositionCurve curve = PositionCurve.Linear;

        [Tooltip("Part of the range at each end that already counts as that end (0 = none, 0.2 = the outer fifth).")]
        [Range(0f, 0.2f)]
        public float deadZone = 0f;

        [Tooltip("When nobody is inside: Hold keeps the last value (on each device — someone joining later starts at Rest Value), Go To Rest glides to Rest Value.")]
        public PositionExit onExit = PositionExit.Hold;

        [Tooltip("The value before anyone was inside, and where Go To Rest glides to.")]
        public float restValue = 0f;
    }

    /// <summary>
    /// Turns where exactly a hand, a head or an object is inside a box or near a point into numbers — a theremin, a
    /// conductor's hand, an air dial. Box: X, Y and Z along its edges; Distance: how far from a point or a rod. Each
    /// value runs from Value At Start to Value At End (Linear or Exponential), is smoothed, and fires its event when it
    /// changes. The volume is pure maths: no collider, nothing blocks or triggers. Nothing is synced: every device
    /// computes it from what it sees — the same everywhere for Whoever Is Inside and synced objects.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Derived, SdkPersist.None, Group = "People & Zones", Order = 9,
        Description = "Where exactly a hand, a head or an object is, as a number: theremin, conductor, air dial.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/People & Zones/Position Value")]
    public partial class PositionValue : MonoBehaviour
    {
        [Header("Volume")]
        [Tooltip("Box: X, Y and Z values along the box edges. Distance: one value, how far from this object or its rod.")]
        public PositionShape shape = PositionShape.Box;

        [Tooltip("Box centre in this object's own space (like a Box Collider).")]
        public Vector3 center = Vector3.zero;

        [Tooltip("Box size in this object's own space, scaled with the object (like a Box Collider).")]
        public Vector3 size = new Vector3(0.5f, 0.5f, 0.5f);

        [Tooltip("Distance to this object's position (Point), or to a rod from it along its own up direction (Line).")]
        public PositionDistanceTo distanceTo = PositionDistanceTo.Point;

        [Tooltip("Line only: the rod's length in metres (not scaled).")]
        public float lineLength = 0.5f;

        [Tooltip("Distance where the value is Value At Start, in metres (not scaled). Closer stays at the start value.")]
        public float minDistance = 0.05f;

        [Tooltip("Distance where the value is Value At End, in metres (not scaled). Farther away counts as outside.")]
        public float maxDistance = 0.6f;

        [Header("What is measured")]
        [Tooltip("Person: a point on a person. Object: one of your objects (its \"_TRACK\" child when it has one).")]
        public PositionSource source = PositionSource.Person;

        [Tooltip("Person: Root (feet), Head (eyes), Gaze, Hand Left / Hand Right (the grip point; an untracked hand counts as outside).")]
        public PlayerAnchor anchor = PlayerAnchor.HandRight;

        [Tooltip("Person: Whoever Is Inside — anyone; with several people inside, the one who has been in the session longest plays, the same on every device. Only Me — only the person on this device: everyone plays their own.")]
        public PositionWho who = PositionWho.WhoeverIsInside;

        [Tooltip("Object: the object that is measured. Use the model below a Grabbable Spawner, not the spawner itself.")]
        public Transform target;

        [Tooltip("Offset of the measured point in metres, in the point's own directions (x right, y up, z forward) — e.g. a fingertip in front of the hand.")]
        public Vector3 offset = Vector3.zero;

        [Header("Values")]
        [Tooltip("Box: the value along the box's X edge.")]
        public PositionAxis x = new PositionAxis();

        [Tooltip("Box: the value along the box's Y edge.")]
        public PositionAxis y = new PositionAxis();

        [Tooltip("Box: the value along the box's Z edge.")]
        public PositionAxis z = new PositionAxis();

        [Tooltip("Distance: the value from Min Distance (start) to Max Distance (end).")]
        public PositionAxis distance = new PositionAxis();

        [Tooltip("Seconds the values take to follow (about two thirds of the way). 0 = at once.")]
        public float smoothSeconds = 0.05f;

        [Tooltip("Digits of the values (0 = whole numbers). Events fire only when the rounded value changes. -1 = Off: exact value, fires on every change.")]
        [Range(-1, 6)]
        public int roundDigits = 3;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("Box: the X value (rounded).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnXChanged = new UnityEvent<float>();

        [Tooltip("Box: the Y value (rounded).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnYChanged = new UnityEvent<float>();

        [Tooltip("Box: the Z value (rounded).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnZChanged = new UnityEvent<float>();

        [Tooltip("Distance: the value (rounded).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnDistanceChanged = new UnityEvent<float>();

        [Tooltip("Someone (or the object) is inside — also at start and for people joining later while someone is inside. Step calls: " + SdkFacts.NeverFromStateEvent)]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnEntered = new UnityEvent();

        [Tooltip("Nobody is inside — also at start when the volume is empty. Step calls: " + SdkFacts.NeverFromStateEvent)]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnExited = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        [NonSerialized] private float _x;
        [NonSerialized] private float _y;
        [NonSerialized] private float _z;
        [NonSerialized] private float _distance;
        [NonSerialized] private bool _isInside;
        [NonSerialized] private bool _isMine;
        [NonSerialized] private int _controllerActor;
        [NonSerialized] private bool _hasState;
        [NonSerialized] private int _reachCache; // 0 = not cached (edit mode), 1 = shared, 2 = this device only
#pragma warning restore CS0649

        /// <summary>Box: the X value now (smoothed, not rounded).</summary>
        public float X => _x;
        /// <summary>Box: the Y value now.</summary>
        public float Y => _y;
        /// <summary>Box: the Z value now.</summary>
        public float Z => _z;
        /// <summary>Distance: the value now.</summary>
        public float Distance => _distance;
        /// <summary>Someone (or the object) is inside on this device.</summary>
        public bool IsInside => _isInside;
        /// <summary>The person playing is the person on this device (always false for an Object source).</summary>
        public bool IsMine => _isMine;
        /// <summary>Actor number of the person playing; 0 = nobody, and always 0 for an Object source.</summary>
        public int ControllerActor => _controllerActor;
        /// <summary>The values were reported at least once since the component started.</summary>
        public bool HasState => _hasState;

        /// <summary>
        /// The values can differ between devices: Only Me, or an Object with local physics (a non-kinematic Rigidbody
        /// not below a Grabbable Spawner). Classified from the editor setup; in play mode read once at start.
        /// </summary>
        public bool IsLocal => Application.isPlaying && _reachCache != 0 ? _reachCache == 2 : _classifyIsLocal();

        private bool _classifyIsLocal()
        {
            if (source == PositionSource.Person) return who == PositionWho.OnlyMe;
            if (target == null) return false;
            var body = target.GetComponentInParent<Rigidbody>(true);
            return body != null && !body.isKinematic && target.GetComponentInParent<GrabbableSpawner>(true) == null;
        }

        private void OnValidate()
        {
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            lineLength = Mathf.Max(0f, lineLength);
            minDistance = Mathf.Max(0f, minDistance);
            smoothSeconds = Mathf.Max(0f, smoothSeconds);
            roundDigits = Mathf.Clamp(roundDigits, -1, 6);
            foreach (var axis in new[] { x, y, z, distance })
                if (axis != null) axis.deadZone = Mathf.Clamp(axis.deadZone, 0f, 0.2f);
        }

        private void OnDrawGizmosSelected()
        {
            var oldMatrix = Gizmos.matrix;
            var oldColor = Gizmos.color;
            var blue = new Color(0.3f, 0.8f, 1f, 0.9f);
            var orange = new Color(1f, 0.6f, 0.2f, 0.9f);

            if (shape == PositionShape.Box)
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.color = blue;
                Gizmos.DrawWireCube(center, size);
                Gizmos.color = orange;
                Gizmos.DrawWireCube(center + new Vector3(-size.x * 0.5f, 0f, 0f), new Vector3(0f, size.y, size.z));
                Gizmos.DrawWireCube(center + new Vector3(0f, -size.y * 0.5f, 0f), new Vector3(size.x, 0f, size.z));
                Gizmos.DrawWireCube(center + new Vector3(0f, 0f, -size.z * 0.5f), new Vector3(size.x, size.y, 0f));
            }
            else
            {
                Gizmos.matrix = Matrix4x4.identity;
                var origin = transform.position;
                if (distanceTo == PositionDistanceTo.Point)
                {
                    Gizmos.color = orange;
                    Gizmos.DrawWireSphere(origin, minDistance);
                    Gizmos.color = blue;
                    Gizmos.DrawWireSphere(origin, maxDistance);
                }
                else
                {
                    var end = origin + transform.up * lineLength;
                    Gizmos.color = Color.white;
                    Gizmos.DrawLine(origin, end);
                    Gizmos.color = blue;
                    Gizmos.DrawWireSphere(origin, maxDistance);
                    Gizmos.DrawWireSphere(end, maxDistance);
                    Gizmos.color = orange;
                    Gizmos.DrawWireSphere(origin, minDistance);
                    Gizmos.DrawWireSphere(end, minDistance);
                    Gizmos.color = blue;
                    var sideX = transform.right * maxDistance;
                    var sideZ = transform.forward * maxDistance;
                    Gizmos.DrawLine(origin + sideX, end + sideX);
                    Gizmos.DrawLine(origin - sideX, end - sideX);
                    Gizmos.DrawLine(origin + sideZ, end + sideZ);
                    Gizmos.DrawLine(origin - sideZ, end - sideZ);
                }
            }

            if (source == PositionSource.Object && target != null)
            {
                Gizmos.matrix = Matrix4x4.identity;
                var p = TrackPoint.Resolve(target);
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(p.position + p.rotation * offset, 0.02f);
            }

            Gizmos.matrix = oldMatrix;
            Gizmos.color = oldColor;
        }
    }
}
