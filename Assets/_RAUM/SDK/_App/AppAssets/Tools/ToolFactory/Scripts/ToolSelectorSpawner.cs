using _App.Scripts.Utils;
#if UNITY_EDITOR
using UnityEditor;
#endif
using Raum.Sdk;
using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    [SdkComponent(SdkReach.Everyone, SdkRole.Placeholder, SdkPersist.None)]
    [DisallowMultipleComponent]
    public partial class ToolSelectorSpawner : ToolSpawnerBase
    {
        public string id;
        public Vector3 selectorOffset;

        [Tooltip("Optional: where the reflection probe of the spawned tool is anchored.")]
        public Transform probePivot;
        
        public enum ToolEnum
        {
            None = 999,
            Canvas = 0,
            Blox = 1,
            Whiteboard = 2,
            Poster = 3,
            Display = 4,
            Tablesmall = 5,
            Tablemedium = 6,
            Tablelarge = 7,
            Taskdesk = 8,
            Worldmap = 9,
            Shelf = 10,
            Deskremote = 11,
            Musicstation = 12,
            Stage3d = 13,
            Persona = 14,
            LearnPod = 15,
            PlateauFull = 16,
            PlateauHalf = 17,
            PlateauThird = 18,
            PlateauQuad = 19,
            PlateauSix = 20,
            PlateauThree = 21,
            ViewingPlatform = 22
        }

        [System.Serializable]
        public struct Tool
        {
            public ToolEnum toolType;
            public bool isActive;
        }

        
        [Header("Tool Overrides")]
        public bool overrideToolConfig = false;

        public Tool[] toolList = new Tool[]
        {
            new Tool { toolType = ToolEnum.Canvas },
            new Tool { toolType = ToolEnum.Blox },
            new Tool { toolType = ToolEnum.Display },
            new Tool { toolType = ToolEnum.Tablesmall },
            new Tool { toolType = ToolEnum.Tablemedium },
            new Tool { toolType = ToolEnum.Tablelarge },
            new Tool { toolType = ToolEnum.Taskdesk },
            new Tool { toolType = ToolEnum.Worldmap },
            new Tool { toolType = ToolEnum.Shelf },
            new Tool { toolType = ToolEnum.Deskremote },
            new Tool { toolType = ToolEnum.Musicstation },
            new Tool { toolType = ToolEnum.Stage3d },
            new Tool { toolType = ToolEnum.Persona },
            new Tool { toolType = ToolEnum.LearnPod },
            new Tool { toolType = ToolEnum.PlateauFull },
            new Tool { toolType = ToolEnum.PlateauHalf },
            new Tool { toolType = ToolEnum.PlateauThird },
            new Tool { toolType = ToolEnum.PlateauQuad },
            new Tool { toolType = ToolEnum.PlateauSix },
            new Tool { toolType = ToolEnum.PlateauThree },
            new Tool { toolType = ToolEnum.ViewingPlatform }
        };
        

        protected override void Awake()
        {
            if (string.IsNullOrEmpty(id))
                id = gameObject.name;
        }

        private void OnDrawGizmos()
        {
            var offset = new Vector3(0, 0.0f, 0.04f);
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
  
            GizmoHelper.DrawWireCube(offset, new Vector3(0.25f, 0.25f, 0.02f), selectable: true);
            GizmoHelper.DrawPlus(offset + selectorOffset, 0.1f, Color.green);
            GizmoHelper.DrawArrow(offset, new Vector3(0, 0, 1), 0.2f, Color.green);
            
            // Menu
            Gizmos.DrawWireCube(offset + new Vector3(0.1f, 0.1f, 0.01f), new Vector3(0.05f, 0.05f, 0.002f));
            // Label
            Gizmos.DrawWireCube(offset + new Vector3(-0.075f, -0.115f, 0.01f), new Vector3(0.1f, 0.02f, 0.002f));
        }
    }
    
#if UNITY_EDITOR
    
    [CustomPropertyDrawer(typeof(ToolSelectorSpawner.Tool))]
    public class ToolPropertyDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var toolTypeProp = property.FindPropertyRelative("toolType");
            var isActiveProp = property.FindPropertyRelative("isActive");

            EditorGUI.BeginProperty(position, label, property);

            float checkboxWidth = 18f;
            float labelWidth = position.width - checkboxWidth - 6f;

            var labelRect = new Rect(position.x, position.y, labelWidth, position.height);
            var checkboxRect = new Rect(position.x + labelWidth + 6f, position.y, checkboxWidth, position.height);

            string toolName = toolTypeProp != null ? toolTypeProp.enumDisplayNames[toolTypeProp.enumValueIndex] : property.name;

            EditorGUI.LabelField(labelRect, toolName);
            isActiveProp.boolValue = EditorGUI.Toggle(checkboxRect, isActiveProp.boolValue);

            EditorGUI.EndProperty();
        }
    }
#endif
}