using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace _App.AppAssets.Tools.CoverFlow.Scripts.Spawnables
{
    /// <summary>
    /// Keeps renderers out of the color picker of a placed 3D model. Empty list = every renderer below this object
    /// (also inactive ones, looked up on each call so late-activated parts count too).
    /// </summary>
    public class IgnoreColorization : MonoBehaviour, IIgnoreColorize
    {
        [Tooltip("Renderers that keep their original color. Leave empty to protect every renderer below this object.")]
        [SerializeField] private List<Renderer> excludedRenderers;

        public List<Renderer> ExcludedRenderers =>
            excludedRenderers != null && excludedRenderers.Count > 0
                ? excludedRenderers
                : GetComponentsInChildren<Renderer>(true).ToList();
    }
}
