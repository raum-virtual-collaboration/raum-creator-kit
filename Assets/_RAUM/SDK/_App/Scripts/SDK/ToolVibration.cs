using UnityEngine;

namespace Raum.Sdk
{
    /// <summary>
    /// Vibrates the controller of the hand that holds a tool — a drill that buzzes while it works, a scanner that
    /// rattles. Only the holder's own hand vibrates, never the other hand or other people's controllers; nothing is sent
    /// over the network. Tracked hands without controllers: nothing happens.
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Output, SdkPersist.None, Group = "Interact", Order = 10,
        Description = "Vibrates the controller of the hand holding a tool (while used, or while a Hold Action runs).")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Interact/Tool Vibration")]
    public partial class ToolVibration : MonoBehaviour
    {
        [Tooltip("The tool: the object with the Grabbable Spawner, or the root of a model with Grab Events. Empty = " +
                 "this object.")]
        public GameObject tool;

        [Tooltip("On (default): vibrates while the trigger is pressed (needs Enable Use on the tool). Off: as long as " +
                 "the tool is held.")]
        public bool whileUsing = true;

        [Tooltip("Optional: vibrates only while this Hold Action runs — e.g. drilling: not on picking the drill up, not " +
                 "outside the work zone, not after Done. Only the person doing the work feels it.")]
        public HoldAction onlyWhileRunning;

        [Tooltip("Allowed from the start. SetActive(false) from an event switches it off on this device, SetActive(true) " +
                 "on again.")]
        public bool startActive = true;

        [Tooltip("How strong it vibrates, 0 … 1.")]
        [Range(0f, 1f)]
        public float strength = 0.5f;

        [Tooltip("Seconds from one short pulse to the next. Small = an even buzz, larger = a rattle.")]
        [Range(0.03f, 0.5f)]
        public float pulseInterval = 0.08f;

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _isVibrating;
#pragma warning restore CS0649

        /// <summary>True while this device vibrates the holding hand.</summary>
        public bool IsVibrating => _isVibrating;

        /// <summary>Allows (true) or stops (false) the vibration on this device. Local: each person's own setting.</summary>
        [ActsFor(SdkReach.ThisDevice), SetCall]
        public void SetActive(bool active) => SetActiveImpl(active);

        /// <summary>One short pulse to the holding hand of this person (e.g. from On Completed); nothing if they do not hold the tool.</summary>
        [ActsFor(SdkReach.ThisDevice)]
        public void Pulse() => PulseImpl();

        partial void SetActiveImpl(bool active);
        partial void PulseImpl();

        private void OnValidate()
        {
            strength = Mathf.Clamp01(strength);
            pulseInterval = Mathf.Clamp(pulseInterval, 0.03f, 0.5f);
        }
    }
}
