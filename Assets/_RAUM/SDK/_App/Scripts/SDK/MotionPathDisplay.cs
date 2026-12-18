using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>Which recorded paths a Motion Path Display shows.</summary>
    public enum MotionPathShow
    {
        None,
        /// <summary>The newest finished path.</summary>
        Last,
        /// <summary>All paths this device keeps (older ones fainter).</summary>
        All
    }

    /// <summary>
    /// Draws the motion paths of a Motion Recorder as lines — head, left hand, right hand in their own colours — where
    /// they were recorded, or on an anchor (a small model of the station on a table). Shows what THIS device recorded:
    /// the person who did the attempt sees their own paths; a trainer or onlookers see nothing in this version.
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Output, SdkPersist.Never, Group = "Stations", Order = 3,
        Description = "Draws recorded motion paths as lines, life size or on a miniature.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Stations/Motion Path Display")]
    public partial class MotionPathDisplay : SyncedBehaviour
    {
        [Tooltip("The Motion Recorder whose paths are shown.")]
        public MotionRecorder recorder;

        [Tooltip("Which path is shown at start: None, the Last finished path, or All kept paths. Show… / Hide calls " +
                 "switch it and it stays; a newly finished path is shown in the current choice.")]
        public MotionPathShow show = MotionPathShow.Last;

        [Tooltip("Also draw the path of the running attempt as it grows (the person sees their path while working) — " +
                 "independent of Show.")]
        public bool showWhileRecording;

        [Tooltip("All / several paths: older paths are drawn fainter, the newest at full colour.")]
        public bool fadeOlderPaths = true;

        [Tooltip("Optional: draw on this object instead of life size where the motion happened — e.g. an empty inside a " +
                 "miniature of the station, at the point that matches the Motion Recorder's object (same relative " +
                 "position and rotation), scaled like the miniature. Empty = life size at the recorder.")]
        public Transform anchor;

        [Header("Look")]
        [Tooltip("Head path colour (default cyan).")]
        public Color headColor = new Color(0.2f, 0.85f, 1f);

        [Tooltip("Left hand path colour (default orange).")]
        public Color leftHandColor = new Color(1f, 0.55f, 0.1f);

        [Tooltip("Right hand path colour (default magenta).")]
        public Color rightHandColor = new Color(0.95f, 0.25f, 0.85f);

        [Tooltip("Line width in metres at life size; on an anchor it shrinks with the anchor's scale (1:10 model: use " +
                 "about 0.03).")]
        [Range(0.0005f, 0.1f)]
        public float lineWidth = 0.006f;

        [Tooltip("Optional line material. It must use vertex colours (e.g. a Particles / Sprites unlit material), " +
                 "otherwise all paths take the material's colour. Empty = a plain unlit material.")]
        public Material lineMaterial;

        [Tooltip("Small spheres where each piece of a path starts and ends — gaps show where tracking was lost or the " +
                 "person teleported.")]
        public bool startAndEndMarkers = true;

        [Header(SdkHeaders.ThisPerson)]
        [Tooltip("Number of paths drawn now (0 = this device has nothing to show — e.g. a hint 'paths are shown only to " +
                 "the person who did the attempt') — on change and once at start.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent<int> OnShownCountChanged = new UnityEvent<int>();

        [Tooltip("The Record Store index (0 = oldest finished attempt, as GetDuration) of the one path shown now; -1 " +
                 "when none or several are shown — e.g. to show that round's time next to it.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent<int> OnShownRecordChanged = new UnityEvent<int>();

        /// <summary>Shows the newest finished path (this device); new paths keep showing as they finish.</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void ShowLast() => ShowImpl(MotionPathShow.Last, -1, 0);

        /// <summary>Shows all paths this device keeps.</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void ShowAll() => ShowImpl(MotionPathShow.All, -1, 0);

        /// <summary>Shows the path of the Record Store's finished attempt at index (0 = oldest, as GetDuration). Nothing when this device has no path for it (someone else's round).</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void ShowRecord(int index) => ShowImpl(MotionPathShow.Last, index, 0);

        /// <summary>Steps to the previous of this device's paths (one at a time; from Last / All: the one before the newest).</summary>
        [ActsFor(SdkReach.ThisDevice), StepCall("ShowRecord(n)")]
        public void ShowPrevious() => ShowImpl(MotionPathShow.Last, -1, -1);

        /// <summary>Steps to the next (newer) of this device's paths.</summary>
        [ActsFor(SdkReach.ThisDevice), StepCall("ShowRecord(n)")]
        public void ShowNext() => ShowImpl(MotionPathShow.Last, -1, 1);

        /// <summary>Shows nothing (until a Show… call).</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void Hide() => ShowImpl(MotionPathShow.None, -1, 0);

        partial void ShowImpl(MotionPathShow mode, int recordIndex, int step);

        protected override void OnValidate()
        {
            base.OnValidate();
            lineWidth = Mathf.Clamp(lineWidth, 0.0005f, 0.1f);
        }
    }
}
