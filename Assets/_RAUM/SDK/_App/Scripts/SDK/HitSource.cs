using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>How a Hit Source finds hits. Stored as the number — never renumber.</summary>
    public enum HitSourceMode
    {
        /// <summary>A shot from the muzzle when the holder pulls the trigger (or Shoot()).</summary>
        Ray = 0,

        /// <summary>Each particle of the particle system is a shot.</summary>
        Particles = 1,

        /// <summary>The object itself hits (ball, sword).</summary>
        Contact = 2,
    }

    /// <summary>
    /// Lets a tool shoot, or a ball or sword hit, Hit Targets. Hits are found on the device of the person holding or
    /// moving it — the shooter decides; the source itself sends nothing.
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Input, SdkPersist.None, Group = "Interact", Order = 5,
        Description = "Lets a tool shoot, or a ball or a sword hit: hits are found on the holder's device.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Interact/Hit Source")]
    public partial class HitSource : MonoBehaviour
    {
        [Tooltip("Ray: a shot from the muzzle when the holder pulls the trigger. Particles: each particle of the " +
                 "particle system is a shot. Contact: the object itself hits (ball, sword).")]
        public HitSourceMode mode = HitSourceMode.Ray;

        [Tooltip("Ray: shoots when the holder pulls the trigger (Grab Events or a Grabbable Spawner with Enable Use, " +
                 "on this object or above). Off: only Shoot().")]
        public bool shootOnUse = true;

        [Tooltip("Ray: keeps shooting while the trigger is held, one shot per Cooldown.")]
        public bool automatic;

        [Tooltip("Ray: where the shot starts, along its blue Z. Empty = this object.")]
        public Transform muzzle;

        [Tooltip("Ray: how far a shot reaches, in metres.")]
        [Min(0.1f)]
        public float range = 50f;

        [Tooltip("Ray: 0 = a thin ray; 0.05 = a forgiving 10 cm beam.")]
        [Min(0f)]
        public float radius;

        [Tooltip("Ray: degrees of random deviation per shot.")]
        [Range(0f, 30f)]
        public float spread;

        [Tooltip("Ray: seconds between two shots (also the rate of Automatic and of a burst).")]
        [Min(0.02f)]
        public float cooldown = 0.2f;

        [Tooltip("Ray: shots per trigger pull, Cooldown apart — 1 = one shot, 3 = a three-round burst. With Automatic " +
                 "the bursts repeat while the trigger is held.")]
        [Min(1)]
        public int burst = 1;

        [Tooltip("Ray: an optional magazine — a Synced Value with Integer on (its Max = the magazine size, Start Value = " +
                 "full, Min 0, Smooth Seconds 0). Every shot takes 1; at 0 nothing shoots (On Empty) until Reload(). " +
                 "Empty = unlimited shots.")]
        public SyncedValue ammo;

        [Tooltip("Ray with Ammo: seconds Reload() takes until the magazine is full again; no shots meanwhile.")]
        [Min(0f)]
        public float reloadSeconds = 1.5f;

        [Tooltip("All modes: the same target (the same person) counts at most once per this many seconds from this " +
                 "source.")]
        [Min(0f)]
        public float hitInterval = 0.2f;

        [Tooltip("Particles: the particle system whose particles are shots. Empty = the first one below. Keep its " +
                 "Random Seed automatic.")]
        public ParticleSystem particles;

        [Tooltip("Contact: metres per second; slower touches do not hit (a sword resting on a target).")]
        [Min(0f)]
        public float minSpeed = 0.5f;

        [Header(SdkHeaders.ThisPerson + " — the device of the person holding or moving it")]
        [Tooltip("Every Ray shot, hit or miss: the bang, the recoil.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent OnShot = new UnityEvent();

        [Tooltip("A shot, particle or contact counted on a Hit Target: vibration, hit marker.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent OnScored = new UnityEvent();

        [Tooltip("A Ray shot that counted nowhere.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent OnMissed = new UnityEvent();

        [Tooltip("Ray with Ammo: a trigger pull or Shoot() with an empty magazine — the click. Also when a burst runs dry.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent OnEmpty = new UnityEvent();

        [Tooltip("Ray with Ammo: Reload() began — the reload sound, the animation.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent OnReloadStarted = new UnityEvent();

        [Tooltip("Ray with Ammo: the magazine is full again (Reload Seconds after Reload()).")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent OnReloaded = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private float _nextShotTime;
        private bool _reloading;
#pragma warning restore CS0649

        /// <summary>Ray: whether a shot now would be ignored because the last one was less than Cooldown ago.</summary>
        public bool IsCoolingDown => Time.realtimeSinceStartup < _nextShotTime;

        /// <summary>Ray with Ammo: a Reload() is under way (no shots until it is done).</summary>
        public bool IsReloading => _reloading;

        /// <summary>Ray with Ammo: the magazine is empty (nothing shoots until Reload()). False without Ammo.</summary>
        public bool IsEmpty => ammo != null && ammo.Value < 0.5f;

        /// <summary>Ray with Ammo: shots left in the magazine; -1 without Ammo (unlimited).</summary>
        public int AmmoLeft => ammo != null ? Mathf.Max(0, Mathf.RoundToInt(ammo.Value)) : -1;

        /// <summary>Ray: one shot now (a burst of Burst shots), for the person whose device runs it. Does nothing while cooling down, reloading or with an empty magazine (On Empty), and nothing when a networked click is replayed on the other devices — from On Clicked or an On Local … event only, never from a shared state event.</summary>
        [ActsFor(SdkReach.ThisPerson)]
        public void Shoot() => ShootImpl();

        /// <summary>Ray with Ammo: fills the magazine (Ammo back to its Max) after Reload Seconds, for the person whose device runs it — from On Clicked or an On Local … event (a reload button, Grab Events On Released). Nothing without Ammo, while reloading, with a full magazine, or when a networked click is replayed on the other devices.</summary>
        [ActsFor(SdkReach.ThisPerson), SetCall]
        public void Reload() => ReloadImpl();

        partial void ShootImpl();
        partial void ReloadImpl();

        private void OnValidate()
        {
            if (cooldown < 0.02f) cooldown = 0.02f;
            if (hitInterval < 0f) hitInterval = 0f;
            if (burst < 1) burst = 1;
            if (reloadSeconds < 0f) reloadSeconds = 0f;
        }

        private void OnDrawGizmosSelected()
        {
            if (mode != HitSourceMode.Ray) return;

            var oldColor = Gizmos.color;
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);

            var start = muzzle != null ? muzzle : transform;
            var origin = start.position;
            var forward = start.forward;
            var end = origin + forward * range;
            Gizmos.DrawLine(origin, end);

            if (spread > 0f)
            {
                // Four lines on the edge of the spread cone
                var coneLength = Mathf.Min(range, 3f);
                var up = start.up;
                var right = start.right;
                Gizmos.DrawLine(origin, origin + Quaternion.AngleAxis(spread, up) * forward * coneLength);
                Gizmos.DrawLine(origin, origin + Quaternion.AngleAxis(-spread, up) * forward * coneLength);
                Gizmos.DrawLine(origin, origin + Quaternion.AngleAxis(spread, right) * forward * coneLength);
                Gizmos.DrawLine(origin, origin + Quaternion.AngleAxis(-spread, right) * forward * coneLength);
            }

            if (radius > 0f)
            {
                Gizmos.DrawWireSphere(origin, radius);
                Gizmos.DrawWireSphere(end, radius);
            }

            Gizmos.color = oldColor;
        }
    }
}
