using System;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>What one column of a Record Table shows.</summary>
    public enum RecordTableColumnKind
    {
        /// <summary>The row's place in the table: 1, 2, 3 … (a ranking with Fastest First / Highest Value First).</summary>
        Place,
        /// <summary>The attempt's number: 1 for the first attempt after Clear All, counting on.</summary>
        Attempt,
        /// <summary>The person: "You" on your own rows (or names, see Person).</summary>
        Person,
        /// <summary>Time from Begin to Complete; empty for an aborted attempt.</summary>
        Duration,
        /// <summary>Time from Begin to the end — completed or aborted.</summary>
        Elapsed,
        /// <summary>Time of the first mark named Key (seconds after Begin); empty when the attempt has none.</summary>
        MarkTime,
        /// <summary>How many marks named Key (Key empty: all marks).</summary>
        MarkCount,
        /// <summary>A measured value with this Key (Record At Complete: the Synced Value's object name); empty when never set.</summary>
        Value,
        /// <summary>A text with this Key; empty when never set.</summary>
        Text,
        /// <summary>Completed Text or Aborted Text.</summary>
        Status,
        /// <summary>The round the attempt began in (Start New Round on the Record Store).</summary>
        Round
    }

    /// <summary>Which rows come first in a Record Table.</summary>
    public enum RecordTableSort
    {
        /// <summary>The latest finished attempt on top.</summary>
        NewestFirst,
        /// <summary>The first finished attempt on top.</summary>
        OldestFirst,
        /// <summary>Shortest completed duration on top; aborted attempts after them, newest first.</summary>
        FastestFirst,
        /// <summary>Highest value of Sort Key on top; attempts without it after them, newest first.</summary>
        HighestValueFirst,
        /// <summary>Lowest value of Sort Key on top (fewest errors); attempts without it after them, newest first.</summary>
        LowestValueFirst
    }

    /// <summary>What a Record Table's Person column shows.</summary>
    public enum RecordTablePerson
    {
        /// <summary>"You" on this person's own rows, Empty Cell on the others — no names.</summary>
        YouOnly,
        /// <summary>The person's name while they are in the session, otherwise the Participant label + four characters of their key.</summary>
        Names
    }

    /// <summary>Which finished attempts a Record Table lists.</summary>
    public enum RecordTableRows
    {
        /// <summary>Every finished attempt (default).</summary>
        All = 0,
        /// <summary>Only the attempts of the person looking at the table — each person sees their own.</summary>
        Mine = 1,
        /// <summary>One row per person: their best attempt by Sort (saved records from earlier sessions rank one by one).</summary>
        BestPerPerson = 2,
    }

    /// <summary>Which rounds a Record Table (or a record query) lists.</summary>
    public enum RecordTableRounds
    {
        /// <summary>Every round (default).</summary>
        All = 0,
        /// <summary>Only attempts begun in the store's current round (Start New Round).</summary>
        Current = 1,
    }

    /// <summary>One column of a Record Table.</summary>
    [Serializable]
    public class RecordTableColumn
    {
        [Tooltip("What the column shows: Place (1, 2, 3 in the table), Attempt number, Person, Duration (completed only), " +
                 "Elapsed (also aborted), Mark Time / Mark Count (mark named Key), Value / Text (Key), Status, Round.")]
        public RecordTableColumnKind show = RecordTableColumnKind.Duration;

        [Tooltip("Mark Time, Mark Count: the mark name (as in Mark / Mark Once). Value: the value key (Record At Complete: " +
                 "the Synced Value's object name). Text: the text key. Ignored by the other columns.")]
        public string key = "";

        [Tooltip("Optional column title. When any column has one, the table text starts with a title line.")]
        public string header = "";

        [Tooltip("Number format for Value and Mark Count: 0 = whole number, 0.0 = one decimal, 0.00 = two. Empty = 0. " +
                 "Times use the table's Time Format.")]
        public string format = "";

        [Tooltip("0 = right after the previous column (Separator). 1–100 = start the column at this percent of the text's " +
                 "width (TextMeshPro <pos> tag) — straight columns in one TextMeshPro text.")]
        [Range(0f, 100f)]
        public float position;
    }

    /// <summary>
    /// Shows the finished attempts of a Record Store as a table — attempt number, person, duration, a mark's time, a
    /// measured value, completed or aborted — the same records for everyone and for people joining later. Wire On Text
    /// Changed to the text of a TextMeshPro (pick "text" under Dynamic string), or one row event per line of your sign.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Output, SdkPersist.Follows, Group = "Stations", Order = 1,
        Description = "A Record Store's finished attempts as a table: last rounds or best times.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Stations/Record Table")]
    public partial class RecordTable : MonoBehaviour
    {
        [Tooltip("The Record Store whose finished attempts are shown.")]
        public RecordStore recordStore;

        [Tooltip("The columns from left to right.")]
        public RecordTableColumn[] columns =
        {
            new RecordTableColumn { show = RecordTableColumnKind.Attempt },
            new RecordTableColumn { show = RecordTableColumnKind.Duration }
        };

        [Tooltip("Newest First (history), Oldest First, Fastest First (best time on top), Highest / Lowest Value First " +
                 "(by Sort Key).")]
        public RecordTableSort sort = RecordTableSort.NewestFirst;

        [Tooltip("Highest / Lowest Value First: the value key to sort by (e.g. score, errors).")]
        public string sortKey = "";

        [Tooltip("Show only completed attempts — aborted ones are left out (a leaderboard).")]
        public bool completedOnly;

        [Tooltip("All: every finished attempt. Mine: only the attempts of the person looking at the table (each person " +
                 "sees their own; Max Rows counts their rows). Best Per Person: one row per person, their best by " +
                 "Sort (Fastest First, Highest / Lowest Value First). Works with both Record Store modes.")]
        public RecordTableRows rows = RecordTableRows.All;

        [Tooltip("All rounds, or Current: only attempts begun in the store's current round (Start New Round).")]
        public RecordTableRounds rounds = RecordTableRounds.All;

        [Tooltip("Text before each row of the person looking at the table, e.g. <b> or \"> \". Every Rows mode.")]
        public string mineRowPrefix = "";

        [Tooltip("Text after each row of the person looking at the table, e.g. </b>. Every Rows mode.")]
        public string mineRowSuffix = "";

        [Tooltip("Best Per Person: when your own row is cut off by Max Rows, add it as an extra last line with its real place.")]
        public bool showMyRowWhenCut;

        [Tooltip("At most this many rows (1–100); the rest is cut off after sorting.")]
        [Range(1, 100)]
        public int maxRows = 10;

        [Tooltip("How Duration, Elapsed and Mark Time are written: mm:ss, mm:ss.f, seconds, seconds with tenths, or h:mm:ss.")]
        public TimerDisplayFormat timeFormat = TimerDisplayFormat.MinutesSecondsTenths;

        [Tooltip("Person column: You Only (\"You\" on your own rows, nothing on the others — no names on a public sign) or " +
                 "Names (the name while the person is in the session). Names are personal data: show them only where " +
                 "the people at the station agree (Role Visibility / Badge Visibility on the sign).")]
        public RecordTablePerson person = RecordTablePerson.YouOnly;

        [Tooltip("Person column, You Only: the text on your own rows.")]
        public string youText = "You";

        [Tooltip("Between two columns (when a column's Position is 0).")]
        public string separator = "   ";

        [Tooltip("A cell without data: an aborted attempt's Duration, a mark that was never set, someone else's row in the " +
                 "Person column (You Only).")]
        public string emptyCell = "-";

        [Tooltip("Status column: a completed attempt.")]
        public string completedText = "done";

        [Tooltip("Status column: an aborted attempt.")]
        public string abortedText = "aborted";

        [Tooltip("The text while there is no row, e.g. \"No results yet\". Empty = an empty text (the title line stays).")]
        public string noRowsText = "";

        [Header(SdkHeaders.SharedState)]
        [Tooltip("The whole table (title line, then one line per row), whenever it changes, and once at start. Wire it to " +
                 "TextMeshPro/Text → text (Dynamic string). \"You\" rows differ per person.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<string> OnTextChanged = new UnityEvent<string>();

        [Tooltip("Number of rows shown — on change, and once at start (e.g. hide the sign at 0).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnRowCountChanged = new UnityEvent<int>();

        [Tooltip("Optional: one event per row (element 0 = the top row) with that row's text, \"\" when the row is empty " +
                 "— for a sign with one TextMeshPro per line.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<string>[] OnRowTextChanged = new UnityEvent<string>[0];

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private string _text;
        private int _rowCount;
#pragma warning restore CS0649

        /// <summary>The table text shown now (title line and rows).</summary>
        public string Text => _text ?? "";

        /// <summary>Number of rows shown now.</summary>
        public int RowCount => _rowCount;

        /// <summary>The text of row number row (0 = top), "" when there is none.</summary>
        public string GetRowText(int row)
        {
            var text = "";
            GetRowTextImpl(row, ref text);
            return text;
        }

        partial void GetRowTextImpl(int row, ref string text);

        private void OnValidate()
        {
            maxRows = Mathf.Clamp(maxRows, 1, 100);
        }
    }
}
