using System;
using Blackbox.Service_Locator;
using UnityEngine;
using UnityEngine.Events;
using UnityUtils;

namespace Blackbox.CustomCulling {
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
                var manager = ServiceLocator.Global.Get<CullingManager>();
                manager.Register(this);
            }
        }

        private void OnDisable() {
            
        }

        #endregion
        
        #region Private API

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