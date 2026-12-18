using UnityEngine;

namespace _App.Scripts.Animations.Animator
{
    public class AnimatorSetBase : MonoBehaviour
    {
        public UnityEngine.Animator animator;

        private void Awake()
        {
            _setAnimatorComponent();
        }

        private void OnValidate()
        {
            _setAnimatorComponent();
        }

        private void _setAnimatorComponent()
        {
            if (animator == null && (GetComponent<UnityEngine.Animator>() is var anim && anim != null))
                animator = anim;
        }
    }
}