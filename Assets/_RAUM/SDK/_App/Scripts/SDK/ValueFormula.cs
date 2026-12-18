using System;
using _App.AppAssets.Tools.ToolFactory;
using Raum.Sdk.Formulas;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>When a Value Formula computes. Stored as the number — never renumber.</summary>
    public enum ValueFormulaMode
    {
        /// <summary>Recomputes whenever a source changes (state events on every device).</summary>
        Continuous = 0,

        /// <summary>Only when Evaluate() is called; can write the result into a Target.</summary>
        OnCall = 1
    }

    /// <summary>
    /// Which value of a source component a formula row reads. Stored as the number — never renumber. 36-39 Position
    /// Value, 40-49 Group Ranking, 50-51 Record Store, 52-54 Hold Action, 55-57 Ride Area, 58-59 Synced Delay, 60-63 free, 64 Position Value.
    /// </summary>
    public enum FormulaSourceMember
    {
        Unbound = 0,
        Constant = 1,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SyncedValueValue = 2,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SyncedValueNormalized = 3,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SelectorIndex = 4,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SlidePosition = 5,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SlideNormalized = 6,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        HingeAngle = 7,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        HingeOpen = 8,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        TimerElapsed = 9,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        TimerRemaining = 10,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        TimerRunning = 11,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        ZoneCount = 12,
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        ZoneLocalInside = 13,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SnapGroupOccupiedCount = 14,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SnapZoneOccupied = 15,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        BadgeHolderCount = 16,
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        BadgeHeldByMe = 17,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RecordCount = 18,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RecordLastDuration = 19,
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        GroupMine = 20,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        GroupSum = 21,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        GroupAverage = 22,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        GroupMin = 23,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        GroupMax = 24,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        GroupCount = 25,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        GroupCountAtThreshold = 26,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SequenceStep = 27,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SequenceErrors = 28,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        SequenceCompleted = 29,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        HitCount = 30,
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        HitLastPart = 31,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        FormulaValue = 32,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        GateSatisfied = 33,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        ButtonOn = 34,
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        GroupMineNormalized = 35,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        PositionX = 36,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        PositionY = 37,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        PositionZ = 38,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        PositionDistance = 39,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RankingLeader = 40,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RankingTie = 41,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RankingTopValue = 42,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RankingMargin = 43,        // reserved, not in v1 (reads "not available")
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RankingRowCount = 44,      // GroupRanking.RankedCount
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RankingTeamCount = 45,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RankingTeamValue = 46,     // row 'number' = team, 1-based
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RankingTeamMembers = 47,   // row 'number' = team, 1-based
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        RankingMyPlace = 48,       // this device only
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        RankingMyTeam = 49,        // this device only
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RecordQuery = 50,          // row 'record'
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RecordCurrentRound = 51,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        HoldDone = 52,             // Hold Action: 1 once the required time was reached
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        HoldRunning = 53,          // Hold Action: 1 while someone holds it and the time counts (the shared run)
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        HoldProgress = 54,         // Hold Action: 0-1 share of the required time held; shared when Networked (every device computes it from the shared run)
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RideMoving = 55,           // Ride Area: 1 from the request until it arrived (Departure Delay included), a playing clip
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RideCurrentStop = 56,      // Ride Area: the stop it stands at or last left; -1 in Clip motion
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        RideTargetStop = 57,       // Ride Area: the stop it travels to; -1 in Clip motion
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        DelayWaiting = 58,         // Synced Delay: 1 while it waits (started, the time not up yet)
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        DelayRemaining = 59,       // Synced Delay: seconds left while it waits, otherwise 0
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        PositionInside = 64,
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        VoteTotal = 65,            // Vote: how many people voted
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        VoteLeader = 66,           // Vote: the option that leads alone, -1 = tie / none / hidden
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        VoteMine = 67,             // Vote: this person's vote, -1 = none; this device only
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        VoteClosed = 68,           // Vote: 1 while closed
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        VoteCorrectCount = 69,     // Vote: how many chose the Correct Option (quiz)
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        VoteOptionCount = 70       // Vote: votes for option 'number' (0-based)
    }

    /// <summary>One name of a Value Formula and where its value comes from: a component's value or a constant.</summary>
    [Serializable]
    public class FormulaVariable
    {
        [Tooltip("The name as written in the formula (case-sensitive).")]
        public string name = "";

        [Tooltip("The component the value comes from. Drag its object here.")]
        public Component source;

        [Tooltip("Which value of the source. Constant = the number below.")]
        public FormulaSourceMember member;

        [Tooltip("The number used when the row is a Constant.")]
        public double constant;

        [Tooltip("Group Ranking Team value / Team members: the team number, 1-based.")]
        public int number = 1;

        [Tooltip("Record Store Query: what is read from the store's finished attempts (Count, Sum, Max … of a value, a " +
                 "time, marks; Everyone or Mine; this round or all).")]
        public RecordQuery record = new RecordQuery();
    }

    /// <summary>
    /// Calculates a number from other values — a price from the chosen options, a score from several counters,
    /// progress in percent, damage per hit. Type the formula ((a + b) * 0.5); every name becomes a row that reads a
    /// value of another component (Synced Value, Selector, Slide, Timer, Group Value, another formula …) or a constant.
    /// Continuous: recomputes on every device whenever a source changes and fires its events. On Call: computes only
    /// when Evaluate() is called and can write the result into a Synced Value, Synced Selector or Group Value. It is
    /// derived, never saved: the same for everyone when all its sources are.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Derived, SdkPersist.Follows, Group = "Logic & Values", Order = 4,
        Description = "Calculates a number from other values — a price, a score, progress, damage — live or on call.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Logic & Values/Value Formula")]
    public partial class ValueFormula : MonoBehaviour
    {
        [Tooltip("The calculation, e.g. (a + b) * 0.5. Every name becomes a row below — bind it to a value or give it " +
                 "a number.")]
        [TextArea(2, 6)]
        public string expression = "";

        [Tooltip("One row per name in the formula: where its value comes from.")]
        public FormulaVariable[] variables = new FormulaVariable[0];

        [Tooltip("Continuous: recomputes whenever a source changes (state events on every device). On Call: only when " +
                 "Evaluate() is called, e.g. from On Clicked.")]
        public ValueFormulaMode mode = ValueFormulaMode.Continuous;

        [Tooltip("On Call only: write the result into a Synced Value (Set Value), Synced Selector (Select, rounded) or " +
                 "Group Value (Set Mine, for the person whose device calls).")]
        public Component target;

        [Tooltip("Digits of the result (0 = whole numbers). Events fire only when the rounded value changes. -1 = Off: " +
                 "exact value, fires on every change.")]
        [Range(-1, 6)]
        public int roundDigits = 2;

        [Tooltip("Keep the result between Clamp Min and Clamp Max.")]
        public bool clamp;

        [Tooltip("Smallest result when Clamp is on.")]
        public double clampMin = 0d;

        [Tooltip("Largest result when Clamp is on.")]
        public double clampMax = 100d;

        [Tooltip("= and != count values this close as equal (also the edges of < <= > >=).")]
        [Min(0f)]
        public double compareTolerance = FormulaDefaults.CompareTolerance;

        [Tooltip("Value while the formula has an error (division by zero, no value from a source …). The error stays " +
                 "visible: On Error, the Inspector, the Check tab.")]
        public float onErrorValue = 0f;

        [Tooltip("Number format of On Text Changed: 0 = whole number, 0.0 = one decimal, #,##0 = thousands separator, " +
                 "0'%' = a percent sign; 0% multiplies by 100.")]
        public string format = "0.0";

        [Tooltip("Text before the number in On Text Changed.")]
        public string prefix = "";

        [Tooltip("Text after the number in On Text Changed.")]
        public string suffix = "";

        [Header("State in Continuous mode — on every device, once at start; On Call: after each Evaluate()")]
        [Tooltip("The result, when it changes (and once at start).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnValueChanged = new UnityEvent<float>();

        [Tooltip("The result as a whole number (rounded), when it changes — for Synced Selector Select, Animator Set Int.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnIntegerChanged = new UnityEvent<int>();

        [Tooltip("The result as text (Prefix + Format + Suffix), when it changes — for a Text Mesh. Only listeners wired " +
                 "in the Inspector receive text; from a script read Value and format it yourself.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<string> OnTextChanged = new UnityEvent<string>();

        [Tooltip("The formula has an error (division by zero, a source without a value …): the message. The value is " +
                 "On Error Value meanwhile.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<string> OnError = new UnityEvent<string>();

        [Tooltip("The formula computes again after an error.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnErrorCleared = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private float _value;
        private bool _hasError;
        private string _errorMessage = "";
#pragma warning restore CS0649

        /// <summary>The result (On Error Value while the formula has an error).</summary>
        public float Value => _value;

        /// <summary>Whether the formula has an error right now.</summary>
        public bool HasError => _hasError;

        /// <summary>The error message, "" when fine.</summary>
        public string ErrorMessage => _errorMessage;

        /// <summary>
        /// Whether the result can differ between devices: a row reads a "this person …" value, or a source with
        /// Networked off. Computed from the rows.
        /// </summary>
        public bool IsLocal => FormulaSourceMembers.IsLocal(this);

        /// <summary>Computes now. On Call: writes the result into the Target and fires the events.</summary>
        [ActsFor(SdkReach.ThisDevice)]
        public void Evaluate() => EvaluateImpl();

        /// <summary>
        /// Whether the formula has its first result on this device (Continuous: after the first report; On Call: after
        /// the first <see cref="Evaluate"/>). Before that, <see cref="Value"/> is not a result.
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

        partial void EvaluateImpl();
        partial void HasStateImpl(ref bool value);
        partial void ResetToStartImpl();

        protected virtual void OnValidate()
        {
            roundDigits = Mathf.Clamp(roundDigits, -1, 6);
            compareTolerance = Math.Max(0d, compareTolerance);
            if (clampMax < clampMin) clampMax = clampMin;
            SyncRows();
        }

        /// <summary>
        /// Adds an Unbound row for every name of the formula that has none yet (first use first). Never deletes rows.
        /// Does nothing while the formula does not compile.
        /// </summary>
        [ActsFor(SdkReach.ThisDevice)]
        public void SyncRows()
        {
            if (!FormulaCompiler.TryCompile(expression ?? "", FormulaSymbols.Collecting(), new FormulaCompileOptions(false),
                    out var program, out _))
                return;

            var rows = variables ?? new FormulaVariable[0];
            var uses = program.Variables;
            var missing = 0;
            for (var i = 0; i < uses.Count; i++)
                if (FindRow(rows, uses[i].Name) == null) missing++;
            if (missing == 0 && variables != null) return;

            var result = new FormulaVariable[rows.Length + missing];
            Array.Copy(rows, result, rows.Length);
            var next = rows.Length;
            for (var i = 0; i < uses.Count; i++)
                if (FindRow(rows, uses[i].Name) == null)
                    result[next++] = new FormulaVariable { name = uses[i].Name };
            variables = result;
        }

        // Reach (IsLocal) counts only the rows the formula reads: names of the compiled program, cached per expression
        [NonSerialized] private bool _usedValid;
        [NonSerialized] private string _usedExpression;
        [NonSerialized] private string[] _usedNames;   // null: does not compile — every row counts

        /// <summary>Whether the program reads this row (every row while the expression does not compile). No allocation
        /// unless the expression changed since the last call.</summary>
        internal bool ReadsRow(FormulaVariable row)
        {
            if (row == null) return false;
            if (!_usedValid || !string.Equals(_usedExpression, expression, StringComparison.Ordinal))
            {
                _usedValid = true;
                _usedExpression = expression;
                _usedNames = null;
                if (FormulaCompiler.TryCompile(expression ?? "", FormulaSymbols.Collecting(), new FormulaCompileOptions(false),
                        out var program, out _))
                {
                    _usedNames = new string[program.Variables.Count];
                    for (var i = 0; i < _usedNames.Length; i++) _usedNames[i] = program.Variables[i].Name;
                }
            }

            if (_usedNames == null) return true;
            for (var i = 0; i < _usedNames.Length; i++)
                if (string.Equals(_usedNames[i], row.name, StringComparison.Ordinal))
                    return true;
            return false;
        }

        internal static FormulaVariable FindRow(FormulaVariable[] rows, string name)
        {
            if (rows == null) return null;
            for (var i = 0; i < rows.Length; i++)
                if (rows[i] != null && string.Equals(rows[i].name, name, StringComparison.Ordinal))
                    return rows[i];
            return null;
        }
    }

    /// <summary>
    /// What each <see cref="FormulaSourceMember"/> reads: component type, label, extra row field, reach, edit-mode
    /// preview. Shared by the runtime, the Inspector and the Check tab.
    /// </summary>
    public static class FormulaSourceMembers
    {
        private const int MaxDepth = 16;

        private static FormulaSourceMember[] _all;

        /// <summary>The component type a member reads (null: Unbound, Constant, or not available in this build).</summary>
        public static Type ComponentTypeOf(FormulaSourceMember member)
        {
            switch (member)
            {
                case FormulaSourceMember.SyncedValueValue:
                case FormulaSourceMember.SyncedValueNormalized: return typeof(SyncedValue);
                case FormulaSourceMember.SelectorIndex: return typeof(SyncedSelector);
                case FormulaSourceMember.SlidePosition:
                case FormulaSourceMember.SlideNormalized: return typeof(InteractiveSlide);
                case FormulaSourceMember.HingeAngle:
                case FormulaSourceMember.HingeOpen: return typeof(InteractiveHinge);
                case FormulaSourceMember.TimerElapsed:
                case FormulaSourceMember.TimerRemaining:
                case FormulaSourceMember.TimerRunning: return typeof(SyncedTimer);
                case FormulaSourceMember.ZoneCount:
                case FormulaSourceMember.ZoneLocalInside: return typeof(PresenceZone);
                case FormulaSourceMember.SnapGroupOccupiedCount: return typeof(SnapZoneGroup);
                case FormulaSourceMember.SnapZoneOccupied: return typeof(SnapDropZoneSpawner);
                case FormulaSourceMember.BadgeHolderCount:
                case FormulaSourceMember.BadgeHeldByMe: return typeof(PlayerBadge);
                case FormulaSourceMember.RecordCount:
                case FormulaSourceMember.RecordLastDuration: return typeof(RecordStore);
                case FormulaSourceMember.GroupMine:
                case FormulaSourceMember.GroupSum:
                case FormulaSourceMember.GroupAverage:
                case FormulaSourceMember.GroupMin:
                case FormulaSourceMember.GroupMax:
                case FormulaSourceMember.GroupCount:
                case FormulaSourceMember.GroupCountAtThreshold:
                case FormulaSourceMember.GroupMineNormalized: return typeof(GroupValue);
                case FormulaSourceMember.SequenceStep:
                case FormulaSourceMember.SequenceErrors:
                case FormulaSourceMember.SequenceCompleted: return typeof(StepSequence);
                case FormulaSourceMember.HitCount:
                case FormulaSourceMember.HitLastPart: return typeof(HitTarget);
                case FormulaSourceMember.FormulaValue: return typeof(ValueFormula);
                case FormulaSourceMember.GateSatisfied: return typeof(EventGate);
                case FormulaSourceMember.ButtonOn: return typeof(InteractiveButton);
                case FormulaSourceMember.RankingLeader:
                case FormulaSourceMember.RankingTie:
                case FormulaSourceMember.RankingTopValue:
                case FormulaSourceMember.RankingRowCount:
                case FormulaSourceMember.RankingTeamCount:
                case FormulaSourceMember.RankingTeamValue:
                case FormulaSourceMember.RankingTeamMembers:
                case FormulaSourceMember.RankingMyPlace:
                case FormulaSourceMember.RankingMyTeam: return typeof(GroupRanking);
                case FormulaSourceMember.RecordQuery:
                case FormulaSourceMember.RecordCurrentRound: return typeof(RecordStore);
                case FormulaSourceMember.PositionX:
                case FormulaSourceMember.PositionY:
                case FormulaSourceMember.PositionZ:
                case FormulaSourceMember.PositionDistance:
                case FormulaSourceMember.PositionInside: return typeof(PositionValue);
                case FormulaSourceMember.HoldDone:
                case FormulaSourceMember.HoldRunning:
                case FormulaSourceMember.HoldProgress: return typeof(HoldAction);
                case FormulaSourceMember.RideMoving:
                case FormulaSourceMember.RideCurrentStop:
                case FormulaSourceMember.RideTargetStop: return typeof(RideArea);
                case FormulaSourceMember.DelayWaiting:
                case FormulaSourceMember.DelayRemaining: return typeof(SyncedDelay);
                case FormulaSourceMember.VoteTotal:
                case FormulaSourceMember.VoteLeader:
                case FormulaSourceMember.VoteMine:
                case FormulaSourceMember.VoteClosed:
                case FormulaSourceMember.VoteCorrectCount:
                case FormulaSourceMember.VoteOptionCount: return typeof(Vote);
                default: return null; // Unbound, Constant, RankingMargin (reserved, not in v1)
            }
        }

        /// <summary>The Inspector popup text.</summary>
        public static string Label(FormulaSourceMember member)
        {
            switch (member)
            {
                case FormulaSourceMember.Unbound: return "(not bound)";
                case FormulaSourceMember.Constant: return "Constant";
                case FormulaSourceMember.SyncedValueValue: return "Value";
                case FormulaSourceMember.SyncedValueNormalized: return "Normalized (0-1)";
                case FormulaSourceMember.SelectorIndex: return "Selected index (-1 = none)";
                case FormulaSourceMember.SlidePosition: return "Position";
                case FormulaSourceMember.SlideNormalized: return "Normalized";
                case FormulaSourceMember.HingeAngle: return "Angle";
                case FormulaSourceMember.HingeOpen: return "Open (0/1)";
                case FormulaSourceMember.TimerElapsed: return "Elapsed s";
                case FormulaSourceMember.TimerRemaining: return "Remaining s";
                case FormulaSourceMember.TimerRunning: return "Running (0/1)";
                case FormulaSourceMember.ZoneCount: return "People inside";
                case FormulaSourceMember.ZoneLocalInside: return "This person inside (0/1)";
                case FormulaSourceMember.SnapGroupOccupiedCount: return "Occupied zones";
                case FormulaSourceMember.SnapZoneOccupied: return "Occupied (0/1)";
                case FormulaSourceMember.BadgeHolderCount: return "Holders";
                case FormulaSourceMember.BadgeHeldByMe: return "This person holds it (0/1)";
                case FormulaSourceMember.RecordCount: return "Records";
                case FormulaSourceMember.RecordLastDuration: return "Last duration s";
                case FormulaSourceMember.GroupMine: return "This person's value";
                case FormulaSourceMember.GroupSum: return "Sum";
                case FormulaSourceMember.GroupAverage: return "Average";
                case FormulaSourceMember.GroupMin: return "Lowest";
                case FormulaSourceMember.GroupMax: return "Highest";
                case FormulaSourceMember.GroupCount: return "Count";
                case FormulaSourceMember.GroupCountAtThreshold: return "Count at threshold";
                case FormulaSourceMember.GroupMineNormalized: return "This person's value normalized (0-1)";
                case FormulaSourceMember.SequenceStep: return "Current step";
                case FormulaSourceMember.SequenceErrors: return "Errors";
                case FormulaSourceMember.SequenceCompleted: return "Completed (0/1)";
                case FormulaSourceMember.HitCount: return "Hits";
                case FormulaSourceMember.HitLastPart: return "Last hit part (Head 1, Torso 2, Hands 4)";
                case FormulaSourceMember.FormulaValue: return "Value";
                case FormulaSourceMember.GateSatisfied: return "Satisfied (0/1)";
                case FormulaSourceMember.ButtonOn: return "On (0/1)";
                case FormulaSourceMember.RankingLeader: return "Leader team";
                case FormulaSourceMember.RankingTie: return "Tie (0/1)";
                case FormulaSourceMember.RankingTopValue: return "Top value";
                case FormulaSourceMember.RankingMargin: return "Margin (not available)";
                case FormulaSourceMember.RankingRowCount: return "Ranked rows";
                case FormulaSourceMember.RankingTeamCount: return "Teams";
                case FormulaSourceMember.RankingTeamValue: return "Team value";
                case FormulaSourceMember.RankingTeamMembers: return "Team members";
                case FormulaSourceMember.RankingMyPlace: return "My place";
                case FormulaSourceMember.RankingMyTeam: return "My team";
                case FormulaSourceMember.RecordQuery: return "Query";
                case FormulaSourceMember.RecordCurrentRound: return "Current round";
                case FormulaSourceMember.PositionX: return "X value";
                case FormulaSourceMember.PositionY: return "Y value";
                case FormulaSourceMember.PositionZ: return "Z value";
                case FormulaSourceMember.PositionDistance: return "Distance value";
                case FormulaSourceMember.PositionInside: return "Someone inside (0/1)";
                case FormulaSourceMember.HoldDone: return "Done (0/1)";
                case FormulaSourceMember.HoldRunning: return "Running (0/1)";
                case FormulaSourceMember.HoldProgress: return "Progress (0-1)";
                case FormulaSourceMember.RideMoving: return "Moving (0/1)";
                case FormulaSourceMember.RideCurrentStop: return "Current stop (-1 = clip)";
                case FormulaSourceMember.RideTargetStop: return "Target stop (-1 = clip)";
                case FormulaSourceMember.DelayWaiting: return "Waiting (0/1)";
                case FormulaSourceMember.DelayRemaining: return "Remaining s";
                case FormulaSourceMember.VoteTotal: return "Total votes";
                case FormulaSourceMember.VoteLeader: return "Leader (option, -1 = none)";
                case FormulaSourceMember.VoteMine: return "This person's vote (-1 = none, this device only)";
                case FormulaSourceMember.VoteClosed: return "Closed (0/1)";
                case FormulaSourceMember.VoteCorrectCount: return "Correct count (quiz)";
                case FormulaSourceMember.VoteOptionCount: return "Votes for option N";
                default: return member.ToString();
            }
        }

        /// <summary>The extra row field the member uses: null, "number" or "record".</summary>
        public static string RowProperty(FormulaSourceMember member)
        {
            switch (member)
            {
                case FormulaSourceMember.RankingTeamValue:
                case FormulaSourceMember.RankingTeamMembers:
                case FormulaSourceMember.VoteOptionCount: return "number";
                case FormulaSourceMember.RecordQuery: return "record";
                default: return null;
            }
        }

        /// <summary>The variable name suggested when the member is dropped or auto-bound ("" = none).</summary>
        public static string DefaultName(FormulaSourceMember member)
        {
            switch (member)
            {
                case FormulaSourceMember.RankingLeader: return "leader";
                case FormulaSourceMember.RankingTie: return "tie";
                case FormulaSourceMember.RankingTopValue: return "top";
                case FormulaSourceMember.RankingRowCount: return "rows";
                case FormulaSourceMember.RankingTeamCount: return "teams";
                case FormulaSourceMember.RankingTeamValue: return "team1";
                case FormulaSourceMember.RankingTeamMembers: return "members1";
                case FormulaSourceMember.RankingMyPlace: return "myplace";
                case FormulaSourceMember.RankingMyTeam: return "myteam";
                case FormulaSourceMember.RecordCurrentRound: return "round";
                case FormulaSourceMember.PositionX: return "x";
                case FormulaSourceMember.PositionY: return "y";
                case FormulaSourceMember.PositionZ: return "z";
                case FormulaSourceMember.PositionDistance: return "dist";
                case FormulaSourceMember.PositionInside: return "inside";
                case FormulaSourceMember.HoldProgress: return "progress";
                case FormulaSourceMember.RideMoving: return "moving";
                case FormulaSourceMember.RideCurrentStop: return "stop";
                case FormulaSourceMember.RideTargetStop: return "target";
                case FormulaSourceMember.DelayRemaining: return "remaining";
                case FormulaSourceMember.VoteTotal: return "votes";
                case FormulaSourceMember.VoteLeader: return "leader";
                case FormulaSourceMember.VoteMine: return "myvote";
                case FormulaSourceMember.VoteClosed: return "closed";
                case FormulaSourceMember.VoteCorrectCount: return "correct";
                case FormulaSourceMember.VoteOptionCount: return "option1";
                default: return "";
            }
        }

        /// <summary>The members a component type offers, in enum order (empty when none).</summary>
        public static FormulaSourceMember[] MembersFor(Type componentType)
        {
            if (componentType == null) return new FormulaSourceMember[0];
            if (_all == null) _all = (FormulaSourceMember[])Enum.GetValues(typeof(FormulaSourceMember));

            var count = 0;
            for (var i = 0; i < _all.Length; i++)
                if (_offers(componentType, _all[i])) count++;
            var result = new FormulaSourceMember[count];
            var next = 0;
            for (var i = 0; i < _all.Length; i++)
                if (_offers(componentType, _all[i])) result[next++] = _all[i];
            return result;
        }

        private static bool _offers(Type componentType, FormulaSourceMember member)
        {
            var type = ComponentTypeOf(member);
            return type != null && type.IsAssignableFrom(componentType);
        }

        /// <summary>Whether a row's value can differ between devices ("this person …", or a source with Networked off).</summary>
        public static bool IsLocal(FormulaVariable row) => _isLocal(row, 0);

        /// <summary>Whether any row the formula reads is local (through other formulas and gates, depth 16; deeper = local).</summary>
        public static bool IsLocal(ValueFormula formula) => _isLocal(formula, 0);

        private static bool _isLocal(ValueFormula formula, int depth)
        {
            if (formula == null || formula.variables == null) return false;
            if (depth > MaxDepth) return true;
            for (var i = 0; i < formula.variables.Length; i++)
                if (formula.ReadsRow(formula.variables[i]) && _isLocal(formula.variables[i], depth)) return true;
            return false;
        }

        private static bool _isLocal(FormulaVariable row, int depth)
        {
            if (row == null) return false;
            var source = row.source;
            if (SdkFacts.RunsOn(row.member)?.Reach == SdkReach.ThisDevice) return true;
            switch (row.member)
            {
                case FormulaSourceMember.SyncedValueValue:
                case FormulaSourceMember.SyncedValueNormalized: return source is SyncedValue value && !value.networked;
                case FormulaSourceMember.SelectorIndex: return source is SyncedSelector selector && !selector.networked;
                case FormulaSourceMember.TimerElapsed:
                case FormulaSourceMember.TimerRemaining:
                case FormulaSourceMember.TimerRunning: return source is SyncedTimer timer && !timer.networked;
                case FormulaSourceMember.SequenceStep:
                case FormulaSourceMember.SequenceErrors:
                case FormulaSourceMember.SequenceCompleted: return source is StepSequence sequence && !sequence.networked;
                case FormulaSourceMember.ButtonOn: return source is InteractiveButton button && !button.networked;
                case FormulaSourceMember.FormulaValue: return source is ValueFormula other && _isLocal(other, depth + 1);
                case FormulaSourceMember.GateSatisfied: return source is EventGate gate && _isLocal(gate, depth + 1);
                case FormulaSourceMember.RecordQuery: return row.record != null && row.record.IsLocal;
                case FormulaSourceMember.PositionX:
                case FormulaSourceMember.PositionY:
                case FormulaSourceMember.PositionZ:
                case FormulaSourceMember.PositionDistance:
                case FormulaSourceMember.PositionInside: return source is PositionValue position && position.IsLocal;
                case FormulaSourceMember.HoldDone:
                case FormulaSourceMember.HoldRunning:
                case FormulaSourceMember.HoldProgress: return source is HoldAction hold && !hold.networked;
                case FormulaSourceMember.RideMoving:
                case FormulaSourceMember.RideCurrentStop:
                case FormulaSourceMember.RideTargetStop: return source is RideArea ride && !ride.networked;
                case FormulaSourceMember.DelayWaiting:
                case FormulaSourceMember.DelayRemaining: return source is SyncedDelay delay && !delay.networked;
                default: return false;
            }
        }

        private static bool _isLocal(EventGate gate, int depth)
        {
            if (gate.sources == null) return false;
            if (depth > MaxDepth) return true;
            for (var i = 0; i < gate.sources.Length; i++)
            {
                var source = gate.sources[i];
                if (source == null || !source.IsSet) continue;
                // A formula source (31/32) recurses with depth; any other source never leads back to a formula
                if (source.component is ValueFormula formula)
                {
                    if (_isLocal(formula, depth + 1)) return true;
                }
                else if (source.IsLocal) return true;
            }
            return false;
        }

        /// <summary>
        /// Edit-mode preview of a row: the value the source starts with (Start Value, Start Selection …); NaN = no
        /// preview (not bound, wrong type, a Group Ranking / Record Store query, a cycle).
        /// </summary>
        public static double PreviewValue(Component source, FormulaVariable row) => _preview(source, row, 0);

        private static double _preview(Component source, FormulaVariable row, int depth)
        {
            if (row == null) return double.NaN;
            if (row.member == FormulaSourceMember.Constant) return row.constant;
            var type = ComponentTypeOf(row.member);
            if (type == null || source == null || !type.IsInstanceOfType(source)) return double.NaN;

            switch (row.member)
            {
                case FormulaSourceMember.SyncedValueValue: return ((SyncedValue)source).startValue;
                case FormulaSourceMember.SyncedValueNormalized:
                {
                    var value = (SyncedValue)source;
                    return value.max > value.min ? Math.Min(1d, Math.Max(0d, (value.startValue - value.min) / (double)(value.max - value.min))) : 0d;
                }
                case FormulaSourceMember.SelectorIndex: return ((SyncedSelector)source).startSelection;
                case FormulaSourceMember.SlidePosition: return ((InteractiveSlide)source).minPosition;
                case FormulaSourceMember.HingeAngle: return ((InteractiveHinge)source).closedAngle;
                case FormulaSourceMember.TimerRemaining: return ((SyncedTimer)source).duration;
                case FormulaSourceMember.ButtonOn: return ((InteractiveButton)source).startOn ? 1d : 0d;
                case FormulaSourceMember.GroupMine:
                case FormulaSourceMember.GroupAverage:
                case FormulaSourceMember.GroupMin:
                case FormulaSourceMember.GroupMax: return ((GroupValue)source).startValue;
                case FormulaSourceMember.GroupMineNormalized:
                {
                    var group = (GroupValue)source;
                    return group.max > group.min ? Math.Min(1d, Math.Max(0d, (group.startValue - group.min) / (double)(group.max - group.min))) : 0d;
                }
                case FormulaSourceMember.FormulaValue: return _previewFormula((ValueFormula)source, depth + 1);
                case FormulaSourceMember.PositionX: return ((PositionValue)source).x.restValue;
                case FormulaSourceMember.PositionY: return ((PositionValue)source).y.restValue;
                case FormulaSourceMember.PositionZ: return ((PositionValue)source).z.restValue;
                case FormulaSourceMember.PositionDistance: return ((PositionValue)source).distance.restValue;
                case FormulaSourceMember.PositionInside: return 0d;
                // A Hold Action starts Waiting, a Ride Area at rest (Stops: at its Start Stop; Clip: stops read -1)
                case FormulaSourceMember.HoldDone:
                case FormulaSourceMember.HoldRunning:
                case FormulaSourceMember.HoldProgress:
                case FormulaSourceMember.RideMoving: return 0d;
                case FormulaSourceMember.RideCurrentStop:
                case FormulaSourceMember.RideTargetStop:
                {
                    var ride = (RideArea)source;
                    return ride.motion == RideMotion.Clip ? -1d : ride.startStop;
                }
                // A Synced Delay with Auto Start waits from the start, otherwise it is idle
                case FormulaSourceMember.DelayWaiting: return ((SyncedDelay)source).autoStart ? 1d : 0d;
                case FormulaSourceMember.DelayRemaining: return ((SyncedDelay)source).autoStart ? ((SyncedDelay)source).seconds : 0d;
                default:
                    // Group Ranking (40-49) and Record Store queries (50/51): no edit-mode value
                    return (int)row.member >= 40 ? double.NaN : 0d;
            }
        }

        private static double _previewFormula(ValueFormula formula, int depth)
        {
            if (depth > MaxDepth) return double.NaN;
            if (!FormulaCompiler.TryCompile(formula.expression ?? "", FormulaSymbols.Collecting(),
                    new FormulaCompileOptions(false), out var program, out _))
                return double.NaN;

            var slots = new double[program.SlotCount];
            for (var i = 0; i < slots.Length; i++) slots[i] = double.NaN;
            var uses = program.Variables;
            for (var i = 0; i < uses.Count; i++)
            {
                var row = ValueFormula.FindRow(formula.variables, uses[i].Name);
                if (row == null) continue;
                var value = _preview(row.source, row, depth);
                // Group Ranking / Record Store rows have no preview: evaluate with 0
                if (double.IsNaN(value) && (int)row.member >= 40) value = 0d;
                slots[uses[i].Slot] = value;
            }

            var context = new SlotArrayContext(slots);
            var result = program.Evaluate(ref context, formula.compareTolerance);
            if (result.Error != FormulaError.None) return double.NaN;
            var shown = formula.roundDigits < 0 ? result.Value : FormulaMath.RoundHalfAway(result.Value, formula.roundDigits);
            if (formula.clamp) shown = Math.Min(Math.Max(shown, formula.clampMin), formula.clampMax);
            return shown;
        }
    }
}
