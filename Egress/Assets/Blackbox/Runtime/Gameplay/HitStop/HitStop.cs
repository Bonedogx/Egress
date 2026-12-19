using System.Collections;
using Blackbox.Core.Timers;
using UnityEngine;

namespace Blackbox.Runtime.Gameplay.HitStop {
    public class HitStop : MonoBehaviour {
        #region Private Fields

        private readonly UnscaledCountdownTimer _timer;
        private float _originalTimeScale = 1f;

        #endregion

        #region Public Properties

        public bool IsActive => _timer.isRunning;

        #endregion

        #region Constructors

        public HitStop() {
            _timer = new UnscaledCountdownTimer(0f);
            _timer.OnTimerStop += RestoreTimeScale;
        }

        #endregion

        #region Public Methods

        public void Apply(float duration, float timeScale = 0f) {
            if (duration <= 0f) return;

            if (!IsActive)
                _originalTimeScale = Time.timeScale;

            Time.timeScale = Mathf.Clamp01(timeScale);

            _timer.Reset(duration);
            _timer.Start();
        }

        public void Resume() {
            _timer.Stop();
        }

        public void Dispose() {
            Resume();
            _timer.Dispose();
        }

        #endregion

        #region Private Methods

        private void RestoreTimeScale() {
            Time.timeScale = _originalTimeScale;
        }

        #endregion
    }
}