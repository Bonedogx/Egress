using UnityEngine;

namespace Blackbox.Editor.SmartMouse {
    /// <summary>
    /// A single mesh-bearing GameObject that hover selection is allowed to raycast against.
    /// Populated by an <see cref="IHoverCandidateProvider"/> and cached by <see cref="SmartMouseHoverSelector"/>
    /// until the hierarchy changes.
    /// </summary>

    public readonly struct HoverCandidate {
        #region Fields
        public readonly GameObject GameObject;
        public readonly Transform Transform;
        public readonly Mesh Mesh;
        #endregion
        
        #region Constructors

        public HoverCandidate(GameObject gameObject, Transform transform, Mesh mesh) {
            GameObject = gameObject;
            Transform = transform;
            Mesh = mesh;
        }
        #endregion
    }
}