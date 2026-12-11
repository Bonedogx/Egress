using UnityEngine;

namespace Egress.Scripts.Player.Controller {
    public readonly struct MantlePath {
        private const float Lift = 0.05f; // keeps the capsule bottom just above the ledge edge while it slides over

        private readonly Vector3 _start;
        private readonly Vector3 _top;
        private readonly Vector3 _end;
        private readonly float _riseShare;

        public MantlePath(Vector3 start, Vector3 stand, float riseShare) {
            _start = start;
            _top = new Vector3(start.x, stand.y + Lift, start.z); // above the ledge, still at the wall
            _end = stand + Vector3.up * Lift;
            _riseShare = riseShare;
        }

        public Vector3 Evaluate(float progress) {
            // Ease in and out over the whole climb, then split it into "up the wall" and "over the edge".
            float path = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress));

            return path < _riseShare
                ? Vector3.Lerp(_start, _top, path / _riseShare)
                : Vector3.Lerp(_top, _end, (path - _riseShare) / (1f - _riseShare));
        }
    }
}