using UnityEngine;

namespace Raum.Sdk
{
    /// <summary>
    /// Reset Areas above this object leave it and everything below it as it is — e.g. a language selector, a score
    /// value or the operator's badge inside a station that is reset after every round. Its controls also stay usable
    /// while an Ordered Reset settles. Reset Areas below this object still reset what is below them.
    /// </summary>
    [SdkComponent(SdkReach.ThisDevice, SdkRole.Helper, SdkPersist.None, Group = "Stations", Order = 5,
        Description = "A Reset Area above leaves this object and everything below it alone.")]
    [DisallowMultipleComponent]
    [AddComponentMenu("RAUM/Stations/Keep On Reset")]
    public class KeepOnReset : MonoBehaviour
    {
    }
}
