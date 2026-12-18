namespace Raum.Sdk
{
    /// <summary>
    /// Version of the SDK contract. Content built with the SDK carries ApiLevel as a stamp; a RAUM app refuses (or warns
    /// about) content whose stamp is higher than its own ApiLevel, because new components, methods, events and fields
    /// would otherwise fail silently on an older app.
    /// Raise ApiLevel with every release that adds public surface (class, method, UnityEvent, behavior-bearing field).
    /// </summary>
    public static class SdkVersion
    {
        /// <summary>Contract level. 1 = first SDK release (facades, reducers, ResetArea, Book exclusions). 2 = Cinema.
        /// 3 = wave 2026-10-10: Value Formula, Synced Value Networked off, Record Store Computed At Complete / rounds /
        /// queries, Record Table Best Per Person, Feedback, Snap Drop Zone Accept Wrong Parts, Group Ranking, Event Gate
        /// sources 31/32/35/36/37. 4 = 2026-10-12: Position Value (SDK-138) and its Value Formula sources. 5 = 2026-10-13: Interactive Slide Keep
        /// Grab When Moved. 6 = 2026-10-16 (SDK-162): Hold Action / Ride Area as gate and formula sources, HasState and ResetToStart on
        /// every synced component, Synced Timer OnDone / OnNotDone, Ride Area OnDeparted, GroupValue Lowest / Highest, Snap Drop Zone
        /// SetLockedForEveryone, probePivot in the public spawner parts. 7 = 2026-10-20 (SDK-101): Vote (SDK-103) and Sync
        /// Status, Synced Timer Auto Reset / AddTime, Hit Source Burst / Ammo / Reload, Event Gate sources 43-45 and Value
        /// Formula members 65-70 of the Vote. 8 = 2026-11-24: Snap Drop Zone Snap Placed Model At Origin (on by default) and
        /// Push Out Refused Parts; behaviour changes before the first release: Fire Once Event Gate calls from the writer only
        /// (SDK-90), hinge / slide state at rest without hysteresis (SDK-132).</summary>
        public const int ApiLevel = 8;

        /// <summary>Name of the stamp: TextAsset in prefab/folder bundles, root GameObject prefix in scene bundles.</summary>
        public const string StampName = "raum_sdk_stamp";
    }
}
