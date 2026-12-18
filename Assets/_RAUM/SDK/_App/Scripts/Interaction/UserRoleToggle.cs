using System;
using UnityEngine;
using UnityEngine.Events;

namespace _App.Scripts.VR.Interaction
{
    public partial class UserRoleToggle : MonoBehaviour
    {
        [Header("Settings")]
        public UserRoleFlags selectedRoles = UserRoleFlags.all;
        public StageEnum stage = StageEnum.Awake;

        public bool enabling = true;
        public bool disabling = true;

        [Header("Callbacks")]
        public Action OnEnableCallback;
        public Action OnDisableCallback;
        public UnityEvent onEnable;
        public UnityEvent onDisable;

        public enum StageEnum
        {
            Awake,
            OnEnable,
            Start,
            OnDisable,
            OnDestroy
        }
    }
}
