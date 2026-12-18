using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace Raum.Sdk
{
    /// <summary>How many attempts a Record Store runs at once.</summary>
    public enum RecordStoreConcurrency
    {
        /// <summary>One attempt at a time for the whole station (default).</summary>
        OneAtATime = 0,
        /// <summary>Each person has their own attempt; several people at once.</summary>
        OnePerPerson = 1,
    }

    /// <summary>How a record query turns the matching finished attempts into one number.</summary>
    public enum RecordAggregate
    {
        /// <summary>The field of the newest matching attempt (finish order).</summary>
        Last = 0,
        /// <summary>How many matching attempts have the field.</summary>
        Count = 1,
        /// <summary>The sum of the field over the matching attempts (0 when none).</summary>
        Sum = 2,
        /// <summary>The average of the field over the matching attempts.</summary>
        Average = 3,
        /// <summary>The smallest value of the field.</summary>
        Min = 4,
        /// <summary>The largest value of the field.</summary>
        Max = 5,
        /// <summary>1 when any matching attempt has the field, else 0.</summary>
        Exists = 6,
    }

    /// <summary>What a record query reads from each finished attempt.</summary>
    public enum RecordField
    {
        /// <summary>The attempt itself (1 per attempt): Count / Exists of attempts.</summary>
        Record = 0,
        /// <summary>A measured value with Key — only attempts where it was set.</summary>
        Value = 1,
        /// <summary>Seconds from Begin to Complete — completed attempts only.</summary>
        Duration = 2,
        /// <summary>Seconds from Begin to the end — completed or aborted.</summary>
        Elapsed = 3,
        /// <summary>How many marks named Key (Key empty: all marks).</summary>
        MarkCount = 4,
        /// <summary>Seconds after Begin of the first mark named Key — only attempts that have one.</summary>
        MarkTime = 5,
        /// <summary>The attempt's number (1 for the first attempt after Clear All).</summary>
        AttemptNumber = 6,
        /// <summary>The round the attempt began in (Start New Round).</summary>
        Round = 7,
    }

    /// <summary>Whose attempts a record query reads.</summary>
    public enum RecordWho
    {
        /// <summary>Everyone's attempts — the same number on every device.</summary>
        Everyone = 0,
        /// <summary>Only the attempts of the person on this device — each person reads their own.</summary>
        Mine = 1,
    }

    /// <summary>
    /// A number read from a Record Store's finished attempts (running attempts never count) — a Value Formula source,
    /// or RecordStore.TryGetAggregate. Example: Max of Value "score", Everyone = the best score.
    /// </summary>
    [Serializable]
    public class RecordQuery
    {
        [Tooltip("Last (the newest matching attempt), Count, Sum, Average, Min, Max, or Exists (1 / 0).")]
        public RecordAggregate aggregate = RecordAggregate.Last;

        [Tooltip("What is read per attempt: Record (1 per attempt — counts attempts), Value (Key), Duration (completed " +
                 "only), Elapsed, Mark Count (Key; empty = all marks), Mark Time (first mark named Key), Attempt Number, Round.")]
        public RecordField field = RecordField.Value;

        [Tooltip("Value: the value key (Record At Complete: the Synced Value's object name). Mark Count / Mark Time: the " +
                 "mark name. Ignored by the other fields.")]
        public string key = "";

        [Tooltip("Everyone: all attempts, the same number for everyone. Mine: only the attempts of the person on this " +
                 "device — each person sees their own.")]
        public RecordWho who = RecordWho.Everyone;

        [Tooltip("All rounds, or only attempts begun in the store's current round (Start New Round).")]
        public RecordTableRounds rounds = RecordTableRounds.All;

        [Tooltip("Read only completed attempts — aborted ones are left out.")]
        public bool completedOnly = true;

        [Tooltip("Last / Average / Min / Max with nothing to read (no matching attempt, or the newest lacks the field) " +
                 "is an error by default — the formula shows its On Error. On: use Empty Value instead.")]
        public bool useEmptyValue;

        [Tooltip("The number used when there is nothing to read and Use Empty Value is on.")]
        public float emptyValue;

        /// <summary>Whether the result depends on the person on this device (Mine) — it differs per device.</summary>
        public bool IsLocal => who == RecordWho.Mine;
    }

    /// <summary>One value computed when an attempt completes (Computed At Complete): Key = the value key it is stored under.</summary>
    [Serializable]
    public class RecordComputedValue
    {
        [Tooltip("The value key the result is stored under — read it like any value (Record Table Value column, Sort Key, " +
                 "a Value Formula query).")]
        public string key = "";

        [Tooltip("The formula, e.g. marks(\"hit\") * 10 - marks(\"miss\") * 5. Value keys of the attempt as names " +
                 "(value(\"Error Counter\") for keys with spaces), mark(\"name\"), marks(\"name\"), has(\"key\"), duration, " +
                 "attempt, round, and every Value Formula function. A missing value is an error: write " +
                 "if(has(\"k\"), k, 0) or value(\"k\", 0) for a fallback.")]
        [TextArea(1, 4)]
        public string expression = "";
    }

    /// <summary>
    /// Keeps the attempts made at a station — who, when, how long, finished or aborted, with marks and measured values —
    /// the same for everyone and, with Save With Session, in the workspace's saved state. One attempt at a time for the
    /// station, or one per person (Concurrent Attempts): Begin() starts the caller's attempt, Complete() or Abort() ends
    /// it; Mark() and the value methods add to the caller's running attempt. Records hold the person's key (a hash of their
    /// RAUM account), never a name or the account id; names are resolved while the person is in the session
    /// (GetParticipantName).
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Store, SdkPersist.Saved, Group = "Stations", Order = 0,
        Description = "Attempts at a station: who, how long, marks and values; saved with the session.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Stations/Record Store")]
    public partial class RecordStore : SyncedBehaviour
    {
        [Tooltip("How many finished attempts the station keeps (1–100). Nothing is overwritten: when full, Begin is " +
                 "denied (On Begin Denied) until Clear All or Delete Oldest.")]
        [Range(1, 100)]
        public int maxRecords = 5;

        [Tooltip("One At A Time: one attempt for the station; Begin is denied while one runs. One Per Person: each " +
                 "person runs their own attempt at the same time; Mark, values, Complete and Abort act on the caller's " +
                 "own attempt, Abort All ends everyone's. A running attempt reserves a place of Max Records.")]
        public RecordStoreConcurrency concurrentAttempts = RecordStoreConcurrency.OneAtATime;

        [Tooltip("Keep the records, saved with the workspace; the next session starts from them. An attempt still " +
                 "open when the workspace is saved comes back as aborted.")]
        public bool saveWithSession = true;

        [Tooltip("Optional: only a holder of this Player Badge may Begin, Mark, set values and Complete. Abort and Abort " +
                 "All are open to everyone (One Per Person: Abort ends only the caller's own attempt).")]
        public PlayerBadge requiredBadge;

        [Tooltip("Synced Values recorded automatically when the attempt completes: each one's current value is stored " +
                 "with the attempt (key = the object's name) — e.g. an error counter. Also possible at any time with " +
                 "Record Value.")]
        public SyncedValue[] recordAtComplete;

        [Tooltip("Values computed when an attempt completes, in this order (a later one may use an earlier one's key). " +
                 "Stored as ordinary values on the record — they count toward the 20 values. A formula that fails (a " +
                 "missing value or mark) leaves its key out and tells On Compute Failed; the attempt still completes. " +
                 "Computed once: records made before a formula change keep their values (raise Schema Version).")]
        public RecordComputedValue[] computedAtComplete = new RecordComputedValue[0];

        [Tooltip("Your own version number for what you record (mark names, value keys, units). Stored with the records " +
                 "so a later reader of the export knows the layout. Raise it when you change the keys.")]
        public int schemaVersion = 1;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("Number of finished attempts (completed + aborted) — on every change, and once at start.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnRecordCountChanged = new UnityEvent<int>();

        [Tooltip("An attempt is running. Also once at start if so.")]
        [FormerlySerializedAs("OnAttemptOpen")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnAttemptRunning = new UnityEvent();

        [Tooltip("No attempt is running. Also once at start if so.")]
        [FormerlySerializedAs("OnNoAttemptOpen")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnNoAttemptRunning = new UnityEvent();

        [Tooltip("Duration in seconds of the last COMPLETED attempt — on change, and once at start (0 if none).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnLastDurationChanged = new UnityEvent<float>();

        [Tooltip("The store is full (Max Records reached). Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnFull = new UnityEvent();

        [Tooltip("The store has room (again). Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnNotFull = new UnityEvent();

        [Tooltip("The round number — on change, and once at start. 0 until the first Start New Round (and after Clear All).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnRoundChanged = new UnityEvent<int>();

        [Header(SdkHeaders.Moments)]
        [Tooltip("An attempt began.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnAttemptStarted = new UnityEvent();

        [Tooltip("The open attempt was completed.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnAttemptCompleted = new UnityEvent();

        [Tooltip("The open attempt was aborted (Abort, or the person at the station lost the connection).")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent OnAttemptAborted = new UnityEvent();

        [Tooltip("A mark was set on the open attempt — with its name.")]
        [RunsOn(SdkReach.Everyone, SdkKind.Moment)]
        public UnityEvent<string> OnMarked = new UnityEvent<string>();

        [Header(SdkHeaders.ThisPerson)]
        [Tooltip("Begin was refused: an attempt is already running (One Per Person: this person's own), the store is full " +
                 "(One Per Person: running attempts count too), or this person lacks the Required Badge (a limited badge " +
                 "needs a moment after Give To Me — wire Begin to its On Local Gained).")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent OnBeginDenied = new UnityEvent();

        [Tooltip("Mark, a value, a text or Complete was refused for this person — with the reason: \"no-attempt\" (none " +
                 "open), \"badge\" (Required Badge missing), \"place-changed\" (the badge place was freed and taken again " +
                 "since Begin), \"limit\" (50 marks or 20 values / texts per attempt), \"full\" (the store's size limit), " +
                 "\"conflict\" (others kept writing at the same moment), \"invalid\" (empty name, not a number).")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent<string> OnChangeDenied = new UnityEvent<string>();

        [Tooltip("A Computed At Complete formula failed on this device's Complete — \"key: reason\" (e.g. \"total: no value " +
                 "for 'K_E'\"). The attempt completed without that key. Once per failed formula.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.Moment)]
        public UnityEvent<string> OnComputeFailed = new UnityEvent<string>();

        [Header(SdkHeaders.OneDevice + " — this person's own attempt")]
        [Tooltip("This person's attempt began (seen live — never for the state found on joining).")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnLocalAttemptStarted = new UnityEvent();

        [Tooltip("This person's attempt was completed.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnLocalAttemptCompleted = new UnityEvent();

        [Tooltip("This person's attempt was aborted — by Abort, Abort All, Clear All or a Reset Area, losing the " +
                 "Required Badge, or leaving.")]
        [RunsOn(SdkReach.OneDevice, SdkKind.Moment)]
        public UnityEvent OnLocalAttemptAborted = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private int _recordCount;
        private bool _isAttemptOpen;
        private bool _isFull;
        private float _lastDuration;
#pragma warning restore CS0649

        /// <summary>Number of finished attempts (completed + aborted).</summary>
        public int RecordCount => _recordCount;

        /// <summary>Whether an attempt is running — anyone's.</summary>
        public bool IsAttemptOpen => _isAttemptOpen;

        /// <summary>Whether the person on this device has a running attempt (both modes).</summary>
        public bool IsMyAttemptOpen
        {
            get
            {
                var open = false;
                IsMyAttemptOpenImpl(ref open);
                return open;
            }
        }

        /// <summary>Whether Max Records is reached (One Per Person: finished + running attempts).</summary>
        public bool IsFull => _isFull;

        /// <summary>Duration in seconds of the last completed attempt, 0 if none.</summary>
        public float LastDurationSeconds => _lastDuration;
        /// <summary>True once this copy has reported its shared state — its own at start, the room's for people joining later. Before that, readings are the editor values.</summary>
        public bool HasState { get { var v = false; HasStateImpl(ref v); return v; } }
        partial void HasStateImpl(ref bool value);

        /// <summary>The current round: 0 until the first StartNewRound(), back to 0 on Clear All. Attempts keep the round they began in.</summary>
        public int CurrentRound
        {
            get
            {
                var round = 0;
                CurrentRoundImpl(ref round);
                return round;
            }
        }

        /// <summary>Seconds since the running attempt began (One Per Person: this person's own); 0 when none.</summary>
        public float OpenAttemptSeconds
        {
            get
            {
                var seconds = 0f;
                OpenAttemptSecondsImpl(ref seconds);
                return seconds;
            }
        }

        /// <summary>Duration of the COMPLETED attempt at index (0 = oldest), 0 when out of range or aborted (see GetElapsed).</summary>
        public float GetDuration(int index)
        {
            var seconds = 0f;
            GetDurationImpl(index, ref seconds);
            return seconds;
        }

        /// <summary>
        /// Seconds from Begin to the end of the finished attempt at index — completed OR aborted (an aborted one: until
        /// the abort; one that was open when the session was saved: until the save). 0 when out of range.
        /// </summary>
        public float GetElapsed(int index)
        {
            var seconds = 0f;
            GetElapsedImpl(index, ref seconds);
            return seconds;
        }

        /// <summary>"completed", "aborted" or "" when out of range.</summary>
        public string GetStatus(int index)
        {
            var status = "";
            GetStatusImpl(index, ref status);
            return status;
        }

        /// <summary>Display name of the person of the finished attempt at index — resolved live, never stored.</summary>
        public string GetParticipantName(int index)
        {
            var name = "";
            GetParticipantNameImpl(index, ref name);
            return name;
        }

        /// <summary>Number of marks of the finished attempt at index (0 when out of range).</summary>
        public int GetMarkCount(int index)
        {
            var count = 0;
            GetMarkCountImpl(index, null, ref count);
            return count;
        }

        /// <summary>Number of marks with this name on the finished attempt at index — e.g. how often "wrong_part" happened.</summary>
        public int GetMarkCount(int index, string markName)
        {
            var count = 0;
            GetMarkCountImpl(index, markName ?? "", ref count);
            return count;
        }

        /// <summary>Name of mark number mark (0 = first) of the finished attempt at index, "" when out of range.</summary>
        public string GetMarkName(int index, int mark)
        {
            var markName = "";
            GetMarkNameImpl(index, mark, ref markName);
            return markName;
        }

        /// <summary>Seconds after Begin at which mark number mark of the finished attempt at index was set, 0 when out of range.</summary>
        public float GetMarkSeconds(int index, int mark)
        {
            var seconds = 0f;
            GetMarkSecondsImpl(index, mark, ref seconds);
            return seconds;
        }

        /// <summary>Seconds after Begin of the FIRST mark with this name on the finished attempt at index, 0 when it has none.</summary>
        public float GetMarkSeconds(int index, string markName)
        {
            var seconds = 0f;
            GetFirstMarkSecondsImpl(index, markName ?? "", ref seconds);
            return seconds;
        }

        /// <summary>
        /// Number of the finished attempt at index: 1 for the first attempt after Clear All (or since the store exists),
        /// counting on — it stays when older records are deleted. 0 when out of range.
        /// </summary>
        public int GetAttemptNumber(int index)
        {
            var number = 0;
            GetAttemptNumberImpl(index, ref number);
            return number;
        }

        /// <summary>A measured value of the finished attempt at index, 0 when the key was never set.</summary>
        public float GetValue(int index, string key)
        {
            var value = 0f;
            GetValueImpl(index, key ?? "", ref value);
            return value;
        }

        /// <summary>A text of the finished attempt at index, "" when the key was never set.</summary>
        public string GetText(int index, string key)
        {
            var text = "";
            GetTextImpl(index, key ?? "", ref text);
            return text;
        }

        /// <summary>
        /// Reads one number from the finished attempts (see RecordQuery): e.g. the best score, my last time, how many
        /// rounds I completed. False with a reason in error when there is nothing to read (Last / Average / Min / Max
        /// without a matching attempt — unless the query's Use Empty Value is on) or the query needs a Key it lacks.
        /// </summary>
        public bool TryGetAggregate(RecordQuery query, out float value, out string error)
        {
            value = 0f;
            error = "not available";
            var ok = false;
            TryGetAggregateImpl(query, ref value, ref error, ref ok);
            return ok;
        }

        /// <summary>The whole store as JSON: the saved state's layout with "v" and "names" in front (see the README, Appendix A).</summary>
        public string ExportJson()
        {
            var json = "";
            ExportJsonImpl(ref json);
            return json;
        }

        /// <summary>
        /// Starts an attempt for THIS person. Denied (On Begin Denied) when an attempt is running (One Per Person: this
        /// person's own), the store is full, or the badge is missing.
        /// </summary>
        [ActsFor(SdkReach.ThisPerson)]
        public void Begin() => BeginImpl();

        /// <summary>Puts a named mark with the current time on the open attempt (lap, step done, "wrong_part"). Marks of the same name add up.</summary>
        [ActsFor(SdkReach.ThisPerson), StepCall("MarkOnce(name)")]
        public void Mark(string markName) => MarkImpl(markName ?? "");

        /// <summary>
        /// Puts a named mark on the open attempt only if it has no mark of this name yet ("press" done) — checked in the
        /// same shared write, so calls from several devices land once. A repeated call does nothing and is no denial;
        /// a call without a running attempt or without the Required Badge does nothing either, without On Change Denied.
        /// </summary>
        [ActsFor(SdkReach.ThisPerson), SetCall]
        public void MarkOnce(string markName) => MarkOnceImpl(markName ?? "");

        /// <summary>Stores a measured value on the open attempt; the same key overwrites.</summary>
        public void SetValue(string key, float value) => SetValueImpl(key ?? "", value);

        /// <summary>Adds to a measured value of the open attempt (starts at 0) — error counters.</summary>
        public void AddValue(string key, float amount) => AddValueImpl(key ?? "", amount);

        /// <summary>Stores a text on the open attempt; the same key overwrites.</summary>
        public void SetText(string key, string text) => SetTextImpl(key ?? "", text ?? "");

        /// <summary>Stores a Synced Value's current value on the open attempt (key = the Synced Value's object name).</summary>
        [ActsFor(SdkReach.ThisPerson), SetCall]
        public void RecordValue(SyncedValue value)
        {
            if (value != null) SetValueImpl(value.name, value.Value);
        }

        /// <summary>
        /// Stores a Synced Selector's selected option (0 = first, -1 = none) on the running attempt (key = the
        /// selector's object name) — for per-person inputs use a selector with Networked off.
        /// </summary>
        [ActsFor(SdkReach.ThisPerson), SetCall]
        public void RecordValue(SyncedSelector selector)
        {
            if (selector != null) SetValueImpl(selector.name, selector.SelectedIndex);
        }

        /// <summary>
        /// Stores this person's own value of a Group Value (Mine) on the running attempt (key = the Group Value's object
        /// name) — with One Per Person exactly the caller's own.
        /// </summary>
        [ActsFor(SdkReach.ThisPerson), SetCall]
        public void RecordValue(GroupValue value)
        {
            if (value != null) SetValueImpl(value.name, value.Mine);
        }

        /// <summary>Ends the open attempt as completed; its duration becomes the last duration.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void Complete() => CompleteImpl();

        /// <summary>
        /// Ends the open attempt as aborted (kept as a record: GetDuration stays 0, GetElapsed has the time until the
        /// abort; its marks and values stay). One Per Person: the caller's own attempt only — Abort All for everyone's.
        /// </summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void Abort() => AbortImpl();

        /// <summary>Ends every running attempt as aborted — everyone's, open to everyone. In One At A Time the same as Abort().</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void AbortAll() => AbortAllImpl();

        /// <summary>
        /// Ends every running attempt as completed — everyone's, open to everyone (a time-out): Record At Complete and
        /// Computed At Complete run as for Complete(). Each person's device completes their own attempt, the host
        /// completes what is still open a moment later. Quiet on devices without an attempt (no On Change Denied).
        /// </summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void CompleteAll() => CompleteAllImpl();

        /// <summary>Removes the oldest finished attempt (frees a place when full).</summary>
        [ActsFor(SdkReach.Everyone), StepCall("On Clicked only — every device would delete one")]
        public void DeleteOldest() => DeleteOldestImpl();

        /// <summary>Removes every record and aborts the running attempts — for everyone (also done by a Reset Area).</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ClearAll() => ClearAllImpl();
        /// <summary>Back to the start state — what a Reset Area does to this component. The start state is written for everyone; Keep On Reset does not apply to a direct call. Same as ClearAll.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();
        partial void ResetToStartImpl();

        /// <summary>
        /// Starts a new round for everyone: attempts begun from now on are stamped with it (a Record Table with Rounds =
        /// Current shows only them). Running attempts keep their round. Call it from a moment (a button press), never from
        /// a state event — it steps on every device and again for people joining later.
        /// </summary>
        [ActsFor(SdkReach.Everyone), StepCall("On Clicked only")]
        public void StartNewRound() => StartNewRoundImpl();

        partial void BeginImpl();
        partial void MarkImpl(string markName);
        partial void MarkOnceImpl(string markName);
        partial void SetValueImpl(string key, float value);
        partial void AddValueImpl(string key, float amount);
        partial void SetTextImpl(string key, string text);
        partial void CompleteImpl();
        partial void AbortImpl();
        partial void AbortAllImpl();
        partial void CompleteAllImpl();
        partial void DeleteOldestImpl();
        partial void ClearAllImpl();
        partial void StartNewRoundImpl();

        // Classic partial hooks only (no C# 9 extended partials — the SDK-only build has no implementation)
        partial void OpenAttemptSecondsImpl(ref float seconds);
        partial void IsMyAttemptOpenImpl(ref bool open);
        partial void CurrentRoundImpl(ref int round);
        partial void GetDurationImpl(int index, ref float seconds);
        partial void GetElapsedImpl(int index, ref float seconds);
        partial void GetStatusImpl(int index, ref string status);
        partial void GetParticipantNameImpl(int index, ref string name);
        partial void GetMarkCountImpl(int index, string markName, ref int count);
        partial void GetMarkNameImpl(int index, int mark, ref string markName);
        partial void GetMarkSecondsImpl(int index, int mark, ref float seconds);
        partial void GetFirstMarkSecondsImpl(int index, string markName, ref float seconds);
        partial void GetAttemptNumberImpl(int index, ref int number);
        partial void GetValueImpl(int index, string key, ref float value);
        partial void GetTextImpl(int index, string key, ref string text);
        partial void ExportJsonImpl(ref string json);
        partial void TryGetAggregateImpl(RecordQuery query, ref float value, ref string error, ref bool ok);
        partial void ComputedChangedImpl();

        protected override void OnValidate()
        {
            base.OnValidate();
            maxRecords = Mathf.Clamp(maxRecords, 1, 100);
            schemaVersion = Mathf.Max(1, schemaVersion);
            ComputedChangedImpl();
        }
    }
}
