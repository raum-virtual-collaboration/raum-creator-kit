using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.Everyone, SdkRole.Placeholder, SdkPersist.None)]
    [DisallowMultipleComponent]
    public class CameraPanelSpawner : ToolSpawnerBase
    {
        private void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
  
            Gizmos.DrawWireCube(new Vector3(0, 0, 0), new Vector3(0.66f, 0.44f, 0.02f));
            GizmoHelper.DrawArrow(Vector3.zero, new Vector3(0, 0, -1), 0.2f, Color.white);
        }
    }
}