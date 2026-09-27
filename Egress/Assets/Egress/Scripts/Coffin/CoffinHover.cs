using UnityEngine;

namespace Egress.Scripts.Coffin {
    [RequireComponent(typeof(Rigidbody))]
    public class CoffinHover : MonoBehaviour {
        [SerializeField] private float hoverHeight = 0.5f;
        [SerializeField] private float rayLength = 3f;
        [SerializeField] private float springStrength = 50f;
        [SerializeField] private float springDamper = 5f;
        [SerializeField] private LayerMask groundMask;

        private Rigidbody _rb;

        private void Awake() => _rb = GetComponent<Rigidbody>();

        private void FixedUpdate() {
            if (_rb.isKinematic) return; // Carried drives position directly; forces would be ignored anyway

            if (!Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, rayLength, groundMask)) {
                return; // nothing below within range — falls normally (e.g. thrown off a ledge)
            }

            float displacement = hoverHeight - hit.distance;
            float springForce = displacement * springStrength;
            float dampingForce = -_rb.linearVelocity.y * springDamper;

            _rb.AddForce(Vector3.up * (springForce + dampingForce), ForceMode.Acceleration);
        }
    }
}