using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>Who is in the aggregates. Stored as the number — never renumber.</summary>
    public enum GroupValueWhoCounts
    {
        /// <summary>Only people who set a value (a vote, SetMine / AddMine). Default — polls.</summary>
        WhoSetAValue = 0,
        /// <summary>Everyone present (with a Badge: every holder); without an own value they count with Start Value — hit points, progress.</summary>
        EveryonePresent = 1,
    }

    /// <summary>
    /// A number per person, seen by everyone: each person changes only their own value (Set Mine, Add Mine …),
    /// every device shows the same Sum, Average, Min, Max and Count of all values — votes, hit points per player,
    /// progress '3 of 7 done', a live high score. Mine methods act for the person whose device runs them (from a
    /// networked button: the person who pressed). Its events are state: people joining later get them, nothing fires
    /// twice.
    /// </summary>
    [SdkComponent(SdkReach.ThisPerson, SdkRole.Store, SdkPersist.Saved, Group = "Logic & Values", Order = 2,
        Description = "A number per person, seen by everyone: votes, hit points, progress — sum, average, min, max and count for all.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Logic & Values/Group Value")]
    public partial class GroupValue : SyncedBehaviour
    {
        [Tooltip("Each person's value before they change it, and after Reset Mine / Reset All. Average, Min and Max " +
                 "show it while nobody counts.")]
        public float startValue = 0f;

        [Tooltip("Smallest value a person can have. Their value is clamped to it.")]
        public float min = 0f;

        [Tooltip("Largest value a person can have. Their value is clamped to it.")]
        public float max = 1f;

        [Tooltip("How much Increment Mine / Decrement Mine change this person's value.")]
        [Min(0f)]
        public float step = 1f;

        [Tooltip("Whole numbers per person (votes, hit points). Average stays a decimal.")]
        public bool integer;

        [Tooltip("Optional: only holders of this Player Badge count (a team, only players). Empty = everyone.")]
        public PlayerBadge badge;

        [Tooltip("Who Set A Value: only people who set a value count (polls). Everyone Present: everyone present " +
                 "counts, with Start Value until they change it (hit points, progress).")]
        public GroupValueWhoCounts whoCounts = GroupValueWhoCounts.WhoSetAValue;

        [Tooltip("On: a person's value stays in the results after they leave (votes). Off: it drops out while they " +
                 "are away (hit points); back with the same account, it counts again.")]
        public bool keepWhenLeft;

        [Tooltip("A person counts for Count At Threshold / All At Threshold when their value is at least this " +
                 "(e.g. 100 = done).")]
        public float countThreshold = 0f;

        [Tooltip("With Keep When Left: the values go into the workspace's saved state; the next session starts with " +
                 "them. Without Keep When Left it does nothing.")]
        public bool saveWithSession;

        [Header(SdkHeaders.ThisDevice + " — this person's own value")]
        [Tooltip("This person's value, on every change and once at start (Start Value until they set one).")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent<float> OnMineChanged = new UnityEvent<float>();

        [Tooltip("This person's value mapped to 0 → 1 between Min and Max — a bar.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent<float> OnMineNormalizedChanged = new UnityEvent<float>();

        [Tooltip("This person's value reached Max. Also once at start if so.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnMineReachedMax = new UnityEvent();

        [Tooltip("This person's value is below Max (again). Also once at start if so.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnMineLeftMax = new UnityEvent();

        [Tooltip("This person's value reached Min. Also once at start if so.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnMineReachedMin = new UnityEvent();

        [Tooltip("This person's value is above Min (again). Also once at start if so.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnMineLeftMin = new UnityEvent();

        [Header(SdkHeaders.SharedState)]
        [Tooltip("How many people count (see Who Counts) — show it next to an average.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnCountChanged = new UnityEvent<int>();

        [Tooltip("The sum of everyone's counted values.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnSumChanged = new UnityEvent<float>();

        [Tooltip("The average of the counted values (Start Value while nobody counts — show On Count Changed next " +
                 "to it).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnAverageChanged = new UnityEvent<float>();

        [Tooltip("The average mapped to 0 → 1 between Min and Max.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnAverageNormalizedChanged = new UnityEvent<float>();

        [Tooltip("The lowest counted value (Start Value while nobody counts).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnMinChanged = new UnityEvent<float>();

        [Tooltip("The highest counted value (Start Value while nobody counts) — a live high score.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnMaxChanged = new UnityEvent<float>();

        [Tooltip("How many counted people are at Count Threshold or above — '3 of 7 done'.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnCountAtThresholdChanged = new UnityEvent<int>();

        [Tooltip("Everyone counted is at Count Threshold or above (and at least one counts). Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnAllAtThreshold = new UnityEvent();

        [Tooltip("Not everyone counted is at Count Threshold (or nobody counts). Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnNotAllAtThreshold = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private float _mine;
        private bool _mineCounted;
        private int _count;
        private float _sum;
        private float _average;
        private float _lowest;
        private float _highest;
        private int _countAtThreshold;
        private bool _allAtThreshold;
#pragma warning restore CS0649

        /// <summary>This person's own value (Start Value until they set one in the current round).</summary>
        public float Mine { get { RefreshImpl(); return _mine; } }

        /// <summary>This person's own value mapped to 0 → 1 between Min and Max.</summary>
        public float MineNormalized { get { RefreshImpl(); return max > min ? Mathf.Clamp01((_mine - min) / (max - min)) : 0f; } }

        /// <summary>Whether this person's own value is counted (e.g. they voted; with a Badge: false while not holding it).</summary>
        public bool IsMineCounted { get { RefreshImpl(); return _mineCounted; } }

        /// <summary>How many people count (see Who Counts).</summary>
        public int Count { get { RefreshImpl(); return _count; } }

        /// <summary>The sum of the counted values (0 while nobody counts).</summary>
        public float Sum { get { RefreshImpl(); return _sum; } }

        /// <summary>The average of the counted values; Start Value while nobody counts.</summary>
        public float Average { get { RefreshImpl(); return _average; } }

        /// <summary>The average mapped to 0 → 1 between Min and Max.</summary>
        public float AverageNormalized { get { RefreshImpl(); return max > min ? Mathf.Clamp01((_average - min) / (max - min)) : 0f; } }

        /// <summary>The lowest value anyone counted currently has; Start Value while nobody counts. Not the Min setting — that is the lower limit of the values.</summary>
        public float Lowest => Min;

        /// <summary>The highest value anyone counted currently has; Start Value while nobody counts. Not the Max setting — that is the upper limit of the values.</summary>
        public float Highest => Max;

        /// <summary>The same reading as Lowest, kept for older content: the lowest value anyone counted currently has — not the Min setting (the lower limit of the values).</summary>
        public float Min { get { RefreshImpl(); return _lowest; } }

        /// <summary>The same reading as Highest, kept for older content: the highest value anyone counted currently has — not the Max setting (the upper limit of the values).</summary>
        public float Max { get { RefreshImpl(); return _highest; } }

        /// <summary>How many counted people are at Count Threshold or above.</summary>
        public int CountAtThreshold { get { RefreshImpl(); return _countAtThreshold; } }

        /// <summary>Whether everyone counted is at Count Threshold or above (false while nobody counts).</summary>
        public bool AllAtThreshold { get { RefreshImpl(); return _allAtThreshold; } }
        /// <summary>True once this copy has reported its shared state — its own at start, the room's for people joining later. Before that, readings are the editor values.</summary>
        public bool HasState { get { var v = false; HasStateImpl(ref v); return v; } }
        partial void HasStateImpl(ref bool value);

        /// <summary>Sets this person's own value (clamped to Min..Max). Acts for the person whose device runs it (from a networked button: the person who pressed). Safe from On Clicked, every 'On Local …' event and a non-networked button; from a shared state event every present person sets their own.</summary>
        [ActsFor(SdkReach.ThisPerson), SetCall]
        public void SetMine(float value) => SetMineImpl(value);

        /// <summary>Adds an amount to this person's own value (negative to subtract). Acts for that person. Safe from On Clicked and 'On Local …' events; never from a shared state event or a sensor button.</summary>
        [ActsFor(SdkReach.ThisPerson), StepCall("SetMine(n)")]
        public void AddMine(float amount) => AddMineImpl(amount);

        /// <summary>Adds Step to this person's own value. Safe from On Clicked and 'On Local …' events; never from a shared state event or a sensor button.</summary>
        [ActsFor(SdkReach.ThisPerson), StepCall("SetMine(n)")]
        public void IncrementMine() => AddMineImpl(step);

        /// <summary>Subtracts Step from this person's own value. Safe from On Clicked and 'On Local …' events; never from a shared state event or a sensor button.</summary>
        [ActsFor(SdkReach.ThisPerson), StepCall("SetMine(n)")]
        public void DecrementMine() => AddMineImpl(-step);

        /// <summary>This person's value back to Start Value and no longer counted (withdraws a vote). Safe from any event.</summary>
        [ActsFor(SdkReach.ThisPerson), SetCall]
        public void ResetMine() => ResetMineImpl();

        /// <summary>Clears everyone's value — a new round. Safe from On Clicked, 'On Local …' events and a Reset Area; never from a shared state event.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetAll() => ResetAllImpl();
        /// <summary>Back to the start state — what a Reset Area does to this component. The start state is written for everyone; Keep On Reset does not apply to a direct call. Same as ResetAll.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();
        partial void ResetToStartImpl();

        partial void SetMineImpl(float value);
        partial void AddMineImpl(float amount);
        partial void ResetMineImpl();
        partial void ResetAllImpl();
        partial void RefreshImpl();

        protected override void OnValidate()
        {
            base.OnValidate();
            if (max < min) max = min;
            step = Mathf.Max(0f, step);
            if (integer)
            {
                startValue = Mathf.Round(startValue);
                min = Mathf.Round(min);
                max = Mathf.Round(max);
                step = Mathf.Max(1f, Mathf.Round(step));
                countThreshold = Mathf.Round(countThreshold);
            }
            startValue = Mathf.Clamp(startValue, min, max);
            countThreshold = Mathf.Clamp(countThreshold, min, max);
        }
    }
}
