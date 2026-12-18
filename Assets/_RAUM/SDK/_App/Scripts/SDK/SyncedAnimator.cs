using UnityEngine;

namespace Raum.Sdk
{
    /// <summary>
    /// Keeps an Animator's parameters the same for everyone in a session, including people who join later.
    /// Change parameters as usual (e.g. AnimatorSetBool from a button event) — whoever changes a value shares it.
    /// Triggers are one-off and must go through SetTrigger(name) to reach the others.
    /// </summary>
    [SdkComponent(SdkReach.Everyone, SdkRole.Store, SdkPersist.Saved, Group = "Interact", Order = 9,
        Description = "Keeps an Animator's parameters the same for everyone.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Interact/Synced Animator")]
    public partial class SyncedAnimator : SyncedBehaviour
    {
        [Tooltip("Animator to synchronize. Empty = the Animator on this object.")]
        public Animator animator;

        [Tooltip("Bool/Int/Float parameters to synchronize. Empty = all of them. Triggers: use SetTrigger(name).")]
        public string[] parameters = new string[0];

        [Tooltip("Also synchronize layer weights (e.g. set with AnimatorSetLayerWeight).")]
        public bool syncLayerWeights;

        [Tooltip("Keep the state, saved with the workspace; the next session starts from it. Off = every session " +
                 "starts from the editor values.")]
        public bool saveWithSession = true;

        /// <summary>Fires the trigger here and for everyone else (not replayed for people who join later).</summary>
        [ActsFor(SdkReach.Everyone), StepCall("Animator Set Bool")]
        public void SetTrigger(string parameterName) => SetTriggerImpl(parameterName);
        /// <summary>Back to the start state — what a Reset Area does to this component. The start state is written for everyone; Keep On Reset does not apply to a direct call. Parameters back to the controller's values at start.</summary>
        [ActsFor(SdkReach.Everyone), SetCall]
        public void ResetToStart() => ResetToStartImpl();
        partial void ResetToStartImpl();

        partial void SetTriggerImpl(string parameterName);
    }
}
