using UnityEngine;

namespace Blackbox.Runtime.Movement.VaultSystem {
    public class VaultDetector {
        private readonly VaultSettings settings;

        public VaultDetector(VaultSettings settings) {
            this.settings = settings;
        }

        public bool TryFindVault(Vector3 characterPosition, Vector3 forward, float characterHeight, out VaultInfo info) {
            info = default;

            if (settings == null || forward.sqrMagnitude < 0.001f) return false;

            forward.Normalize();

            Vector3 lowOrigin = characterPosition + Vector3.up * settings.minimumHeight;

            // Detect the front face of the obstacle.
            if (!Physics.SphereCast(lowOrigin, settings.sphereCastRadius, forward, 
                    out RaycastHit obstacleHit, settings.detectionDistance, settings.collisionMask, settings.triggerInteraction)) {
                return false;
            }

            // Find the obstacle's top surface.
            Vector3 topOrigin = obstacleHit.point +
                                forward * settings.sphereCastRadius +
                                Vector3.up * settings.maximumHeight;

            if (!Physics.Raycast(topOrigin, Vector3.down, out RaycastHit topHit, 
                    settings.maximumHeight + settings.minimumHeight, 
                    settings.collisionMask, settings.triggerInteraction)) {
                
                return false;
            }

            if (Vector3.Angle(topHit.normal, Vector3.up) > 30f) return false;

            float obstacleHeight = topHit.point.y - characterPosition.y;

            if (obstacleHeight < settings.minimumHeight || obstacleHeight > settings.maximumHeight) {
                return false;
            }

            // Find a landing surface beyond the obstacle.
            Vector3 landingOrigin = topHit.point +
                                    forward * settings.landingDistance +
                                    Vector3.up * settings.maximumHeight;

            if (!Physics.Raycast(landingOrigin, Vector3.down, out RaycastHit landingHit, 
                    settings.maximumHeight * 2f, settings.collisionMask, settings.triggerInteraction)) {
                return false;
            }

            if (Vector3.Angle(landingHit.normal, Vector3.up) > 30f) return false;

            // Check that the landing position has some clearance.
            Vector3 clearanceCenter = landingHit.point +
                                      Vector3.up * (settings.landingClearance + 0.1f);

            if (Physics.CheckSphere(clearanceCenter, 
                    settings.sphereCastRadius, settings.collisionMask, settings.triggerInteraction)) {
                return false;
            }

            info = new VaultInfo(obstacleHit.point, obstacleHit.normal, 
                landingHit.point,
                forward, obstacleHeight, obstacleHit, landingHit);  
            
            return true;
        }
    }
}