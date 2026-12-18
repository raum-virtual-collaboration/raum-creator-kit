using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _BLX.Lib.AssetBundle.Scripts
{
    public class AssetBundleLoader : MonoBehaviour
    {
        [SerializeField] private string path;

        private async void Start()
        {
            if (!string.IsNullOrEmpty(path))
            {
                if (path.IndexOf("http://", StringComparison.Ordinal) > -1 ||
                    path.IndexOf("https://", StringComparison.Ordinal) > -1)
                {
                    await AssetBundleUtils.DownloadBundle(path, true, LoadSceneMode.Additive);
                    Debug.Log($"Done loading {path}");
                }
                else
                    AssetBundleUtils.LoadBundle(path, true);
            }
        }
    }
}