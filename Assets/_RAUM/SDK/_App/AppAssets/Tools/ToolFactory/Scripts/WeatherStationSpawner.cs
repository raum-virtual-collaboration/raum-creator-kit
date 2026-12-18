using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.Everyone, SdkRole.Placeholder, SdkPersist.None)]
    [DisallowMultipleComponent]
    public class WeatherStationSpawner : ToolSpawnerBase
    {
        private void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
  
            var offset = new Vector3(-0.05f, 1.4f, 0.07f);
            GizmoHelper.DrawWireCube(offset, new Vector3(0.55f, 0.75f, 0.03f), selectable: true);
            GizmoHelper.DrawArrow(offset, new Vector3(0, 0, 1), 0.2f, Color.green);
        }
    }
}