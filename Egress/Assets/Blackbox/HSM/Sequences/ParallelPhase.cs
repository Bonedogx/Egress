using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Blackbox.HSM.Core;

namespace Blackbox.HSM.Sequences{
    public class ParallelPhase : ISequence {
        #region Private Fields
        private readonly List<PhaseStep> steps;
        private readonly CancellationToken ct;
        private List<Task> tasks;
        #endregion
        
        #region Public Properties
        public bool IsDone { get; private set; }
        #endregion
        
        #region Constructor
        public ParallelPhase(List<PhaseStep> steps, CancellationToken ct) {
            this.steps = steps;
            this.ct = ct;
        }
        #endregion
        
        #region Public API
        public void Start() {
            if (steps == null || steps.Count == 0) {
                IsDone = true;
                return;
            }

            tasks = new List<Task>(steps.Count);

            for (int i = 0; i < steps.Count; i++) {
                tasks.Add(steps[i](ct));
            }
        }

        public bool Update() {
            if (IsDone) {
                return true;
            }
            
            IsDone = tasks == null || tasks.TrueForAll(t => t.IsCompleted);
            return IsDone;
        }
        #endregion
    }
}
