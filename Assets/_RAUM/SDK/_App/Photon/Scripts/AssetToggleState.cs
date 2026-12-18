using UnityEngine;
using UnityEngine.Events;

namespace _App.Networking
{
    public partial class AssetToggleState : MonoBehaviour
    {
#pragma warning disable CS0169 // read by the internal part, unused in the SDK-only build
        [SerializeField] private GameObject[] toggleObjects;
        [SerializeField] private Animation[] animations;
#pragma warning restore CS0169

        public UnityEvent OnShow;
        public UnityEvent OnHide;

        public void Show() => ShowImpl();

        public void Hide() => HideImpl();

        partial void ShowImpl();
        partial void HideImpl();
    }
}
