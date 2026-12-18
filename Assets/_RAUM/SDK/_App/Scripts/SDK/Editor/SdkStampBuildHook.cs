using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using _BLX.Lib.AssetBundle.Scripts;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Raum.Sdk.Editor
{
    /// <summary>
    /// Stamps every bundle built with the SDK tooling with SdkVersion.ApiLevel, so a RAUM app can tell content that
    /// needs a newer app. Non-scene bundles get the TextAsset `raum_sdk_stamp.json`; scene bundles cannot hold assets,
    /// so their scenes get an inactive root GameObject `raum_sdk_stamp:&lt;level&gt;` while being built.
    /// </summary>
    [InitializeOnLoad]
    internal static class SdkStampBuildHook
    {
        // GUID of Assets/.../SDK/Stamp/raum_sdk_stamp.json — found by GUID so the SDK folder can live anywhere.
        private const string StampGuid = "7d3f1c2a9b8e4f6a8c5d2e1f0a9b8c7d";

        static SdkStampBuildHook()
        {
            AssetBundleBuildHooks.ProcessAssetPaths = _addStamp;
        }

        private static string[] _addStamp(string[] assetPaths)
        {
            if (assetPaths == null || assetPaths.Length == 0) return assetPaths;
            if (assetPaths.Any(p => p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))) return assetPaths;

            var stampPath = _ensureStampAsset();
            if (stampPath == null)
            {
                // A prefab bundle with Raum.Sdk components and no stamp reads as level 0 in every app and loads with missing
                // scripts (SDK-153, M49): that is a build error, not a log line. Bundles without SDK components may go on.
                var sdkPrefab = _firstPrefabWithSdkComponent(assetPaths);
                if (sdkPrefab != null)
                    throw new BuildFailedException("[RAUM SDK] " + sdkPrefab + " has Raum.Sdk components, but the version stamp raum_sdk_stamp.json is missing, so the bundle would load as level 0. Re-import the SDK.");
                return assetPaths;
            }
            if (assetPaths.Contains(stampPath)) return assetPaths;

            return assetPaths.Concat(new[] { stampPath }).ToArray();
        }

        private static string _firstPrefabWithSdkComponent(string[] assetPaths)
        {
            foreach (var path in assetPaths)
            {
                if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                foreach (var behaviour in prefab.GetComponentsInChildren<MonoBehaviour>(true))
                    if (behaviour != null && behaviour.GetType().Namespace == "Raum.Sdk") return path;
            }

            return null;
        }

        private static string _ensureStampAsset()
        {
            var path = AssetDatabase.GUIDToAssetPath(StampGuid);
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                Debug.LogError("[RAUM SDK] Version stamp raum_sdk_stamp.json is missing — bundles are built without it. Re-import the SDK.");
                return null;
            }

            // The SDK delivery writes the json from SdkVersion.cs (SDK-153); the hook only verifies it. A mismatch means the
            // file was not written by a deploy: say so, and still build with the corrected stamp.
            var content = "{\"apiLevel\":" + SdkVersion.ApiLevel + "}\n";
            var onDisk = File.ReadAllText(path);
            if (onDisk.Trim() != content.Trim()) // git may check it out with CRLF
            {
                var level = Regex.Match(onDisk, "\"apiLevel\"\\s*:\\s*(\\d+)");
                if (!level.Success || level.Groups[1].Value != SdkVersion.ApiLevel.ToString())
                    Debug.LogError("[RAUM SDK] raum_sdk_stamp.json says apiLevel " + (level.Success ? level.Groups[1].Value : "?") + ", SdkVersion.ApiLevel is " + SdkVersion.ApiLevel
                                   + ": the SDK files in this project do not belong to the same SDK version. Get the current SDK version from RAUM. This build uses the corrected stamp.");
                File.WriteAllText(path, content);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            return path;
        }
    }

    /// <summary>Adds the scene stamp while a scene is built into a bundle (not in play mode, not in player builds).</summary>
    internal class SdkStampSceneProcessor : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            // BuildPipeline.isBuildingPlayer is also true during BuildAssetBundles — the report tells them apart.
            if (Application.isPlaying || report == null || report.summary.buildType != BuildType.AssetBundle) return;

            var stamp = new GameObject(SdkVersion.StampName + ":" + SdkVersion.ApiLevel);
            stamp.SetActive(false);
            SceneManager.MoveGameObjectToScene(stamp, scene);
        }
    }
}
