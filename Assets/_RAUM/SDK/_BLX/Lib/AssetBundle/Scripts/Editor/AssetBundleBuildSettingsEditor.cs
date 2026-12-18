using UnityEditor;
using UnityEngine;

namespace _BLX.Lib.AssetBundle.Scripts
{
    [CustomEditor(typeof(AssetBundleBuildSettings))]
    public class AssetBundleBuildSettingsEditor : UnityEditor.Editor
    {
        private AssetBundleBuildSettings _settings;

        void Reset()
        {
            Setup();
        }

        void OnEnable()
        {
            Setup();
        }

        void Setup()
        {
            //Get reference to mover component;
            _settings = (AssetBundleBuildSettings)target;
        }
        
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            
            GUILayout.Space(30);
            if (GUILayout.Button("Build Bundles")) _settings.BuildBundles();
        }
    }
}