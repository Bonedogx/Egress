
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

        private Transform _originalParent;
        private bool _wasKinematic;
        private bool _wasDetectCollisions;
        private bool _isAttached;

        private Collider[] _coffinColliders;
        private Collider[] _actorColliders;
        private bool[,] _previousIgnoreStates;
        #endregion

        #region Properties
        public Rigidbody Body => _body;
        public Transform AttachmentPoint => attachmentPoint;
        public Transform TetherPoint => tetherPoint;
        public Transform CarryPoint => carryPoint;
        public bool IsAttached => _isAttached;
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
                CustomLogger.LogWarning(showLogs,
                    "CoffinMotor: Attachment Point is missing.");

            if (tetherPoint == null)
                CustomLogger.LogWarning(showLogs,
                    "CoffinMotor: Tether Point is missing.");

            if (carryPoint == null)
                CustomLogger.LogWarning(showLogs,
                    "CoffinMotor: Carry Point is missing.");
        }

        private void IgnoreActorCollisions(CoffinCarrier carrier) {
            _coffinColliders = GetComponentsInChildren<Collider>(true);
            _actorColliders = carrier.GetComponentsInChildren<Collider>(true);

            _previousIgnoreStates =
                new bool[_coffinColliders.Length, _actorColliders.Length];

            for (int i = 0; i < _coffinColliders.Length; i++) {
                Collider coffinCollider = _coffinColliders[i];

                if (coffinCollider == null)
                    continue;

                for (int j = 0; j < _actorColliders.Length; j++) {
                    Collider actorCollider = _actorColliders[j];

                    if (actorCollider == null)
                        continue;

                    bool wasIgnored = Physics.GetIgnoreCollision(
                        coffinCollider,
                        actorCollider
                    );

                    _previousIgnoreStates[i, j] = wasIgnored;

                    Physics.IgnoreCollision(
                        coffinCollider,
                        actorCollider,
                        true
                    );
                }
            }
        }

        private void RestoreActorCollisions() {
            if (_coffinColliders == null || _actorColliders == null)
                return;

            for (int i = 0; i < _coffinColliders.Length; i++) {
                Collider coffinCollider = _coffinColliders[i];

                if (coffinCollider == null)
                    continue;

                for (int j = 0; j < _actorColliders.Length; j++) {
                    Collider actorCollider = _actorColliders[j];

                    if (actorCollider == null)
                        continue;

                    Physics.IgnoreCollision(
                        coffinCollider,
                        actorCollider,
                        _previousIgnoreStates[i, j]
                    );
                }
            }

            _coffinColliders = null;
            _actorColliders = null;
            _previousIgnoreStates = null;
        }

        private void AlignCarryPoint(Transform socket) {
            Transform anchor = carryPoint != null ? carryPoint : transform;

            Quaternion rotationDelta =
                socket.rotation * Quaternion.Inverse(anchor.rotation);

            transform.rotation = rotationDelta * transform.rotation;
            transform.position += socket.position - anchor.position;
        }
        #endregion

        #region Public API
        public bool AttachTo(CoffinCarrier carrier) {
            if (_body == null ||
                carrier == null ||
                carrier.CarrySocket == null ||
                _isAttached)
                return false;

            _originalParent = transform.parent;
            _wasKinematic = _body.isKinematic;
            _wasDetectCollisions = _body.detectCollisions;

            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.isKinematic = true;

            IgnoreActorCollisions(carrier);

            transform.SetParent(carrier.CarrySocket, true);
            AlignCarryPoint(carrier.CarrySocket);

            _isAttached = true;

            Physics.SyncTransforms();

            if (showLogs)
                Debug.Log("CoffinMotor: Attached to carrier.", this);

            return true;
        }

        public bool DetachFromCarrier(CoffinCarrier carrier) {
            if (!_isAttached || _body == null || carrier == null)
                return false;

            Transform dropPoint = carrier.DropPoint;

            if (dropPoint == null)
                return false;

            Vector3 dropPosition = dropPoint.position;
            Quaternion dropRotation = dropPoint.rotation;

            Rigidbody actorBody = carrier.GetComponent<Rigidbody>();
            Vector3 inheritedVelocity = actorBody != null
                ? actorBody.linearVelocity
                : Vector3.zero;

            transform.SetParent(_originalParent, true);
            transform.SetPositionAndRotation(dropPosition, dropRotation);

            RestoreActorCollisions();

            _body.detectCollisions = _wasDetectCollisions;
            _body.isKinematic = _wasKinematic;

            if (!_body.isKinematic) {
                _body.linearVelocity = inheritedVelocity;
                _body.angularVelocity = Vector3.zero;
            }

            _originalParent = null;
            _isAttached = false;

            Physics.SyncTransforms();

            if (showLogs)
                Debug.Log("CoffinMotor: Released from carrier.", this);

            return true;
        }

        public void SetPhysicsEnabled(bool enabled) {
            _body.isKinematic = !enabled;

            if (!enabled) {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }
        }

        public void AddForce(
            Vector3 force,
            ForceMode mode = ForceMode.Force
        ) {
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
