using UnityEditor;
using UnityEngine;

#if UNITY_EDITOR
namespace _BLX.Lib.AssetBundle.Scripts
{
    [CustomEditor(typeof(AssetBundleDefinition))]
    public class AssetBundleDefinitionEditor : UnityEditor.Editor
    {
        //private DefaultAsset sourceFolder = null;
        //private SceneAsset sourceScene = null;

        public override void OnInspectorGUI()
        {
            var script = (AssetBundleDefinition)target;

            base.OnInspectorGUI();

            if (script.prefabAssets != null && script.prefabAssets.Length > 0)
                return;

            // Only a real change marks the asset dirty (this runs on every repaint)
            var folderBefore = script.folderAsset;
            var sceneBefore = script.sceneAsset;
            var pathBefore = script.assetPath;

            if(string.IsNullOrEmpty(script.sceneAsset))
                _updateField<DefaultAsset>("Asset folder", ref script.folderAsset);

            if(string.IsNullOrEmpty(script.folderAsset))
                _updateField<SceneAsset>("Scene asset", ref script.sceneAsset);

            if (script.folderAsset != folderBefore || script.sceneAsset != sceneBefore || script.assetPath != pathBefore)
                EditorUtility.SetDirty(script);
        }


        private void _updateField<T>(string fieldName, ref string targetField) where T : Object
        {
            var script = (AssetBundleDefinition)target;

            string savedAssetPath = null;
            savedAssetPath = AssetDatabase.GUIDToAssetPath(targetField);
            
            script.assetPath = null;

            var slot = (T)EditorGUILayout.ObjectField(
                fieldName,
                AssetDatabase.LoadAssetAtPath<T>(savedAssetPath),
                typeof(T),
                false);
            
            if (slot != null)
            {
                script.assetPath = savedAssetPath;

                targetField = null;
                
                var assetPath = AssetDatabase.GetAssetPath(slot);
                var assetGuid = AssetDatabase.AssetPathToGUID(assetPath);
                
                if (!string.IsNullOrEmpty(assetGuid) && (string.IsNullOrEmpty(targetField) || targetField.Equals(assetGuid)))
                {
                    targetField = assetGuid;
                    
                }
            }
            else
            {
                targetField = null;
            }
        }
    }
}
#endif