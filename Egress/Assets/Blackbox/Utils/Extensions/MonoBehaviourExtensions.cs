using System;
using System.Threading;
using UnityEngine;

namespace Blackbox.Utils.Extensions {
    /// <summary>
    /// Coroutine-free scheduling helpers built on Unity 6's Awaitable API, mirroring the
    /// old Invoke/InvokeRepeating workflow without the string-based method lookup or the
    /// need to manually track/stop a Coroutine reference. All methods key off
    /// <see cref="MonoBehaviour.destroyCancellationToken"/> by default, so a delayed or
    /// repeating call is automatically canceled if the owning object is destroyed first -
    /// callers don't need to null-check `this` after an await.
    /// </summary>
    public static class MonoBehaviourExtensions {
        /// <summary>
        /// Runs an action once after a delay, Awaitable-based equivalent of MonoBehaviour.Invoke.
        /// Cancels automatically if the MonoBehaviour is destroyed before the delay elapses.
        /// </summary>
        /// <param name="mb">The MonoBehaviour that owns this call's lifetime.</param>
        /// <param name="delaySeconds">Delay in seconds before the action runs.</param>
        /// <param name="action">The action to invoke after the delay.</param>
        /// <param name="ct">Optional external token; combined with the MonoBehaviour's own destroy token.</param>
        public static async void InvokeAfter(this MonoBehaviour mb, float delaySeconds, Action action, CancellationToken ct = default) {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(mb.destroyCancellationToken, ct);
            try {
                await Awaitable.WaitForSecondsAsync(delaySeconds, linked.Token);
                action?.Invoke();
            }
            catch (OperationCanceledException) {
                // Expected when the object is destroyed or the token is cancelled mid-wait.
            }
        }

        /// <summary>
        /// Awaitable version of InvokeAfter for callers that want to await completion
        /// rather than fire-and-forget.
        /// </summary>
        /// <param name="mb">The MonoBehaviour that owns this call's lifetime.</param>
        /// <param name="delaySeconds">Delay in seconds before returning.</param>
        /// <param name="ct">Optional external token; combined with the MonoBehaviour's own destroy token.</param>
        /// <returns>An Awaitable that completes after the delay.</returns>
        public static Awaitable InvokeAfterAsync(this MonoBehaviour mb, float delaySeconds, CancellationToken ct = default) {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(mb.destroyCancellationToken, ct);
            return Awaitable.WaitForSecondsAsync(delaySeconds, linked.Token);
        }

        /// <summary>
        /// Repeatedly runs an action on a fixed interval, Awaitable-based equivalent of
        /// MonoBehaviour.InvokeRepeating. Runs until the MonoBehaviour is destroyed or the
        /// supplied token is cancelled - there is no separate CancelInvoke call needed.
        /// </summary>
        /// <param name="mb">The MonoBehaviour that owns this call's lifetime.</param>
        /// <param name="intervalSeconds">Seconds between each invocation.</param>
        /// <param name="action">The action to invoke on each tick.</param>
        /// <param name="initialDelaySeconds">Optional delay before the first invocation. Defaults to firing immediately.</param>
        /// <param name="ct">Optional external token; combined with the MonoBehaviour's own destroy token.</param>
        public static async void InvokeRepeating(this MonoBehaviour mb, float intervalSeconds, Action action, float initialDelaySeconds = 0f, CancellationToken ct = default) {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(mb.destroyCancellationToken, ct);
            try {
                if (initialDelaySeconds > 0f) await Awaitable.WaitForSecondsAsync(initialDelaySeconds, linked.Token);

                while (!linked.Token.IsCancellationRequested) {
                    action?.Invoke();
                    await Awaitable.WaitForSecondsAsync(intervalSeconds, linked.Token);
                }
            }
            catch (OperationCanceledException) {
                // Expected when the object is destroyed or the token is cancelled mid-loop.
            }
        }

        /// <summary>
        /// Waits for a fixed number of frames to pass. Useful for staggering initialization
        /// across a frame or two without depending on Unity's script execution order.
        /// </summary>
        /// <param name="mb">The MonoBehaviour that owns this call's lifetime.</param>
        /// <param name="frameCount">Number of frames to wait, minimum 1.</param>
        /// <param name="ct">Optional external token; combined with the MonoBehaviour's own destroy token.</param>
        /// <returns>An Awaitable that completes after the given number of frames.</returns>
        public static async Awaitable WaitFrames(this MonoBehaviour mb, int frameCount, CancellationToken ct = default) {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(mb.destroyCancellationToken, ct);
            for (int i = 0; i < Mathf.Max(1, frameCount); i++) {
                await Awaitable.NextFrameAsync(linked.Token);
            }
        }

        /// <summary>
        /// Fire-and-forget helper for an async void-style call site: awaits the Awaitable and
        /// swallows OperationCanceledException, since cancellation via destroyCancellationToken
        /// is an expected outcome rather than an error to surface.
        /// </summary>
        /// <param name="awaitable">The Awaitable to run to completion without blocking the caller.</param>
        /// <param name="onException">Optional handler for any non-cancellation exception thrown.</param>
        public static async void Forget(this Awaitable awaitable, Action<Exception> onException = null) {
            try {
                await awaitable;
            }
            catch (OperationCanceledException) {
                // Expected outcome when tied to a destroyCancellationToken - not an error.
            }
            catch (Exception exception) {
                if (onException == null) throw;
                onException(exception);
            }
        }

        /// <summary>
        /// Returns true if the MonoBehaviour reference is null or has been destroyed by Unity,
        /// correctly handling Unity's overridden `==` for "fake null" destroyed objects.
        /// </summary>
        /// <param name="mb">The MonoBehaviour to check.</param>
        public static bool IsDestroyed(this MonoBehaviour mb) => mb.OrNull() == null;
    }
}