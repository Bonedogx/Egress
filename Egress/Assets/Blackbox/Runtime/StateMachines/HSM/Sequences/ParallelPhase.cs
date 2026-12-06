using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Blackbox.Runtime.StateMachines.HSM.Core;

namespace Blackbox.Runtime.StateMachines.HSM.Sequences{
    public class ParallelPhase : ISequence {
        #region Private Fields
        private readonly List<PhaseStep> _steps;
        private readonly CancellationToken _ct;
        private List<Task> _tasks;
        #endregion
        
        #region Public Properties
        public bool IsDone { get; private set; }
        #endregion
        
        #region Constructor
        public ParallelPhase(List<PhaseStep> steps, CancellationToken ct) {
            this._steps = steps;
            this._ct = ct;
        }
        #endregion
        
        #region Public API
        public void Start() {
            if (_steps == null || _steps.Count == 0) {
                IsDone = true;
                return;
            }

            _tasks = new List<Task>(_steps.Count);

            for (int i = 0; i < _steps.Count; i++) {
                _tasks.Add(_steps[i](_ct));
            }
        }

        public bool Update() {
            if (IsDone) {
                return true;
            }
            
            IsDone = _tasks == null || _tasks.TrueForAll(t => t.IsCompleted);
            return IsDone;
        }
        #endregion
    }
}
