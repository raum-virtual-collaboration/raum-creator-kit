using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>
    /// Puts everything below this object back to its editor values, for everyone in the session: Interactive Button
    /// toggles, Interactive Hinges, Grabbable Spawners (objects back to their spawner), Synced Movers, Synced Selectors,
    /// Synced Animators, Synced Timers, Synced Values, Event Gates, Player Badges, Record Stores, Ride Areas, Motion
    /// Recorders, Bots and snap zones (released). One call instead of one per object — e.g. the "Reset" button of a
    /// training station. Objects below a Keep On Reset (and the types ticked under Keep) are left as they are.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Helper, SdkPersist.None, Group = "Stations", Order = 4,
        Description = "Puts everything below it back to its editor values with one call.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Stations/Reset Area")]
    public partial class ResetArea : SyncedBehaviour
    {
        [Header("Order")]
        [Tooltip("Reset in a fixed order: the Interactive Buttons, Hinges, Slides and Grabbable Spawners below take no " +
                 "input, presses, grabs and timers stop, snap zones are " +
                 "released, everything goes back to its start values, and Event Gates decide only once it has settled " +
                 "— they fire nothing for the in-between states of the reset, and a Fire Once gate whose inputs are " +
                 "still met afterwards waits until they drop once. Off: every component resets on its own, as before.")]
        public bool orderedReset;

        [Tooltip("Ordered Reset: how long the controls below stay blocked and the Event Gates wait after a reset — time " +
                 "for objects to fly back and Start Snapped parts to snap in again.")]
        [Min(0.2f)]
        public float settleSeconds = 1f;

        [Header("Keep")]
        [Tooltip("Record Stores below (and Motion Recorders, whose paths belong to the records) keep their records.")]
        public bool keepRecordStores;

        [Tooltip("Player Badges below keep their holders.")]
        public bool keepPlayerBadges;

        [Header(SdkHeaders.Moments)]
        [Tooltip("Fires on every device after a reset (Ordered Reset: when the start values are back, before it has " +
                 "settled).")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnReset = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _resetting;
#pragma warning restore CS0649

        /// <summary>Ordered Reset: true while a reset settles (input below blocked, Event Gates waiting).</summary>
        public bool IsResetting => _resetting;

        /// <summary>
        /// Resets every SDK component below this object (also inactive ones) for everyone. Fine to call from
        /// networked and local buttons alike.
        /// </summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetAll() => ResetAllImpl();

        partial void ResetAllImpl();
    }
}
