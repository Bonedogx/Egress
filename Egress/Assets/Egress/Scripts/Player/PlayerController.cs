using Blackbox.Attributes;
using Blackbox.HSM.Core;
using UnityEngine;

namespace Egress.Scripts.Player {
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class PlayerController : MonoBehaviour {
        #region Inspector Fields
        [SerializeField] private PlayerControllerData data;
        [SerializeField] private PlayerInputReader inputReader;
        #endregion
        
        #region Private Fields
        private Rigidbody _rb;
        private CapsuleCollider _collider;
        
        private PlayerCtx _ctx;
        private StateMachine _machine;
        private PlayerRoot _root;
        private PlayerMover _mover;
        #endregion
        
        #region Unity Lifecycle

        private void Awake() {
            _ctx = new PlayerCtx(data, _mover, _rb, _collider);
            _machine = new StateMachine(_root);
        }
        #endregion
        
        #region Private API

        private void InitializeClasses() {
            _mover = new PlayerMover();
            _machine = new StateMachine(_root);
            _root = new PlayerRoot(_ctx, _machine, _root);
        }

        private void InitializeContext() => _ctx = new PlayerCtx(data, _mover, _rb, _collider);
        #endregion
    }
}