    
using Blackbox.Core.Attributes;
using Egress.Scripts.Player.Controller;
using UnityEngine;

namespace Egress.Scripts.Coffin {
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCoffinInteractor : MonoBehaviour {
        #region Inspector Fields
        [Header("Interaction")]
        [SerializeField, Min(0.1f)] private float interactionRadius = 2f;
        [SerializeField] private LayerMask coffinLayers = ~0;

        [Header("Debug")]
        [SerializeField] private bool showLogs = true;
        [SerializeField, ReadOnly] private string nearbyCoffinName;
        #endregion

        #region Private Fields
        private PlayerController _playerController;
        private CoffinController _nearbyCoffin;
        #endregion

        #region Unity Lifecycle
        private void Awake() {
            _playerController = GetComponent<PlayerController>();
        }

        private void OnEnable() {
            if (_playerController != null)
                _playerController.InteractRequested += HandleInteract;
        }

        private void OnDisable() {
            if (_playerController != null)
                _playerController.InteractRequested -= HandleInteract;
        }
        #endregion

        #region Public API
        public CoffinController NearbyCoffin => _nearbyCoffin;
        #endregion

        #region Private API
        private void HandleInteract() {
            _nearbyCoffin = FindNearestCoffin();

            if (_nearbyCoffin == null) {
                nearbyCoffinName = "None";

                if (showLogs)
                    Debug.Log("PlayerCoffinInteractor: No coffin in range.", this);

                return;
            }

            nearbyCoffinName = _nearbyCoffin.name;

            if (showLogs) {
                Debug.Log(
                    $"PlayerCoffinInteractor: Found coffin '{nearbyCoffinName}'.",
                    _nearbyCoffin
                );
            }
        }

        private CoffinController FindNearestCoffin() {
            Collider[] hits = Physics.OverlapSphere(
                transform.position,
                interactionRadius,
                coffinLayers,
                QueryTriggerInteraction.Ignore
            );

            CoffinController closest = null;
            float closestDistance = float.MaxValue;

            foreach (Collider hit in hits) {
                CoffinController coffin = hit.GetComponentInParent<CoffinController>();

                if (coffin == null)
                    continue;

                float distance = (
                    coffin.transform.position - transform.position
                ).sqrMagnitude;

                if (distance >= closestDistance)
                    continue;

                closest = coffin;
                closestDistance = distance;
            }

            return closest;
        }
        #endregion

        #region Debug
        private void OnDrawGizmosSelected() {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, interactionRadius);
        }
        #endregion
    }
}
