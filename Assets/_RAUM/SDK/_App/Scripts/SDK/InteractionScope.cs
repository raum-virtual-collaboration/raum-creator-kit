using System;
using _App.Scripts.VR.Interaction;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>What a condition of an Interaction Scope reads. Stored as the number — never renumber.</summary>
    public enum ScopeConditionKind
    {
        /// <summary>An Event Gate is satisfied.</summary>
        EventGateSatisfied = 0,

        /// <summary>A Synced Selector has a given option selected.</summary>
        SelectorOption = 1,

        /// <summary>An Interactive Button (Toggle or Hold mode) is On.</summary>
        ButtonOn = 2,

        /// <summary>A Step Sequence is at a given step (Or Later: at it or beyond).</summary>
        SequenceAtStep = 3,

        /// <summary>A Step Sequence is completed.</summary>
        SequenceCompleted = 4
    }

    /// <summary>Whether a condition is meant to be the same for everyone. A label for the Check tab only.</summary>
    public enum ScopeConditionReach
    {
        /// <summary>The same for everyone: a networked button, a networked selector, a gate fed by shared events.</summary>
        Shared,

        /// <summary>May differ per person on purpose: e.g. a gate fed by On Grabbed or On Local Entered.</summary>
        ThisPerson
    }

    /// <summary>One condition of an Interaction Scope.</summary>
    [Serializable]
    public class ScopeCondition
    {
        [Tooltip("What decides: Event Gate Satisfied, Selector Option (a Synced Selector has this option selected), " +
                 "Button On (an Interactive Button in Toggle or Hold mode is On), Sequence At Step (a Step Sequence is " +
                 "at Step; Or Later: or beyond), or Sequence Completed (a Step Sequence is completed). Fill only the " +
                 "matching field below.")]
        public ScopeConditionKind kind = ScopeConditionKind.EventGateSatisfied;

        [Tooltip("Event Gate Satisfied: the gate.")]
        public EventGate eventGate;

        [Tooltip("Selector Option: the selector.")]
        public SyncedSelector selector;

        [Tooltip("Selector Option: the option that must be selected (first = 0).")]
        public int option;

        [Tooltip("Button On: the button (Toggle or Hold mode — a button in Button mode is never On).")]
        public InteractiveButton button;

        [Tooltip("Sequence At Step / Sequence Completed: the Step Sequence.")]
        public StepSequence sequence;

        [Tooltip("Sequence At Step: the step (n = n steps done, first = 0; the step count = completed).")]
        public int step;

        [Tooltip("Sequence At Step: also holds at every later step.")]
        public bool orLater;

        [Tooltip("Usable while the condition is NOT met — e.g. the controls lock once the gate is satisfied.")]
        public bool invert;

        [Tooltip("Shared (default): meant to be the same for everyone. This Person: may differ per person on purpose " +
                 "(a gate fed by On Grabbed or On Local Entered). Only a label: the Check tab warns when a Shared " +
                 "condition reads a source that runs on one device only.")]
        public ScopeConditionReach reach = ScopeConditionReach.Shared;
    }

    /// <summary>
    /// Decides who may USE the controls below this object — Interactive Buttons, Interactive Hinges, Grabbable Spawners
    /// — and when: usable only while every condition holds (a phase from an Event Gate, Synced Selector or toggle
    /// button), for the allowed roles, and for the holders (or non-holders) of Player Badges. It never hides anything:
    /// people who may not use the controls still see them move when others use them. Nested scopes all apply; a
    /// control's own Set Interactable / Set Locked applies on top. Decided on every device for its own person.
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Derived, SdkPersist.Follows, Group = "Interact", Order = 7,
        Description = "Who may use the controls below it, and when — without hiding them.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Interact/Interaction Scope")]
    public partial class InteractionScope : MonoBehaviour
    {
        [Tooltip("All must hold for the controls below to be usable — the phase of your content. Empty = no phase " +
                 "condition. A condition whose object is missing never holds.")]
        public ScopeCondition[] conditions = new ScopeCondition[0];

        [Header("This person")]
        [Tooltip("Roles that may use the controls below. Use the role presets, e.g. Presenter.")]
        public UserRoleFlags allowedRoles = UserRoleFlags.all;

        [Tooltip("Optional. Player Badges that decide who may use the controls — holding any one of them counts. " +
                 "Empty = badges do not matter.")]
        public PlayerBadge[] badges = new PlayerBadge[0];

        [Tooltip("Holders: only people with one of the badges may use the controls. Everyone Else: only people with " +
                 "none of them.")]
        public BadgeAudience usableFor = BadgeAudience.Holders;

        [Header("While in use")]
        [Tooltip("When the controls stop being usable while this person presses a button or holds a part below: end " +
                 "it (the press ends without a click, the object or door is let go). Off: what is running may finish; " +
                 "only new presses and grabs are blocked.")]
        public bool endWhenNotUsable = true;

        [Header(SdkHeaders.ThisPerson)]
        [Tooltip("Fires when the controls become usable for this person — also once at start if they are.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnUsable = new UnityEvent();

        [Tooltip("Fires when the controls stop being usable for this person — also once at start if they are not.")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent OnNotUsable = new UnityEvent();

        [Tooltip("true / false at the same moments as On Usable / On Not Usable — e.g. → Animator Set Bool of a " +
                 "ready light (Dynamic bool).")]
        [RunsOn(SdkReach.ThisDevice, SdkKind.State)]
        public UnityEvent<bool> OnUsableChanged = new UnityEvent<bool>();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private bool _usable = true;
#pragma warning restore CS0649

        /// <summary>Whether the controls below are usable for the person on this device (all conditions hold).</summary>
        public bool IsUsable => _usable;

        private void OnValidate()
        {
            if (conditions == null) return;
            foreach (var condition in conditions)
            {
                if (condition != null && condition.option < 0) condition.option = 0;
                if (condition != null && condition.sequence != null)
                    condition.step = Mathf.Clamp(condition.step, 0, condition.sequence.StepCount);
            }
        }
    }
}
