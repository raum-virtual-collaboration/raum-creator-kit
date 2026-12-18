namespace _App.Scripts.Animations.Animator
{
    public class AnimatorSetInt : AnimatorSetParameters
    {
        public void SetValue(int targeIntValue)
        {
            if (animator != null)
                animator.SetInteger(parameterName,targeIntValue);
        }
    }
}