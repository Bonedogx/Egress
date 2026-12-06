using System;
using System.Collections.Generic;
using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    public readonly struct WeightedProfile {
        public readonly WeatherProfile Profile;
        public readonly float Weight;

        public WeightedProfile(WeatherProfile profile, float weight) {
            Profile = profile;
            Weight = weight;
        }
    }

    /// <summary>
    /// Decides which weather is active and how much of each profile is blended in. Switching weather
    /// cross-fades: the incoming profile rises and everything else falls proportionally, so the weights
    /// always total 1 and interrupting a transition never dips back to the default look. Optionally picks
    /// the next weather from a <see cref="WeatherSchedule"/> after a random number of game hours.
    /// </summary>
    [RequiresWeatherModule(typeof(TimeModule))]
    [AddComponentMenu("Blackbox/Weather/Modules/Weather Profile Module")]
    public class WeatherProfileModule : WeatherModule {
        private sealed class Entry {
            public WeatherProfile Profile;
            public float Start;
            public float Weight;
        }

        #region Inspector
        [Title("Weather")]
        [SerializeField, Tooltip("Weather at start. If empty and auto schedule is on, the first scheduled weather is used.")]
        private WeatherProfile initialProfile;
        [SerializeField, Tooltip("Shapes the cross-fade (0-1 in, 0-1 out).")]
        private AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField, Min(0f), Tooltip("Fade time in seconds when clearing weather to the default look.")]
        private float clearSeconds = 20f;

        [Title("Schedule")]
        [SerializeField] private bool autoSchedule = true;
        [SerializeField] private WeatherSchedule schedule;
        [SerializeField, Min(0.1f), Tooltip("Game hours manual weather lasts before the schedule resumes (when the profile is not in the schedule).")]
        private float defaultHoldHours = 6f;
        [SerializeField, Tooltip("0 = random seed each run.")]
        private int seed;
        #endregion

        #region Private Fields
        private readonly List<Entry> entries = new();
        private readonly List<WeightedProfile> activeView = new();
        private readonly List<WeightedProfile> effectiveView = new();
        private TimeModule time;
        private System.Random rng;
        private WeatherProfile target;
        private bool begun;
        private float elapsed;
        private float duration;
        private double nextChangeHours;
        #endregion

        #region Public State
        public override int Order => -50;

        /// <summary>The weather being faded towards (or fully active). Null means the default look.</summary>
        public WeatherProfile CurrentProfile => target;
        public bool IsTransitioning { get; private set; }

        public float TransitionProgress =>
            !IsTransitioning ? 1f : duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);

        /// <summary>Profiles with a non-zero weight right now. Rebuilt every frame; do not hold on to it.</summary>
        public IReadOnlyList<WeightedProfile> ActiveProfiles => activeView;

        /// <summary>
        /// What the player is really under: the active profiles after local filters (biomes) have remapped
        /// them. This is what feeds the variable store and the FX module. Rebuilt every frame.
        /// </summary>
        public IReadOnlyList<WeightedProfile> EffectiveProfiles => effectiveView;

        /// <summary>Game hour (TimeModule.TotalHours) at which the schedule will pick the next weather.</summary>
        public double NextChangeHours => nextChangeHours;

        /// <summary>Raised when a transition starts, with (previous target, new target).</summary>
        public event Action<WeatherProfile, WeatherProfile> WeatherChanged;
        public event Action<WeatherProfile> TransitionCompleted;
        #endregion

        #region WeatherModule
        protected override void OnAttached() {
            time = Hub.GetModule<TimeModule>();
            rng = new System.Random(seed != 0 ? seed : System.Environment.TickCount);

            if (initialProfile) {
                Begin(initialProfile, 0f);
                nextChangeHours = time.TotalHours + HoldHours(initialProfile);
            } else if (autoSchedule) {
                PickNext(true);
            }

            RebuildView();
        }

        protected override void OnDetached() {
            entries.Clear();
            activeView.Clear();
            effectiveView.Clear();
            time = null;
            target = null;
            begun = false;
            IsTransitioning = false;
            elapsed = 0f;
            duration = 0f;
        }

        protected override void OnUpdateWeatherWeights(WeatherFrameContext context) {
            Step(context.DeltaTime);

            if (autoSchedule && schedule != null && time.TotalHours >= nextChangeHours) PickNext(false);

            RebuildView();
            BuildEffectiveView();
            for (int i = 0; i < effectiveView.Count; i++)
                effectiveView[i].Profile.ContributeTo(Hub.Variables, effectiveView[i].Weight);
        }
        #endregion

        #region Public API
        /// <summary>
        /// Cross-fades to a profile. Pass a negative duration to use the profile's own transition time, or 0
        /// to snap. Holds the weather for a schedule-rolled number of hours before the scheduler moves on.
        /// </summary>
        public void SetWeather(WeatherProfile profile, float transitionSeconds = -1f) {
            if (Hub == null) return;
            Begin(profile, transitionSeconds);
            nextChangeHours = time.TotalHours + HoldHours(profile);
        }

        /// <summary>Fades everything out so the channel defaults show.</summary>
        public void ClearWeather(float transitionSeconds = -1f) => SetWeather(null, transitionSeconds);

        public float GetWeight(WeatherProfile profile) {
            foreach (Entry entry in entries)
                if (entry.Profile == profile) return entry.Weight;
            return 0f;
        }
        #endregion

        #region Private API
        private void Begin(WeatherProfile profile, float transitionSeconds) {
            if (begun && profile == target) return;

            WeatherProfile previous = target;
            begun = true;
            target = profile;

            foreach (Entry entry in entries) entry.Start = entry.Weight;
            if (profile != null && !HasEntry(profile)) entries.Add(new Entry { Profile = profile });

            duration = transitionSeconds >= 0f ? transitionSeconds : profile != null ? profile.TransitionSeconds : clearSeconds;
            elapsed = 0f;
            IsTransitioning = true;

            WeatherChanged?.Invoke(previous, profile);
            if (duration <= 0f) ApplyProgress(1f);
        }

        private void Step(float deltaTime) {
            if (!IsTransitioning) return;
            elapsed += deltaTime;
            ApplyProgress(duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration));
        }

        // Incoming = lerp(start, 1, t); everything else = start * (1 - t). Total stays at 1.
        private void ApplyProgress(float t) {
            float eased = t >= 1f ? 1f : Mathf.Clamp01(transitionCurve.Evaluate(t));
            foreach (Entry entry in entries)
                entry.Weight = entry.Profile == target ? Mathf.Lerp(entry.Start, 1f, eased) : entry.Start * (1f - eased);

            if (t < 1f) return;

            entries.RemoveAll(e => e.Profile != target);
            IsTransitioning = false;
            TransitionCompleted?.Invoke(target);
        }

        private void PickNext(bool instant) {
            if (schedule == null || !schedule.TryPick(rng, target, out WeatherScheduleEntry entry)) {
                nextChangeHours = time.TotalHours + defaultHoldHours;
                return;
            }

            Begin(entry.Profile, instant ? 0f : -1f);
            nextChangeHours = time.TotalHours + schedule.RollHours(entry, rng);
        }

        private float HoldHours(WeatherProfile profile) =>
            profile != null && schedule != null && schedule.TryGetEntry(profile, out WeatherScheduleEntry entry)
                ? schedule.RollHours(entry, rng)
                : defaultHoldHours;

        private bool HasEntry(WeatherProfile profile) {
            foreach (Entry entry in entries)
                if (entry.Profile == profile) return true;
            return false;
        }

        private void BuildEffectiveView() {
            if (Hub.TryGetModule(out IWeatherProfileFilter filter)) {
                filter.Filter(activeView, effectiveView);
                return;
            }

            effectiveView.Clear();
            effectiveView.AddRange(activeView);
        }

        private void RebuildView() {
            activeView.Clear();
            foreach (Entry entry in entries)
                if (entry.Weight > 0f && entry.Profile != null) activeView.Add(new WeightedProfile(entry.Profile, entry.Weight));
        }
        #endregion
    }
}