using UnityEngine;

namespace _App.Scripts.Animations.Animator
{
    public partial class AnimatorSetFloat : AnimatorSetParameters
    {
        [SerializeField] protected float animationDuration;
        private AnimatorSetTransition _animatorTransition;

        private AnimatorSetTransition Transition => _animatorTransition ??= new AnimatorSetTransition(this);

        public void SetValue(float targetValue)
        {
            if (animator != null)
            {
                Transition.SetValue(animator.GetFloat(parameterName), targetValue, animationDuration,
                    value => { animator.SetFloat(parameterName, value); });
            }
        }
    }
}
