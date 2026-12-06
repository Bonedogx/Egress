using UnityEngine;

namespace SkunkWorks.Runtime {
    /// <summary>Tags the generated child object that holds a solid's boolean-cut mesh. Safe to delete: it is rebuilt from the cutters.</summary>
    [DisallowMultipleComponent]
    public sealed class SkunkCutResult : MonoBehaviour { }
}
