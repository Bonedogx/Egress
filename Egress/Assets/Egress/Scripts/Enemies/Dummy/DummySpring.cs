
using Blackbox.Core.Attributes;
using Blackbox.Core.Logger;
using Blackbox.Runtime.Gameplay.Springs.Runtime;
using UnityEngine;

namespace Egress.Scripts.Enemies.Dummy {
    [RequireComponent(typeof(SpringToRotation))]
    [RequireComponent(typeof(CombatDummyTarget))]
    public class DummySpring : MonoBehaviour {
        #region Inspector Fields

        [SerializeField] private SpringToRotation rotationSpring;

        [SerializeField] private float impulseStrength = 140f;
        [SerializeField] private float maxImpulse = 220f;

        #endregion

        #region Private Fields

        private CombatDummyTarget _dummy;

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            _dummy = GetComponent<CombatDummyTarget>();

            if (rotationSpring == null)
                rotationSpring = GetComponent<SpringToRotation>();
        }

        private void Start() {
            _dummy.OnHitReaction += ReactToHit;
        }

        #endregion

        #region Public API

        public void ReactToHit(Vector3 hitPoint, Vector3 impactDirection, float hitStrength = 1f) {
            if (rotationSpring == null) return;
            if (impactDirection.sqrMagnitude < 0.001f) return;

            Vector3 leverArm = hitPoint - rotationSpring.transform.position;

            Vector3 torqueDirection = Vector3.Cross(
                leverArm,
                impactDirection.normalized
            );

            Vector3 impulse = torqueDirection * (impulseStrength * hitStrength);

            impulse = Vector3.ClampMagnitude(impulse, maxImpulse);

            rotationSpring.Nudge(impulse);
        }

        [Button("Test Spring")]
        private void TestSpring() {
            if (!Application.isPlaying) {
                CustomLogger.LogWarning(true, "Enter Play Mode to test the dummy spring.");
                return;
            }

            Vector3 hitPoint = transform.position + transform.up;
            ReactToHit(hitPoint, transform.forward);
        }

        #endregion
    }
}
