using System;
using Blackbox.FSM;
using Blackbox.Logger;
using Egress.Scripts.Input;
using UnityEngine;

namespace Egress.Scripts.Coffin {
    [RequireComponent(typeof(Rigidbody))]
    [DisallowMultipleComponent]
    public class CoffinController : MonoBehaviour {
        #region Inspector Fields

        [SerializeField] private CoffinInputReader inputReader;
        [SerializeField] private Transform player;
        [SerializeField] private Transform playerBackSocket;
        [SerializeField] private float tetherMaxDistance = 3f;
        [SerializeField] private CoffinRopeVisual rope;

        #endregion
        
        #region Private Fields

        
        private Rigidbody _rb;
        private Rigidbody _playerRb;
        private SpringJoint _joint;
        private FiniteStateMachine _fsm;

        private bool _attachRequested;
        private bool _detachRequested;
        private bool _recallRequested;
        private bool _coffinActionRequested; 
        private Vector2 _pullInput;

        #endregion
        
        #region Unity Lifecycle

        private void Awake() {
            _rb = GetComponent<Rigidbody>();
            _playerRb = player.GetComponent<Rigidbody>();
            _joint = gameObject.AddComponent<SpringJoint>();
            _joint.enableCollision = false;

            inputReader.Bind();
            BuildStateMachine();
        }

        private void Update() {
            _fsm.Update();
        }

        private void FixedUpdate() {
            _fsm.FixedUpdate();
        }

        private void OnEnable() {
            inputReader.OnAttachEvent += OnAttach;
            inputReader.OnDetachEvent += OnDetach;
            inputReader.OnRecallEvent += OnRecall;
            // inputReader.OnPullEvent += OnPull;
            inputReader.OnCoffinActionEvent += OnCoffinAction;
        }

        private void OnDisable() {
            inputReader.OnAttachEvent -= OnAttach;
            inputReader.OnDetachEvent -= OnDetach;
            inputReader.OnRecallEvent -= OnRecall;
            // inputReader.OnPullEvent -= OnPull;
            inputReader.OnCoffinActionEvent -= OnCoffinAction;
        }

        #endregion
        
        #region Private API

        private void OnAttach() {
            _attachRequested = true;
            CustomLogger.Log(true, "Player Attach Requested");
        }

        private void OnDetach() {
            _detachRequested = true;
        }

        private void OnRecall() {
            _recallRequested = true;
        }

        private void OnPull() {
            
        }
        
        private void OnCoffinAction() {}
        
        private void BuildStateMachine() {
            _fsm = new FiniteStateMachine();

            var detached = new DetachedState();
            var carried = new CarriedState(_rb, playerBackSocket);
            var attached = new AttachedState(gameObject,_rb,  _playerRb, transform, player, tetherMaxDistance, rope);
            var recalling = new RecallingState(transform, _playerRb);

            At(detached, carried, Consuming(() => _coffinActionRequested, () => _coffinActionRequested = false));
            At(detached, attached, Consuming(() => _attachRequested, () => _attachRequested = false));
            At(carried, detached, Consuming(() => _coffinActionRequested, () => _coffinActionRequested = false));

            At(recalling, detached, new FuncPredicate(() => recalling.TeleportComplete));

            Any(detached, Consuming(() => _detachRequested, () => _detachRequested = false));
            Any(recalling, Consuming(() => _recallRequested, () => _recallRequested = false));

            _fsm.SetState(detached);
        }
        
        private static FuncPredicate Consuming(Func<bool> check, Action clear) =>
            new FuncPredicate(() => {
                if (!check()) return false;
                clear();
                return true;
            });
        
        private void At(IState from, IState to, IPredicate condition) => _fsm.AddTransition(from, to, condition);
        private void Any(IState to, IPredicate condition) => _fsm.AddAnyTransition(to, condition);
        
        #endregion
    }
}