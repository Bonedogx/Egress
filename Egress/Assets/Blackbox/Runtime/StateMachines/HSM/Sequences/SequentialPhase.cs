using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Blackbox.Runtime.StateMachines.HSM.Core;

namespace Blackbox.Runtime.StateMachines.HSM.Sequences {
    public class SequentialPhase : ISequence{
        #region Private Fields
        private readonly List<PhaseStep> _steps;
        private readonly CancellationToken _ct;
        private int _index = -1;
        private Task _current;
        #endregion
        
        #region Public Properties
        public bool IsDone { get; private set; }
        #endregion
        
        #region Constructor
        public SequentialPhase(List<PhaseStep> steps, CancellationToken ct) {
            this._steps = steps;
            this._ct = ct;
        }
        #endregion
        
        #region Public API
        public void Start() => Next();

        public bool Update() {
            if (IsDone) return true;
            if (_current == null || _current.IsCompleted) Next();
            return IsDone;
        }
        #endregion
        
        #region Private API
        private void Next() {
            _index++;
            if (_index >= _steps.Count) { IsDone = true; return; }
            _current = _steps[_index](_ct);
        }
        #endregion
    }
}