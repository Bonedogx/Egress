using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Blackbox.Utils.Extensions {
    public static class CanvasGroupExtensions {
        /// <summary>
        /// Sets the visibility of a CanvasGroup. It will set the alpha, interactable, and blocksRaycasts from the 'visible' bool
        /// </summary>
        /// <param name="canvasGroup">CanvasGroup Component to set visible or not.</param>
        /// <param name="visible">Bool that determines to turn CanvasGroup Component to on or off. Ture is on, False is Off. </param>
        public static void SetVisibility(this CanvasGroup canvasGroup, bool visible) {
            canvasGroup.alpha = visible ? 1 : 0;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
        }

        /// <summary>
        /// Sets a CanvasGroup component interactivity. Will sets its interactable, and blocksRaycasts to true of false. 
        /// </summary>
        /// <param name="canvasGroup"></param>
        /// <param name="interactable"></param>
        public static void SetInteractable(this CanvasGroup canvasGroup, bool interactable) {
            canvasGroup.interactable = interactable;
            canvasGroup.blocksRaycasts = interactable;
        }

        /// <summary>
        /// Checks if a CanvasGroup Component is visible by checking its alpha value, and if it is greater than 0. 
        /// </summary>
        /// <param name="canvasGroup">CanvasGroup component to check visibility.</param>
        /// <returns></returns>
        public static bool IsVisible(this CanvasGroup canvasGroup) => canvasGroup.alpha > 0f;

        /// <summary>
        /// Immediately reveals the canvasGroup, settings alpha to 1 and enabling interactivity.
        /// </summary>
        /// <param name="canvasGroup">Canvas Group Instance</param>
        public static void Show(this CanvasGroup canvasGroup) {
            canvasGroup.SetVisibility(true);
        }

        /// <summary>
        /// Immediately hides the CanvasGroup, setting alpha to 0 and disabling interactivity.
        /// </summary>
        public static void Hide(this CanvasGroup canvasGroup) {
            canvasGroup.SetVisibility(false);
        }

        /// <summary>
        /// Toggles the current visibility state of the CanvasGroup.
        /// </summary>
        public static void ToggleVisibility(this CanvasGroup canvasGroup) {
            canvasGroup.SetVisibility(!canvasGroup.IsVisible());
        }

        #region Coroutine Fades

        /// <summary>
        /// Fades the <see cref="CanvasGroup.alpha"/> over a given timeframe driven by an <see cref="AnimationCurve"/>.
        /// </summary>
        /// <param name="canvasGroup">The target <see cref="CanvasGroup"/> component.</param>
        /// <param name="targetAlpha">The desired ending alpha value, clamped visually between 0 and 1.</param>
        /// <param name="duration">Total execution time of the fade in seconds.</param>
        /// <param name="curve">An evaluation curve mapping normalized time [0..1] to progress values.</param>
        /// <param name="autoToggleInteractivity">
        /// When <c>true</c>, instantly disables hit-testing during transition and restores it at completion only if <paramref name="targetAlpha"/> is greater than 0.
        /// </param>
        /// <returns>An <see cref="IEnumerator"/> suitable for running with <see cref="MonoBehaviour.StartCoroutine(IEnumerator)"/>.</returns>
        public static IEnumerator FadeRoutine(this CanvasGroup canvasGroup, float targetAlpha, float duration,
            AnimationCurve curve, bool autoToggleInteractivity = true) {
            return canvasGroup.FadeRoutine(targetAlpha, duration, t => curve.Evaluate(t), autoToggleInteractivity);
        }

        /// <summary>
        /// Fades the <see cref="CanvasGroup.alpha"/> over a given timeframe using custom mathematical easing functions.
        /// </summary>
        /// <param name="canvasGroup">The target <see cref="CanvasGroup"/> component.</param>
        /// <param name="targetAlpha">The desired ending alpha value, clamped visually between 0 and 1.</param>
        /// <param name="duration">Total execution time of the fade in seconds.</param>
        /// <param name="easeFunc">
        /// An optional mathematical delegate <c>t => ease(t)</c> receiving a normalized time factor [0..1]. 
        /// Defaults to <see cref="CanvasGroupEase.Linear"/> if left null.
        /// </param>
        /// <param name="autoToggleInteractivity">
        /// When <c>true</c>, instantly disables hit-testing during transition and restores it at completion only if <paramref name="targetAlpha"/> is greater than 0.
        /// </param>
        /// <returns>An <see cref="IEnumerator"/> suitable for running with <see cref="MonoBehaviour.StartCoroutine(IEnumerator)"/>.</returns>
        public static IEnumerator FadeRoutine(this CanvasGroup canvasGroup, float targetAlpha, float duration,
            Func<float, float> easeFunc = null, bool autoToggleInteractivity = true) {
            easeFunc ??= CanvasGroupEase.Linear;

            if (autoToggleInteractivity) {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            float startAlpha = canvasGroup.alpha;
            float elapsed = 0f;

            while (elapsed < duration) {
                elapsed += Time.deltaTime;
                float normalizedTime = Mathf.Clamp01(elapsed / duration);
                float easedTime = easeFunc(normalizedTime);

                canvasGroup.alpha = Mathf.LerpUnclamped(startAlpha, targetAlpha, easedTime);
                yield return null;
            }

            canvasGroup.alpha = targetAlpha;

            if (autoToggleInteractivity) {
                bool isFullyVisible = targetAlpha > 0f;
                canvasGroup.interactable = isFullyVisible;
                canvasGroup.blocksRaycasts = isFullyVisible;
            }
        }

        #endregion

        #region Async/Task Fades

        /// <summary>
        /// Asynchronously interpolates <see cref="CanvasGroup.alpha"/> over a given timeframe driven by an <see cref="AnimationCurve"/>.
        /// </summary>
        /// <param name="canvasGroup">The target <see cref="CanvasGroup"/> component.</param>
        /// <param name="targetAlpha">The target opacity level between 0 and 1.</param>
        /// <param name="duration">Total execution time of the fade in seconds.</param>
        /// <param name="curve">An evaluation curve mapping normalized time [0..1] to progress values.</param>
        /// <param name="autoToggleInteractivity">
        /// When <c>true</c>, instantly disables hit-testing during transition and restores it at completion only if <paramref name="targetAlpha"/> is greater than 0.
        /// </param>
        /// <param name="cancellationToken">Token used to abort execution early before completion.</param>
        /// <returns>A <see cref="Task"/> that resolves once the interpolation completes or is canceled.</returns>
        public static Task FadeAsync(this CanvasGroup canvasGroup, float targetAlpha, float duration,
            AnimationCurve curve, bool autoToggleInteractivity = true, CancellationToken cancellationToken = default) {
            return canvasGroup.FadeAsync(targetAlpha, duration, curve.Evaluate, autoToggleInteractivity,
                cancellationToken);
        }

        /// <summary>
        /// Asynchronously interpolates <see cref="CanvasGroup.alpha"/> over a given timeframe using a custom mathematical easing formula.
        /// </summary>
        /// <param name="canvasGroup">The target <see cref="CanvasGroup"/> component.</param>
        /// <param name="targetAlpha">The target opacity level between 0 and 1.</param>
        /// <param name="duration">Total execution time of the fade in seconds.</param>
        /// <param name="easeFunc">
        /// An optional mathematical delegate <c>t => ease(t)</c> receiving normalized time factor [0..1]. 
        /// Defaults to <see cref="CanvasGroupEase.Linear"/> if left null.
        /// </param>
        /// <param name="autoToggleInteractivity">
        /// When <c>true</c>, instantly disables hit-testing during transition and restores it at completion only if <paramref name="targetAlpha"/> is greater than 0.
        /// </param>
        /// <param name="cancellationToken">Token used to abort execution early before completion.</param>
        /// <returns>A <see cref="Task"/> that resolves once the interpolation completes or is canceled.</returns>
        public static async Task FadeAsync(this CanvasGroup canvasGroup, float targetAlpha, float duration,
            Func<float, float> easeFunc = null, bool autoToggleInteractivity = true,
            CancellationToken cancellationToken = default) {
            easeFunc ??= CanvasGroupEase.Linear;

            if (autoToggleInteractivity) {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            float startAlpha = canvasGroup.alpha;
            float elapsed = 0f;

            while (elapsed < duration) {
                if (cancellationToken.IsCancellationRequested) return;

                elapsed += Time.deltaTime;
                float normalizedTime = Mathf.Clamp01(elapsed / duration);
                float easedTime = easeFunc(normalizedTime);

                canvasGroup.alpha = Mathf.LerpUnclamped(startAlpha, targetAlpha, easedTime);
                await Task.Yield();
            }

            canvasGroup.alpha = targetAlpha;

            if (autoToggleInteractivity) {
                bool isFullyVisible = targetAlpha > 0f;
                canvasGroup.interactable = isFullyVisible;
                canvasGroup.blocksRaycasts = isFullyVisible;
            }
        }

        #endregion
    }

    /// <summary>
    /// Common easing functions for CanvasGroup transitions taking a normalized time t (0 to 1).
    /// </summary>
    public static class CanvasGroupEase {
        public static readonly Func<float, float> Linear = t => t;

        public static readonly Func<float, float> SmoothStep = t => Mathf.SmoothStep(0f, 1f, t);

        public static readonly Func<float, float> ExpIn = t => t == 0f ? 0f : Mathf.Pow(2f, 10f * (t - 1f));

        public static readonly Func<float, float> ExpOut = t =>
            Mathf.Approximately(t, 1f) ? 1f : 1f - Mathf.Pow(2f, -10f * t);

        public static readonly Func<float, float> ExpInOut = t => {
            if (t == 0f) return 0f;
            if (Mathf.Approximately(t, 1f)) return 1f;
            if ((t *= 2f) < 1f) return 0.5f * Mathf.Pow(2f, 10f * (t - 1f));
            return 0.5f * (-Mathf.Pow(2f, -10f * --t) + 2f);
        };
    }
}
