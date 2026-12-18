using UnityEngine;

namespace _App.Scripts.Animations.Animator
{
    public class AnimatorSetLayerWeight : AnimatorSetBase
    {
        [SerializeField] private int layerIndex = 0;
        [SerializeField] protected float animationDuration = 0f;
        private AnimatorSetTransition _animatorTransition;

        private AnimatorSetTransition Transition => _animatorTransition ??= new AnimatorSetTransition(this);

        public void SetValue(float targetValue)
        {
            Transition.SetValue(animator.GetLayerWeight(layerIndex), targetValue, animationDuration, weight =>
            {
                animator.SetLayerWeight(layerIndex, weight);
            });
        }
    }
}
