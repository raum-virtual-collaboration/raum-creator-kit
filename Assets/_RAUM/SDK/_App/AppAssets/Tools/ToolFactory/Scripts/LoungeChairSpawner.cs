using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.Everyone, SdkRole.Placeholder, SdkPersist.None)]
    [DisallowMultipleComponent]
    public class LoungeChairSpawner : ToolSpawnerBase
    {
        private void OnDrawGizmos()
        {
            var rotation = transform.rotation * Quaternion.Euler(0, 180, 0);
            
            Gizmos.matrix = Matrix4x4.TRS(transform.position, rotation, Vector3.one);
            GizmoHelper.DrawWireCube(new Vector3(0, 0.229f, 0.014f), new Vector3(0.63f, 0.50f, 0.70f), selectable: true);
            GizmoHelper.DrawWireCube(new Vector3(0, 0.80f, -0.35f), new Vector3(0.6f, 0.70f, 0.05f), selectable: true);
        }
    }
}