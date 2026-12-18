using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using _BLX.Lib.UnityCLI;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace _BLX.Lib.AssetBundle.Scripts
{
    [UnityEngine.CreateAssetMenu(fileName = "AssetBundleBuildSettings", menuName = "ScriptableObjects/Assetbundle Build Settings", order = 0)]
    public class AssetBundleBuildSettings : ScriptableObject
    {
        [Space(30)]

        [Tooltip("Valid placeholder for the output directory are [BUNDLE], [PLATFORM]")]
        public string sharedBundlesDirectory = "SharedBundles/AssetBundles/[PLATFORM]";
        public AssetBundleDefinition[] sharedBundles;

        [Space(30)]
        public AssetBundleDefinition[] assetBundles;

        [Header("Config")]
        public bool keepSharedBundles;
        
        public bool clearDestinationFolder;
        
        public bool forceRebuild;
        public bool copySharedBundles = true;


        [Header("Platforms")]
        public bool buildWindows = true;
        public bool buildAndroid = true;
        public bool buildOSX = false;
        public bool buildIOS = false;
        public bool buildVisionOS = false;


        [Header("Output")]
        public string overrideTargetDirectory;
        [Tooltip("Adds the platform to the file name: <bundle>_android, <bundle>_standalonewindows64. Keeps the files of two platforms apart when you upload them.")]
        public bool addPlatformToFilename = true;
        [Tooltip("Adds the file extension .assetbundle.")]
        public bool useAssetBundleExtension = true;

#if UNITY_EDITOR
        private static bool _compilationRunning;
        
        private void _setCompilationStart(object o)
        {
            _compilationRunning = true;
        }
        
        private void _setCompilationStopped(object o)
        {
            _compilationRunning = false;
        }
        
        /// <summary>
        /// Batch entry point (-executeMethod). Exit code 0 = every bundle built, 1 = a bundle build failed (see the log
        /// and build-report.txt), 2 = -bundleSettings missing or no such asset (SDK-151; it used to exit 1 in every case).
        /// </summary>
        public static void BuildBundleAssets()
        {
            Debug.Log(EditorUserBuildSettings.activeBuildTarget);
            var assetPath = CommandLineManager.GetCommandLineParameter("-bundleSettings");
            Debug.Log(assetPath);

            if (string.IsNullOrEmpty(assetPath))
            {
                Debug.LogError("-bundleSettings <name or path of the AssetBundleBuildSettings asset> is missing.");
                EditorApplication.Exit(2);
                return;
            }

            var settings = _findBundleSettingsAsset(assetPath);
            if (settings == null)
            {
                Debug.LogError($"Could not find AssetBundleBuildSettings asset for '{assetPath}'.");
                EditorApplication.Exit(2);
                return;
            }

            Debug.Log($"Using AssetBundleBuildSettings asset: {AssetDatabase.GetAssetPath(settings)}");

            settings.buildAndroid = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android;
            settings.buildWindows = EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64;
            settings.buildOSX = EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneOSX;
            settings.buildIOS = EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS;
            settings.buildVisionOS = EditorUserBuildSettings.activeBuildTarget == BuildTarget.VisionOS;

            var built = settings.BuildBundles();
            EditorApplication.Exit(built ? 0 : 1);
        }

        // SDK-151: result of the last BuildBundles run — one line per bundle and platform, written next to the output
        private bool _lastBuildFailed;
        private readonly List<string> _buildReport = new List<string>();

        /// <summary>The build report of the last BuildBundles run, one line per bundle and platform (OK / FAILED).</summary>
        public IReadOnlyList<string> LastBuildReport => _buildReport;

        private static AssetBundleBuildSettings _findBundleSettingsAsset(string assetPath)
        {
            if (string.IsNullOrWhiteSpace(assetPath))
                return null;

            var searchPath = assetPath.Replace('\\', '/').Trim();
            if (searchPath.IndexOf(".asset", StringComparison.Ordinal) < 0)
                searchPath += ".asset";

            var assets = AssetDatabase.FindAssets($"t:{nameof(AssetBundleBuildSettings)}");

            foreach (var guid in assets)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid).Replace('\\', '/');
                Debug.Log(path);

                if (path.EndsWith(searchPath, StringComparison.OrdinalIgnoreCase))
                {
                    Debug.Log("Found path");
                    var settings = AssetDatabase.LoadAssetAtPath<AssetBundleBuildSettings>(path);

                    return settings;
                }
            }

            Debug.LogError($"Nothing found for {assetPath}");


            return null;
        }

        
        /// <summary>Builds every included bundle for every target platform. False when any bundle build failed (SDK-151).</summary>
        public bool BuildBundles()
        {
            _compilationRunning = false;
            _lastBuildFailed = false;
            _buildReport.Clear();

            // F12: stop before building what would load wrong in RAUM (missing XR setup) or build nothing at all
            if (!_checkBeforeBuild(_getTargetPlatforms()))
            {
                _writeBuildReport();
                return false;
            }

            UnityEditor.Compilation.CompilationPipeline.compilationStarted -= _setCompilationStart;
            UnityEditor.Compilation.CompilationPipeline.compilationFinished -= _setCompilationStopped;

            UnityEditor.Compilation.CompilationPipeline.compilationStarted += _setCompilationStart;
            UnityEditor.Compilation.CompilationPipeline.compilationFinished += _setCompilationStopped;

            Debug.Log("Build bundles");

            var platforms = _getTargetPlatforms();

            // No platform ticked: nothing to build, and platforms[0] below would throw
            if (platforms.Length == 0)
            {
                Debug.LogError("No target platform selected: tick at least one platform in the AssetBundleBuildSettings asset.");
                _buildReport.Add("FAILED  no target platform selected");
                _lastBuildFailed = true;
            }

#if UNITY_EDITOR_WIN
            // _setTargetPlatform switches the Standalone scripting backend per platform: put the project's own value back
            // at the end, so a bundle build leaves ProjectSettings unchanged
            _origImplementation = PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone);
#endif

            foreach (var platform in platforms)
            {
                //await _setTargetPlatform(platform);
                _setTargetPlatform(platform);
                
                var sharedBundleBuilds = new List<AssetBundleBuild>();

                var activeShareBundles = sharedBundles?.Where(s => s != null && s.includeInBuild).ToList();
            
                var activeBundles = assetBundles?.Where(s => s != null && s.includeInBuild).ToList();
                if (activeBundles != null)
                {
                    foreach (var assetBundle in activeBundles)
                    {
                        if (assetBundle == null)
                        {
                            continue;
                        }
                        Debug.Log($"Build bundle {assetBundle.BundleName} for {platform}");

                        //await WaitForEditor();
                        
                        _buildBundles(new List<AssetBundleDefinition>(){assetBundle}, activeShareBundles, platform, keepSharedBundles);
                    }
                }
                
                if (sharedBundles != null && sharedBundles.Length > 0)
                {
                    //if (assetBundles == null || assetBundles.Length == 0 || assetBundles.All(b => !b.includeInBuild))
                    {
                        _buildBundles(null, activeShareBundles, platform, true);
                    }
                }
            }
            
            //await _setTargetPlatform(platforms[0]);
            if (platforms.Length > 0)
                _setTargetPlatform(platforms[0]);

#if UNITY_EDITOR_WIN
            if (PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone) != _origImplementation)
                PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, _origImplementation);
#endif

            Debug.Log("Finish building bundles" + (_lastBuildFailed ? " — FAILED, see build-report.txt" : ""));

            UnityEditor.Compilation.CompilationPipeline.compilationStarted -= _setCompilationStart;
            UnityEditor.Compilation.CompilationPipeline.compilationFinished -= _setCompilationStopped;

            _writeBuildReport();

            return !_lastBuildFailed;
        }

        // SDK-151: the report next to the output, so a batch run can be judged without reading the log
        private void _writeBuildReport()
        {
            try
            {
                var reportPath = $"{_getRootPath()}/build-report.txt";
                Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
                File.WriteAllText(reportPath, string.Join("\n", _buildReport) + "\n");
                Debug.Log($"Build report: {reportPath}");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Could not write the build report: {e.Message}");
            }
        }

        /// <summary>
        /// False (FAILED lines in the report, an error per problem, a dialog outside batch mode) when no definition has
        /// Include In Build ticked, or a target platform lacks its XR setup (XrBuildCheck).
        /// </summary>
        private bool _checkBeforeBuild(BuildTarget[] platforms)
        {
            var problems = new List<string>();
            var hasBundles = assetBundles != null && assetBundles.Any(b => b != null && b.includeInBuild);
            var hasShared = sharedBundles != null && sharedBundles.Any(b => b != null && b.includeInBuild);
            if (!hasBundles && !hasShared)
                problems.Add("no AssetBundle Definition in this settings asset has Include In Build ticked: nothing would be built");

            foreach (var platform in platforms)
                foreach (var problem in XrBuildCheck.Problems(platform))
                    problems.Add($"{platform}: {problem}. Bundles built so miss the VR shader variants (on Quest one eye only)");

            if (problems.Count == 0) return true;

            foreach (var problem in problems)
            {
                Debug.LogError("Bundle build stopped: " + problem);
                _buildReport.Add("FAILED  " + problem);
            }
            _lastBuildFailed = true;

            if (!Application.isBatchMode)
                EditorUtility.DisplayDialog("Bundle build stopped",
                    string.Join("\n\n", problems) + "\n\nNothing was built. RAUM > Building Blocks > Check lists it too.", "OK");
            return false;
        }

        
        public void _buildBundles(List<AssetBundleDefinition> assetBundleDefinitions, List<AssetBundleDefinition> sharedBundleDefinitions, BuildTarget platform, bool keepSharedBundles = true)
        {
            // A definition that names no existing asset throws here, before the build's try below: it must fail the run
            // the same way (FAILED line in build-report.txt, exit 1, no older output left) instead of aborting it
            // (measured 2026-11-25, release test SDK-151: no report, the previous bundles stayed in the output folder)
            List<AssetBundleBuild> assetBundleBuilds, sharedBundleBuilds;
            try
            {
                assetBundleBuilds = _getBuildList(assetBundleDefinitions);
                sharedBundleBuilds = _getBuildList(sharedBundleDefinitions);
            }
            catch (Exception e)
            {
                _recordFailure(assetBundleDefinitions, platform, e);
                return;
            }

            var compression = AssetBundleDefinition.CompressOptionsEnum.ChunkBasedCompression;
            if (assetBundleDefinitions != null && assetBundleDefinitions.Count > 0)
                compression = assetBundleDefinitions[0].compression;

            //await Task.Delay(500);

            //await WaitForEditor();
           

            // Build final build list
            var finalList = new List<AssetBundleBuild>();
            if(assetBundleBuilds != null && assetBundleBuilds.Count > 0)
                finalList.AddRange(assetBundleBuilds);
            if(sharedBundleBuilds != null && sharedBundleBuilds.Count > 0)
                finalList.AddRange(sharedBundleBuilds);

            // Create temp working folder
            var tempWorkingFolder = $"{Application.temporaryCachePath}/{UnityEngine.Random.Range(1111111, 9999999)}";
            var tempWorkingFolderPlatform = $"{tempWorkingFolder}/{platform.ToString()}";
            _createDirectory(tempWorkingFolderPlatform);

            // Build bundles
            try
            {
                var buildSettings = BuildAssetBundleOptions.None;

                switch (compression)
                {
                    case AssetBundleDefinition.CompressOptionsEnum.Uncompressed:
                        buildSettings |= BuildAssetBundleOptions.UncompressedAssetBundle;
                        break;
                    case AssetBundleDefinition.CompressOptionsEnum.StandardCompression:
                        // Nothing to set here. Is default
                        break;
                    case AssetBundleDefinition.CompressOptionsEnum.ChunkBasedCompression:
                        buildSettings |= BuildAssetBundleOptions.ChunkBasedCompression;
                        break;
                }
                if (forceRebuild)
                    buildSettings |= BuildAssetBundleOptions.ForceRebuildAssetBundle;

                // Get path config
                var rootPath = _getRootPath();
                (string finalOutputPath, string sharedBundlesPath, string bundleName) =
                    _prepareDirectories(assetBundleDefinitions, platform);

                if (!forceRebuild && Directory.Exists(sharedBundlesPath) && copySharedBundles && sharedBundleDefinitions != null && sharedBundleDefinitions.Count > 0)
                {
                    foreach (var file in Directory.GetFiles($"{sharedBundlesPath}"))
                    {
                        File.Copy(file, Path.Combine(tempWorkingFolderPlatform, Path.GetFileName(file)));
                    }
                }
                
                var result = AssetBundleBuilder.Build(tempWorkingFolderPlatform, finalList.ToArray(), buildSettings, platform);

                if (!result.Successful)
                {
                    Debug.LogError("AssetBundle build failed");
                    throw new InvalidOperationException("AssetBundle build failed");
                }


                // Log results
                Debug.Log(
                    $"Assetbundle: {bundleName} Platform: {platform} duration: {result.Duration} seconds\n{result.AssetDetails}");
                System.IO.File.WriteAllText($"{rootPath}/{bundleName}_assetlog.{platform}.txt", result.AssetDetails);

                // Manage shared bundles after regular build
                if (sharedBundleBuilds != null)
                {
                    var hasBundles = assetBundleBuilds != null && assetBundleBuilds.Count > 0;
                    foreach (var sharedBundle in sharedBundleBuilds)
                    {
                        _parseSharedBundle($"{tempWorkingFolderPlatform}/{sharedBundle.assetBundleName}",
                            $"{sharedBundlesPath}/{sharedBundle.assetBundleName}", keepSharedBundles,
                            copySharedBundles && hasBundles);
                        _parseSharedBundle($"{tempWorkingFolderPlatform}/{sharedBundle.assetBundleName}.manifest",
                            $"{sharedBundlesPath}/{sharedBundle.assetBundleName}.manifest", keepSharedBundles,
                            copySharedBundles && hasBundles);
                        _parseSharedBundle($"{tempWorkingFolderPlatform}/{platform}", $"{sharedBundlesPath}/{platform}",
                            keepSharedBundles, copySharedBundles && hasBundles);
                        _parseSharedBundle($"{tempWorkingFolderPlatform}/{platform}.manifest",
                            $"{sharedBundlesPath}/{platform}.manifest", keepSharedBundles,
                            copySharedBundles && hasBundles);
                    }
                }


                // Move files to target directory
                var files = Directory.GetFiles(tempWorkingFolderPlatform);
                foreach (var file in files)
                {
                    var fileName = Path.GetFileName(file);
                    _moveFile(file, $"{finalOutputPath}/{fileName}");
                }


                if (assetBundleBuilds != null && assetBundleBuilds.Count > 0)
                {
                    string outputBundleFilePath = $"{finalOutputPath}/{bundleName}";
                    string finalBundleFilePath = outputBundleFilePath;

                    // Add .platform
                    if (addPlatformToFilename)
                    {
                        finalBundleFilePath += $"_{platform.ToString().ToLower()}";
                    }
                
                    // Add .assetbundle extension
                    if (useAssetBundleExtension)
                    {
                        finalBundleFilePath += ".assetbundle";
                    }

                    if (outputBundleFilePath != finalBundleFilePath)
                    {
                        _moveFile(outputBundleFilePath, finalBundleFilePath);

                        var manifestPath = $"{outputBundleFilePath}.manifest";
                        var finalManifestPath = $"{finalBundleFilePath.Replace(".assetbundle", "")}.manifest";
                        
                        if(File.Exists(manifestPath) && manifestPath != finalManifestPath)
                            _moveFile(manifestPath, finalManifestPath);
                    }

                    if (platform == BuildTarget.StandaloneWindows64)
                    {
                        foreach (var definition in assetBundleDefinitions)
                        {
                            definition.assetBundleFile = finalBundleFilePath;
                        }
                    }

                    _buildReport.Add($"OK {platform} {bundleName} -> {finalBundleFilePath}");
                }
                else _buildReport.Add($"OK {platform} shared bundles -> {sharedBundlesPath}");
            }
            catch (Exception e)
            {
                _recordFailure(assetBundleDefinitions, platform, e);
            }
            finally
            {
                _deleteDirectory(tempWorkingFolder);
            }
        }


        private void _parseSharedBundle(string sourceFile, string targetFile, bool keep, bool copy)
        {
            if (System.IO.File.Exists(sourceFile))
            {
                if (copy && !string.IsNullOrEmpty(targetFile))
                {
                    if(System.IO.Path.GetDirectoryName(targetFile) is var directoryName && !string.IsNullOrEmpty(directoryName))
                        _createDirectory(directoryName);

                    System.IO.File.Copy(sourceFile, targetFile, true);
                }

                if(!keep)
                    System.IO.File.Delete(sourceFile);
            }

        }

        #region Path

        private void _moveFile(string originalFilePath, string newFilePath)
        {
            if (System.IO.File.Exists(originalFilePath))
            {
                if (System.IO.File.Exists(newFilePath))
                    System.IO.File.Delete(newFilePath);

                System.IO.File.Move(originalFilePath, newFilePath);
            }
        }
        
        
        private void _createDirectory(string directory)
        {
            if (!System.IO.Directory.Exists(directory))
                System.IO.Directory.CreateDirectory(directory);
        }
        
        
        private void _deleteDirectory(string directory, bool recursive = true)
        {
            if (System.IO.Directory.Exists(directory))
                System.IO.Directory.Delete(directory, recursive);
        }

        private string _getRootPath()
        {
            var rootPath =  $"{Application.dataPath.Replace("/Assets", "")}/AssetBundles/";

            if (!string.IsNullOrEmpty(overrideTargetDirectory))
                rootPath = overrideTargetDirectory;

            return rootPath;
        }

        // SDK-151: a failed bundle fails the run (exit code 1 in batch mode) instead of passing in silence, and its
        // output folder of this platform is emptied: an older bundle left there would look like this build's result.
        // Shared bundles keep their folder (other bundles' builds use it).
        private void _recordFailure(List<AssetBundleDefinition> assetBundleDefinitions, BuildTarget platform, Exception e)
        {
            _lastBuildFailed = true;
            var bundle = assetBundleDefinitions != null && assetBundleDefinitions.Count > 0 ? assetBundleDefinitions[0] : null;
            var names = bundle != null
                ? string.Join(", ", assetBundleDefinitions.Select(d => d != null ? d.BundleName : "?"))
                : "shared bundles";
            _buildReport.Add($"FAILED {platform} {names}: {e.Message}");
            Debug.LogException(e);

            if (bundle == null) return;
            try
            {
                var outputPath = _outputPathOf(bundle, platform);
                if (Directory.Exists(outputPath)) _deleteDirectory(outputPath);
            }
            catch (Exception cleanup)
            {
                Debug.LogWarning($"Could not clear the output of the failed bundle: {cleanup.Message}");
            }
        }

        private string _outputPathOf(AssetBundleDefinition bundle, BuildTarget platform)
        {
            var bundleName = bundle.BundleName;
            return $"{_getRootPath()}/{_parsePlaceHolder(bundle.relativeOutputPath, $"{bundleName}/AssetBundles/{platform.ToString()}", bundleName, platform)}";
        }

        private (string outputPath, string sharedBundlesPath, string bundleName) _prepareDirectories(List<AssetBundleDefinition> assetBundleDefinitions, BuildTarget platform)
        {
            var rootPath = _getRootPath();
            
            string bundleName = String.Empty;
            string outputPath = String.Empty;
            if (assetBundleDefinitions != null && assetBundleDefinitions.Count > 0)
            {
                var bundle = assetBundleDefinitions[0];
                bundleName = bundle.BundleName;
                outputPath = _outputPathOf(bundle, platform);
            }
            
            string sharedBundlesPath = String.Empty;
            sharedBundlesPath = $"{rootPath}/{_parsePlaceHolder(sharedBundlesDirectory, $"SharedBundles/AssetBundles/{platform.ToString()}", bundleName, platform)}";

            if (clearDestinationFolder)
                _deleteDirectory(outputPath);

            _createDirectory(outputPath);

            return (outputPath, sharedBundlesPath, bundleName);
        }


        private string _parsePlaceHolder(string path, string defaultPath, string bundleName, BuildTarget platform)
        {
            if (string.IsNullOrEmpty(path))
            {
                Debug.Log("default path");
                return defaultPath;
            }
            
            StringBuilder finalPath = new StringBuilder();
            finalPath.Append(path);

            if (!_replacePlaceHolder(finalPath, "bundle", bundleName))
            {
                //Debug.LogError("bundle not found");
            }
            
            if (!_replacePlaceHolder(finalPath, "platform", platform.ToString()))
            {
                Debug.LogError("platform not found");
                
                throw new System.Exception("Missing platform placeholder");
            }

            return finalPath.ToString();
        }


        private bool _replacePlaceHolder(StringBuilder sb, string searchString, string newValue)
        {
            if (!string.IsNullOrEmpty(sb.ToString()) &&
                sb.ToString().ToLower().IndexOf(searchString, StringComparison.Ordinal) > -1)
            {
                sb.Replace($"[{searchString.ToLower()}]", newValue);
                sb.Replace($"[{searchString.ToUpper()}]", newValue);
                sb.Replace($"{{{searchString.ToLower()}}}", newValue);
                sb.Replace($"{{{searchString.ToUpper()}}}", newValue);
                
                return true;
            }

            return false;
        }

        #endregion
        

        private ScriptingImplementation _origImplementation;
        private void _setTargetPlatform(BuildTarget platform)
        {
#if UNITY_EDITOR_WIN
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,
                platform != BuildTarget.StandaloneOSX
                    ? ScriptingImplementation.IL2CPP
                    : ScriptingImplementation.Mono2x);
#endif

            if (EditorUserBuildSettings.activeBuildTarget == platform) return;
            
            Debug.Log($"Set active build platform {platform}");
            
            AssetDatabase.Refresh();

            if(platform == BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget (BuildTargetGroup.Android, platform);
            else if(platform == BuildTarget.StandaloneWindows64)
                EditorUserBuildSettings.SwitchActiveBuildTarget (BuildTargetGroup.Standalone, platform);
            else if(platform == BuildTarget.StandaloneOSX)
                EditorUserBuildSettings.SwitchActiveBuildTarget (BuildTargetGroup.Standalone, platform);
            else if(platform == BuildTarget.iOS)
                EditorUserBuildSettings.SwitchActiveBuildTarget (BuildTargetGroup.iOS, platform);
            else if(platform == BuildTarget.VisionOS)
                EditorUserBuildSettings.SwitchActiveBuildTarget (BuildTargetGroup.VisionOS, platform);

            AssetDatabase.Refresh();
        }


        private static bool IsEditorBusy()
        {
            return EditorApplication.isUpdating || EditorApplication.isCompiling || _compilationRunning;
        }
        
        private static async Task WaitForEditor()
        {
            while (IsEditorBusy())
            {
                Debug.Log("Busy");
                await Task.Delay(500);
            }
        }


        private BuildTarget[] _getTargetPlatforms()
        {
            var platforms = new List<BuildTarget>();

            if (buildWindows)
                _addPlatform(ref platforms, BuildTarget.StandaloneWindows64);
            
            if (buildAndroid)
                _addPlatform(ref platforms, BuildTarget.Android);
            
            if (buildOSX)
                _addPlatform(ref platforms, BuildTarget.StandaloneOSX);
            
            if (buildIOS)
                _addPlatform(ref platforms, BuildTarget.iOS);
            
            if (buildVisionOS)
                _addPlatform(ref platforms, BuildTarget.VisionOS);

            return platforms.ToArray();
        }

        private void _addPlatform(ref List<BuildTarget> platformList, BuildTarget platform)
        {
            if(platform == EditorUserBuildSettings.activeBuildTarget)
                platformList.Insert(0, platform);
            else
                platformList.Add(platform);
        }

        
        private List<AssetBundleBuild> _getBuildList(List<AssetBundleDefinition> assetBundleDefinitions)
        {
            var sharedBundleBuilds = new List<AssetBundleBuild>();

            if (assetBundleDefinitions != null)
                foreach (var definition in assetBundleDefinitions)
                {
                    if (definition == null || !definition.includeInBuild) continue;

                    var assetPaths = definition.GetAssetPaths();
                    if (AssetBundleBuildHooks.ProcessAssetPaths != null)
                        assetPaths = AssetBundleBuildHooks.ProcessAssetPaths(assetPaths);

                    var build = AssetBundleUtils.GetAssetBuild(definition.BundleName, assetPaths);

                    sharedBundleBuilds.Add(build);
                }

            return sharedBundleBuilds;
        }
#endif
    }
}