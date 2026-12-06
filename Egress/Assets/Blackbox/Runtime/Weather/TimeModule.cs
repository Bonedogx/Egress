using System;
using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    public enum DayPhase { Night, Dawn, Day, Dusk }

    /// <summary>
    /// The world clock: time of day, day count, year progress and day phase. Advances in FrameReset
    /// (earliest in the frame, Order -100) so every other module sees this frame's time in every later phase.
    /// </summary>
    /// <remarks>
    /// Events fire at most once per kind per update, with the new value, even if a large step skipped
    /// several hours or days. Phases: Dawn = [sunrise, sunrise + twilight), Day until sunset,
    /// Dusk = [sunset, sunset + twilight), Night otherwise.
    /// </remarks>
    [AddComponentMenu("Blackbox/Weather/Modules/Time Module")]
    public class TimeModule : WeatherModule {
        #region Inspector
        [Title("Clock")]
        [SerializeField, Range(0f, 24f), Tooltip("Hour of day when the module starts.")]
        private float startHour = 8f;
        [SerializeField, Min(0)] private int startDay;
        [SerializeField, Min(1f), Tooltip("Real seconds for one full 24 hour day at time scale 1.")]
        private float dayLengthSeconds = 600f;
        [SerializeField, Min(0f)] private float timeScale = 1f;
        [SerializeField] private bool running = true;

        [Title("Calendar")]
        [SerializeField, Min(1)] private int daysPerYear = 360;

        [Title("Daylight")]
        [SerializeField, Range(0f, 12f)] private float sunriseHour = 6f;
        [SerializeField, Range(12f, 24f)] private float sunsetHour = 18f;
        [SerializeField, Range(0.1f, 4f), Tooltip("Length of dawn and of dusk, in hours.")]
        private float twilightHours = 1.5f;
        #endregion

        #region Private Fields
        private float _timeOfDay;
        private int _day;
        private int _lastHour;
        private DayPhase _lastPhase;
        private float _hoursAdvanced;
        private float _pendingHours;
        private int _advancedFrame = -1;
        #endregion

        #region Public State
        public override int Order => -100;

        /// <summary>Hours since midnight, in [0, 24).</summary>
        public float TimeOfDay => _timeOfDay;
        public int Hour => (int)_timeOfDay;
        public int Minute => (int)((_timeOfDay - Hour) * 60f);
        /// <summary>Time of day as 0-1 (0 = midnight, 0.5 = noon).</summary>
        public float NormalizedTimeOfDay => _timeOfDay / 24f;

        /// <summary>Hours since day 0 midnight. Use for "has N hours passed" timers.</summary>
        public double TotalHours => _day * 24.0 + _timeOfDay;

        /// <summary>
        /// Hours the running clock moved this frame (plus any AdvanceHours calls since the last frame).
        /// SetTime / SetDay jumps are not counted. Valid in every phase after FrameReset; 0 if this module
        /// did not run this frame. Use it to scale gradual processes such as drying or melting.
        /// </summary>
        public float HoursAdvanced => Hub != null && _advancedFrame == Hub.FrameIndex ? _hoursAdvanced : 0f;

        /// <summary>Days elapsed since day 0.</summary>
        public int Day => _day;
        public int DaysPerYear => daysPerYear;
        public int DayOfYear => Mod(_day, daysPerYear);
        public int Year => (int)Math.Floor(_day / (double)daysPerYear);
        /// <summary>Position in the year as 0-1, including the fraction of the current day.</summary>
        public float YearProgress => (DayOfYear + NormalizedTimeOfDay) / daysPerYear;

        public DayPhase Phase => _lastPhase;
        public float SunriseHour => sunriseHour;
        public float SunsetHour => sunsetHour;

        public bool IsRunning { get => running; set => running = value; }
        public float TimeScale { get => timeScale; set => timeScale = Mathf.Max(0f, value); }
        public float DayLengthSeconds { get => dayLengthSeconds; set => dayLengthSeconds = Mathf.Max(1f, value); }

        public event Action<int> HourChanged;
        public event Action<int> DayChanged;
        public event Action<DayPhase, DayPhase> PhaseChanged;
        #endregion

        #region Unity Lifecycle
        private void OnValidate() {
            twilightHours = Mathf.Clamp(twilightHours, 0.1f, 4f);
            sunsetHour = Mathf.Clamp(Mathf.Max(sunsetHour, sunriseHour + twilightHours + 0.1f), 12f, 24f - twilightHours);
        }
        #endregion

        #region WeatherModule
        protected override void OnAttached() {
            _timeOfDay = Mathf.Repeat(startHour, 24f);
            _day = startDay;
            _lastHour = Hour;
            _lastPhase = EvaluatePhase(_timeOfDay);
        }

        protected override void OnFrameReset(WeatherFrameContext context) {
            _advancedFrame = context.FrameIndex;
            _hoursAdvanced = _pendingHours;
            _pendingHours = 0f;

            if (!running || timeScale <= 0f || dayLengthSeconds <= 0f) return;

            float step = context.DeltaTime * timeScale * 24f / dayLengthSeconds;
            _hoursAdvanced += step;
            Apply(_day, _timeOfDay + step);
        }
        #endregion

        #region Public API
        /// <summary>Moves the clock by a number of hours (negative moves backwards) and raises events.</summary>
        public void AdvanceHours(float hours) {
            _pendingHours += Mathf.Max(0f, hours);
            Apply(_day, _timeOfDay + hours);
        }

        /// <summary>Jumps to an hour of the current day (wraps into [0, 24)).</summary>
        public void SetTime(float hour) => Apply(_day, Mathf.Repeat(hour, 24f));

        public void SetDay(int newDay) => Apply(newDay, _timeOfDay);

        public void SetDateTime(int newDay, float hour) => Apply(newDay, Mathf.Repeat(hour, 24f));
        #endregion

        #region Private API
        private void Apply(int baseDay, float rawHours) {
            int dayStep = Mathf.FloorToInt(rawHours / 24f);
            int newDay = baseDay + dayStep;
            float newTime = rawHours - dayStep * 24f;
            if (newTime >= 24f) newTime = 0f; // float rounding guard

            int previousDay = _day;
            _day = newDay;
            _timeOfDay = newTime;

            int hour = Hour;
            DayPhase phase = EvaluatePhase(newTime);
            DayPhase previousPhase = _lastPhase;
            bool hourChanged = hour != _lastHour;
            _lastHour = hour;
            _lastPhase = phase;

            if (_day != previousDay) DayChanged?.Invoke(_day);
            if (hourChanged) HourChanged?.Invoke(hour);
            if (phase != previousPhase) PhaseChanged?.Invoke(previousPhase, phase);
        }

        private DayPhase EvaluatePhase(float hour) {
            if (hour >= sunriseHour && hour < sunriseHour + twilightHours) return DayPhase.Dawn;
            if (hour >= sunriseHour + twilightHours && hour < sunsetHour) return DayPhase.Day;
            if (hour >= sunsetHour && hour < sunsetHour + twilightHours) return DayPhase.Dusk;
            return DayPhase.Night;
        }

        private static int Mod(int value, int modulus) => ((value % modulus) + modulus) % modulus;
        #endregion
    }
}