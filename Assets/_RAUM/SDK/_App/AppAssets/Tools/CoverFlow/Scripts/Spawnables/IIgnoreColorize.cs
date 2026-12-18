using System.Collections.Generic;
using UnityEngine;

namespace _App.AppAssets.Tools.CoverFlow.Scripts.Spawnables
{
    public interface IIgnoreColorize
    {
        List<Renderer> ExcludedRenderers { get; } 
    }
}