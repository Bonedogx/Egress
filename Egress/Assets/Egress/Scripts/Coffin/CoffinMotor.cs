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

        [Header("Drag Settings")]
        [SerializeField, Min(0.1f)] private float dragTetherLength = 1.6f;
        [SerializeField, Min(0f)] private float dragSpring = 120f;
        [SerializeField, Min(0f)] private float dragDamper = 20f;
        
        [Header("Tether Visual")]
        [SerializeField] private LineRenderer tetherLine;
        [SerializeField, Min(2)] private int tetherVisualSegments = 12;
        [SerializeField, Min(0f)] private float tetherVisualSag = 0.12f;
        [SerializeField, Min(0.001f)] private float tetherVisualWidth = 0.035f;

        [Header("Debug Settings")]
        [SerializeField] private bool showLogs = true;
        #endregion

        #region Private Fields
        private Rigidbody _body;
        private SpringJoint _dragJoint;
        
        private Transform _tetherActorPoint;
        private Transform _originalParent;
        private bool _wasKinematic;
        private bool _wasDetectCollisions;

        private bool _isAttached;
        private bool _isTethered;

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
        public bool IsTethered => _isTethered;
        #endregion

        #region Unity Lifecycle
        private void Awake() {
            _body = GetComponent<Rigidbody>();
            ValidateReferences();
            SetupTetherVisual();
        }
        
        private void LateUpdate() {
            UpdateTetherVisual();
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
        
        private void SetupTetherVisual() {
            if (tetherLine == null)
                return;

            tetherLine.useWorldSpace = true;
            tetherLine.positionCount =
                Mathf.Max(2, tetherVisualSegments) + 1;

            tetherLine.startWidth = tetherVisualWidth;
            tetherLine.endWidth = tetherVisualWidth;

            tetherLine.enabled = false;
        }
        
        private void UpdateTetherVisual() {
            if (!_isTethered ||
                tetherLine == null ||
                tetherPoint == null ||
                _tetherActorPoint == null)
                return;

            int segments = Mathf.Max(2, tetherVisualSegments);

            if (tetherLine.positionCount != segments + 1)
                tetherLine.positionCount = segments + 1;

            Vector3 start = tetherPoint.position;
            Vector3 end = _tetherActorPoint.position;

            for (int i = 0; i <= segments; i++) {
                float t = i / (float)segments;

                Vector3 point = Vector3.Lerp(start, end, t);

                // Create a smooth downward sag in the rope.
                float sag = Mathf.Sin(t * Mathf.PI) * tetherVisualSag;

                point.y -= sag;

                tetherLine.SetPosition(i, point);
            }
        }
        #endregion

        #region Carry API
        public bool AttachTo(CoffinCarrier carrier) {
            if (_body == null ||
                carrier == null ||
                carrier.CarrySocket == null ||
                _isAttached ||
                _isTethered)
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
        #endregion

        #region Drag API
        public bool AttachToTether(CoffinCarrier carrier) {
            if (_body == null || carrier == null || carrier.DropPoint == null 
                || tetherPoint == null || _isAttached || _isTethered)
                return false;

            Rigidbody actorBody = carrier.GetComponent<Rigidbody>();

            if (actorBody == null)
                return false;

            _originalParent = transform.parent;
            _wasKinematic = _body.isKinematic;
            _wasDetectCollisions = _body.detectCollisions;

            _body.isKinematic = false;
            _body.detectCollisions = true;
            _body.WakeUp();

            IgnoreActorCollisions(carrier);

            _dragJoint = gameObject.AddComponent<SpringJoint>();

            _dragJoint.autoConfigureConnectedAnchor = false;
            _dragJoint.connectedBody = actorBody;

            // Connect the coffin's tether point to the player's rear drop point.
            _dragJoint.anchor =
                transform.InverseTransformPoint(tetherPoint.position);

            _dragJoint.connectedAnchor =
                actorBody.transform.InverseTransformPoint(
                    carrier.DropPoint.position
                );

            _dragJoint.minDistance = 0f;
            _dragJoint.maxDistance = dragTetherLength;
            _dragJoint.spring = dragSpring;
            _dragJoint.damper = dragDamper;
            _dragJoint.tolerance = 0.05f;
            _dragJoint.enableCollision = false;

            _isTethered = true;

            Physics.SyncTransforms();
            
            _tetherActorPoint = carrier.DropPoint;
            if (tetherLine != null)
                tetherLine.enabled = true;

            if (showLogs)
                Debug.Log("CoffinMotor: Tether attached.", this);

            return true;
        }

        public bool DetachFromTether() {
            if (!_isTethered || _body == null)
                return false;

            if (_dragJoint != null) {
                Destroy(_dragJoint);
                _dragJoint = null;
            }

            RestoreActorCollisions();

            _body.detectCollisions = _wasDetectCollisions;
            _body.isKinematic = _wasKinematic;

            if (!_body.isKinematic)
                _body.WakeUp();

            _originalParent = null;
            _isTethered = false;

            Physics.SyncTransforms();
            
            if (tetherLine != null)
                tetherLine.enabled = false;

            _tetherActorPoint = null;

            if (showLogs)
                Debug.Log("CoffinMotor: Tether released.", this);

            return true;
        }
        #endregion

        #region Physics Helpers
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