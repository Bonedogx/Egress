using Blackbox.Core.Attributes;
using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Coffin.States;
using UnityEngine;

namespace Egress.Scripts.Coffin {
    [RequireComponent(typeof(CoffinMotor))]
    public class CoffinController : MonoBehaviour {
        #region Inspector Fields
        [Header("Debug")]
        [SerializeField, ReadOnly] private string currentState;
        #endregion

        #region Private Fields
        private CoffinCtx _ctx;
        private StateMachine _machine;
        private State _lastLeaf;
        #endregion

        #region Unity Lifecycle
        private void Awake() {
            CoffinMotor motor = GetComponent<CoffinMotor>();

            _ctx = new CoffinCtx(this, motor);

            _machine = new StateMachineBuilder(
                new CoffinRoot(_ctx)
            ).Build();
        }

        private void Start() {
            _machine.Start();
            UpdateDebugState();
        }

        private void FixedUpdate() {
            _machine.Tick(Time.fixedDeltaTime);
            UpdateDebugState();
        }
        #endregion

        #region Public API
        public State CurrentState => _machine?.Root.Leaf();
        #endregion

        #region Debug
        private void UpdateDebugState() {
            State leaf = _machine.Root.Leaf();

            if (leaf == _lastLeaf)
                return;

            _lastLeaf = leaf;

            string path = string.Empty;

            foreach (State state in leaf.PathToRoot()) {
                string name = state.GetType().Name.Replace("State", string.Empty);

                path = path.Length == 0
                    ? name
                    : name + " > " + path;
            }

            currentState = path;
        }
        #endregion
    }
}