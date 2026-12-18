
using Blackbox.Core.Logger;
using Egress.Scripts.Combat;
using Egress.Scripts.Interaction.Core;
using Egress.Scripts.Player.Controller;
using UnityEngine;

namespace Egress.Scripts.Interaction.Input {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(Interactor))]
    [RequireComponent(typeof(PlayerCombatController))]
    public class PlayerInteractionInput : MonoBehaviour {
        #region Inspector Fields

        [Header("Debug")]
        [SerializeField] private bool showDebug = true;

        #endregion

        #region Private Fields

        private PlayerController _playerController;
        private Interactor _interactor;
        private PlayerCombatController _combatController;

        private bool _holdInteractionStarted;

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            _playerController = GetComponent<PlayerController>();
            _interactor = GetComponent<Interactor>();
            _combatController = GetComponent<PlayerCombatController>();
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

            CustomLogger.Log(
                showDebug,
                result.Succeeded
                    ? "Hold interaction started."
                    : "No hold interaction available."
            );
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

            // Interaction always has priority.
            if (_interactor.HasTarget) {
                InteractionResult result =
                    _interactor.TryInteract();

                CustomLogger.Log(
                    showDebug,
                    $"Interaction attempted. Success: {result.Succeeded}."
                );

                return;
            }

            // No interactable: attack the current combat target
            // or perform a free attack.
            _combatController.Attack();
        }

        #endregion
    }
}
