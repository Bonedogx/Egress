using Egress.Scripts.Interaction.Core;
using Egress.Scripts.Player.Controller;
using UnityEngine;

namespace Egress.Scripts.Interaction.Input {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(Interactor))]
    public class PlayerInteractionInput : MonoBehaviour {
        #region Private Fields
        private PlayerController _playerController;
        private Interactor _interactor;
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

            _interactor?.EndHoldInteraction();
        }
        #endregion

        #region Private API
        private void HandleInteractRequested() {
            _interactor.TryInteract();
        }

        private void HandleDragRequested() {
            _interactor.TryBeginHoldInteraction();
        }

        private void HandleDragReleased() {
            _interactor.EndHoldInteraction();
        }
        #endregion
    }
}