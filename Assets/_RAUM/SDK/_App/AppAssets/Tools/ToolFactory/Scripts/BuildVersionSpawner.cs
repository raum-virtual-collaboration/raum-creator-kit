using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.Everyone, SdkRole.Placeholder, SdkPersist.None)]
    [DisallowMultipleComponent]
    public class BuildVersionSpawner : ToolSpawnerBase
    {
        private void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);

            GizmoHelper.DrawWireCube(new Vector3(0, 0, 0), new Vector3(0.648f, 0.1f, 0.00f));
            GizmoHelper.DrawArrow(Vector3.zero, new Vector3(0, 0, -1), 0.2f, Color.white);
        }
    }
}