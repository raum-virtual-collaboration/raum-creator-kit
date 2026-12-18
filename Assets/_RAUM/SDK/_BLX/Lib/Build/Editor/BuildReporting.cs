using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace _BLX.Lib.Build.Editor
{
    public static class BuildReporting
    {
        [MenuItem("RAUM Build Tools/Print Build file sizes")]
        public static void BuildAllBundles()
        {
            Debug.Log(GetAssetDetails());
        }

        
        public static string GetAssetDetails()
        {
            return GetAssetDetails(_getLastReport());
        }
       
        
        public static BuildReport GetBuildReport()
        {
            return _getLastReport();
        }
        
        public static BuildSummary GetBuildSummery()
        {
            var report = _getLastReport();
            return report != null ? report.summary : default;
        }
        
  
        public static string GetAssetDetails(BuildReport report)
        {
            if (report != null)
            {
                var sb = new StringBuilder();
                sb.AppendLine($"Build result   : {report.summary.result}\tBuild size     : {report.summary.totalSize}\tBuild time     : {report.summary.totalTime}");
                sb.AppendLine("");

                foreach (var asset in _parsePackedAssets(report))
                {
                    var path = asset.path.PadRight(150, '.' );
                    var size = $"{(asset.size / 1024f / 1024f).ToString("F2")} Mb";
                    string line = $"{path} \t {size}";
                    sb.AppendLine(line);
                }
                sb.AppendLine("Cut off below 4kb file size");

                return sb.ToString();

            }
            else
            {
                // Certain errors like invalid input can fail the build immediately, with no BuildReport written
                return "AssetBundle build failed";
            }
        }
        
        private static BuildReport _getLastReport()
        {
            const string lastReport = "Library/LastBuild.buildreport";
            // The archive copy lives under Logs/ (outside Assets/): no asset import, nothing that grows in the project
            const string buildReportDir = "Logs/BuildReports";

            if (!File.Exists(lastReport))
                return null;

            try
            {
                Directory.CreateDirectory(buildReportDir);
                var date = File.GetLastWriteTime(lastReport);
                var copyPath = buildReportDir + "/Build_" +
                               date.ToString("yyyy-MM-dd_HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture) + ".buildreport";
                File.Copy(lastReport, copyPath, true);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Could not keep a copy of the build report: {e.Message}");
            }

            try
            {
                // Loads the report straight from Library/, it needs no asset path
                var objects = UnityEditorInternal.InternalEditorUtility.LoadSerializedFileAndForget(lastReport);
                return objects?.OfType<BuildReport>().FirstOrDefault();
            }
            catch (Exception e)
            {
                Debug.LogError("Failed to load the build report");
                Debug.LogException(e);
                return null;
            }
        }


        private static List<AssetEntry> _parsePackedAssets(BuildReport report)
        {
            var assets = new List<AssetEntry>();
            var outputFiles = new Dictionary<string, int>();
            var assetTypes = new Dictionary<string, int>();
            foreach (var packedAsset in report.packedAssets)
            {
                outputFiles[packedAsset.shortPath] = 0;
                var totalSizeProp = packedAsset.overhead;
                outputFiles[packedAsset.shortPath] = (int)totalSizeProp;
                foreach (var entry in packedAsset.contents)
                {
                    var asset = AssetImporter.GetAtPath(entry.sourceAssetPath);
                    var type = asset != null? asset.GetType().Name : "Unknown";
                    if (type.EndsWith("Importer"))
                        type = type.Substring(0, type.Length - 8);
                    var sizeProp = entry.packedSize;
                    if (!assetTypes.ContainsKey(type))
                        assetTypes[type] = 0;
                    outputFiles[packedAsset.shortPath] += (int)sizeProp;
                    assetTypes[type] += (int)sizeProp;
                    
                    if((int) sizeProp < 4096) continue;
                    
                    assets.Add(new AssetEntry
                    {
                        size = (int) sizeProp,
                        icon = AssetDatabase.GetCachedIcon(entry.sourceAssetPath),
                        outputFile = packedAsset.shortPath,
                        type = type,
                        path = entry.sourceAssetPath
                    });
                }
            }
            assets = assets.OrderBy(p => -p.size).ToList();
            outputFiles = outputFiles.OrderBy(p => -p.Value).ToDictionary(x => x.Key, x => x.Value);
            assetTypes = assetTypes.OrderBy(p => -p.Value).ToDictionary(x => x.Key, x => x.Value);

            return assets;
        }
        
        private struct AssetEntry
        {
            public string path;
            public int size;
            public string outputFile;
            public string type;
            public Texture icon;
        }
    }
}