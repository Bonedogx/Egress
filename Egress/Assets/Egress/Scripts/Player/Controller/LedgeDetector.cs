using UnityEngine;

namespace Egress.Scripts.Player.Controller {
     public readonly struct LedgeInfo {
        public readonly bool Found;
        public readonly Vector3 StandPosition; // where the feet end up, on top of the ledge
        public readonly float Height;          // ledge top above the feet

        public LedgeInfo(Vector3 standPosition, float height) {
            Found = true;
            StandPosition = standPosition;
            Height = height;
        }

        public static LedgeInfo None => default;
    }

    /// <summary>
    /// Looks for something to climb in front of the player: a wall, a flat top above it, and room to stand there.
    /// Pure queries, no state. PlayerCtx calls it only while the player is asking to climb (jump held or buffered).
    /// </summary>
    public class LedgeDetector {
        private const float Skin = 0.1f;        // keeps rays and the clearance capsule off the surfaces they touch
        private const float MaxWallTilt = 0.3f; // a surface with |normal.y| above this isn't a wall
        private readonly PlayerCtx _ctx;

        public LedgeDetector(PlayerCtx ctx) => _ctx = ctx;

        public LedgeInfo Detect() {
            PlayerControllerData data = _ctx.Data;
            Transform root = _ctx.Controller.transform;
            float radius = _ctx.CapCollider.radius;
            Vector3 feet = root.position;

            // 1) A wall in front, starting at the lowest point we would climb.
            Vector3 wallOrigin = feet + Vector3.up * data.mantleMinHeight;
            if (!Physics.Raycast(wallOrigin, root.forward, out RaycastHit wall, radius + data.mantleReach,
                    data.wallMask, QueryTriggerInteraction.Ignore))return LedgeInfo.None;
            
            if (Mathf.Abs(wall.normal.y) > MaxWallTilt) return LedgeInfo.None;

            // 2) Drop a ray just behind the wall face, from the highest point we could reach.
            //    A wall taller than that puts the ray start inside the wall, so it finds nothing.
            Vector3 into = -Vector3.ProjectOnPlane(wall.normal, Vector3.up).normalized;
            Vector3 topOrigin = wall.point + into * (radius + Skin);
            topOrigin.y = feet.y + data.mantleMaxHeight + Skin;
            float dropLength = data.mantleMaxHeight + Skin - data.mantleMinHeight;
            if (!Physics.Raycast(topOrigin, Vector3.down, out RaycastHit top, dropLength,
                    data.groundMask, QueryTriggerInteraction.Ignore)) return LedgeInfo.None;
            
            if (Vector3.Angle(top.normal, Vector3.up) > data.maxSlopeAngle) return LedgeInfo.None;

            // 3) Room to stand up there?
            Vector3 stand = top.point;
            Vector3 bottom = stand + Vector3.up * (radius + Skin);
            Vector3 head = stand + Vector3.up * (data.standHeight - radius);
            if (Physics.CheckCapsule(bottom, head, radius * 0.95f, 
                    data.groundMask, QueryTriggerInteraction.Ignore)) return LedgeInfo.None;

            return new LedgeInfo(stand, stand.y - feet.y);
        }
    }
}