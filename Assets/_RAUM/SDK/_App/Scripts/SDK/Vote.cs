using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>When a Vote closes by itself. Stored as the number — never renumber.</summary>
    public enum VoteCloseWhen
    {
        /// <summary>Only Close() closes it.</summary>
        Manual = 0,

        /// <summary>Closes by itself once Required Votes votes are in.</summary>
        RequiredVotes = 1,

        /// <summary>Closes by itself once everyone present (with a Badge: every present holder) has voted.</summary>
        EveryonePresent = 2,
    }

    /// <summary>One choice of a Vote: its name and the events of its count.</summary>
    [System.Serializable]
    public class VoteOption
    {
        [Tooltip("The name on the sign. The number of the option (0, 1, 2 … in this order) is what VoteFor(n) takes.")]
        public string name = "";

        [Header(SdkHeaders.SharedState)]
        [Tooltip("How many people chose this option — on every change and once at start. 0 while the vote is Secret " +
                 "and open.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnCountChanged = new UnityEvent<int>();

        [Tooltip("This option leads alone (the most votes, no tie). Also once at start if so. Never while Secret and open.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnLeading = new UnityEvent();

        [Tooltip("This option does not lead alone: a tie, another option leads, or no votes yet. Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnNotLeading = new UnityEvent();
    }

    /// <summary>
    /// One vote per person, the result for everyone: a poll, a decision, "everyone ready?", or a quiz each person
    /// answers alone instead of the first presser deciding for all. Each person votes for one option (Vote For from a
    /// networked button acts for the presser), everyone sees the count per option, the total and which option leads;
    /// the vote closes by hand or by itself. Its events are state: people joining later get the counts and the closed
    /// state, nothing fires twice.
    /// </summary>
    [SdkComponent(SdkReach.ThisPerson, SdkRole.Store, SdkPersist.Saved, Group = "Logic & Values", Order = 3,
        Description = "One vote per person, the result for everyone: polls, decisions, a quiz each person answers.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Logic & Values/Vote")]
    public partial class Vote : SyncedBehaviour
    {
        [Tooltip("The choices, in order: VoteFor(0) is the first. Two or more.")]
        public VoteOption[] options = { new VoteOption { name = "Yes" }, new VoteOption { name = "No" } };

        [Tooltip("A person may change their vote while the vote is open. Off: the first vote counts, later ones are ignored.")]
        public bool changeVote = true;

        [Tooltip("Manual: only Close() closes. Required Votes: closes by itself once that many votes are in. Everyone " +
                 "Present: closes by itself once everyone present (with a Badge: every present holder) has voted.")]
        public VoteCloseWhen closeWhen = VoteCloseWhen.Manual;

        [Tooltip("Required Votes: how many votes close the vote.")]
        [Min(1)]
        public int requiredVotes = 1;

        [Tooltip("Optional: only holders of this Player Badge may vote and count (a jury, the players). Empty = everyone.")]
        public PlayerBadge badge;

        [Tooltip("The counts stay hidden (0, nobody leads) until the vote is closed — a secret ballot, a quiz. The total " +
                 "and each person's own vote are always known.")]
        public bool secret;

        [Tooltip("Quiz: the number of the correct option; -1 = no quiz. Once the vote is closed, each person gets On My " +
                 "Vote Correct or On My Vote Wrong and everyone On Correct Count Changed.")]
        public int correctOption = -1;

        [Tooltip("On: a person's vote stays in the result after they leave (a poll). Off: it drops out while they are " +
                 "away; back with the same account, it counts again.")]
        public bool keepWhenLeft = true;

        [Tooltip("With Keep When Left: the votes and the closed state go into the workspace's saved state; the next " +
                 "session starts with them. Without Keep When Left it does nothing.")]
        public bool saveWithSession;

        [Header(SdkHeaders.ThisDevice + " — this person's own vote")]
        [Tooltip("This person's vote (the option number, -1 = none), on every change and once at start.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent<int> OnMyVoteChanged = new UnityEvent<int>();

        [Tooltip("Quiz: this person chose the Correct Option — once the vote is closed (also for people joining later). " +
                 "Before that and without a quiz: On My Vote Undecided.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnMyVoteCorrect = new UnityEvent();

        [Tooltip("Quiz: this person chose another option, or none — once the vote is closed.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnMyVoteWrong = new UnityEvent();

        [Tooltip("Not judged: the vote is open, or there is no quiz (Correct Option -1). Once at start if so, and after " +
                 "Reset Votes.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnMyVoteUndecided = new UnityEvent();

        [Header(SdkHeaders.SharedState)]
        [Tooltip("How many people have voted (turnout) — on every change and once at start. Known while Secret too.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnTotalVotesChanged = new UnityEvent<int>();

        [Tooltip("The option that leads alone (its number); -1 = a tie or no votes. Once the vote is closed, the winner. " +
                 "-1 while Secret and open.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnLeaderChanged = new UnityEvent<int>();

        [Tooltip("The vote takes votes. Once at start if so, and after Reset Votes.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnVoteOpen = new UnityEvent();

        [Tooltip("The vote is closed: the counts are final (and shown, with Secret). Once at start if so, and for people " +
                 "joining later.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnVoteClosed = new UnityEvent();

        [Tooltip("Quiz: how many people chose the Correct Option — on every change and once at start. 0 while Secret and open.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnCorrectCountChanged = new UnityEvent<int>();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private int _myVote = -1;
        private int _total;
        private int _leader = -1;
        private int _correctCount;
        private bool _closedState;
        private int[] _counts;
#pragma warning restore CS0649

        /// <summary>This person's vote: the option number, -1 = none.</summary>
        public int MyVote { get { RefreshImpl(); return _myVote; } }

        /// <summary>Whether this person has voted (in the current round).</summary>
        public bool HasVoted { get { RefreshImpl(); return _myVote >= 0; } }

        /// <summary>How many people have voted.</summary>
        public int TotalVotes { get { RefreshImpl(); return _total; } }

        /// <summary>The option that leads alone; -1 = a tie, no votes, or hidden (Secret and open).</summary>
        public int Leader { get { RefreshImpl(); return _leader; } }

        /// <summary>The vote is closed.</summary>
        public bool IsClosed { get { RefreshImpl(); return _closedState; } }

        /// <summary>Quiz: how many people chose the Correct Option (0 while Secret and open, or without a quiz).</summary>
        public int CorrectCount { get { RefreshImpl(); return _correctCount; } }

        /// <summary>Quiz: this person chose the Correct Option and the vote is closed.</summary>
        public bool IsMyVoteCorrect { get { RefreshImpl(); return _closedState && correctOption >= 0 && _myVote >= 0 && _myVote == correctOption; } }

        /// <summary>The number of options.</summary>
        public int OptionCount => options != null ? options.Length : 0;

        /// <summary>Votes for one option (0 while Secret and open, 0 for an unknown option).</summary>
        public int CountOf(int option)
        {
            RefreshImpl();
            return _counts != null && option >= 0 && option < _counts.Length ? _counts[option] : 0;
        }

        /// <summary>True once this copy has reported its shared state — its own at start, the room's for people joining later. Before that, readings are the editor values.</summary>
        public bool HasState { get { var v = false; HasStateImpl(ref v); return v; } }
        partial void HasStateImpl(ref bool value);

        /// <summary>This person votes for option number n (0 = the first). Acts for the person whose device runs it (from a networked button: the person who pressed). Nothing while the vote is closed, after this person voted with Change Vote off, without the Badge, or for an unknown option. Safe from On Clicked and 'On Local …' events; from a shared state event every present person would vote.</summary>
        [ActsFor(SdkReach.ThisPerson), SetCall]
        public void VoteFor(int option) => VoteForImpl(option);

        /// <summary>This person's vote is withdrawn (no longer counted) while the vote is open. Acts for that person.</summary>
        [ActsFor(SdkReach.ThisPerson), SetCall]
        public void WithdrawMyVote() => WithdrawMyVoteImpl();

        /// <summary>Closes the vote for everyone: the counts are final, Vote For does nothing. Safe from On Clicked, 'On Local …' events and moments; from a shared state event a late joiner would close it again (harmless once closed).</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void Close() => CloseImpl();

        /// <summary>Clears every vote and opens the vote again — a new round, for everyone. Safe from On Clicked, 'On Local …' events and a Reset Area; never from a shared state event.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetVotes() => ResetVotesImpl();

        /// <summary>Back to the start state — what a Reset Area does to this component. The start state is written for everyone; Keep On Reset does not apply to a direct call. Same as ResetVotes.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();

        partial void VoteForImpl(int option);
        partial void WithdrawMyVoteImpl();
        partial void CloseImpl();
        partial void ResetVotesImpl();
        partial void ResetToStartImpl();
        partial void RefreshImpl();

        protected override void OnValidate()
        {
            base.OnValidate();
            if (requiredVotes < 1) requiredVotes = 1;
            if (correctOption < -1) correctOption = -1;
        }
    }
}
