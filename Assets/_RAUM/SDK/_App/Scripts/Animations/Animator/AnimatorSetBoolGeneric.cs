namespace _App.Scripts.Animations.Animator
{
    public class AnimatorSetBoolGeneric : AnimatorSetBase
    {
        public void ActivateBoolParameter(string paramName)
        {
            if(animator != null)
                animator.SetBool(paramName, true);
        }

        public void DeactivateBoolParameter(string paramName)
        {
            if (animator != null)
                animator.SetBool(paramName, false);
        }
    }
}