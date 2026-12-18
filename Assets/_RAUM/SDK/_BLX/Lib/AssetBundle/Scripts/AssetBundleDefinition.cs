using System;
using System.Collections.Generic;
using System.Linq;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace _BLX.Lib.AssetBundle.Scripts
{
    [UnityEngine.CreateAssetMenu(fileName = "AssetBundleDefinition", menuName = "ScriptableObjects/Assetbundle Definition", order = 0)]
    public class AssetBundleDefinition : ScriptableObject
    {
        public string bundleName;
        public int versionNumber = -1;
        public int buildNumber = -1;

        public bool includeInBuild;
        public bool includeBuildNumber = false;
        public bool includeVersionNumber = false;

        [Header("Source Assets")]
        public string folderAsset;
        public string sceneAsset;
        public string assetPath;

        public GameObject[] prefabAssets;
        
        public string BundleName { 
            get {
                var finalName = bundleName;
        
                    if (includeVersionNumber && versionNumber > -1)
                        finalName += $"_v{versionNumber.ToString().PadLeft(2, '0')}";
        
                    if (includeBuildNumber && buildNumber > -1)
                        finalName += $"_b{buildNumber.ToString().PadLeft(2, '0')}";
        
                    return finalName; 
            } 
        }
        
        [Header("Output")]
        [Tooltip("Valid placeholder for the output directory are [BUNDLE], [PLATFORM]")]
        public string relativeOutputPath = "[BUNDLE]/AssetBundles/[PLATFORM]";
        
        public CompressOptionsEnum compression = CompressOptionsEnum.ChunkBasedCompression;

        public enum CompressOptionsEnum
        {
            Uncompressed = 0,
            StandardCompression,
            ChunkBasedCompression,
        }

        [HideInInspector]
        public string assetBundleFile;

        
#if UNITY_EDITOR
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(bundleName))
            {
                includeInBuild = false;
            }
            else
            {
                string defaultCharacter = "_";

                var cleanName = bundleName.ToLower()
                    .Replace(" ", defaultCharacter)
                    .Replace(":", defaultCharacter)
                    .Replace("/", defaultCharacter)
                    .Replace("-", defaultCharacter)
                    .Replace("&", defaultCharacter);

                // Only a real change marks the asset dirty (OnValidate runs on every load and inspector edit)
                if (cleanName != bundleName)
                {
                    bundleName = cleanName;
                    EditorUtility.SetDirty(this);
                }
            }
        }

        public string[] GetAssetPaths()
        {
            if (!string.IsNullOrEmpty(sceneAsset) && !string.IsNullOrEmpty(folderAsset) ||
                !string.IsNullOrEmpty(sceneAsset) && prefabAssets != null && prefabAssets.Length > 0 ||
                !string.IsNullOrEmpty(folderAsset) && prefabAssets != null && prefabAssets.Length > 0
               )
                throw new Exception("Multiple different asset types provided");
            
            if (!string.IsNullOrEmpty(folderAsset))
            {
                var path = AssetDatabase.GUIDToAssetPath(folderAsset);
                // the field holds a GUID (the inspector writes it); a path or a deleted asset would build an empty bundle
                if (string.IsNullOrEmpty(path))
                    throw new Exception($"Assetbundle Definition '{name}': {nameof(folderAsset)} '{folderAsset}' is not the GUID of an existing asset " +
                                        "(it holds a GUID, not a path: AssetDatabase.AssetPathToGUID(path)).");

                var allAssets = AssetDatabase.FindAssets("t:AnimationClip t:AudioClip t:AudioMixer t:Font t:Material t:Mesh t:Model t:PhysicsMaterial t:Prefab t:Shader t:Sprite t:Texture t:VideoClip", new string[] { path }).ToList();
                var sceneAssets = AssetDatabase.FindAssets("t:Scene", new string[] { path });
                //var scriptAssets = AssetDatabase.FindAssets("t:Script", new string[] { path });

                if (sceneAssets != null && sceneAssets.Length > 0)
                {
                    for (int i = 0; i < sceneAssets.Length; i++)
                    {
                        if (allAssets.Contains(sceneAssets[i]))
                            allAssets.Remove(sceneAssets[i]);
                    }

                    var allPath = new List<string>();
                    for (int i = 0; i < allAssets.Count; i++)
                    {
                        var bundleAssetPath = AssetDatabase.GUIDToAssetPath(allAssets[i]);
                        if(allPath.Contains(bundleAssetPath)) continue;
                        allPath.Add(bundleAssetPath);
                    }
                    
                    return allPath.ToArray();
                }
                
                return new []{path};
            }
            
            if(!string.IsNullOrEmpty(sceneAsset))
            {
                var path = AssetDatabase.GUIDToAssetPath(sceneAsset);
                // the field holds a GUID (the inspector writes it); a path or a deleted asset would build an empty bundle
                if (string.IsNullOrEmpty(path))
                    throw new Exception($"Assetbundle Definition '{name}': {nameof(sceneAsset)} '{sceneAsset}' is not the GUID of an existing asset " +
                                        "(it holds a GUID, not a path: AssetDatabase.AssetPathToGUID(path)).");
                return new[] { path };
            }

            if (prefabAssets != null && prefabAssets.Length > 0)
            {
                var paths = new string[prefabAssets.Length];
                for (int i = 0; i < prefabAssets.Length; i++)
                {
                    paths[i] = AssetDatabase.GetAssetPath(prefabAssets[i]);
                }

                return paths;
            }

            return null;
        }

#endif
    }
}