using UnityEngine;

namespace Blackbox.Runtime.Movement.LedgeSystem {
    public class LedgeDetector {
        private readonly LedgeDetectionSettings _settings;

        public LedgeDetector(LedgeDetectionSettings settings) {
            _settings = settings;
        }

        public bool TryDetect(Vector3 origin, Vector3 direction, float capsuleHeight, float capsuleRadius,
            out LedgeInfo ledgeInfo) {
            ledgeInfo = default;

            if (_settings == null) return false;

            direction = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;

            if (direction.sqrMagnitude < 0.001f) return false;

            capsuleRadius = Mathf.Max(0.01f, capsuleRadius);
            capsuleHeight = Mathf.Max(capsuleHeight, capsuleRadius * 2f);

            // Check for a wall.
            Vector3 wallOrigin = origin + Vector3.up * _settings.wallCheckHeight;

            if (!Physics.Raycast(wallOrigin, direction, out RaycastHit wallHit, 
                    _settings.wallCheckDistance, _settings.collisionMask, _settings.triggerInteraction)) {
                return false;
            }

            // Reject surfaces that are too horizontal.
            if (Vector3.Angle(wallHit.normal, Vector3.up) <
                90f - 10f) {
                return false;
            }

            // Check for a surface above the wall.
            Vector3 topOrigin =
                origin +
                (wallHit.point - origin) +
                direction * _settings.topProbeForwardDistance +
                Vector3.up * _settings.topProbeHeight;

            float topRayDistance =
                _settings.topProbeHeight -
                _settings.minLedgeHeight + 0.25f;

            if (!Physics.Raycast(topOrigin, Vector3.down, out RaycastHit topHit, 
                    topRayDistance, _settings.collisionMask, _settings.triggerInteraction)) {
                return false;
            }

            // Check the surface slope.
            float slopeAngle =
                Vector3.Angle(topHit.normal, Vector3.up);

            if (slopeAngle > _settings.maxSlopeAngle)
                return false;

            // 4. Check ledge height.
            float ledgeHeight = topHit.point.y - origin.y;

            if (ledgeHeight < _settings.minLedgeHeight ||
                ledgeHeight > _settings.maxLedgeHeight) {
                return false;
            }

            // Calculate the landing position.
            Vector3 landingPosition =
                topHit.point +
                Vector3.up * (capsuleHeight * 0.5f +
                              _settings.clearancePadding) +
                direction * (capsuleRadius +
                             _settings.landingForwardOffset);

            // Check whether the character fits at the destination.
            float checkRadius = Mathf.Max(
                0.01f,
                capsuleRadius - _settings.clearancePadding);

            float checkHeight = Mathf.Max(
                capsuleHeight - _settings.clearancePadding * 2f,
                checkRadius * 2f);

            Vector3 bottom =
                landingPosition +
                Vector3.down * (checkHeight * 0.5f - checkRadius);

            Vector3 top =
                landingPosition +
                Vector3.up * (checkHeight * 0.5f - checkRadius);

            if (Physics.CheckCapsule(
                    bottom,
                    top,
                    checkRadius,
                    _settings.collisionMask,
                    _settings.triggerInteraction)) {
                return false;
            }

            // Return the detection result.
            ledgeInfo = new LedgeInfo(wallHit.point, wallHit.normal,
                topHit.point, topHit.normal,
                direction, landingPosition, ledgeHeight);

            return true;
        }
    }
}