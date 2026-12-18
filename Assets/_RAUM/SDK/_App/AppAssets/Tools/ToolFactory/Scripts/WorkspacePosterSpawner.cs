using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.Everyone, SdkRole.Placeholder, SdkPersist.None)]
    [DisallowMultipleComponent]
    public partial class WorkspacePosterSpawner : ToolSpawnerBase
    {
        public Vector2 size = new Vector2(1.35f,1f);
        
        private void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
  
            var width = Mathf.Clamp(Mathf.Abs(size.x), 0.2f, 20f);
            var height = Mathf.Clamp(Mathf.Abs(size.y), 0.2f, 20f);

            GizmoHelper.DrawWireCube(new Vector3(0, 0, 0), new Vector3(width, height, 0.005f), selectable: true);
            GizmoHelper.DrawArrow(Vector3.zero, new Vector3(0, 0, -1), 0.2f, Color.white);
        }
    }
}