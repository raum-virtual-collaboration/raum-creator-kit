using UnityEngine;
using UnityEngine.Rendering;

public class OptimizePerformance : MonoBehaviour
{
    public Transform probeAnchor;

    Renderer[] renderers;

    // Start is called before the first frame update
    void OnEnable()
    {
        UpdateMeshes();
    }

    public void UpdateMeshes()
    {
        renderers = GetComponentsInChildren<Renderer>(true);

        for (int i = 0; i < renderers.Length; i++)
        {
            if(probeAnchor!= null)
                renderers[i].probeAnchor = probeAnchor;
            renderers[i].reflectionProbeUsage = renderers[i].reflectionProbeUsage != ReflectionProbeUsage.Off ? UnityEngine.Rendering.ReflectionProbeUsage.Simple : ReflectionProbeUsage.Off;
        }
    }
}