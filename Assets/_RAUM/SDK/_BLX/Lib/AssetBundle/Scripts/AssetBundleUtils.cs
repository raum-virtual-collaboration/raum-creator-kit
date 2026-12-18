using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace _BLX.Lib.AssetBundle.Scripts
{
    public static class AssetBundleUtils
    {
#if UNITY_EDITOR
        public static AssetBundleBuild GetAssetBuild(string bundleName, string[] assetPaths, string variantName = null)
        {
            var build = new AssetBundleBuild();
            
            build.assetBundleName = bundleName;
            build.assetNames = assetPaths;
            build.assetBundleVariant = variantName;

            return build;
        }
#endif

        public static void LoadSceneBundle(string bundlePath, UnityEngine.SceneManagement.LoadSceneMode mode = UnityEngine.SceneManagement.LoadSceneMode.Single)
        {
            var bundle = LoadBundle(bundlePath);

            if (bundle.isStreamedSceneAssetBundle)
                _loadScenes(bundle);
        }
        
        public static async Task<UnityEngine.AssetBundle> DownloadBundle(string bundleUrl, bool loadContents = false, UnityEngine.SceneManagement.LoadSceneMode mode = UnityEngine.SceneManagement.LoadSceneMode.Additive)
        {
            if (string.IsNullOrEmpty(bundleUrl)) return null;
            
            using var webRequest = UnityWebRequestAssetBundle.GetAssetBundle(bundleUrl);
            
            webRequest.SendWebRequest();

            while (!webRequest.isDone)
            {
                await Task.Yield();
            }

            var bundle =  DownloadHandlerAssetBundle.GetContent(webRequest);
            
            if (loadContents)
            {
                if (bundle.isStreamedSceneAssetBundle)
                    _loadScenes(bundle, mode);
                else
                    _loadPrefabs(bundle);
            }

            return bundle;
        }
        
        public static UnityEngine.AssetBundle LoadBundle(string bundlePath, bool loadContents = false)
        {
            if (!File.Exists(bundlePath)) return null;
            
            var bundle = UnityEngine.AssetBundle.LoadFromFile(bundlePath);

            if (loadContents)
            {
                if (bundle.isStreamedSceneAssetBundle)
                    _loadScenes(bundle, LoadSceneMode.Additive);
                else
                    _loadPrefabs(bundle);
            }

            return bundle;
        }
        
        private static void _loadPrefabs(UnityEngine.AssetBundle bundle)
        {
            string[] assetNames = bundle.GetAllAssetNames();
            foreach (string name in assetNames)
            {
                var go = bundle.LoadAsset(name) as GameObject;

                GameObject.Instantiate(go);
            }
        }

        

        private static void _loadScenes(UnityEngine.AssetBundle assetBundle, UnityEngine.SceneManagement.LoadSceneMode mode = UnityEngine.SceneManagement.LoadSceneMode.Additive)
        {
            foreach (var scenePath in assetBundle.GetAllScenePaths())
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(scenePath, mode);
            }
        }
    }
}