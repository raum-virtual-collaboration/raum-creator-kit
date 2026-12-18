using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>What a Hit Target is. Stored as the number — never renumber.</summary>
    public enum HitTargetKind
    {
        /// <summary>The colliders below this object can be hit.</summary>
        ThisObject = 0,

        /// <summary>Every other person can be hit (head, torso, hands) — one per location is enough.</summary>
        People = 1,
    }

    /// <summary>Parts of a person. Stored as the number — never renumber.</summary>
    [System.Flags]
    public enum HitBodyParts { None = 0, Head = 1, Torso = 2, Hands = 4, All = 7 }

    /// <summary>Which hits count on an object. Stored as the number — never renumber.</summary>
    public enum HitDirection
    {
        /// <summary>Every hit counts.</summary>
        Any = 0,

        /// <summary>Only moving down, against the object's green Y (a ring, a basket).</summary>
        FromAbove = 1,

        /// <summary>Only from the side the object's blue Z faces.</summary>
        FromFront = 2,
    }

    /// <summary>
    /// Something that can be hit — the colliders below this object, or every other person. The device that decided a
    /// hit fires On Hit (scores), the person hit gets On Local Hit on their own device (damage), everyone gets On Hit
    /// Effect, and the hit count is shared state for people joining later.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Input, SdkPersist.Saved, Group = "Interact", Order = 6,
        Description = "Something that can be hit — an object, or every person — with events for the shooter, the one hit and everyone.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Interact/Hit Target")]
    public partial class HitTarget : SyncedBehaviour
    {
        [Tooltip("This Object: the colliders below this object can be hit. People: every other person can be hit " +
                 "(head, torso, hands) — put one anywhere in the location, nothing on the avatar.")]
        public HitTargetKind targets = HitTargetKind.ThisObject;

        [Tooltip("People: only holders of this Player Badge can be hit. Empty = everyone except you.")]
        public PlayerBadge badge;

        [Tooltip("People: which parts count. For a headshot bonus use two Hit Targets: one with Head, one with Torso " +
                 "and Hands.")]
        public HitBodyParts bodyParts = HitBodyParts.All;

        [Tooltip("Hits by holders of any of these badges do not count (your own team, people who are out).")]
        public PlayerBadge[] ignoreShooterBadges = new PlayerBadge[0];

        [Tooltip("This Object: From Above counts only hits moving down through it (a ring, a basket); From Front only " +
                 "hits from the side its blue Z faces.")]
        public HitDirection directionCheck = HitDirection.Any;

        [Tooltip("Moved to the hit point just before On Hit Effect — put a particle system or a sound here.")]
        public Transform effectPoint;

        [Tooltip("The hit count goes into the workspace's saved state; the next session starts with it.")]
        public bool saveWithSession;

        [Header(SdkHeaders.OneDevice + " — the device that decided the hit, once per hit")]
        [Tooltip("Once per hit, on the device that decided it: the shooter, the person holding the tool, or whoever " +
                 "moved the object last. Count scores here (Group Value Increment Mine).")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnHit = new UnityEvent();

        [Header(SdkHeaders.OneDevice + " — the person who was hit (People only)")]
        [Tooltip("On the device of the person who was hit, as their own action: damage (Group Value Add Mine), Give To " +
                 "Me, Teleport Me. Never fires for This Object.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnLocalHit = new UnityEvent();

        [Header(SdkHeaders.Moments + " — effects")]
        [Tooltip("On every device present, once per hit (the deciding device at once, the others on arrival): sounds, " +
                 "particles at Effect Point. Synced calls here act on the deciding device only.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnHitEffect = new UnityEvent();

        [Header(SdkHeaders.SharedState)]
        [Tooltip("How many hits this target has taken since the last reset (all shooters), on every change and once " +
                 "at start.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnHitCountChanged = new UnityEvent<int>();

        // People hit box shapes — the single place (gizmo and the people hit boxes)
        internal const float HeadRadius = 0.14f, TorsoRadius = 0.20f, TorsoHeight = 0.70f, HandRadius = 0.10f;
        internal static readonly Vector3 HeadCenter = new Vector3(0f, 0.03f, -0.07f);   // Head anchor local
        internal static readonly Vector3 TorsoCenter = new Vector3(0f, -0.15f, 0f);    // Chest anchor local, capsule along Y

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private int _hitCount;
        private HitBodyParts _lastHitPart;
        private Vector3 _lastHitPoint;
        private bool _lastHitMine;
#pragma warning restore CS0649

        /// <summary>Hits since the last reset, all shooters — current right after a hit on this device.</summary>
        public int HitCount { get { RefreshImpl(); return _hitCount; } }

        /// <summary>The part of the last hit this device knows (None for objects).</summary>
        public HitBodyParts LastHitPart => _lastHitPart;

        /// <summary>The point of the last hit this device knows.</summary>
        public Vector3 LastHitPoint => _lastHitPoint;

        /// <summary>This device decided the last hit it knows.</summary>
        public bool WasLastHitMine => _lastHitMine;
        /// <summary>True once this copy has reported its shared state — its own at start, the room's for people joining later. Before that, readings are the editor values.</summary>
        public bool HasState { get { var v = false; HasStateImpl(ref v); return v; } }
        partial void HasStateImpl(ref bool value);

        /// <summary>Sets the hit count back to 0 for everyone (a new round). A Reset Area does it too. From On Clicked or a Reset Area — never from a shared state event.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetCount() => ResetCountImpl();
        /// <summary>Back to the start state — what a Reset Area does to this component. The start state is written for everyone; Keep On Reset does not apply to a direct call. Same as ResetCount.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();
        partial void ResetToStartImpl();

        partial void ResetCountImpl();
        partial void RefreshImpl();

        private void OnDrawGizmosSelected()
        {
            var oldMatrix = Gizmos.matrix;
            var oldColor = Gizmos.color;
            Gizmos.color = new Color(1f, 0.45f, 0.2f, 0.9f);

            if (targets == HitTargetKind.People)
            {
                // A dummy person standing at the target's position: the head and torso hit boxes
                Gizmos.matrix = Matrix4x4.TRS(transform.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), Vector3.one);
                Gizmos.DrawWireSphere(new Vector3(0f, 1.62f, 0f) + HeadCenter, HeadRadius);

                var torso = new Vector3(0f, 1.30f, 0f) + TorsoCenter;
                var half = Vector3.up * (TorsoHeight / 2f - TorsoRadius);
                var top = torso + half;
                var bottom = torso - half;
                Gizmos.DrawWireSphere(top, TorsoRadius);
                Gizmos.DrawWireSphere(bottom, TorsoRadius);
                Gizmos.DrawLine(top + Vector3.left * TorsoRadius, bottom + Vector3.left * TorsoRadius);
                Gizmos.DrawLine(top + Vector3.right * TorsoRadius, bottom + Vector3.right * TorsoRadius);
            }
            else if (directionCheck != HitDirection.Any)
            {
                // The way a counted hit moves: down through it, or towards it from its blue Z side
                const float length = 0.3f;
                var position = transform.position;
                var from = directionCheck == HitDirection.FromAbove ? position + transform.up * length : position + transform.forward * length;
                var direction = (position - from).normalized;
                var side = Vector3.Cross(direction, directionCheck == HitDirection.FromAbove ? transform.forward : transform.up).normalized;
                Gizmos.DrawLine(from, position);
                Gizmos.DrawLine(position, position - direction * 0.08f + side * 0.05f);
                Gizmos.DrawLine(position, position - direction * 0.08f - side * 0.05f);
            }

            Gizmos.matrix = oldMatrix;
            Gizmos.color = oldColor;
        }
    }
}
