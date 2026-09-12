using UnityEngine;

namespace Blackbox.Editor.SmartMouse {
    /// <summary>
    /// Result of a successful ray/mesh intersection against a single <see cref="HoverCandidate"/>.
    /// </summary>
    public readonly struct MeshRaycastHit {
        #region Fields
        public readonly GameObject GameObject;
        public readonly float Distance;
        public readonly Vector3 Point;
        public readonly Vector3 Normal;
        #endregion
        
        #region Constructors

        public MeshRaycastHit(GameObject gameObject, float distance, Vector3 point, Vector3 normal) {
            GameObject = gameObject;
            Distance = distance;
            Point = point;
            Normal = normal;
        }
        #endregion
    }
}