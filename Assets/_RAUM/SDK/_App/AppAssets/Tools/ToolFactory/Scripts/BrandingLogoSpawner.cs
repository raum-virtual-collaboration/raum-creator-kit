using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.Everyone, SdkRole.Placeholder, SdkPersist.None)]
    [DisallowMultipleComponent]
    public partial class BrandingLogoSpawner : ToolSpawnerBase
    {
        public bool useScale = true;

        [Tooltip("Optional: where the reflection probe of the spawned tool is anchored.")]
        public Transform probePivot;
        private void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, !useScale ? Vector3.one : transform.lossyScale);
  
            GizmoHelper.DrawWireCube(new Vector3(0, 0, 0.035f), new Vector3(0.5f, 0.5f, 0.03f), selectable: true);
        }

        protected override void OnValidate()
        {
            if(!useScale)
                transform.localScale = Vector3.one;
        }
    }
}