using UnityEngine;
using UnityEngine.ProBuilder;

namespace SkunkWorks.Tools.Brush {
    /// <summary>Builds the ProBuilder mesh for a brush that fills the given world-space bounds. Add wedge/cylinder/etc. by implementing this.</summary>
    public interface IBrushFactory {
        string DisplayName { get; }
        ProBuilderMesh Create(Bounds bounds);
    }
}
