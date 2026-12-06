using UnityEngine;

namespace Blackbox.Runtime.Movement.LedgeSystem {
    public class LedgeHangDetector {
        private readonly LedgeHangSettings settings;

        public LedgeHangDetector(LedgeHangSettings settings) {
            this.settings = settings;
        }

        public bool TryFindHang(Vector3 characterPosition, Vector3 forward,
            float characterHeight, float characterRadius, out LedgeHangInfo info) {
            info = default;

            if (settings == null) return false;

            if (forward.sqrMagnitude < 0.001f) return false;

            forward.Normalize();

            Vector3 up = Vector3.up;

            // Find the wall in front of the character.
            Vector3 wallOrigin =
                characterPosition + up * settings.handHeight;

            if (!Physics.SphereCast(wallOrigin, settings.sphereCastRadius, forward, out RaycastHit wallHit, 
                    settings.detectionDistance, settings.collisionMask, settings.triggerInteraction)) {
                return false;
            }

            // Reject surfaces that are not approximately vertical.
            float wallAngle = Vector3.Angle(wallHit.normal, up);

            if (wallAngle < 75f || wallAngle > 105f)
                return false;

            // Cast down from above and slightly beyond the wall.
            Vector3 topOrigin = wallHit.point +
                                forward * settings.topForwardOffset +
                                up * settings.maximumLedgeHeight;

            float castDistance = settings.maximumLedgeHeight +
                                 settings.minimumLedgeHeight;

            if (!Physics.Raycast(topOrigin, Vector3.down, out RaycastHit topHit,
                    castDistance, settings.collisionMask, settings.triggerInteraction)) {
                return false;
            }

            // The top surface must be reasonably horizontal.
            if (Vector3.Angle(topHit.normal, up) > 30f)
                return false;

            float ledgeHeight = topHit.point.y - characterPosition.y;

            if (ledgeHeight < settings.minimumLedgeHeight || ledgeHeight > settings.maximumLedgeHeight) {
                return false;
            }

            // Calculate where the character should hang.
            Vector3 hangForward = -wallHit.normal;

            Vector3 hangPosition = topHit.point -
                                   hangForward * settings.wallOffset -
                                   up * settings.handHeight;

            // Check that there is room around the upper body.
            Vector3 clearanceCenter = hangPosition +
                                      up * (settings.clearanceHeight * 0.5f);

            bool blocked = Physics.CheckCapsule(
                clearanceCenter - up * (settings.clearanceHeight * 0.5f),
                clearanceCenter + up * (settings.clearanceHeight * 0.5f),
                settings.clearanceRadius,
                settings.collisionMask,
                settings.triggerInteraction);

            if (blocked) return false;

            info = new LedgeHangInfo(wallHit.point, wallHit.normal, 
                topHit.point, hangPosition, hangForward, ledgeHeight, wallHit, topHit);

            return true;
        }
    }
}