
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace Egress.Scripts.Player.PlayerAnimation {
    public class PlayerFootGrounding : MonoBehaviour {
        [System.Serializable]
        private class Foot {
            [Header("References")]
            public Transform animatedFoot;
            public Transform target;
            public TwoBoneIKConstraint constraint;

            [HideInInspector] public Vector3 positionVelocity;
            [HideInInspector] public float currentWeight;
        }

        [Header("Feet")]
        [SerializeField] private Foot leftFoot = new Foot();
        [SerializeField] private Foot rightFoot = new Foot();

        [Header("Ground Detection")]
        [SerializeField] private LayerMask groundLayers = ~0;
        [SerializeField, Min(0f)] private float raycastStartHeight = 0.25f;
        [SerializeField, Min(0.01f)] private float raycastDistance = 0.75f;
        [SerializeField, Range(0f, 89f)] private float maxSlopeAngle = 60f;

        [Header("Foot Placement")]
        [SerializeField] private float footHeightOffset = 0.08f;
        [SerializeField] private bool alignToGround = true;

        [Header("Foot Planting")]
        [SerializeField, Min(0f)] private float plantHeight = 0.08f;
        [SerializeField, Min(0f)] private float releaseHeight = 0.35f;
        [SerializeField, Min(0.01f)] private float weightSharpness = 12f;

        [Header("Smoothing")]
        [SerializeField, Min(0.001f)] private float positionSmoothTime = 0.08f;
        [SerializeField, Min(0f)] private float rotationSharpness = 15f;

        private void Awake() {
            InitializeFoot(leftFoot);
            InitializeFoot(rightFoot);
        }

        private void Update() {
            UpdateFoot(leftFoot);
            UpdateFoot(rightFoot);
        }

        private void InitializeFoot(Foot foot) {
            if (foot.animatedFoot == null || foot.target == null)
                return;

            foot.target.SetPositionAndRotation(
                foot.animatedFoot.position,
                foot.animatedFoot.rotation
            );

            foot.currentWeight = 0f;

            if (foot.constraint != null)
                foot.constraint.weight = 0f;
        }

        private void UpdateFoot(Foot foot) {
            if (foot.animatedFoot == null ||
                foot.target == null ||
                foot.constraint == null)
                return;

            Transform animatedFoot = foot.animatedFoot;

            Vector3 rayOrigin =
                animatedFoot.position + Vector3.up * raycastStartHeight;

            bool foundGround = Physics.Raycast(
                rayOrigin,
                Vector3.down,
                out RaycastHit hit,
                raycastDistance,
                groundLayers,
                QueryTriggerInteraction.Ignore
            );

            if (foundGround) {
                float slopeAngle = Vector3.Angle(hit.normal, Vector3.up);

                if (slopeAngle > maxSlopeAngle)
                    foundGround = false;
            }

            Vector3 targetPosition;
            Quaternion targetRotation;
            float targetWeight;

            if (foundGround) {
                targetPosition =
                    hit.point + hit.normal * footHeightOffset;

                Vector3 forward = animatedFoot.forward;

                if (alignToGround) {
                    forward = Vector3.ProjectOnPlane(forward, hit.normal);

                    if (forward.sqrMagnitude < 0.001f)
                        forward = Vector3.ProjectOnPlane(transform.forward, hit.normal);

                    targetRotation = Quaternion.LookRotation(
                        forward.normalized,
                        hit.normal
                    );
                }
                else {
                    targetRotation = animatedFoot.rotation;
                }

                float footHeight = Vector3.Dot(
                    animatedFoot.position - hit.point,
                    hit.normal
                );

                targetWeight = CalculatePlantWeight(footHeight);
            }
            else {
                // No valid ground: follow the animated foot and release IK.
                targetPosition = animatedFoot.position;
                targetRotation = animatedFoot.rotation;
                targetWeight = 0f;
            }

            foot.target.position = Vector3.SmoothDamp(
                foot.target.position,
                targetPosition,
                ref foot.positionVelocity,
                positionSmoothTime
            );

            float rotationT = 1f - Mathf.Exp(
                -rotationSharpness * Time.deltaTime
            );

            foot.target.rotation = Quaternion.Slerp(
                foot.target.rotation,
                targetRotation,
                rotationT
            );

            foot.currentWeight = Mathf.MoveTowards(
                foot.currentWeight,
                targetWeight,
                weightSharpness * Time.deltaTime
            );

            foot.constraint.weight = foot.currentWeight;
        }

        private float CalculatePlantWeight(float height) {
            if (releaseHeight <= plantHeight)
                return height <= plantHeight ? 1f : 0f;

            float t = Mathf.InverseLerp(
                plantHeight,
                releaseHeight,
                height
            );

            // Smooth transition from planted to lifted.
            t = t * t * (3f - 2f * t);

            return 1f - t;
        }

        private void OnDrawGizmosSelected() {
            DrawFootRay(leftFoot);
            DrawFootRay(rightFoot);
        }

        private void DrawFootRay(Foot foot) {
            if (foot == null || foot.animatedFoot == null)
                return;

            Vector3 origin =
                foot.animatedFoot.position + Vector3.up * raycastStartHeight;

            Gizmos.color = Color.yellow;

            Gizmos.DrawLine(
                origin,
                origin + Vector3.down * raycastDistance
            );

            Gizmos.DrawWireSphere(
                origin + Vector3.down * raycastDistance,
                0.025f
            );
        }
    }
}
