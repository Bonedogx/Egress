using Blackbox.Core.Logger;
using UnityEngine;

namespace Egress.Scripts.Coffin {
    [RequireComponent(typeof(Rigidbody))]
    public class CoffinMotor : MonoBehaviour {
        #region Inspector Fields
        [Header("References")]
        [SerializeField] private Transform attachmentPoint;
        [SerializeField] private Transform tetherPoint;
        [SerializeField] private Transform carryPoint;

        [Header("Debug Settings")]
        [SerializeField] private bool showLogs = true;
        #endregion
        
        #region Private Fields
        private Rigidbody _body;

        public Rigidbody Body => _body;
        public Transform AttachmentPoint => attachmentPoint;
        public Transform TetherPoint => tetherPoint;
        public Transform CarryPoint => carryPoint;
        #endregion
        
        #region Unity Lifecycle
        private void Awake() {
            _body = GetComponent<Rigidbody>();

            ValidateReferences();
        }
        #endregion
        
        #region Private API
        private void ValidateReferences() {
            if (attachmentPoint == null)
                CustomLogger.LogWarning(showLogs,"CoffinMotor: Attachment Point is missing.");

            if (tetherPoint == null)
                CustomLogger.LogWarning(showLogs, "CoffinMotor: Tether Point is missing.");

            if (carryPoint == null)
                CustomLogger.LogWarning(showLogs, "CoffinMotor: Carry Point is missing.");
        }
        #endregion
        
        #region Public API
        public void SetPhysicsEnabled(bool enabled) {
            _body.isKinematic = !enabled;

            if (!enabled) {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }
        }

        public void AddForce(Vector3 force, ForceMode mode = ForceMode.Force) {
            if (_body.isKinematic)
                return;

            _body.AddForce(force, mode);
        }

        public void SetVelocity(Vector3 velocity) {
            if (_body.isKinematic)
                return;

            _body.linearVelocity = velocity;
        }
        #endregion
    }
}