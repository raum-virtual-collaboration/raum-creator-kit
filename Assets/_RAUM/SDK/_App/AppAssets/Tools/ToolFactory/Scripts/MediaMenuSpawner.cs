using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.Everyone, SdkRole.Placeholder, SdkPersist.None)]
    [DisallowMultipleComponent]
    public class MediaMenuSpawner : ToolSpawnerBase
    {
        private void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            
            GizmoHelper.DrawWireCube(Vector3.zero, new Vector3(0.02f, 0.02f, 0.005f), selectable: true);
            GizmoHelper.DrawArrow(Vector3.zero, Vector3.back, 0.02f);
        }
    }
}