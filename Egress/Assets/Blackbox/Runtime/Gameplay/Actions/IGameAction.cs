using System.Threading;
using System.Threading.Tasks;
using Blackbox.Runtime.Gameplay.Game;

namespace Blackbox.Runtime.Gameplay.Actions {
    /// <summary>
    /// A discrete, ordered unit of simulation work. Inputs and system triggers are packaged as actions
    /// and executed one at a time by <see cref="ActionQueueRunner"/>.
    /// </summary>
    public interface IGameAction {
        /// <summary>Stable type key (used for logging, events and a future replay/network type registry).</summary>
        string ActionType { get; }
 
        /// <summary>Who issued this action (player id, "System", AI id...).</summary>
        string ActorId { get; }
 
        /// <summary>Logical order index assigned by the runner on enqueue. Not wall-clock time, so replays stay deterministic.</summary>
        long Sequence { get; set; }
 
        /// <summary>Higher runs first among eligible pending actions. Equal priority is FIFO by sequence.</summary>
        int Priority { get; }
 
        /// <summary>True for actions that must run even while the simulation is gated (unpause, UI close).</summary>
        bool BypassesPause { get; }
 
        /// <summary>Checked right before execution (not at enqueue) so it reflects the state the action will really run in.</summary>
        bool CanExecute(GameState currentState);
 
        Task ExecuteAsync(ActionContext context, CancellationToken ct);
    }
}