namespace _App.Scripts.Animations.Animator
{
    public class AnimatorSetBool : AnimatorSetParameters
    {
        public void SetValue(bool active)
        {
            animator.SetBool(parameterName, active);
        }    
    }
}