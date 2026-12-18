using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.Everyone, SdkRole.Placeholder, SdkPersist.None)]
    [DisallowMultipleComponent]
    public partial class ToolBoxSpawner : ToolSpawnerBase
    {
        public bool addMediaSpawner;

        [Tooltip("Optional: where the reflection probe of the spawned tool is anchored.")]
        public Transform probePivot;
        
        private void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
  
            GizmoHelper.DrawWireCube(new Vector3(0, 0.25f, 0.04f), new Vector3(0.45f, 0.45f, 0.02f), selectable: true);
            GizmoHelper.DrawArrow(Vector3.zero, new Vector3(0, 0, 1), 0.2f, Color.green);
        }
    }
}