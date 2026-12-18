using System;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>What the rows of a Group Ranking are. Stored as the number — never renumber.</summary>
    public enum GroupRankingRows
    {
        /// <summary>One row per team (a Player Badge in Teams).</summary>
        Teams = 0,
        /// <summary>One row per counted person of the Group Value.</summary>
        Persons = 1,
    }

    /// <summary>How a Group Ranking turns its members' values into a team's number. Stored as the number — never renumber.</summary>
    public enum GroupRankingMeasure
    {
        /// <summary>The sum of the members' values.</summary>
        Sum = 0,
        /// <summary>The average of the members' values.</summary>
        Average = 1,
        /// <summary>The highest value of a member.</summary>
        Max = 2,
        /// <summary>The lowest value of a member.</summary>
        Min = 3,
        /// <summary>How many members count.</summary>
        Count = 4,
        /// <summary>How many members are at the Group Value's Count Threshold or above.</summary>
        CountAtThreshold = 5,
    }

    /// <summary>The order of a Group Ranking's team rows. Stored as the number — never renumber.</summary>
    public enum GroupRankingOrder
    {
        /// <summary>A ranking: the best row on top.</summary>
        BestFirst = 0,
        /// <summary>Side by side in the order of Teams (places are still computed).</summary>
        TeamOrder = 1,
    }

    /// <summary>One team of a Group Ranking: a Player Badge and its own events.</summary>
    [Serializable]
    public class GroupRankingTeam
    {
        [Tooltip("The Player Badge of this team. Its holders are the team's members — now, while they hold it.")]
        public PlayerBadge badge;

        [Tooltip("The team's name on the board. Empty = the badge's object name.")]
        public string label = "";

        [Tooltip("The team's number (see Team Value), on change and once at start.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnValueChanged = new UnityEvent<float>();

        [Tooltip("How many counted people are in the team, on change and once at start.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnMembersChanged = new UnityEvent<int>();

        [Tooltip("This team leads alone (place 1, no tie). Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnLeading = new UnityEvent();

        [Tooltip("This team does not lead alone (any more). Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnNotLeading = new UnityEvent();
    }

    /// <summary>
    /// Compares the people of a Group Value: by team (Player Badges) or person by person — who leads, a tie, a
    /// scoreboard or a top list, the same for everyone. Nothing is stored; people joining later see the same ranking.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Derived, SdkPersist.Follows, Group = "Logic & Values", Order = 3,
        Description = "Teams or people of a Group Value compared: who leads, a tie, a scoreboard or a top 5 — the same for everyone.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Logic & Values/Group Ranking")]
    public partial class GroupRanking : MonoBehaviour
    {
        [Tooltip("The Group Value whose per-person numbers are compared.")]
        public GroupValue groupValue;

        [Tooltip("Teams: one row per team below. Persons: one row per counted person.")]
        public GroupRankingRows rows = GroupRankingRows.Teams;

        [Tooltip("Teams: the Player Badges of the teams (best: one badge Group, e.g. \"team\"). Team number = position " +
                 "1, 2 …; at most 8 are read.")]
        public GroupRankingTeam[] teams = { new GroupRankingTeam(), new GroupRankingTeam() };

        [Tooltip("Teams: a team's number — the sum of its members' values, their average, the best, the lowest, how " +
                 "many, or how many are at the Group Value's Count Threshold.")]
        public GroupRankingMeasure teamValue = GroupRankingMeasure.Sum;

        [Tooltip("Teams: a person who left stays in the team they last held, with their value. Needs Keep When Left " +
                 "on the Group Value (that keeps the value; this keeps the team). Off (default): the points of a " +
                 "leaver leave the team.")]
        public bool keepWhenLeft;

        [Tooltip("The lowest value ranks first (fewest errors). Top Value is then the lowest.")]
        public bool lowestFirst;

        [Tooltip("Teams: Best First = a ranking; Team Order = side by side in the order of Teams (places are still " +
                 "computed).")]
        public GroupRankingOrder order = GroupRankingOrder.BestFirst;

        [Tooltip("Teams: a team without counted members has no row.")]
        public bool hideEmpty = true;

        [Tooltip("A row whose value is 0 is not shown and cannot lead (a top list without zeros).")]
        public bool hideZero;

        [Tooltip("Rows on the board (1–100). Places, leader and tie are computed over all rows.")]
        [Range(1, 100)]
        public int maxRows = 5;

        [Tooltip("The text of one row: {place}, {name}, {value}, {members} (Teams only; empty for Persons).")]
        public string rowFormat = "{place} {name}  {value}";

        [Tooltip("How {value} is written: 0 = whole number, 0.0 = one decimal, 0.00 = two.")]
        public string valueFormat = "0";

        [Tooltip("{place}: the text per place (element 0 = place 1). Beyond the list: \"4.\", \"5.\" … Medals go here.")]
        public string[] placeTexts = { "1.", "2.", "3." };

        [Tooltip("Persons, {name}: You Only (\"You\" on your own row, Empty Cell on the others — no names on a public " +
                 "sign) or Names (the name while the person is in the session). Names are personal data: show them " +
                 "only where the people at the station agree (Role Visibility / Badge Visibility on the sign).")]
        public RecordTablePerson person = RecordTablePerson.YouOnly;

        [Tooltip("Persons, You Only: the name on your own row.")]
        public string youText = "You";

        [Tooltip("Persons, You Only: the name on the other people's rows.")]
        public string emptyCell = "-";

        [Tooltip("The text while no row is shown, e.g. \"No points yet\". Empty = an empty text.")]
        public string noRowsText = "";

        [Header(SdkHeaders.SharedState)]
        [Tooltip("Teams: the number of the team that leads alone. Persons: 1 while one person leads alone. 0 = no " +
                 "leader (a tie or nothing ranked).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnLeaderChanged = new UnityEvent<int>();

        [Tooltip("At least two rows share place 1. Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnTie = new UnityEvent();

        [Tooltip("No tie at place 1 (any more). Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnNoTie = new UnityEvent();

        [Tooltip("The value at place 1 (with Lowest First: the lowest), 0 while nothing is ranked.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnTopValueChanged = new UnityEvent<float>();

        [Tooltip("The whole board (one line per row), whenever it changes, and once at start. Wire it to " +
                 "TextMeshPro/Text → text (Dynamic string). \"You\" rows differ per person.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<string> OnTextChanged = new UnityEvent<string>();

        [Tooltip("Number of rows shown — on change, and once at start (e.g. hide the board at 0).")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnRowCountChanged = new UnityEvent<int>();

        [Tooltip("Optional: one event per row (element 0 = the top row) with that row's text, \"\" when the row is empty " +
                 "— for a board with one TextMeshPro per line.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<string>[] OnRowTextChanged = new UnityEvent<string>[0];

        [Header(SdkHeaders.ThisDevice + " — this person's place and team")]
        [Tooltip("This person's place (Teams: the place of their team), 0 = not ranked.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent<int> OnMyPlaceChanged = new UnityEvent<int>();

        [Tooltip("The number of the first team whose badge this person holds, 0 = none.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent<int> OnMyTeamChanged = new UnityEvent<int>();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private int _leader;
        private bool _tie;
        private float _top;
        private int _rowCount;
        private int _rankedCount;
        private string _text;
        private int _myPlace;
        private int _myTeam;
#pragma warning restore CS0649

        /// <summary>Teams: the number of the team that leads alone; Persons: 1 while one person leads alone; 0 = no leader.</summary>
        public int LeaderNumber { get { RefreshImpl(); return _leader; } }

        /// <summary>Whether at least two rows share place 1.</summary>
        public bool IsTie { get { RefreshImpl(); return _tie; } }

        /// <summary>The value at place 1 (with Lowest First: the lowest); 0 while nothing is ranked.</summary>
        public float TopValue { get { RefreshImpl(); return _top; } }

        /// <summary>Number of rows shown on the board (at most Max Rows).</summary>
        public int RowCount { get { RefreshImpl(); return _rowCount; } }

        /// <summary>Number of rows in the ranking — not capped by Max Rows.</summary>
        public int RankedCount { get { RefreshImpl(); return _rankedCount; } }

        /// <summary>Number of teams read (at most 8).</summary>
        public int TeamCount => teams == null ? 0 : Mathf.Min(teams.Length, 8);

        /// <summary>The board text shown now (one line per row).</summary>
        public string Text { get { RefreshImpl(); return _text ?? ""; } }

        /// <summary>This person's place (Teams: the place of their team); 0 = not ranked. This device only.</summary>
        public int MyPlace { get { RefreshImpl(); return _myPlace; } }

        /// <summary>The number of the first team whose badge this person holds; 0 = none. This device only.</summary>
        public int MyTeamNumber { get { RefreshImpl(); return _myTeam; } }
        /// <summary>True once this copy has reported its shared state — its own at start, the room's for people joining later. Before that, readings are the editor values.</summary>
        public bool HasState { get { var v = false; HasStateImpl(ref v); return v; } }
        partial void HasStateImpl(ref bool value);

        /// <summary>The number of team number (1, 2 …); 0 when there is no such team.</summary>
        public float GetTeamValue(int number)
        {
            var value = 0f;
            GetTeamValueImpl(number, ref value);
            return value;
        }

        /// <summary>How many counted people are in team number (1, 2 …); 0 when there is no such team.</summary>
        public int GetTeamMembers(int number)
        {
            var members = 0;
            GetTeamMembersImpl(number, ref members);
            return members;
        }

        /// <summary>The text of row number row (0 = top), "" when there is none.</summary>
        public string GetRowText(int row)
        {
            var text = "";
            GetRowTextImpl(row, ref text);
            return text;
        }

        partial void RefreshImpl();
        partial void GetTeamValueImpl(int number, ref float value);
        partial void GetTeamMembersImpl(int number, ref int members);
        partial void GetRowTextImpl(int row, ref string text);

        private void OnValidate()
        {
            maxRows = Mathf.Clamp(maxRows, 1, 100);
            teams ??= new GroupRankingTeam[0];
            for (var i = 0; i < teams.Length; i++)
                if (teams[i] == null) teams[i] = new GroupRankingTeam();
        }
    }
}
