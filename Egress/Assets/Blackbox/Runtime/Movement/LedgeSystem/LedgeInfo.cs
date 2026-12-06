using UnityEngine;

namespace Blackbox.Runtime.Movement.LedgeSystem {
    public readonly struct LedgeInfo {
        public Vector3 WallPoint { get; }
        public Vector3 WallNormal { get; }
        public Vector3 TopPoint { get; }
        public Vector3 TopNormal { get; }
        public Vector3 Direction { get; }
        public Vector3 LandingPosition { get; }
        public float Height { get; }

        public LedgeInfo(Vector3 wallPoint, Vector3 wallNormal, 
            Vector3 topPoint, Vector3 topNormal,
            Vector3 direction, Vector3 landingPosition, float height) {
            
            WallPoint = wallPoint;
            WallNormal = wallNormal;

            TopPoint = topPoint;
            TopNormal = topNormal;

            Direction = direction;
            LandingPosition = landingPosition;
            Height = height;
        }
    }
}