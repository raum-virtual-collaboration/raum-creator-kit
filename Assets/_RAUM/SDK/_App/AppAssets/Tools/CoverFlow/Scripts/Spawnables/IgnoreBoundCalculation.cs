using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace _App.AppAssets.Tools.CoverFlow.Scripts.Spawnables
{
    /// <summary>
    /// Keeps renderers out of the size/bounds calculation of a placed 3D model (e.g. a large helper plane or an
    /// effect). Empty list = every renderer below this object (also inactive ones, looked up on each call).
    /// </summary>
    public class IgnoreBoundCalculation : MonoBehaviour, IIgnoreBoundCalculation
    {
        [Tooltip("Renderers that do not count for the model's size. Leave empty to ignore every renderer below this object.")]
        [SerializeField] private List<Renderer> excludedRenderers;

        public List<Renderer> ExcludedRenderers =>
            excludedRenderers != null && excludedRenderers.Count > 0
                ? excludedRenderers
                : GetComponentsInChildren<Renderer>(true).ToList();
    }
}
