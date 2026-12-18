using UnityEngine;

namespace Raum.Sdk
{
    /// <summary>Where on a person Attach To Player shows its object.</summary>
    public enum PlayerAnchor
    {
        /// <summary>At the feet: on the floor below the person, turned the way their body faces.</summary>
        Root = 0,
        /// <summary>The eyes: where the person looks from, turning and tilting with the head.</summary>
        Head = 1,
        /// <summary>Like Head, but stays level when the head tilts sideways — for a laser or a spotlight.</summary>
        Gaze = 2,
        /// <summary>The left hand's grip point, where a grabbed object sits. Hidden while the hand is not tracked.</summary>
        HandLeft = 3,
        /// <summary>The right hand's grip point. Hidden while the hand is not tracked.</summary>
        HandRight = 4
    }

    /// <summary>On whose body Attach To Player shows its object.</summary>
    public enum AttachApplyTo
    {
        /// <summary>On every person, yourself included.</summary>
        Everyone = 0,
        /// <summary>On everyone but yourself: others see it on you, you see it on them.</summary>
        OthersOnly = 1,
        /// <summary>Only on yourself, and only you see it.</summary>
        OnlyMe = 2
    }

    /// <summary>
    /// Shows the object it sits on once per person, on a point of that person: a hat on the head, a torch in the hand, a
    /// ring at the feet. The object itself is the template — it is hidden at runtime, and each person gets a copy that
    /// follows them. Optional: only holders of a Player Badge, only on others or only on yourself. Nothing is synced:
    /// every device builds the copies from the people present and their badges. Copies never interact: their colliders
    /// are switched off.
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Output, SdkPersist.Follows, Group = "People & Zones", Order = 8,
        Description = "Hangs your object on each person: hat on the head, torch in the hand, ring at the feet.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/People & Zones/Attach To Player")]
    public partial class AttachToPlayer : MonoBehaviour
    {
        [Tooltip("The point on each person the object follows: Root (feet), Head (eyes), Gaze (head, kept level), " +
                 "Hand Left / Hand Right (grip point; hidden while the hand is not tracked).")]
        public PlayerAnchor anchor = PlayerAnchor.Head;

        [Tooltip("Offset from the point in metres, in the point's own directions (x right, y up, z forward).")]
        public Vector3 offsetPosition = Vector3.zero;

        [Tooltip("Rotation from the point in degrees, in the point's own directions.")]
        public Vector3 offsetRotation = Vector3.zero;

        [Tooltip("Optional: only people holding this Player Badge get a copy — it appears when they get the badge and " +
                 "disappears when they lose it. Empty = everyone.")]
        public PlayerBadge badge;

        [Tooltip("Everyone: on every person. Others Only: other people see it on you, you see it on them (a name sign). " +
                 "Only Me: only on yourself, and only you see it (a display in front of your eyes).")]
        public AttachApplyTo applyTo = AttachApplyTo.Everyone;

        [Tooltip("Hand Left only: mirror the offset, so an offset tuned on the right hand fits the left one.")]
        public bool mirrorForLeftHand = true;

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        [System.NonSerialized] private int _attachedCount;
        [System.NonSerialized] private bool _isOnMe;
#pragma warning restore CS0649

        /// <summary>Copies shown on this device right now (people who wear it and whose point is tracked).</summary>
        public int AttachedCount => _attachedCount;

        /// <summary>Whether this person wears a copy right now (seen on this device).</summary>
        public bool IsOnMe => _isOnMe;

        // Editor preview: a simple person drawn around the object, so the object sits where it will sit on people
        private void OnDrawGizmosSelected()
        {
            // Dummy anchor points: Root at the origin, +Z forward, identity rotations
            var headPoint = new Vector3(0f, 1.62f, 0.08f);
            var handRightPoint = new Vector3(0.22f, 0.95f, 0.18f);
            var handLeftPoint = new Vector3(-0.22f, 0.95f, 0.18f);

            Vector3 anchorPoint;
            switch (anchor)
            {
                case PlayerAnchor.Root: anchorPoint = Vector3.zero; break;
                case PlayerAnchor.HandLeft: anchorPoint = handLeftPoint; break;
                case PlayerAnchor.HandRight: anchorPoint = handRightPoint; break;
                default: anchorPoint = headPoint; break;
            }

            // Offset as the runtime applies it (mirrored for the left hand)
            var p = offsetPosition;
            var q = Quaternion.Euler(offsetRotation);
            if (anchor == PlayerAnchor.HandLeft && mirrorForLeftHand)
            {
                p.x = -p.x;
                q = new Quaternion(q.x, -q.y, -q.z, q.w);
            }

            // The object stays where it lies: the dummy is placed around it
            var objectTrs = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            var offset = Matrix4x4.TRS(p, q, Vector3.one);
            var dummy = objectTrs * offset.inverse * Matrix4x4.Translate(-anchorPoint);

            var oldMatrix = Gizmos.matrix;
            var oldColor = Gizmos.color;
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.9f);

            Gizmos.matrix = dummy;
            Gizmos.DrawWireSphere(new Vector3(0f, 1.58f, 0f), 0.11f);
            Gizmos.DrawWireSphere(handRightPoint, 0.03f);
            Gizmos.DrawWireSphere(handLeftPoint, 0.03f);
            Gizmos.DrawLine(headPoint, headPoint + Vector3.forward);
            Gizmos.DrawSphere(anchorPoint, 0.03f);

            Gizmos.matrix = dummy * Matrix4x4.Scale(new Vector3(1f, 0.01f, 1f));
            Gizmos.DrawWireSphere(Vector3.zero, 0.3f);

            Gizmos.matrix = oldMatrix;
            Gizmos.color = oldColor;
        }
    }
}
