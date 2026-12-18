using System;

namespace _BLX.Lib.AssetBundle.Scripts
{
    /// <summary>
    /// Extension points of the bundle build, set by editor code of the project (e.g. the RAUM SDK adds its version
    /// stamp to every non-scene bundle). Keeps this library free of project references.
    /// </summary>
    public static class AssetBundleBuildHooks
    {
        /// <summary>
        /// Called per bundle with its asset paths (one scene, or prefabs/assets); returns the paths to build. Scene
        /// bundles must stay scene-only (Unity does not allow mixing scenes and assets in one bundle).
        /// </summary>
        public static Func<string[], string[]> ProcessAssetPaths;
    }
}
