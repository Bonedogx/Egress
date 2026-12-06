using UnityEngine;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// Base class for weather modules. Put module components on the hub's GameObject or any child; the
    /// hub finds them on Awake. Override only the phases you need. Do not use Update/LateUpdate to
    /// drive weather state - the hub calls the phase hooks in a fixed order instead.
    /// </summary>
    public abstract class WeatherModule : MonoBehaviour, IWeatherModule {
        /// <summary>The hub this module is registered with; null while unregistered.</summary>
        public WeatherHub Hub { get; private set; }

        public virtual int Order => 0;

        public bool IsActive => Hub != null && isActiveAndEnabled;

        #region Hooks (override what you need)

        /// <summary>Hub and sibling modules are registered by now; safe to call Hub.TryGetModule.</summary>
        protected virtual void OnAttached() {
        }

        protected virtual void OnDetached() {
        }

        protected virtual void OnFrameReset(WeatherFrameContext context) {
        }

        protected virtual void OnUpdateWeatherWeights(WeatherFrameContext context) {
        }

        protected virtual void OnUpdateFXWeights(WeatherFrameContext context) {
        }

        protected virtual void OnPropagateVariables(WeatherFrameContext context) {
        }

        protected virtual void OnPostUpdate(WeatherFrameContext context) {
        }

        #endregion

        #region IWeatherModule (explicit so only the hub can call these)

        void IWeatherModule.Attach(WeatherHub hub) {
            Hub = hub;
            OnAttached();
        }

        void IWeatherModule.Detach() {
            OnDetached();
            Hub = null;
        }

        void IWeatherModule.FrameReset(WeatherFrameContext context) => OnFrameReset(context);
        void IWeatherModule.UpdateWeatherWeights(WeatherFrameContext context) => OnUpdateWeatherWeights(context);
        void IWeatherModule.UpdateFXWeights(WeatherFrameContext context) => OnUpdateFXWeights(context);
        void IWeatherModule.PropagateVariables(WeatherFrameContext context) => OnPropagateVariables(context);
        void IWeatherModule.PostUpdate(WeatherFrameContext context) => OnPostUpdate(context);

        #endregion
    }
}