using System;
using System.Collections.Generic;
using Blackbox.Core.Attributes;
using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Interaction.Events;
using UnityEngine;

namespace Egress.Scripts.Interaction.Core {
    [DisallowMultipleComponent]
    public class Interactor : MonoBehaviour {
        #region Inspector Fields

        [Header("Detection")] [SerializeField] private Transform detectionOrigin;
        [SerializeField, Min(0.1f)] private float detectionRadius = 2.5f;
        [SerializeField] private LayerMask interactionLayers = ~0;
        [SerializeField, Min(8)] private int initialOverlapCapacity = 32;

        [Header("Debug")] [SerializeField] private bool showDebug;
        [SerializeField, ReadOnly] private string currentTargetName = "None";

        #endregion

        #region Private Fields

        private Collider[] _overlapBuffer;
        private readonly HashSet<IInteractable> _evaluatedTargets = new();

        private IInteractable _currentTarget;
        private IHoldInteractable _activeHoldTarget;
        private InteractionContext _activeHoldContext;

        #endregion

        #region Properties

        public IInteractable CurrentTarget =>
            IsValidInteractable(_currentTarget) ? _currentTarget : null;

        public bool HasTarget => CurrentTarget != null;

        public string CurrentPrompt =>
            CurrentTarget != null
                ? CurrentTarget.InteractionPrompt
                : string.Empty;

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            _overlapBuffer = new Collider[Mathf.Max(8, initialOverlapCapacity)];
        }

        private void Update() {
            RefreshTarget();
        }

        #endregion

        #region Public API

        public InteractionResult TryInteract() {
            RefreshTarget();

            IInteractable target = CurrentTarget;
            InteractionResult result;

            if (target == null) {
                result = InteractionResult.Failure(
                    "No valid interaction target."
                );
            }
            else {
                Transform interactionPoint = GetInteractionPoint(target);

                if (interactionPoint == null) {
                    result = InteractionResult.Failure(
                        "Interaction point is missing."
                    );
                }
                else {
                    InteractionContext context = new InteractionContext(
                        gameObject,
                        interactionPoint
                    );

                    if (!target.CanInteract(in context)) {
                        result = InteractionResult.Failure(
                            "This object cannot be interacted with."
                        );

                        RefreshTarget();
                    }
                    else {
                        result = target.Interact(in context);
                    }
                }
            }

            EventBus<InteractionResolvedEvent>.Raise(
                new InteractionResolvedEvent(this, target, result)
            );

            if (showDebug) {
                Debug.Log(
                    $"Interactor: Interaction result: {result.Succeeded} - {result.Message}",
                    this
                );
            }

            return result;
        }

        public InteractionResult TryBeginHoldInteraction() {
            if (_activeHoldTarget != null) {
                return InteractionResult.Failure(
                    "A hold interaction is already active."
                );
            }

            RefreshTarget();

            IInteractable target = CurrentTarget;
            InteractionResult result;

            if (target == null) {
                result = InteractionResult.Failure(
                    "No valid hold interaction target."
                );
            }
            else if (!(target is IHoldInteractable holdTarget)) {
                result = InteractionResult.Failure(
                    "This object does not support hold interactions."
                );
            }
            else {
                Transform interactionPoint = GetInteractionPoint(target);

                if (interactionPoint == null) {
                    result = InteractionResult.Failure(
                        "Interaction point is missing."
                    );
                }
                else {
                    InteractionContext context = new InteractionContext(
                        gameObject,
                        interactionPoint
                    );

                    if (!target.CanInteract(in context) ||
                        !holdTarget.CanBeginHoldInteraction(in context)) {
                        result = InteractionResult.Failure(
                            "This object cannot begin a hold interaction."
                        );
                    }
                    else {
                        result = holdTarget.BeginHoldInteraction(in context);

                        if (result.Succeeded) {
                            _activeHoldTarget = holdTarget;
                            _activeHoldContext = context;
                        }
                    }
                }
            }

            EventBus<InteractionResolvedEvent>.Raise(
                new InteractionResolvedEvent(this, target, result)
            );

            return result;
        }

        public InteractionResult EndHoldInteraction() {
            IHoldInteractable target = _activeHoldTarget;
            InteractionContext context = _activeHoldContext;

            // Clear the active reference before invoking the interactable.
            _activeHoldTarget = null;
            _activeHoldContext = default;

            Component targetComponent = target as Component;

            if (targetComponent == null) {
                return InteractionResult.Failure(
                    "The hold interaction target is no longer available."
                );
            }

            InteractionResult result =
                target.EndHoldInteraction(in context);

            EventBus<InteractionResolvedEvent>.Raise(
                new InteractionResolvedEvent(this, target, result)
            );

            return result;
        }

        public void RefreshTarget() {
            Transform origin = detectionOrigin != null
                ? detectionOrigin
                : transform;

            float radiusSqr = detectionRadius * detectionRadius;

            int hitCount = GetOverlapCount(origin.position);

            IInteractable bestTarget = null;
            float closestDistanceSqr = float.MaxValue;

            _evaluatedTargets.Clear();

            for (int i = 0; i < hitCount; i++) {
                Collider hit = _overlapBuffer[i];

                if (hit == null)
                    continue;

                IInteractable candidate =
                    hit.GetComponentInParent<IInteractable>();

                if (!IsValidInteractable(candidate))
                    continue;

                // An interactable may have multiple colliders.
                if (!_evaluatedTargets.Add(candidate))
                    continue;

                Transform point = GetInteractionPoint(candidate);

                if (point == null)
                    continue;

                float distanceSqr =
                    (point.position - origin.position).sqrMagnitude;

                if (distanceSqr > radiusSqr ||
                    distanceSqr >= closestDistanceSqr)
                    continue;

                InteractionContext context = new InteractionContext(
                    gameObject,
                    point
                );

                if (!candidate.CanInteract(in context))
                    continue;

                bestTarget = candidate;
                closestDistanceSqr = distanceSqr;
            }

            SetCurrentTarget(bestTarget);
        }

        #endregion

        #region Private API

        private int GetOverlapCount(Vector3 position) {
            int hitCount;

            while (true) {
                hitCount = Physics.OverlapSphereNonAlloc(
                    position,
                    detectionRadius,
                    _overlapBuffer,
                    interactionLayers,
                    QueryTriggerInteraction.Collide
                );

                // Grow the buffer if it was filled, so targets aren't missed.
                if (hitCount < _overlapBuffer.Length)
                    return hitCount;

                Array.Resize(
                    ref _overlapBuffer,
                    _overlapBuffer.Length * 2
                );
            }
        }

        private static bool IsValidInteractable(IInteractable interactable) {
            if (interactable == null)
                return false;

            Component component = interactable as Component;

            if (component == null ||
                !component.gameObject.activeInHierarchy)
                return false;

            Behaviour behaviour = component as Behaviour;

            return behaviour == null || behaviour.isActiveAndEnabled;
        }

        private static Transform GetInteractionPoint(
            IInteractable interactable
        ) {
            if (interactable == null)
                return null;

            Transform point = interactable.InteractionPoint;

            if (point != null)
                return point;

            Component component = interactable as Component;

            return component != null ? component.transform : null;
        }

        private void SetCurrentTarget(IInteractable target) {
            if (ReferenceEquals(_currentTarget, target))
                return;

            IInteractable previousTarget = _currentTarget;

            _currentTarget = target;

            Component targetComponent = target as Component;

            currentTargetName = targetComponent != null
                ? targetComponent.name
                : "None";

            EventBus<InteractionTargetChangedEvent>.Raise(
                new InteractionTargetChangedEvent(
                    this,
                    previousTarget,
                    target
                )
            );

            if (showDebug) {
                Debug.Log(
                    $"Interactor: Target changed to {currentTargetName}.",
                    this
                );
            }
        }

        #endregion

        #region Debug

        private void OnDrawGizmosSelected() {
            Transform origin = detectionOrigin != null
                ? detectionOrigin
                : transform;

            Gizmos.color = HasTarget ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(origin.position, detectionRadius);
        }

        #endregion
    }
}