using System.Collections.Generic;

namespace Blackbox.Editor.SmartMouse {
    /// <summary>
    /// Supplies mesh-bearing candidates for hover selection to raycast against. Implement this to add
    /// support for additional renderer types (e.g. SkinnedMeshRenderer, ParticleSystem billboard bounds)
    /// without touching the core hover/cycle/select logic in <see cref="SmartMouseHoverSelector"/>.
    /// </summary>
    public interface IHoverCandidateProvider {
        IEnumerable<HoverCandidate> GetCandidates();
    }
}