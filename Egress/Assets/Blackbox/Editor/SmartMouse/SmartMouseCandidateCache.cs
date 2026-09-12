using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace Blackbox.Editor.SmartMouse {
    /// <summary>
    /// Shared, hierarchy-change-invalidated cache of raycastable mesh candidates. Hover selection and
    /// surface snapping both raycast against the same scene geometry, so this is the single place that
    /// scans the scene via IHoverCandidateProvider rather than each feature re-scanning independently.
    /// </summary>
    [InitializeOnLoad]
    public static class SmartMouseCandidateCache {
        #region Private Fields
        private static readonly List<IHoverCandidateProvider> providers = new() {
            new MeshFilterHoverCandidateProvider()
        };
 
        private static List<HoverCandidate> candidates = new();
        #endregion
 
        #region Static Constructor
        static SmartMouseCandidateCache() {
            EditorApplication.hierarchyChanged -= Refresh;
            EditorApplication.hierarchyChanged += Refresh;
            Refresh();
        }
        #endregion
 
        #region Public API
        public static IReadOnlyList<HoverCandidate> Candidates => candidates;
 
        /// <summary>Adds an additional candidate source (e.g. a future SkinnedMeshRenderer provider) and rescans immediately.</summary>
        public static void RegisterProvider(IHoverCandidateProvider provider) {
            providers.Add(provider);
            Refresh();
        }
 
        public static void Refresh() => candidates = providers.SelectMany(static provider => provider.GetCandidates()).ToList();
        #endregion

    }
}