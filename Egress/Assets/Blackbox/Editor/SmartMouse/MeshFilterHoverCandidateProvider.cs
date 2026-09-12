using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.Editor.SmartMouse {
    /// <summary>
    /// Default candidate provider - collects every enabled MeshRenderer/MeshFilter pair in the currently
    /// loaded scenes with a valid, readable sharedMesh. Skinned meshes are intentionally out of scope here;
    /// add a separate IHoverCandidateProvider for SkinnedMeshRenderer if/when that's needed.
    /// </summary>
    public class MeshFilterHoverCandidateProvider : IHoverCandidateProvider {
        #region Public API

        public IEnumerable<HoverCandidate> GetCandidates() {
            MeshFilter[] filters = Object.FindObjectsByType<MeshFilter>();

            foreach (MeshFilter filter in filters) {
                if (filter == null || filter.sharedMesh == null) continue;
                if(!filter.TryGetComponent(out MeshRenderer meshRenderer) || !meshRenderer.enabled) continue;
                if ((filter.gameObject.hideFlags & HideFlags.HideInHierarchy) != 0) continue;
                
                yield return new HoverCandidate(filter.gameObject, filter.transform, filter.sharedMesh);
            }
        }
        #endregion
    }
}