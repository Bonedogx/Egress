using System.Threading;
using System.Threading.Tasks;

namespace Blackbox.Runtime.StateMachines.HSM.Core {
    public interface ISequence {
        bool IsDone { get; }
        void Start();
        bool Update();
    }
    
    //One activity per operation (Active or Deactivate) to run for this phase of the task
    public delegate Task PhaseStep(CancellationToken ct);

    public class NoopPhase : ISequence {
        public bool IsDone { get; private set; }
        public void Start() => IsDone = true; // completes immediately
        public bool Update() => IsDone;
    }
}