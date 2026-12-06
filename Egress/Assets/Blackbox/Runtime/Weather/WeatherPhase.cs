namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// The five ordered stages of a weather frame. Every active module is visited once per stage, in
    /// module Order, before the next stage begins - so a value written in stage N is always complete
    /// before any module reads it in stage N+1, regardless of which module ran first.
    /// </summary>
    public enum WeatherPhase {
        /// <summary>Reset transient per-frame values to their baseline defaults.</summary>
        FrameReset,
        /// <summary>Compute active weather profile weights (and biome influences).</summary>
        UpdateWeatherWeights,
        /// <summary>Compute particle / screen / audio / wind FX weights driven by the weather weights.</summary>
        UpdateFXWeights,
        /// <summary>Blend resolved values and push them to modules and scene targets.</summary>
        PropagateVariables,
        /// <summary>Post-stabilisation work. Runs in LateUpdate when the hub auto-ticks.</summary>
        PostUpdate
    }
}