namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// A pluggable unit of the weather system. Implement <see cref="WeatherModule"/> instead of this
    /// interface unless you need a non-MonoBehaviour module. Attach/Detach and the phase methods are
    /// called by <see cref="WeatherHub"/> only.
    /// </summary>
    public interface IWeatherModule {
        /// <summary>Inactive modules are skipped by the pipeline but stay registered.</summary>
        bool IsActive { get; }

        /// <summary>Lower runs first within each phase. Ties keep registration order.</summary>
        int Order { get; }

        void Attach(WeatherHub hub);
        void Detach();

        void FrameReset(WeatherFrameContext context);
        void UpdateWeatherWeights(WeatherFrameContext context);
        void UpdateFXWeights(WeatherFrameContext context);
        void PropagateVariables(WeatherFrameContext context);
        void PostUpdate(WeatherFrameContext context);
    }
}