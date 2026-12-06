using UnityEngine;

namespace Blackbox.Runtime.Movement.LedgeSystem {
    public struct LedgeHangInfo {
        public Vector3 WallPosition;
        public Vector3 WallNormal;
        public Vector3 LedgePosition;
        public Vector3 HangPosition;
        public Vector3 HangForward;

        public float LedgeHeight;

        public RaycastHit WallHit;
        public RaycastHit TopHit;

        public LedgeHangInfo(Vector3 wallPosition, Vector3 wallNormal, Vector3 ledgePosition, 
            Vector3 hangPosition, Vector3 hangForward, float ledgeHeight, RaycastHit wallHit, RaycastHit topHit) {
            WallPosition = wallPosition;
            WallNormal = wallNormal;
            LedgePosition = ledgePosition;
            HangPosition = hangPosition;
            HangForward = hangForward;
            LedgeHeight = ledgeHeight;
            WallHit = wallHit;
            TopHit = topHit;
        }
    }
}