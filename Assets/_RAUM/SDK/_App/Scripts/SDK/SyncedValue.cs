using UnityEngine;
using UnityEngine.Events;

namespace Raum.Sdk
{
    /// <summary>
    /// One number that is the same for everyone — a score, a counter, a dimmer, a mood from 0 to 1, a progress value.
    /// Buttons change it (Set Value, Increment, Add), its events drive lights, Animator values, music levels and
    /// texts (Value Display). It is state: people joining later get the current value, and with Save With Session the
    /// next session starts from it. Not for values that change every frame while someone drags — that is an
    /// Interactive Hinge; wire its release to Set Value instead.
    /// With Networked off each person has their own value — for inputs that only the person sees (a self-assessment, a local counter).
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Store, SdkPersist.Saved, Group = "Logic & Values", Order = 1,
        Description = "One shared number: score, counter, dimmer, mood, progress.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Logic & Values/Synced Value")]
    public partial class SyncedValue : SyncedBehaviour
    {
        [Tooltip("Value at session start (and after Reset Value / a Reset Area).")]
        public float startValue = 0f;

        [Tooltip("Smallest allowed value. Set Value and Add are clamped to it.")]
        public float min = 0f;

        [Tooltip("Largest allowed value. Set Value and Add are clamped to it.")]
        public float max = 1f;

        [Tooltip("How much Increment / Decrement change the value.")]
        [Min(0f)]
        public float step = 1f;

        [Tooltip("Whole numbers only (counters, scores). Values are rounded.")]
        public bool integer;

        [Tooltip("Synchronize with everyone in the session. Off = each person has their own value (not saved, not shared).")]
        public bool networked = true;

        [Tooltip("Keep the value, saved with the workspace; the next session starts from it. Off = every session " +
                 "starts from Start Value.")]
        public bool saveWithSession = true;

        [Tooltip("Seconds over which a received change glides to the new value on this device (dimmers, mood). 0 = " +
                 "jump (counters). Only the events follow the glide; the shared value changes at once.")]
        [Min(0f)]
        public float smoothSeconds = 0f;

        [Header(SdkHeaders.SharedState)]
        [Tooltip("The value, on every change (and once at start). Wire to Animator Set Float, Music Speaker Group " +
                 "Set Level, Value Display …")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnValueChanged = new UnityEvent<float>();

        [Tooltip("The value mapped to 0 → 1 between Min and Max, on every change.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<float> OnNormalizedChanged = new UnityEvent<float>();

        [Tooltip("The value as a whole number (rounded), on every change — for Synced Selector Select, Animator Set Int.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent<int> OnIntegerChanged = new UnityEvent<int>();

        [Tooltip("The value reached Max. Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnReachedMax = new UnityEvent();

        [Tooltip("The value is below Max (again). Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnLeftMax = new UnityEvent();

        [Tooltip("The value reached Min. Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnReachedMin = new UnityEvent();

        [Tooltip("The value is above Min (again). Also once at start if so.")]
        [RunsOn(SdkReach.Everyone, SdkKind.State)]
        public UnityEvent OnLeftMin = new UnityEvent();

#pragma warning disable CS0649 // assigned by the internal part, unused in the SDK-only build
        private float _value;
        private bool _atMax;
        private bool _atMin;
#pragma warning restore CS0649

        /// <summary>The current value (same for everyone; on this device after the glide).</summary>
        public float Value => _value;

        /// <summary>The value mapped to 0 → 1 between Min and Max.</summary>
        public float Normalized => max > min ? Mathf.Clamp01((_value - min) / (max - min)) : 0f;

        /// <summary>Whether the value is at Max.</summary>
        public bool IsAtMax => _atMax;

        /// <summary>Whether the value is at Min.</summary>
        public bool IsAtMin => _atMin;
        /// <summary>True once this copy has reported its shared state — its own at start, the room's for people joining later. Before that, readings are the editor values.</summary>
        public bool HasState { get { var v = false; HasStateImpl(ref v); return v; } }
        partial void HasStateImpl(ref bool value);

        /// <summary>Sets the value for everyone (clamped to Min..Max). Fixed result — fine from a networked button.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void SetValue(float value) => SetValueImpl(value);

        /// <summary>Sets the value from 0 → 1 between Min and Max, for everyone. Fixed result.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void SetNormalized(float normalized) => SetValueImpl(Mathf.Lerp(min, max, Mathf.Clamp01(normalized)));

        /// <summary>Back to Start Value, for everyone. Fixed result.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetValue() => SetValueImpl(startValue);
        /// <summary>Back to the start state — what a Reset Area does to this component. The start state is written for everyone; Keep On Reset does not apply to a direct call. Same as ResetValue.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();
        partial void ResetToStartImpl();

        /// <summary>Adds an amount (negative to subtract), for everyone. Safe from any button's On Clicked; from a state event (On Toggle On/Off …) use Set Value instead.</summary>
        [ActsFor(SdkReach.Everyone), StepCall("Set Value(n)")]
        public void Add(float amount) => AddImpl(amount);

        /// <summary>Adds Step, for everyone. Safe from any button's On Clicked; from a state event (On Toggle On/Off …) use Set Value instead.</summary>
        [ActsFor(SdkReach.Everyone), StepCall("Set Value(n)")]
        public void Increment() => AddImpl(step);

        /// <summary>Subtracts Step, for everyone. Safe from any button's On Clicked; from a state event (On Toggle On/Off …) use Set Value instead.</summary>
        [ActsFor(SdkReach.Everyone), StepCall("Set Value(n)")]
        public void Decrement() => AddImpl(-step);

        partial void SetValueImpl(float value);
        partial void AddImpl(float amount);

        protected override void OnValidate()
        {
            base.OnValidate();
            if (max < min) max = min;
            step = Mathf.Max(0f, step);
            smoothSeconds = Mathf.Max(0f, smoothSeconds);
            if (integer)
            {
                startValue = Mathf.Round(startValue);
                min = Mathf.Round(min);
                max = Mathf.Round(max);
                step = Mathf.Max(1f, Mathf.Round(step));
            }
            startValue = Mathf.Clamp(startValue, min, max);
        }
    }
}
