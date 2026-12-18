using System;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>How a Ride Area moves.</summary>
    public enum RideMotion
    {
        /// <summary>Between stop markers (lift, shuttle A → B in any direction): GoToStop / Next / Previous.</summary>
        Stops,
        /// <summary>Plays an Animation Clip on this object (pre-animated flight, round trip): PlayClip / StopClip.</summary>
        Clip
    }

    /// <summary>How a clip plays (Ride Area, motion Clip).</summary>
    public enum RideClipPlayback
    {
        /// <summary>Repeats forever — the clip should end where it starts.</summary>
        Loop,
        /// <summary>Forward, backward, forward …</summary>
        PingPong,
        /// <summary>Plays once per PlayClip and holds at the end; PlayClipBackward rides it back.</summary>
        Once
    }

    /// <summary>Which turns of the Ride Area are passed on to the people riding it.</summary>
    public enum RideRotation
    {
        /// <summary>Turns about the vertical axis are passed on (a turning platform turns the rider). Tilt never is.</summary>
        YawOnly,
        /// <summary>Riders only move along; their view direction never changes.</summary>
        None
    }

    /// <summary>One stop of a Ride Area: where it stands, and what happens there (doors, lamps, signs).</summary>
    [Serializable]
    public class RideStop
    {
        [Tooltip("Marker object (empty GameObject) OUTSIDE the Ride Area: the Ride Area's pivot goes exactly onto its " +
                 "position and rotation. Read once at start. Tip: right-click the Ride Area → Add Stop Here.")]
        public Transform marker;

        [Tooltip("Arrived at this stop (e.g. open this floor's doors) — also once at start and for people joining later " +
                 "while it stands here.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnArrived = new UnityEvent();

        [Tooltip("About to leave this stop (e.g. close this floor's doors) — at the request, Departure Delay before it moves.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnLeaving = new UnityEvent();
    }

    /// <summary>
    /// A moving floor that carries the people standing on it: a lift, a shuttle, a ferry, a platform flying a
    /// pre-animated path. This object moves itself (stop markers or an Animation Clip), the same for everyone in the
    /// session and for people who join later. Whoever stands on its floor (or inside its box) moves along. Put the
    /// floor colliders, walls, buttons and seats (Teleport Destination spawners) below this object.
    /// All methods are fine from networked buttons: only the device that pressed decides.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Input, SdkPersist.Saved, Group = "Platforms", Order = 0,
        Description = "Lift, shuttle or moving platform that carries the people standing on it.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Platforms/Ride Area")]
    public partial class RideArea : SyncedBehaviour
    {
        [Tooltip("Stops: moves between stop markers. Clip: plays an Animation Clip on this object.")]
        public RideMotion motion = RideMotion.Stops;

        [Header("Stops")]
        [Tooltip("The stops (stop 0 is the first). Each has a marker outside the Ride Area and its own events — e.g. one " +
                 "per floor, with that floor's doors on On Arrived / On Leaving.")]
        public RideStop[] stops = new RideStop[0];

        [Tooltip("Stop where the session starts (a saved session starts where it was saved).")]
        public int startStop;

        [Tooltip("Top speed in metres per second. Comfortable: up to 1.5 (faster riders look shifted for the others).")]
        [Min(0.01f)]
        public float speed = 1f;

        [Tooltip("How fast it speeds up and slows down (m/s²). Low = gentle start and stop.")]
        [Min(0.01f)]
        public float acceleration = 0.5f;

        [Tooltip("Seconds between a request and the start of the motion — time for doors to close (On Leaving / On " +
                 "Started fire at the request, On Departed when the motion begins).")]
        [Min(0f)]
        public float departureDelay = 1f;

        [Tooltip("A call while it travels is remembered and served after it arrived (one call — the latest wins). " +
                 "Off: calls while it travels are ignored.")]
        public bool rememberCalls = true;

        [Tooltip("A remembered call leaves after it stood this many seconds at the stop it reached (time to get off).")]
        [Min(0f)]
        public float waitAtStop = 3f;

        [Tooltip("Next after the last stop goes to the first (and Previous before the first to the last). Off: Next at the " +
                 "last stop and Previous at the first do nothing — for Up/Down buttons of a lift.")]
        public bool wrapAround = true;

        [Header("Clip")]
        [Tooltip("Animation of this object, made in Unity's Animation window on THIS object (not a child). No Animator " +
                 "needed — remove an Animator that plays the same clip.")]
        public AnimationClip clip;

        [Tooltip("Loop: repeats (end = start). Ping Pong: back and forth. Once: PlayClip rides it once and holds at the " +
                 "end, PlayClipBackward rides it back.")]
        public RideClipPlayback playback = RideClipPlayback.Loop;

        [Tooltip("Starts playing by itself at session start (and after a Reset Area reset). For Loop / Ping Pong flights; " +
                 "turn it off for Once rides started by a button.")]
        public bool playOnStart = true;

        [Header("Riders")]
        [Tooltip("Yaw Only: turns about the vertical axis turn the riders along. None: riders keep their view direction.")]
        public RideRotation carryRotation = RideRotation.YawOnly;

        [Tooltip("Optional box (in this object's space) that counts as 'on board'. Size 0 = whoever stands on a floor " +
                 "collider below this object is on board.")]
        public Vector3 boardingSize = Vector3.zero;

        [Tooltip("Centre of the box in this object's space.")]
        public Vector3 boardingCenter = Vector3.zero;

        [Tooltip("Same motion for everyone in the session. Off = each person has their own.")]
        public bool networked = true;

        [Tooltip("Keep the position, saved with the workspace; the next session starts from it, at the stop it was at (a " +
                 "ride in progress counts as arrived; a looping clip keeps playing). Off = every session starts from the " +
                 "editor values.")]
        public bool saveWithSession = true;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("Arrived at a stop or at the end of a Once clip — also once at start and for people joining later while it " +
                 "stands there (shows the current state: doors, lamps).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnArrived = new UnityEvent();

        [Tooltip("Number of the stop it arrived at (0 = first), same timing as On Arrived — e.g. → Synced Selector Select " +
                 "for a floor display.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnStopReached = new UnityEvent<int>();

        [Header(SdkHeaders.Moments)]
        [Tooltip("A ride was requested and starts after Departure Delay (towards a stop, or a clip) — seen live. Fires at " +
                 "the request; On Departed fires when it really sets off.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnStarted = new UnityEvent();

        [Tooltip("It really sets off: Departure Delay is over and the motion begins (a clip starts playing) — seen live " +
                 "by everyone present, never at start or for people joining later (a departure chime, the doors are shut " +
                 "by now). On Started and On Leaving come earlier, when the ride is requested.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnDeparted = new UnityEvent();

        [Tooltip("A ride just ended — only seen live, never at start or for people joining later (chimes, sounds).")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnRideFinished = new UnityEvent();

        [Header(SdkHeaders.ThisPerson)]
        [Tooltip("The person on this device got on board (stepped or teleported onto it).")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent OnLocalBoarded = new UnityEvent();

        [Tooltip("The person on this device got off.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent OnLocalLeft = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _isMoving;
        private int _currentStop;
        private int _targetStop;
        private bool _localOnBoard;
#pragma warning restore CS0649

        /// <summary>True while a ride is under way (including Departure Delay), or a clip plays.</summary>
        public bool IsMoving => _isMoving;

        /// <summary>Stops: the stop it stands at or last left (-1 = none; also -1 in Clip motion).</summary>
        public int CurrentStop => _currentStop;

        /// <summary>Stops: the stop it travels to (equals CurrentStop at rest; -1 in Clip motion).</summary>
        public int TargetStop => _targetStop;

        /// <summary>
        /// Whether this copy has its state: its own at start, or the room's for a person joining later. Before that,
        /// <see cref="IsMoving"/>, <see cref="CurrentStop"/> and <see cref="TargetStop"/> show the start values, not the
        /// shared ride. An Event Gate or Value Formula reading the Ride Area waits for it.
        /// </summary>
        public bool HasState
        {
            get
            {
                var value = false;
                HasStateImpl(ref value);
                return value;
            }
        }

        /// <summary>Back to the start state, what a Reset Area does to this component — for everyone.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();

        /// <summary>True while the person on this device rides it.</summary>
        public bool IsLocalPlayerOnBoard => _localOnBoard;

        /// <summary>Travels to a stop (0 = first) for everyone. While it travels: remembered (Remember Calls) or ignored.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void GoToStop(int stop) => GoToStopImpl(stop);

        /// <summary>Travels to the next stop (see Wrap Around).</summary>
        [ActsFor(SdkReach.Everyone), StepCall("GoToStop(i)")]
        public void Next() => StepImpl(1);

        /// <summary>Travels to the previous stop (see Wrap Around).</summary>
        [ActsFor(SdkReach.Everyone), StepCall("GoToStop(i)")]
        public void Previous() => StepImpl(-1);

        /// <summary>Clip: starts playing for everyone (Once: from the start; ignored while it plays or when it stands at the end).</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void PlayClip() => PlayClipImpl(false);

        /// <summary>Clip, Once: rides the clip back from its end to the start (ignored unless it stands at the end).</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void PlayClipBackward() => PlayClipImpl(true);

        /// <summary>Clip: stops for everyone and JUMPS back to the start of the clip (riders jump with it).</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void StopClip() => StopClipImpl();

        partial void GoToStopImpl(int stop);
        partial void StepImpl(int direction);
        partial void PlayClipImpl(bool backward);
        partial void StopClipImpl();
        partial void HasStateImpl(ref bool value);
        partial void ResetToStartImpl();

        protected override void OnValidate()
        {
            base.OnValidate();
            speed = Mathf.Max(0.01f, speed);
            acceleration = Mathf.Max(0.01f, acceleration);
            departureDelay = Mathf.Max(0f, departureDelay);
            waitAtStop = Mathf.Max(0f, waitAtStop);
            boardingSize = new Vector3(Mathf.Abs(boardingSize.x), Mathf.Abs(boardingSize.y), Mathf.Abs(boardingSize.z));
            if (stops != null && stops.Length > 0) startStop = Mathf.Clamp(startStop, 0, stops.Length - 1);
        }

#if UNITY_EDITOR
        /// <summary>Creates a stop marker at the Ride Area's current pose, next to it (outside), and adds it to Stops.</summary>
        [ContextMenu("Add Stop Here")]
        private void AddStopHere()
        {
            var marker = new GameObject($"{name} Stop {(stops != null ? stops.Length : 0)}").transform;
            UnityEditor.Undo.RegisterCreatedObjectUndo(marker.gameObject, "Add Stop Here");
            marker.SetParent(transform.parent, false);
            marker.SetPositionAndRotation(transform.position, transform.rotation);
            marker.SetSiblingIndex(transform.GetSiblingIndex() + 1);

            UnityEditor.Undo.RecordObject(this, "Add Stop Here");
            var list = new System.Collections.Generic.List<RideStop>(stops ?? new RideStop[0])
            {
                new RideStop { marker = marker, OnArrived = new UnityEvent(), OnLeaving = new UnityEvent() }
            };
            stops = list.ToArray();
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif

        private void OnDrawGizmosSelected()
        {
            if (boardingSize != Vector3.zero)
            {
                Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.8f);
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawWireCube(boardingCenter, boardingSize);
            }

            if (motion != RideMotion.Stops || stops == null) return;

            // Each stop: the ride area's outline where it will stand, its forward direction, and the path
            var bounds = _localBounds();
            Transform previous = null;
            foreach (var stop in stops)
            {
                var marker = stop != null ? stop.marker : null;
                if (marker == null) continue;

                Gizmos.color = new Color(1f, 0.6f, 0.1f);
                Gizmos.matrix = Matrix4x4.TRS(marker.position, marker.rotation, transform.lossyScale);
                Gizmos.DrawWireCube(bounds.center, bounds.size);
                Gizmos.matrix = Matrix4x4.identity;
                Gizmos.DrawLine(marker.position, marker.position + marker.forward * 0.5f);
                if (previous != null) Gizmos.DrawLine(previous.position, marker.position);
                previous = marker;
            }
        }

        /// <summary>Renderer bounds in this object's space (for the stop outlines).</summary>
        private Bounds _localBounds()
        {
            var renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one * 0.5f);

            var inverse = transform.worldToLocalMatrix;
            var bounds = new Bounds(inverse.MultiplyPoint3x4(renderers[0].bounds.center), Vector3.zero);
            foreach (var r in renderers)
            {
                var b = r.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    bounds.Encapsulate(inverse.MultiplyPoint3x4(corner));
                }
            }
            return bounds;
        }
    }
}
