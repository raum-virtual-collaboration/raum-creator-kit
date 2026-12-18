using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.Everyone, SdkRole.Placeholder, SdkPersist.None)]
    [DisallowMultipleComponent]
    public class GameBasketballSpawner : ToolSpawnerBase
    {
        private void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation * Quaternion.Euler(0, -90, 0), Vector3.one);
  
            GizmoHelper.DrawWireCube(new Vector3(0, 3.43f, 0), new Vector3(1.8f, 1.05f, 0.01f), selectable: true);
            Gizmos.DrawWireCube(new Vector3(0, 3.27f, 0), new Vector3(0.6f, 0.44f, 0.01f));
            GizmoHelper.DrawCircle(new Vector3(0, 3.03f, 0.342f), 0.25f, Color.white);
            GizmoHelper.DrawArrow(Vector3.zero, new Vector3(0, 0, 1), 0.2f, Color.white);
        }
    }
}