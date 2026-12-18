using UnityEngine;

namespace _App.AppAssets.Tools.ToolFactory
{
    public interface IToolSpawner
    {
        Pose GetPose();
        void ConfigureTool(GameObject opResult);
        void ConfigureTools(GameObject[] opResult);
    }
}