#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;

namespace _BLX.Lib.AssetBundle.Scripts
{
    /// <summary>
    /// The XR setup a bundle build needs (F12). Without the OpenXR and XR Plug-in Management packages and an active
    /// OpenXR loader for the target, Unity strips the stereo shader variants (STEREO_MULTIVIEW_ON on Quest: content
    /// renders on one eye only) and URP strips light and shadow variants; the build itself reports nothing. Measured
    /// 2026-12-15 on Unity 6000.3. The OpenXR Render Mode must stay Single Pass Instanced as delivered: the app renders
    /// both eyes in one pass. Reflection only, so this compiles in a project without the packages. Used by
    /// AssetBundleBuildSettings.BuildBundles (stops the build) and the SDK Check (xr-setup-missing).
    /// </summary>
    public static class XrBuildCheck
    {
        private const string LoaderSettingsKey = "com.unity.xr.management.loader_settings";
        private const int SinglePassInstanced = 1; // OpenXRSettings.RenderMode.SinglePassInstanced

        /// <summary>The problems for bundles of this target, empty when its XR setup is complete. macOS and iOS need none.</summary>
        public static List<string> Problems(BuildTarget target)
        {
            var problems = new List<string>();
            switch (target)
            {
                case BuildTarget.Android:
                case BuildTarget.StandaloneWindows64:
                case BuildTarget.StandaloneWindows:
                    var group = target == BuildTarget.Android ? BuildTargetGroup.Android : BuildTargetGroup.Standalone;
                    var label = target == BuildTarget.Android ? "Android" : "Windows";
                    if (FindType("UnityEngine.XR.OpenXR.OpenXRLoader") == null)
                        problems.Add("the package OpenXR (com.unity.xr.openxr) is missing");
                    if (FindType("UnityEngine.XR.Management.XRGeneralSettings") == null)
                    {
                        problems.Add("the package XR Plug-in Management (com.unity.xr.management) is missing");
                        break;
                    }
                    if (!HasActiveLoader(group, "OpenXRLoader"))
                        problems.Add($"OpenXR is not ticked for {label} (Project Settings > XR Plug-in Management)");
                    var renderMode = OpenXrRenderMode(group);
                    if (renderMode.HasValue && renderMode.Value != SinglePassInstanced)
                        problems.Add($"the OpenXR Render Mode for {label} is not Single Pass Instanced (Project Settings > XR Plug-in Management > OpenXR)");
                    break;
                case BuildTarget.VisionOS:
                    if (FindType("UnityEngine.XR.Management.XRGeneralSettings") == null)
                        problems.Add("the package XR Plug-in Management (com.unity.xr.management) is missing");
                    else if (!HasActiveLoader(BuildTargetGroup.VisionOS, null))
                        problems.Add("no XR loader is ticked for visionOS (Project Settings > XR Plug-in Management)");
                    break;
            }
            return problems;
        }

        /// <summary>Whether XR Plug-in Management has an active loader for the group; loaderTypeName null = any loader.</summary>
        private static bool HasActiveLoader(BuildTargetGroup group, string loaderTypeName)
        {
            if (!EditorBuildSettings.TryGetConfigObject(LoaderSettingsKey, out UnityEngine.Object perTarget) || perTarget == null)
                return false;
            var settings = perTarget.GetType().GetMethod("SettingsForBuildTarget", new[] { typeof(BuildTargetGroup) })
                ?.Invoke(perTarget, new object[] { group });
            var manager = settings?.GetType().GetProperty("AssignedSettings")?.GetValue(settings);
            if (!(manager?.GetType().GetProperty("activeLoaders")?.GetValue(manager) is IEnumerable loaders))
                return false;
            foreach (var loader in loaders)
                if (loader is UnityEngine.Object o && o != null && (loaderTypeName == null || o.GetType().Name == loaderTypeName))
                    return true;
            return false;
        }

        /// <summary>The serialized OpenXR Render Mode of the group (0 Multi Pass, 1 Single Pass Instanced); null = unknown.</summary>
        private static int? OpenXrRenderMode(BuildTargetGroup group)
        {
            var settings = FindType("UnityEngine.XR.OpenXR.OpenXRSettings")
                ?.GetMethod("GetSettingsForBuildTargetGroup", new[] { typeof(BuildTargetGroup) })
                ?.Invoke(null, new object[] { group }) as UnityEngine.Object;
            if (settings == null) return null;
            var property = new SerializedObject(settings).FindProperty("m_renderMode");
            return property?.intValue;
        }

        private static Type FindType(string fullName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType(fullName, false);
                if (type != null) return type;
            }
            return null;
        }
    }
}
#endif
