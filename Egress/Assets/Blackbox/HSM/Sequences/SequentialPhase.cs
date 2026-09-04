using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Blackbox.HSM.Core;

namespace Blackbox.HSM.Sequences {
    public class SequentialPhase : ISequence{
        #region Private Fields
        private readonly List<PhaseStep> steps;
        private readonly CancellationToken ct;
        private int index = -1;
        private Task current;
        #endregion
        
        #region Public Properties
        public bool IsDone { get; private set; }
        #endregion
        
        #region Constructor
        public SequentialPhase(List<PhaseStep> steps, CancellationToken ct) {
            this.steps = steps;
            this.ct = ct;
        }
        #endregion
        
        #region Public API
        public void Start() => Next();

        public bool Update() {
            if (IsDone) return true;
            if (current == null || current.IsCompleted) Next();
            return IsDone;
        }
        #endregion
        
        #region Private API
        private void Next() {
            index++;
            if (index >= steps.Count) { IsDone = true; return; }
            current = steps[index](ct);
        }
        #endregion
    }
}