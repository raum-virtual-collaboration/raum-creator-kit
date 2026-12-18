using _App.Scripts.Utils;
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.Everyone, SdkRole.Placeholder, SdkPersist.None)]
    [DisallowMultipleComponent]
    public partial class ArchiveSpawner : MonoBehaviour
    {
        public int drawerCount = 21;
        public bool negativeDirection;

        [Tooltip("Optional: where the reflection probe of the spawned tool is anchored.")]
        public Transform probePivot;

        private readonly Vector3 _drawerSize = new UnityEngine.Vector3(0.132f, 1.74f, 0.393f);
        private const float XOffset = -0.136f;

        private void OnDrawGizmos()
        {
            var delta = new Vector3(-0.06701049f, 0.8688607f, -0.1966047f);

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);



            var position = delta;
            if (!negativeDirection)
                position.x -= XOffset;

            for (int i = 0; i < drawerCount; i++)
            {
                position.x += XOffset * (negativeDirection ? -1f : 1f);

                Gizmos.color = Color.white;
                GizmoHelper.DrawWireCube(position, _drawerSize, selectable: true);
            }
        }
    }    
}

