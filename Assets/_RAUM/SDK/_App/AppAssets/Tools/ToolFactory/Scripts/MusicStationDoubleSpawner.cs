using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.Everyone, SdkRole.Placeholder, SdkPersist.None)]
    [DisallowMultipleComponent]
    public partial class MusicStationDoubleSpawner : MusicStationSpawner
    {
        private void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
  
            GizmoHelper.DrawWireCube(new Vector3(0, 0.48f, 0.24f), new Vector3(1.1f, 0.95f, 0.35f), selectable: true);
            GizmoHelper.DrawArrow(new Vector3(0, 0.95f, 0.35f), new Vector3(0, 0, 1), 0.2f);
        }
    }
}