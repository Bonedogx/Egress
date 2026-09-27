using UnityEngine;

namespace Egress.Scripts.Coffin {
    [RequireComponent(typeof(LineRenderer))]
    public class CoffinRopeVisual : MonoBehaviour {
        [SerializeField] private int segments = 10;
        [SerializeField] private float maxSag = 0.5f; // world units of dip when fully slack

        private LineRenderer _line;

        private void Awake() {
            _line = GetComponent<LineRenderer>();
            _line.positionCount = segments + 1;
            _line.enabled = false;
        }

        public void Show() => _line.enabled = true;
        public void Hide() => _line.enabled = false;

        // tautness: 0 = fully slack, 1 = fully taut (distance == maxDistance)
        public void Draw(Vector3 start, Vector3 end, float tautness) {
            float sag = maxSag * (1f - Mathf.Clamp01(tautness));

            for (int i = 0; i <= segments; i++) {
                float t = i / (float)segments;
                Vector3 point = Vector3.Lerp(start, end, t);
                point.y -= sag * 4f * t * (1f - t); // parabolic dip, zero at both ends, max at midpoint
                _line.SetPosition(i, point);
            }
        }
    }
}