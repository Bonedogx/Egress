using UnityEngine;

namespace Blackbox.Runtime.Movement.VaultSystem {
    public struct VaultInfo {
        public Vector3 ObstaclePosition;
        public Vector3 ObstacleNormal;
        public Vector3 LandingPosition;
        public Vector3 Direction;

        public float ObstacleHeight;

        public RaycastHit ObstacleHit;
        public RaycastHit LandingHit;

        public VaultInfo(Vector3 obstaclePosition, Vector3 obstacleNormal, Vector3 landingPosition, Vector3 direction,
            float obstacleHeight, RaycastHit obstacleHit, RaycastHit landingHit) {
            
            ObstaclePosition = obstaclePosition;
            ObstacleNormal = obstacleNormal;
            LandingPosition = landingPosition;
            Direction = direction;
            ObstacleHeight = obstacleHeight;
            ObstacleHit = obstacleHit;
            LandingHit = landingHit;
        }
    }
}