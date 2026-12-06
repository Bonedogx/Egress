using System;
using UnityEngine;

namespace Blackbox.Core.Utils {
    [Serializable]
    public class RaycastSensor {
        #region Public Fields
        //Public values
        public float castLength;
        public LayerMask layerMask = 225;
        
        /// <summary>
        /// Enum that Provides the directions in which a raycast sensor should fire. 
        /// </summary>
        public enum CastDirection {
            Forward,
            Right,
            Up,
            Backwards,
            Left,
            Down
        }
        #endregion
        
        #region Private Fields
        //Private values
        private Vector3 origin = Vector3.zero;
        private Transform transform;
        private CastDirection castDirection;
        private RaycastHit hitInfo;
        #endregion
        
        #region Constructor
        // Constructor Method
        public RaycastSensor(Transform transform) {
            this.transform = transform;
        }
        #endregion

        #region Public API
        /// <summary>
        /// Cast the raycast from its origin [Transform] and gets its direction as well to return a Physics raycast method
        /// </summary>
        public void Cast() {
            Vector3 worldOrigin = transform.TransformPoint(origin);
            Vector3 worldDirection = GetCastDirection();

            Physics.Raycast(worldOrigin, worldDirection, out hitInfo, castLength, layerMask,
                QueryTriggerInteraction.Ignore);
            //Will not set off trigger colliders
        }

        //Helper Methods from the raycast 
        public bool HasDetectedHit() => hitInfo.collider != null;
        public float GetDistance() => hitInfo.distance;
        public Vector3 GetNormal() => hitInfo.normal;
        public Vector3 GetPosition() => hitInfo.point;
        public Collider GetCollider() => hitInfo.collider;
        public Transform GetTransform() => hitInfo.transform;


        /// <summary>
        /// Sets the raycast into the CastDirection Enum, Forward, Right ,Etc...
        /// </summary>
        /// <param name="direction"> Direction in witch raycast will shoot</param>
        public void SetCastDirection(CastDirection direction) => castDirection = direction;


        /// <summary>
        /// Set Raycast Origin from the position of the transform
        /// </summary>
        /// <param name="pos"></param>
        public void SetCastOrigin(Vector3 pos) => origin = transform.InverseTransformPoint(pos);
        #endregion
        
        #region Private API
        /// <summary>
        /// Gets the raycast direction by comparing what enum it is and settings its transform value to the raycast. 
        /// </summary>
        /// <returns>Returns CastDirection Enum value</returns>
        private Vector3 GetCastDirection() {
            return castDirection switch {
                CastDirection.Forward => transform.forward,
                CastDirection.Right => transform.right,
                CastDirection.Up => transform.up,
                CastDirection.Backwards => -transform.forward,
                CastDirection.Left => -transform.right,
                CastDirection.Down => -transform.up,
                _ => Vector3.zero
            };
        }
        #endregion
    }
}