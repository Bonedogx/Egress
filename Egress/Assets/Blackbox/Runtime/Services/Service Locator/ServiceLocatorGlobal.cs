using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.Services.Service_Locator {
    [AddComponentMenu("Blackbox/ServiceLocator/ServiceLocator Global")]
    public class ServiceLocatorGlobal : SLBootstrapper {
        #region Inspector Fields
        [Title("Service Locator Global Settings")]
        [LabelText("Do Not Destroy On Load")]
        [SerializeField] private bool dontDestroyOnLoad = true;
        #endregion
        
        #region API
        protected override void Bootstrap() {
            Container.ConfigureAsGlobal(dontDestroyOnLoad);
        }
        #endregion
    }
}