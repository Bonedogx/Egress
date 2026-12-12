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
            if (_playerController != null)
                _playerController.InteractRequested += HandleInteractRequested;
        }

        private void OnDisable() {
            if (_playerController != null)
                _playerController.InteractRequested -= HandleInteractRequested;
        }
        #endregion

        #region Private API
        private void HandleInteractRequested() {
            InteractionResult result = _interactor.TryInteract();
        }
        #endregion
    }
}