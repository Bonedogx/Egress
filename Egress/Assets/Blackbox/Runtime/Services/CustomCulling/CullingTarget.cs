using Blackbox.Core.Logger;
using Blackbox.Core.Timers;
using Blackbox.Runtime.Services.Service_Locator;
using UnityEngine;
using UnityEngine.Events;

namespace Blackbox.Runtime.Services.CustomCulling {
    [AddComponentMenu("Blackbox/Services/Culling Target")]
    public class CullingTarget : MonoBehaviour{
        #region Public Feilds

        public UnityEvent onCulled, OnVisible;
        public float BoundarySphereRadius = 1f;
        public Renderer objectRenderer;
        public float fadeDuration = 2f;
        public CullingBehaviour cullingBehaviour = CullingBehaviour.FadeInOut;
        public bool isPriorityObject;

        #endregion
        
        #region Private Fields
        
        private MaterialPropertyBlock _mpb;
        private MonoBehaviour[] scripts;
        
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private CountdownTimer _fadeTimer;
        private float _startAlpha;
        private float _currentAlpha;
        private float _targetAlpha;

        #endregion
        
        #region Unity Lifecycle

        private void Awake() {
            objectRenderer = gameObject.GetComponentInChildren<Renderer>();
            scripts = GetComponents<MonoBehaviour>();

            for (int i = 0; i < scripts.Length; i++) {
                if(scripts[i] == this) scripts[i] = null;
            }
            
            _fadeTimer = new CountdownTimer(fadeDuration);
        }

        private void OnEnable() {
            _currentAlpha = GetAlpha();

            if (isPriorityObject) {
                OnVisible.Invoke();
            }
            else {
                var manager = CullingManager.Instance;
                manager.Register(this);
            }
        }

        private void OnDisable() {
            _fadeTimer.Dispose();
        }

        #endregion
        
        #region Public API
        
        
        public void ToggleOn() {
            CustomLogger.Log(true, "TURNING ON");
            if (_fadeTimer.isRunning) _fadeTimer.Stop();

            if (isPriorityObject) {
                OnVisible?.Invoke();
                return;
            }

            switch (cullingBehaviour) {
                case CullingBehaviour.FadeInOut:
                    if (objectRenderer && !objectRenderer.enabled) objectRenderer.enabled = true;
                    BeginFadeTo(1f, deactivate: false);
                    break;
                case CullingBehaviour.ToggleScripts:
                    EnableScripts(true);
                    break;
            }
        }

        public void ToggleOff() {
            CustomLogger.Log(true, "TURNING OFF");
            if (_fadeTimer.isRunning) _fadeTimer.Stop();
            if (isPriorityObject) return;

            switch (cullingBehaviour) {
                case CullingBehaviour.FadeInOut:
                    BeginFadeTo(0f, deactivate: true);
                    break;
                case CullingBehaviour.ToggleScripts:
                    EnableScripts(false);
                    break;
            }
        
            onCulled?.Invoke();
        }
        
        #endregion
        
        #region Private API
        
        private void BeginFadeTo(float target, bool deactivate) {
            if (!objectRenderer) return;
        
            _mpb ??= new MaterialPropertyBlock();
        
            _startAlpha = _currentAlpha;
            _targetAlpha = Mathf.Clamp01(target);

            if (deactivate && _targetAlpha <= 0f) {
                _fadeTimer.OnTimerStop = () => { if (objectRenderer) objectRenderer.enabled = false; };
            }
            else {
                _fadeTimer.OnTimerStop = () => { };
            }
        
            _fadeTimer.Reset(fadeDuration);
            _fadeTimer.Start();
        }

        private void EnableScripts(bool v) {
            for (int i = 0; i < scripts.Length; i++) {
                var s = scripts[i];
                if (s == null) continue;
                s.enabled = v;
            }
        }

        private float GetAlpha() {
            if (!objectRenderer) return 1f;
            
            var m = objectRenderer.sharedMaterial;
            if (!m) return 1f;

            if (m.HasProperty(BaseColorId)) return m.GetColor(BaseColorId).a;
            if (m.HasProperty(ColorId)) return m.GetColor(ColorId).a;
            return 1f;
        }
        #endregion
    }
}