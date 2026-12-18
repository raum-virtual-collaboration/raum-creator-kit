using System;
using System.Diagnostics;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build.Reporting;
#endif
using UnityEngine;
using Debug = System.Diagnostics.Debug;

namespace _BLX.Lib.AssetBundle.Scripts
{
    public static class AssetBundleBuilder
    {
        public struct AssetBundleBuildResult
        {
            public bool Successful;
            public float Duration;

            public AssetBundleManifest Manifest;

            public string AssetDetails;

            public string OutputFolder;

            public void WriteLog(string logPath)
            {
                if(string.IsNullOrEmpty(logPath)) return;
                
                System.IO.File.WriteAllText(logPath, AssetDetails);
            }
        }

        #if UNITY_EDITOR
        public static AssetBundleBuildResult Build(string outputPath, AssetBundleBuild[] builds, BuildAssetBundleOptions bundleOptions, BuildTarget platform)
        {
            var sw = Stopwatch.StartNew();

            var buildResult = new AssetBundleBuildResult();

            try
            {

                buildResult.Manifest = BuildPipeline.BuildAssetBundles(
                    outputPath,
                    builds,
                    bundleOptions,
                    platform);


                buildResult.Successful = true;
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogException(e);
            }
            finally
            {
                var buildReport = _BLX.Lib.Build.Editor.BuildReporting.GetBuildReport();

                if (buildResult.Successful)
                {
                    buildResult.AssetDetails = _BLX.Lib.Build.Editor.BuildReporting.GetAssetDetails(buildReport);
                }
                else
                {
                    UnityEngine.Debug.LogError(buildReport.summary.result);
                    UnityEngine.Debug.LogError(buildReport.summary.totalErrors);
                    UnityEngine.Debug.LogError(buildReport.summary);
                }

                buildResult.Successful = buildReport.summary.result == BuildResult.Succeeded;

                var summary = buildReport.summary;

                buildResult.Duration = sw.ElapsedMilliseconds / 1000f;
            }

            return buildResult;
        }
        
        #endif
    }
}