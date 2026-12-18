using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.Everyone, SdkRole.Placeholder, SdkPersist.None)]
    [DisallowMultipleComponent]
    public class LadderSpawner : ToolSpawnerBase
    {
        private void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
  
            GizmoHelper.DrawWireCube(new Vector3(0.055f, 0.26f, -0.07f), new Vector3(0.55f, 0.52f, 0.43f), selectable: true);
            GizmoHelper.DrawArrow(Vector3.zero, new Vector3(0, 0, 1), 0.2f, Color.green);
        }
    }
}