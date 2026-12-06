using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Blackbox.Core.Extensions;
using Blackbox.Core.Logger;
using Blackbox.Runtime.Gameplay.Game;
using Blackbox.Runtime.Services.EventBus;

namespace Blackbox.Runtime.Gameplay.Actions {
    /// <summary>
    /// Pure C# async action queue. Actions run strictly one at a time; each is fully awaited (including
    /// nested actions and view completion) before the next starts. There is no per-frame polling: the
    /// drain loop only exists while work is pending, sleeps on a signal while the simulation is gated
    /// (Paused / InUI), and ends completely when the queue empties. Enqueue restarts it.
    ///
    /// Uses <see cref="Task"/> (not Unity Awaitable) so the runner stays engine-agnostic. Intended for
    /// the main thread: continuations resume on Unity's synchronization context.
    /// Gating applies BETWEEN actions; an in-flight action always finishes.
    /// A rejected or failed action is logged and skipped; the queue keeps going.
    /// </summary>
    public sealed class ActionQueueRunner : IDisposable {
        #region Private Fields
        private readonly List<IGameAction> pending = new();
        private readonly HashSet<long> activeSequences = new();
        private readonly Dictionary<long, TaskCompletionSource<bool>> viewGates = new();
        private readonly CancellationTokenSource lifetime = new();
        private readonly EventBinding<GameStateChangedEvent> stateBinding;
        private readonly bool showLogs;

        private TaskCompletionSource<bool> wake;
        private long nextSequence;
        private bool isRunning;
        private bool disposed;
        #endregion

        #region Public Fields
        public int PendingCount => pending.Count;
        /// <summary>True when nothing is running and nothing is queued.</summary>
        public bool IsIdle => !isRunning && pending.Count == 0;
        #endregion

        #region Constructor
        public ActionQueueRunner(bool showLogs = true) {
            this.showLogs = showLogs;

            // Reactive wake-up: leaving Paused/InUI unblocks the queue without any polling.
            stateBinding = new EventBinding<GameStateChangedEvent>((GameStateChangedEvent _) => Wake());
            EventBus<GameStateChangedEvent>.AddBinding(stateBinding);
        }
        #endregion

        #region Public API
        /// <summary>Queues an action. Never executes inline; the drain loop picks it up on the next yield.</summary>
        public void Enqueue(IGameAction action) {
            if (action == null) throw new ArgumentNullException(nameof(action));
            if (disposed) {
                CustomLogger.LogError(true, $"[ActionQueueRunner] Enqueue after dispose ignored: {action.ActionType}");
                return;
            }

            action.Sequence = nextSequence++;
            pending.Add(action);
            CustomLogger.Log(showLogs, $"[ActionQueueRunner] Enqueued #{action.Sequence} {action.ActionType}");
            EventBus<ActionEnqueuedEvent>.Raise(new ActionEnqueuedEvent(action));

            if (isRunning) {
                Wake(); // a bypass action may now be eligible while gated
                return;
            }

            isRunning = true;
            DrainAsync(lifetime.Token).Forget(e => CustomLogger.LogError(true, $"[ActionQueueRunner] Drain faulted: {e}"));
        }

        /// <summary>Views call this when the animation/VFX for <paramref name="actionSequence"/> has finished.</summary>
        public void SignalViewComplete(long actionSequence) {
            if (!activeSequences.Contains(actionSequence)) return; // stale or unknown signal
            GetViewGate(actionSequence).TrySetResult(true);
        }

        /// <summary>Cancels every action that has not started yet. The running action is unaffected.</summary>
        public void Clear() {
            for (int i = 0; i < pending.Count; i++) {
                EventBus<ActionCompletedEvent>.Raise(new ActionCompletedEvent(pending[i], ActionResult.Cancelled));
            }

            pending.Clear();
        }

        public void Dispose() {
            if (disposed) return;
            disposed = true;

            EventBus<GameStateChangedEvent>.RemoveBinding(stateBinding);
            lifetime.Cancel();
            Clear();
            Wake();
            lifetime.Dispose();
        }
        #endregion

        #region Internal API
        internal Task<ActionResult> ExecuteNestedAsync(IGameAction child, CancellationToken ct) {
            if (child == null) throw new ArgumentNullException(nameof(child));
            child.Sequence = nextSequence++;
            return RunActionAsync(child, ct);
        }

        internal async Task WaitForViewAsync(long actionSequence, CancellationToken ct, TimeSpan? timeout) {
            TaskCompletionSource<bool> gate = GetViewGate(actionSequence);
            try {
                if (gate.Task.IsCompleted) return; // view finished before the action got to wait

                using (ct.Register(() => gate.TrySetCanceled(ct))) {
                    if (timeout.HasValue) {
                        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                        Task delay = Task.Delay(timeout.Value, timeoutCts.Token);
                        Task finished = await Task.WhenAny(gate.Task, delay);
                        timeoutCts.Cancel(); // stop the delay either way

                        if (finished == delay) {
                            ct.ThrowIfCancellationRequested();
                            CustomLogger.LogWarning(true,
                                $"[ActionQueueRunner] View did not signal #{actionSequence} within {timeout.Value.TotalSeconds:F1}s; continuing.");
                            return;
                        }
                    }

                    await gate.Task;
                }
            }
            finally {
                viewGates.Remove(actionSequence);
            }
        }
        #endregion

        #region Private API
        private async Task DrainAsync(CancellationToken ct) {
            try {
                await Task.Yield(); // keeps Enqueue non-reentrant: the caller's stack unwinds first

                while (!ct.IsCancellationRequested) {
                    IGameAction next = TakeNextEligible();
                    if (next == null) {
                        if (pending.Count == 0) break;   // idle: loop ends, nothing is polling
                        await WaitForWakeAsync(ct);      // gated: sleep until state change / bypass action
                        continue;
                    }

                    await RunActionAsync(next, ct);
                }
            }
            catch (OperationCanceledException) {
                // Runner disposed mid-wait.
            }
            finally {
                isRunning = false; // set synchronously after the final empty check, so no enqueue can be lost
            }
        }

        private IGameAction TakeNextEligible() {
            bool gated = GameStateHandler.IsSimulationGated;
            int best = -1;

            for (int i = 0; i < pending.Count; i++) {
                IGameAction candidate = pending[i];
                if (gated && !candidate.BypassesPause) continue;
                if (best < 0 || candidate.Priority > pending[best].Priority) best = i; // ties keep earliest (FIFO)
            }

            if (best < 0) return null;

            IGameAction chosen = pending[best];
            pending.RemoveAt(best);
            return chosen;
        }

        private async Task<ActionResult> RunActionAsync(IGameAction action, CancellationToken ct) {
            activeSequences.Add(action.Sequence);
            ActionResult result = ActionResult.Completed;

            try {
                if (!action.CanExecute(GameStateHandler.CurrentState)) {
                    result = ActionResult.Rejected;
                    CustomLogger.LogWarning(showLogs,
                        $"[ActionQueueRunner] Rejected #{action.Sequence} {action.ActionType} in state {GameStateHandler.CurrentState}");
                }
                else {
                    CustomLogger.Log(showLogs, $"[ActionQueueRunner] Started #{action.Sequence} {action.ActionType}");
                    EventBus<ActionStartedEvent>.Raise(new ActionStartedEvent(action));
                    await action.ExecuteAsync(new ActionContext(this, action), ct);
                }
            }
            catch (OperationCanceledException) {
                result = ActionResult.Cancelled;
            }
            catch (Exception e) {
                result = ActionResult.Failed;
                CustomLogger.LogError(true, $"[ActionQueueRunner] #{action.Sequence} {action.ActionType} failed: {e}");
            }
            finally {
                activeSequences.Remove(action.Sequence);
                viewGates.Remove(action.Sequence);
            }

            EventBus<ActionCompletedEvent>.Raise(new ActionCompletedEvent(action, result));
            return result;
        }

        private TaskCompletionSource<bool> GetViewGate(long sequence) {
            if (!viewGates.TryGetValue(sequence, out TaskCompletionSource<bool> gate)) {
                gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                viewGates[sequence] = gate;
            }

            return gate;
        }

        private async Task WaitForWakeAsync(CancellationToken ct) {
            var signal = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            wake = signal;
            using (ct.Register(() => signal.TrySetCanceled(ct))) {
                await signal.Task;
            }
        }

        private void Wake() => wake?.TrySetResult(true);
        #endregion
    }
}