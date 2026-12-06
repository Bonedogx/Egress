namespace Blackbox.Runtime.Weather {
    /// <summary>Immutable per-frame data handed to every module in every phase.</summary>
    public readonly struct WeatherFrameContext {
        /// <summary>Seconds the weather simulation advances this frame.</summary>
        public readonly float DeltaTime;

        /// <summary>Hub-owned frame counter, starting at 1. Independent of Time.frameCount.</summary>
        public readonly int FrameIndex;

        public WeatherFrameContext(float deltaTime, int frameIndex) {
            DeltaTime = deltaTime;
            FrameIndex = frameIndex;
        }
    }
}