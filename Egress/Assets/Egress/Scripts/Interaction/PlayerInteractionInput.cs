using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Interaction.Core;
using Egress.Scripts.Player.Controller;
using UnityEngine;

namespace Egress.Scripts.Interaction.Input {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(Interactor))]
    public class PlayerInteractionInput : MonoBehaviour {
        #region Inspector Fields
        [Header("Debug")]
        [SerializeField] private bool showDebug = true;
        #endregion

        #region Private Fields
        private PlayerController _playerController;
        private Interactor _interactor;

        private bool _holdInteractionStarted;
        #endregion

        #region Unity Lifecycle
        private void Awake() {
            _playerController = GetComponent<PlayerController>();
            _interactor = GetComponent<Interactor>();
        }

        private void OnEnable() {
            if (_playerController == null)
                return;

            _playerController.InteractRequested += HandleInteractRequested;
            _playerController.DragRequested += HandleDragRequested;
            _playerController.DragReleased += HandleDragReleased;
        }

        private void OnDisable() {
            if (_playerController != null) {
                _playerController.InteractRequested -= HandleInteractRequested;
                _playerController.DragRequested -= HandleDragRequested;
                _playerController.DragReleased -= HandleDragReleased;
            }

            if (_holdInteractionStarted)
                _interactor?.EndHoldInteraction();

            _holdInteractionStarted = false;
        }
        #endregion

        #region Input Routing
        private void HandleInteractRequested() {
            RoutePrimaryAction();
        }

        private void HandleDragRequested() {
            InteractionResult result =
                _interactor.TryBeginHoldInteraction();

            _holdInteractionStarted = result.Succeeded;

            if (showDebug && !_holdInteractionStarted) {
                Debug.Log(
                    "PlayerActionRouter: No hold interaction available.",
                    this
                );
            }
        }

        private void HandleDragReleased() {
            if (_holdInteractionStarted) {
                _interactor.EndHoldInteraction();
                _holdInteractionStarted = false;
                return;
            }

            // A hold without a successful hold interaction
            // falls back to the normal action.
            RoutePrimaryAction();
        }
        #endregion

        #region Action Routing
        private void RoutePrimaryAction() {
            _interactor.RefreshTarget();

            // Interaction takes priority over combat.
            if (_interactor.HasTarget) {
                InteractionResult result = _interactor.TryInteract();

                if (showDebug) {
                    Debug.Log(
                        $"PlayerActionRouter: Interaction attempted. " +
                        $"Success: {result.Succeeded}",
                        this
                    );
                }

                return;
            }
        }
        #endregion
    }
}