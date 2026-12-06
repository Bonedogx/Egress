using Blackbox.Core.Extensions;
using UnityEngine;

namespace Blackbox.Runtime.Services.Service_Locator {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ServiceLocator))]
    [AddComponentMenu("Blackbox/Services/Service Locator Bootstrapper")]
    public abstract class SLBootstrapper : MonoBehaviour {
        #region Private Fields
        private ServiceLocator container;
        internal ServiceLocator Container => container.OrNull() ?? (container = GetComponent<ServiceLocator>());
        
        private bool hasBeenBootstrapped;
        #endregion
        
        #region Unity Lifecycle
        private void Awake() => BootstrapOnDemand();
        #endregion
        #region Public API
        public void BootstrapOnDemand() {
            if (hasBeenBootstrapped) return;
            hasBeenBootstrapped = true;
            Bootstrap();
        }
        #endregion
        
        #region Abstract API | Bootstrap
        protected abstract void Bootstrap();
        #endregion
    }
}