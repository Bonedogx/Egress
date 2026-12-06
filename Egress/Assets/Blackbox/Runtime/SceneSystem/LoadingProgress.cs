using System;

namespace Blackbox.Runtime.SceneSystem {
    public class LoadingProgress : IProgress<float> {
        #region Feilds
        public event Action<float> Progressed;

        private const float ratio = 1f;
        #endregion
        
        #region Public API
        public void Report(float value) {
            Progressed?.Invoke(value / ratio);
        }
        #endregion
    }
}