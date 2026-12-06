using UnityEngine;

namespace Blackbox.Runtime.Movement.ZiplineSystem {
    public class ZiplinePath {
        public Vector3 StartPoint { get; private set; }
        public Vector3 EndPoint { get; private set; }

        public float Length => Vector3.Distance(StartPoint, EndPoint);

        public ZiplinePath(Vector3 startPoint, Vector3 endPoint) {
            SetPoints(startPoint, endPoint);
        }

        public void SetPoints(Vector3 startPoint, Vector3 endPoint) {
            StartPoint = startPoint;
            EndPoint = endPoint;
        }

        /// <summary>
        /// Returns a position along the path.
        /// Progress is clamped between 0 and 1.
        /// </summary>
        public Vector3 GetPosition(float progress) {
            return Vector3.Lerp(StartPoint, EndPoint, Mathf.Clamp01(progress));
        }

        /// <summary>
        /// Returns the direction of travel along the path.
        /// </summary>
        public Vector3 GetDirection() {
            return (EndPoint - StartPoint).normalized;
        }

        /// <summary>
        /// Returns the distance from the start of the path.
        /// </summary>
        public float GetDistance(float progress) {
            return Length * Mathf.Clamp01(progress);
        }

        /// <summary>
        /// Converts distance along the path into normalized progress.
        /// </summary>
        public float GetProgress(float distance) {
            if (Length <= Mathf.Epsilon)
                return 0f;

            return Mathf.Clamp01(distance / Length);
        }

        /// <summary>
        /// Returns the position at a distance from the start.
        /// </summary>
        public Vector3 GetPositionAtDistance(float distance) {
            return GetPosition(GetProgress(distance));
        }

        /// <summary>
        /// Returns whether the path has a usable length.
        /// </summary>
        public bool IsValid() {
            return Length > 0.001f;
        }
    }
}