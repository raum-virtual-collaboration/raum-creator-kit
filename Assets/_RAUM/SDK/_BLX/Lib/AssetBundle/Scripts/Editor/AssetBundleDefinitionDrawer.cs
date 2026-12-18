#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Windows;

namespace _BLX.Lib.AssetBundle.Scripts
{
    [CustomPropertyDrawer (typeof(AssetBundleDefinition), true)]
    public class AssetBundleDefinitionDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight (SerializedProperty property, GUIContent label)
        {
            return property.objectReferenceValue != null ? 42f : EditorGUIUtility.singleLineHeight;
        }
        

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {

            EditorGUI.BeginProperty (position, label, property);
            if (property.objectReferenceValue != null)
            {
                var definition = property.objectReferenceValue as AssetBundleDefinition;

                SerializedObject serializedObject = new SerializedObject(definition);

                SerializedProperty prop_includeInBuild = serializedObject.FindProperty("includeInBuild");
                SerializedProperty prop_bundleName = serializedObject.FindProperty("bundleName");
                SerializedProperty prop_assetPath = serializedObject.FindProperty("assetPath");
            

                prop_includeInBuild.boolValue = EditorGUI.Toggle(new Rect(position.x, position.y, 120f, EditorGUIUtility.singleLineHeight), prop_includeInBuild.boolValue);

                if (definition != null && prop_bundleName != null)
                {
                    EditorGUI.LabelField(new Rect(position.x + 30f, position.y, 300, EditorGUIUtility.singleLineHeight),
                        new GUIContent(definition.BundleName));
                
                    EditorGUI.LabelField(new Rect(position.x + 30f, position.y + EditorGUIUtility.singleLineHeight, position.width - 30f, EditorGUIUtility.singleLineHeight),
                        new GUIContent(prop_assetPath.stringValue), EditorStyles.centeredGreyMiniLabel);
                }
                
                // Only a real change marks the asset dirty (this runs on every repaint)
                if (serializedObject.ApplyModifiedProperties())
                    EditorUtility.SetDirty(serializedObject.targetObject);

                if (Application.isPlaying)
                {
                    SerializedProperty prop_assetBundlePath = serializedObject.FindProperty("assetBundleFile");

                    if (prop_assetBundlePath != null && !string.IsNullOrEmpty(prop_assetBundlePath.stringValue) && File.Exists(prop_assetBundlePath.stringValue))
                    {
                        var scenePath = prop_assetBundlePath.stringValue;
                        
                        if (GUI.Button(new Rect(position.width - 120f, position.y, 120f, EditorGUIUtility.singleLineHeight),
                                "test"))
                        {
                            AssetBundleUtils.LoadBundle(scenePath, true);
                        }

                    }
                }
            }
            else
            {
                EditorGUI.PropertyField(position, property, label);
            }

            EditorGUI.EndProperty ();
 
        }
    }
}
#endif