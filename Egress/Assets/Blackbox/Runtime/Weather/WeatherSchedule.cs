using System;
using System.Collections.Generic;
using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    [Serializable]
    public class WeatherScheduleEntry {
        public WeatherProfile Profile;
        [Min(0f), Tooltip("Relative chance of being picked next.")]
        public float SelectionWeight = 1f;
        [Min(0.1f), Tooltip("Shortest time this weather lasts, in game hours.")]
        public float MinHours = 2f;
        [Min(0.1f), Tooltip("Longest time this weather lasts, in game hours.")]
        public float MaxHours = 8f;
    }

    /// <summary>
    /// A weighted pool of weather the WeatherProfileModule picks from over time. Kept as an asset so
    /// biomes (M5) can swap in their own schedule.
    /// </summary>
    [CreateAssetMenu(fileName = "WeatherSchedule", menuName = "Blackbox/Weather/Weather Schedule")]
    public class WeatherSchedule : ScriptableObject {
        [Title("Schedule")]
        [SerializeField] private List<WeatherScheduleEntry> entries = new();

        public IReadOnlyList<WeatherScheduleEntry> Entries => entries;

        private void OnValidate() {
            foreach (WeatherScheduleEntry entry in entries) {
                if (entry != null && entry.MaxHours < entry.MinHours) entry.MaxHours = entry.MinHours;
            }
        }

        public bool TryGetEntry(WeatherProfile profile, out WeatherScheduleEntry entry) {
            foreach (WeatherScheduleEntry candidate in entries) {
                if (candidate == null || candidate.Profile != profile) continue;
                entry = candidate;
                return true;
            }

            entry = null;
            return false;
        }

        /// <summary>
        /// Weighted random pick. <paramref name="exclude"/> (usually the current weather) is skipped unless
        /// it is the only option, so the weather always changes when it can.
        /// </summary>
        public bool TryPick(System.Random rng, WeatherProfile exclude, out WeatherScheduleEntry picked) {
            picked = null;
            float total = TotalWeight(exclude);
            if (total <= 0f) {
                exclude = null;
                total = TotalWeight(null);
                if (total <= 0f) return false;
            }

            float roll = (float)rng.NextDouble() * total;
            WeatherScheduleEntry last = null;
            foreach (WeatherScheduleEntry entry in entries) {
                if (!IsPickable(entry, exclude)) continue;
                last = entry;
                roll -= entry.SelectionWeight;
                if (roll > 0f) continue;
                picked = entry;
                return true;
            }

            picked = last; // float rounding fallback
            return picked != null;
        }

        public float RollHours(WeatherScheduleEntry entry, System.Random rng) =>
            Mathf.Lerp(entry.MinHours, Mathf.Max(entry.MinHours, entry.MaxHours), (float)rng.NextDouble());

        private float TotalWeight(WeatherProfile exclude) {
            float total = 0f;
            foreach (WeatherScheduleEntry entry in entries)
                if (IsPickable(entry, exclude)) total += entry.SelectionWeight;
            return total;
        }

        private static bool IsPickable(WeatherScheduleEntry entry, WeatherProfile exclude) =>
            entry != null && entry.Profile != null && entry.SelectionWeight > 0f && entry.Profile != exclude;
    }
}