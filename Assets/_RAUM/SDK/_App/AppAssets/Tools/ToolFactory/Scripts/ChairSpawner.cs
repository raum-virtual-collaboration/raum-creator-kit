using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.Everyone, SdkRole.Placeholder, SdkPersist.None)]
    [DisallowMultipleComponent]
    public class ChairSpawner : ToolSpawnerBase
    {
        private void OnDrawGizmos()
        {
            var rotation = transform.rotation * Quaternion.Euler(0, 45, 0);
            
            Gizmos.matrix = Matrix4x4.TRS(transform.position, rotation, Vector3.one);
            GizmoHelper.DrawWireCube(new Vector3(0, 0.229f, 0.014f), new Vector3(0.63f, 0.50f, 0.57f), selectable: true);
            Gizmos.DrawWireCube(new Vector3(0, 0.66f, -0.2f), new Vector3(0.6f, 0.50f, 0.05f));
        }
    }
}