using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.Everyone, SdkRole.Placeholder, SdkPersist.None)]
    [DisallowMultipleComponent]
    public partial class MusicStationSpawner : ToolSpawnerBase
    {
        private void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
  
            GizmoHelper.DrawWireCube(new Vector3(0, 0.48f, 0.24f), new Vector3(0.4f, 0.95f, 0.35f), selectable: true);
            GizmoHelper.DrawWireCube(new Vector3(0, 1.27f, 0.015f), new Vector3(0.4f, 0.81f, 0.025f), selectable: true);
        }
    }
}