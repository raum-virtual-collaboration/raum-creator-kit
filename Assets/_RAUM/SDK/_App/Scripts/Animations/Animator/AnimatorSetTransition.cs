using System;
using System.Collections;
using UnityEngine;

namespace _App.Scripts.Animations.Animator
{
    /// <summary>
    /// Tweens a float over time on the host's coroutine runner (OutQuad, scaled time — same curve DOTween used before).
    /// </summary>
    public class AnimatorSetTransition
    {
        private readonly MonoBehaviour _host;
        private Coroutine _routine;

        public AnimatorSetTransition(MonoBehaviour host)
        {
            _host = host;
        }

        public void SetValue(float startValue, float targetValue, float animationDuration , Action<float> setValueAction)
        {
            Stop();

            // Coroutines cannot start on an inactive host; the Animator does not evaluate there either
            if (animationDuration <= 0 || _host == null || !_host.isActiveAndEnabled)
            {
                setValueAction?.Invoke(targetValue);
                return;
            }

            _routine = _host.StartCoroutine(_transition(startValue, targetValue, animationDuration, setValueAction));
        }

        public void Stop()
        {
            if (_routine != null && _host != null)
                _host.StopCoroutine(_routine);

            _routine = null;
        }

        private IEnumerator _transition(float startValue, float targetValue, float duration, Action<float> setValueAction)
        {
            var elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                var t = Mathf.Clamp01(elapsed / duration);
                var eased = t * (2f - t);

                setValueAction?.Invoke(Mathf.LerpUnclamped(startValue, targetValue, eased));

                yield return null;
            }

            _routine = null;
        }
    }
}
