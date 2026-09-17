using System;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.SmartMouse {
    /// <summary>
    /// Shared "closest hit under the cursor" query built on SmartMouseCandidateCache and
    /// MeshTriangleRaycaster. Surface Snap and the Measure tool both only need the single nearest
    /// intersection (unlike hover selection, which needs the whole stack for scroll-cycling), so this
    /// is the one place that logic lives.
    /// </summary>
    public static class SmartMouseRaycast {
        #region Public API
        /// <summary>
        /// Raycasts the shared candidate cache and returns the closest hit, if any. Pass
        /// <paramref name="exclude"/> to skip candidates belonging to specific transforms (e.g. the
        /// objects currently being dragged by Surface Snap).
        /// </summary>
        public static bool TryRaycastNearest(Vector2 mouseScreenPosition, out MeshRaycastHit hit, Func<Transform, bool> exclude = null) {
            hit = default;

            Ray ray = HandleUtility.GUIPointToWorldRay(mouseScreenPosition);
            float closestDistance = float.MaxValue;
            bool found = false;

            foreach (HoverCandidate candidate in SmartMouseCandidateCache.Candidates) {
                if (candidate.GameObject == null) continue;
                if (exclude != null && exclude(candidate.Transform)) continue;
                if (!candidate.GameObject.TryGetComponent(out Renderer renderer)) continue;

                Bounds bounds = renderer.bounds;
                if (!bounds.IntersectRay(ray, out float boundsDistance) ||
                    boundsDistance > SmartMouseSettings.MaxRaycastDistance) {
                    continue;
                }

                if (!MeshTriangleRaycaster.Raycast(ray, candidate.Transform, candidate.Mesh,
                        SmartMouseSettings.MaxTriangleCount, out MeshRaycastHit candidateHit) ||
                    candidateHit.Distance >= closestDistance) {
                    continue;
                }

                closestDistance = candidateHit.Distance;
                hit = candidateHit;
                found = true;
            }

            return found;
        }
        #endregion
    }
}