using System.Collections.Generic;
using UnityEngine;

namespace SkunkWorks.Booleans {
    /// <summary>The outcome of a boolean: a mesh in the solid's LOCAL space plus one material per submesh.</summary>
    public sealed class BooleanResult {
        public Mesh Mesh { get; }
        public Material[] Materials { get; }

        public BooleanResult(Mesh mesh, Material[] materials) {
            Mesh = mesh;
            Materials = materials;
        }
    }

    /// <summary>
    /// Swappable boolean backend. The default lives in its own assembly (ProBuilder's CSG) so the core tool
    /// never touches a specific CSG library and a backend problem can't break the rest of SkunkWorks.
    /// </summary>
    public interface IBooleanSolver {
        /// <summary>Subtracts every cutter from the solid. Returns null on failure. Caller owns the returned mesh.</summary>
        BooleanResult Subtract(GameObject solid, IReadOnlyList<GameObject> cutters);
    }
}
