using System;
using System.Threading;
using System.Threading.Tasks;
using Blackbox.Runtime.Gameplay.Game;

namespace Blackbox.Runtime.Gameplay.Actions {
    /// <summary>
    /// Per-execution handle given to <see cref="IGameAction.ExecuteAsync"/>. It is the only door an
    /// action has back into the runner: nested actions, follow-ups, and the
    /// view-completion handshake.
    /// </summary>
    public sealed class ActionContext {
        #region Private Fields
        private readonly ActionQueueRunner runner;
        #endregion

        #region Public Fields
        public IGameAction Action { get; }
        public long Sequence => Action.Sequence;
        public GameState CurrentState => GameStateHandler.CurrentState;
        #endregion

        #region Constructor
        internal ActionContext(ActionQueueRunner runner, IGameAction action) {
            this.runner = runner;
            Action = action;
        }
        #endregion

        #region Public API
        /// <summary>Appends an action to the END of the queue; it runs after the current action finishes.</summary>
        public void EnqueueFollowUp(IGameAction action) => runner.Enqueue(action);

        /// <summary>
        /// Runs a child action inline and awaits it before returning, ahead of anything in the queue.
        /// Do NOT enqueue-and-await your own follow-up instead: the queue is busy running you, so that deadlocks.
        /// </summary>
        public Task<ActionResult> ExecuteNestedAsync(IGameAction child, CancellationToken ct) =>
            runner.ExecuteNestedAsync(child, ct);

        /// <summary>
        /// Suspends until a view calls <see cref="ActionQueueRunner.SignalViewComplete"/> for this action.
        /// Pass a timeout so a missing or broken view can never freeze the queue; on timeout it logs and continues.
        /// </summary>
        public Task WaitForViewAsync(CancellationToken ct, TimeSpan? timeout = null) =>
            runner.WaitForViewAsync(Sequence, ct, timeout);
        #endregion
    }
}