using UnityEngine;
using UnityEngine.Events;

namespace _BLX.Lib.UnityCLI
{
    public class CommandLineEvent : MonoBehaviour
    {
        public enum SequenceEnum
        {
            Awake,
            OnEnable,
            Start,
        }
        
        [System.Serializable]
        public class ParameterEvent : UnityEvent<string> { }

        [SerializeField] private SequenceEnum startPhase = SequenceEnum.Awake;
        [SerializeField] private string parameterName = "-parameterName";
        [SerializeField] private ParameterEvent onParameterFound;
        [SerializeField] private ParameterEvent onParameterNotFound;

        private string _parameterValue;

        private void Awake()
        {
            _parameterValue = CommandLineManager.GetCommandLineParameter(parameterName);
            
            if (startPhase == SequenceEnum.Awake)
            {
                _callEvent();
            }
        }

        private void OnEnable()
        {
            if (startPhase == SequenceEnum.OnEnable)
            {
                _callEvent();
            }
        }

        private void Start()
        {
            if (startPhase == SequenceEnum.Start)
            {
                _callEvent();
            }
        }

        private void _callEvent()
        {
            if( _parameterValue != null)
                onParameterFound.Invoke(parameterName);
            else
                onParameterNotFound.Invoke(parameterName);

        }
    }
}