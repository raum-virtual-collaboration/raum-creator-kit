using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>How a Grabbable Spawner's object behaves when it is let go.</summary>
    public enum GrabbablePhysics
    {
        /// <summary>No physics: the object stays where it is let go (floats). Default.</summary>
        Off = 0,
        /// <summary>Kinematic until the first person lets it go; from then on it falls, rolls and can be thrown.</summary>
        AfterFirstGrab = 1,
        /// <summary>Physics from the start: it drops onto whatever is below the spawner, and can be thrown.</summary>
        Always = 2,
    }

    /// <summary>
    /// Makes your model grabbable for everyone in the session. Put your model (meshes, colliders) as CHILDREN of
    /// this object, and/or reference it in Target; at runtime it is moved into a networked grabbable object that
    /// RAUM creates at this spot. Position and scale while grabbed are synchronized; the object starts here again
    /// in every new session.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Input, SdkPersist.Never, Group = "Interact", Order = 3,
        Description = "Makes your model grabbable and movable.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Interact/Grabbable Spawner")]
    public partial class GrabbableSpawner : SyncedBehaviour
    {
        [Tooltip("Allow scaling the object with a second hand.")]
        public bool allowScaling = true;

        [Tooltip("Optional. A scene object elsewhere in the hierarchy (moved in at runtime, keeping its placement " +
                 "relative to this spawner — also works for a container a model is loaded into later), or a prefab " +
                 "from the project (created at this spot). Children of this spawner are always included.")]
        public GameObject target;

        [Header("Use (tools)")]
        [Tooltip("Lets the person holding the object use it with the trigger (index finger; a pinch with tracked " +
                 "hands) — a screwdriver, lamp, scanner. Off (default): the trigger does nothing on this object.")]
        public bool enableUse;

        [Header("Physics (throwing)")]
        [Tooltip("Off (default): the object stays where it is let go. After First Grab: it hangs at the spawner until " +
                 "the first person lets it go, then it falls, rolls and can be thrown (balls, dice). Always: physics " +
                 "from the start, it drops onto what is below the spawner (a crate on a seesaw). Whoever holds or " +
                 "moved it last simulates it, everyone else sees the result. Needs solid colliders on the model " +
                 "(a Mesh Collider becomes convex; without a collider a box around the model is used).")]
        public GrabbablePhysics physics = GrabbablePhysics.Off;

        [Tooltip("With physics: when the object has fallen this far below the spawner (metres), it is put back " +
                 "at the spawner — a ball that rolled off a terrace. 0 = only the location's bottom (100 m) catches it.")]
        [Min(0f)]
        public float maxFallDistance;

        [Header(SdkHeaders.OneDevice)]
        [Tooltip("Fires on the device of the person who picks the object up (first hand). Call synced things from " +
                 "here (Synced Selector, Interactive Button SetOn, ...): they reach everyone. Two people grabbing it " +
                 "at once can both fire it.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnGrabbed = new UnityEvent();

        [Tooltip("Fires on the device of the person who lets go (last hand), also when a reset or a snap zone takes " +
                 "the object out of the hand.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnReleased = new UnityEvent();

        [Tooltip("Fires on the device of the person holding the object when they press the trigger (Enable Use on). " +
                 "Local like On Grabbed: call synced things (Synced Timer, Selector, Animator) to reach everyone.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnUseStarted = new UnityEvent();

        [Tooltip("Fires exactly once when that use ends: trigger released, object let go, reset, hidden, or use " +
                 "switched off. Never fires for people joining later.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnUseStopped = new UnityEvent();

        [System.NonSerialized] private bool _isHeldLocally;
        [System.NonSerialized] private bool _isUsingLocally;
        [System.NonSerialized] private bool _useOverridden;
        [System.NonSerialized] private bool _useOverride;

        /// <summary>True while the object is in a hand of THIS person (not: of anyone).</summary>
        public bool IsHeldLocally => _isHeldLocally;

        /// <summary>True while THIS person holds the object and uses it (trigger pressed, Enable Use on).</summary>
        public bool IsUsingLocally => _isUsingLocally;

        /// <summary>Whether use is currently allowed on this device (Enable Use, or the last SetUseEnabled).</summary>
        internal bool IsUseEnabled => _useOverridden ? _useOverride : enableUse;

        /// <summary>
        /// Allows/forbids using the object for THIS person (local), e.g. only while a workpiece is in place. Off ends
        /// a running use (On Use Stopped); on again needs a new trigger press — a trigger still held does not start it.
        /// </summary>
        [ActsFor(SdkReach.ThisPerson)]
        public void SetUseEnabled(bool useEnabled)
        {
            _useOverridden = true;
            _useOverride = useEnabled;
            SetUseEnabledImpl(useEnabled);
        }

        /// <summary>
        /// Puts the object back where this spawner is (at its original size) for everyone — e.g. from a reset button.
        /// Takes it out of a snap zone and out of the hand of whoever holds it.
        /// </summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetPosition() => ResetPositionImpl();
        /// <summary>Releases the object and moves it back to its spawner for everyone — the same as ResetPosition, named like on the other components a Reset Area resets; Keep On Reset does not apply to a direct call.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();
        partial void ResetToStartImpl();

        partial void ResetPositionImpl();
        partial void SetUseEnabledImpl(bool useEnabled);

        private void OnDrawGizmos()
        {
            var renderers = new System.Collections.Generic.List<Renderer>(GetComponentsInChildren<Renderer>());
            if (target != null && target.scene.IsValid()) renderers.AddRange(target.GetComponentsInChildren<Renderer>());
            if (renderers.Count == 0) return;

            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);

            Gizmos.color = new Color(0.3f, 0.8f, 1f);
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.DrawWireCube(bounds.center, bounds.size);
        }
    }
}
