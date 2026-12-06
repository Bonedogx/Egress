using System.Collections.Generic;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// A module that changes which weather profiles apply at the player's location (for example biomes
    /// swapping rain for clear sky). WeatherProfileModule runs its active profiles through the first
    /// registered filter every frame.
    /// </summary>
    public interface IWeatherProfileFilter {
        /// <summary>Fills <paramref name="output"/> (cleared first) with the profiles that actually apply.</summary>
        void Filter(IReadOnlyList<WeightedProfile> input, List<WeightedProfile> output);
    }
}