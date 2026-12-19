using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Coffin;
using Egress.Scripts.Combat.Events;
using Unity.Cinemachine;
using UnityEngine;

namespace Egress.Scripts.Player.Feedback {
    public class CameraFeedBack : MonoBehaviour{
        #region Inspector Fields
        [Header("References")]
        [SerializeField] private CinemachineImpulseSource _punchImpulseSource;
        [SerializeField] private CinemachineImpulseSource _coffinImpulseSource;
        
        #endregion
        
        #region Private Fields
        
        private EventBinding<HitEvent> _hitEventBinding;
        private EventBinding<CoffinPickedUp> _coffinPickedUpBinding;
        private EventBinding<CoffinDropped> _coffinDroppedBinding;
        #endregion
        
        #region Unity Lifecycles

        private void Start() {
            
            BindBussedEvents();
        }

        private void OnDisable() {
            UnbindBussedEvents();
        }
        
        #endregion
        
        #region Private API

        private void TriggerPunchShake() => _punchImpulseSource.GenerateImpulse();
        private void TriggerCoffinShake() => _punchImpulseSource.GenerateImpulse();

        private void BindBussedEvents() {
            // Punch Events
            _hitEventBinding = new EventBinding<HitEvent>(TriggerPunchShake);
            EventBus<HitEvent>.AddBinding(_hitEventBinding);
            //Coffin Events
            _coffinPickedUpBinding = new EventBinding<CoffinPickedUp>(TriggerCoffinShake);
            EventBus<CoffinPickedUp>.AddBinding(_coffinPickedUpBinding);
            _coffinDroppedBinding = new EventBinding<CoffinDropped>(TriggerCoffinShake);
            EventBus<CoffinDropped>.AddBinding(_coffinDroppedBinding);
        }

        private void UnbindBussedEvents() {
            EventBus<HitEvent>.RemoveBinding(_hitEventBinding);
        }
        
        #endregion

    }
}