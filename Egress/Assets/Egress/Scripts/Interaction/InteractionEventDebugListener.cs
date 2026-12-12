
using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Interaction.Core;
using Egress.Scripts.Interaction.Events;
using UnityEngine;

namespace Egress.Scripts.Interaction.Diagnostics {
    public class InteractionEventDebugListener : MonoBehaviour {
        #region Inspector Fields
        [Header("Logging")]
        [SerializeField] private bool logTargetChanges = true;
        [SerializeField] private bool logInteractionResults = true;
        #endregion

        #region Private Fields
        private EventBinding<InteractionTargetChangedEvent> _targetBinding;
        private EventBinding<InteractionResolvedEvent> _resolvedBinding;
        #endregion

        #region Unity Lifecycle
        private void OnEnable() {
            _targetBinding =
                new EventBinding<InteractionTargetChangedEvent>(
                    HandleTargetChanged
                );

            _resolvedBinding =
                new EventBinding<InteractionResolvedEvent>(
                    HandleInteractionResolved
                );

            EventBus<InteractionTargetChangedEvent>.AddBinding(
                _targetBinding
            );

            EventBus<InteractionResolvedEvent>.AddBinding(
                _resolvedBinding
            );
        }

        private void OnDisable() {
            if (_targetBinding != null) {
                EventBus<InteractionTargetChangedEvent>.RemoveBinding(
                    _targetBinding
                );

                _targetBinding = null;
            }

            if (_resolvedBinding != null) {
                EventBus<InteractionResolvedEvent>.RemoveBinding(
                    _resolvedBinding
                );

                _resolvedBinding = null;
            }
        }
        #endregion

        #region Event Handlers
        private void HandleTargetChanged(
            InteractionTargetChangedEvent eventData
        ) {
            if (!logTargetChanges)
                return;

            Debug.Log(
                $"[Interaction Events] Target changed: " +
                $"{GetTargetName(eventData.PreviousTarget)} -> " +
                $"{GetTargetName(eventData.CurrentTarget)}",
                this
            );
        }

        private void HandleInteractionResolved(
            InteractionResolvedEvent eventData
        ) {
            if (!logInteractionResults)
                return;

            Debug.Log(
                $"[Interaction Events] " +
                $"Target: {GetTargetName(eventData.Target)} | " +
                $"Success: {eventData.Result.Succeeded} | " +
                $"Message: {eventData.Result.Message}",
                this
            );
        }
        #endregion

        #region Private API
        private static string GetTargetName(IInteractable interactable) {
            Component component = interactable as Component;

            return component != null ? component.name : "None";
        }
        #endregion
    }
}
