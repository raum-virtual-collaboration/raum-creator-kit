using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    public partial class ToolSpawnerBase : MonoBehaviour
    {
        protected virtual void Awake()
        {
        }

        protected virtual void OnValidate()
        {
            transform.localScale = Vector3.one;
        }
    }
}