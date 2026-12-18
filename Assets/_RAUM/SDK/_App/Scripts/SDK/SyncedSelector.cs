using System;
using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>One choice of a SyncedSelector.</summary>
    [Serializable]
    public class SelectorOption
    {
        [Tooltip("Name for your own overview (not shown in RAUM).")]
        public string label;

        [Tooltip("Optional. Pressing this button selects the option. Use an Interactive Button in Button mode.")]
        public InteractiveButton button;

        [Tooltip("Active while this option is selected, inactive otherwise — for everyone, including people who join " +
                 "later. An object listed in several options stays active while any of them is selected.")]
        public GameObject[] activeWhenSelected = new GameObject[0];

        [Tooltip("SelectRandom may pick this option. Off = only reachable by Select, its button, Next/Previous.")]
        public bool includeInRandom = true;

        [Tooltip("Fires when this option becomes selected — also once at start and for people who join later.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnSelected = new UnityEvent();

        [Tooltip("Fires when this option stops being selected — also once at start for every option that is not selected.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnDeselected = new UnityEvent();
    }

    /// <summary>
    /// A group of options of which exactly one (or none) is selected — for everyone in the session, including people
    /// who join later. Typical: a row of buttons that each show their own panel, variant or material and hide the
    /// others. Replaces wiring every button to switch every other panel off.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Store, SdkPersist.Saved, Group = "Logic & Values", Order = 0,
        Description = "Choose one of several options: variants, panels, materials.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Logic & Values/Synced Selector")]
    public partial class SyncedSelector : SyncedBehaviour
    {
        [Tooltip("The choices. Order matters for Select(index), SelectNext and SelectPrevious.")]
        public SelectorOption[] options = new SelectorOption[0];

        [Tooltip("Option selected at session start, used until someone selects another. -1 = nothing selected.")]
        public int startSelection;

        [Tooltip("Pressing the button of the selected option again deselects it (nothing selected).")]
        public bool pressAgainToDeselect;

        [Tooltip("Synchronize with everyone in the session. Off = each person selects for themselves.")]
        public bool networked = true;

        [Tooltip("Keep the state, saved with the workspace; the next session starts from it. Off = every session " +
                 "starts from the editor values.")]
        public bool saveWithSession = true;

        [Tooltip("Seconds in which repeated SelectNext / SelectPrevious / SelectRandom calls on this device are ignored " +
                 "— e.g. many touch colliders fired by one hand movement. 0 = off. Does not coordinate between people.")]
        public float minInterval;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("Fires with the new index (-1 = nothing) whenever the selection changes, and once at start.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnSelectionChanged = new UnityEvent<int>();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private int _selected = -1;
#pragma warning restore CS0649

        /// <summary>Index of the selected option, -1 = nothing selected.</summary>
        public int SelectedIndex => _selected;
        /// <summary>True once this copy has reported its shared state — its own at start, the room's for people joining later. Before that, readings are the editor values.</summary>
        public bool HasState { get { var v = false; HasStateImpl(ref v); return v; } }
        partial void HasStateImpl(ref bool value);

        /// <summary>Selects the option with this index for everyone. -1 deselects.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void Select(int index) => SelectImpl(index);

        /// <summary>Selects the next option (after the last: the first). Safe from any button's On Clicked; from a state event (On Toggle On/Off …) use Select(n) instead.</summary>
        [ActsFor(SdkReach.Everyone), StepCall("Select(n)")]
        public void SelectNext() => SelectStepImpl(1);

        /// <summary>Selects the previous option (before the first: the last). Safe from any button's On Clicked; from a state event (On Toggle On/Off …) use Select(n) instead.</summary>
        [ActsFor(SdkReach.Everyone), StepCall("Select(n)")]
        public void SelectPrevious() => SelectStepImpl(-1);

        /// <summary>
        /// Selects a random other option among those with Include In Random; the device that calls it rolls, everyone
        /// sees the result. Safe from any button's On Clicked; from a state event (On Toggle On/Off …) use Select(n) instead.
        /// </summary>
        [ActsFor(SdkReach.Everyone), StepCall("Select(n)")]
        public void SelectRandom() => SelectRandomImpl();

        /// <summary>Deselects everything for everyone.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void Deselect() => SelectImpl(-1);
        /// <summary>Back to the start state — what a Reset Area does to this component. The start state is written for everyone; Keep On Reset does not apply to a direct call. Back to Start Selection.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();
        partial void ResetToStartImpl();

        partial void SelectImpl(int index);
        partial void SelectStepImpl(int step);
        partial void SelectRandomImpl();

        protected override void OnValidate()
        {
            base.OnValidate();
            if (options != null) startSelection = Mathf.Clamp(startSelection, -1, Mathf.Max(-1, options.Length - 1));
        }
    }
}
