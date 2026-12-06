using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// Wind direction and speed. Base speed and gustiness come from the blended weather channels; this
    /// module adds a slowly wandering direction and noise-driven gusts, then pushes the result to an
    /// optional WindZone and to the shader global _BBWindParams = (dirX, dirZ, speed, gust 0-1).
    /// </summary>
    [AddComponentMenu("Blackbox/Weather/Modules/Wind Module")]
    public class WindModule : WeatherModule {
        #region Inspector
        [Title("Direction")]
        [SerializeField, Range(0f, 360f), Tooltip("Yaw the wind blows towards (0 = +Z, 90 = +X).")]
        private float directionYaw = 45f;
        [SerializeField, Range(0f, 90f), Tooltip("Max degrees the direction slowly drifts either way.")]
        private float wanderDegrees = 25f;
        [SerializeField, Min(0f)] private float wanderSpeed = 0.05f;

        [Title("Gusts")]
        [SerializeField, Min(0.01f), Tooltip("How fast gusts come and go.")]
        private float gustFrequency = 0.3f;
        [SerializeField, Range(0f, 2f), Tooltip("Speed swing as a fraction of base speed at gustiness 1.")]
        private float gustStrength = 0.8f;
        [SerializeField, Range(0f, 90f), Tooltip("Extra direction jitter in degrees at gustiness 1.")]
        private float directionJitterDegrees = 20f;
        [SerializeField, Tooltip("0 = fixed pattern from seed 0; change for a different noise pattern.")]
        private int seed;

        [Title("Targets")]
        [SerializeField] private WindZone windZone;
        [SerializeField, Min(0f), Tooltip("WindZone main strength per m/s of wind speed.")]
        private float windZoneStrengthPerMs = 0.1f;
        [SerializeField] private bool setShaderGlobals = true;
        #endregion

        #region Private Fields
        private static readonly int WindParamsId = Shader.PropertyToID("_BBWindParams");
        private float windTime;
        private float noiseOffset;
        #endregion

        #region Public State
        /// <summary>Speed before gusts, in m/s.</summary>
        public float BaseSpeed { get; private set; }
        /// <summary>Speed including gusts, in m/s.</summary>
        public float Speed { get; private set; }
        /// <summary>Where the gust noise currently sits, 0-1.</summary>
        public float GustFactor { get; private set; }
        /// <summary>Unit vector the wind blows towards, in the XZ plane.</summary>
        public Vector3 Direction { get; private set; } = Vector3.forward;
        public Vector3 Velocity => Direction * Speed;
        #endregion

        #region WeatherModule
        protected override void OnAttached() {
            noiseOffset = new System.Random(seed).Next(0, 1000);
        }

        protected override void OnPropagateVariables(WeatherFrameContext context) {
            windTime += context.DeltaTime;

            WeatherVariableStore variables = Hub.Variables;
            float biomeMultiplier = Hub.TryGetModule(out BiomeModule biomes) ? biomes.Modifiers.WindSpeedMultiplier : 1f;
            BaseSpeed = variables.Get(WeatherChannels.WindSpeed) * biomeMultiplier;
            float gustiness = Mathf.Clamp01(variables.Get(WeatherChannels.WindGustiness));

            GustFactor = Noise(windTime * gustFrequency, noiseOffset);
            float signedGust = GustFactor * 2f - 1f;
            Speed = Mathf.Max(0f, BaseSpeed * (1f + gustiness * gustStrength * signedGust));

            float wander = (Noise(windTime * wanderSpeed, noiseOffset + 17.3f) * 2f - 1f) * wanderDegrees;
            float jitter = (Noise(windTime * gustFrequency * 1.7f, noiseOffset + 41.9f) * 2f - 1f)
                           * directionJitterDegrees * gustiness;
            float yaw = directionYaw + wander + jitter;
            Direction = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

            Push(yaw, gustiness);
        }
        #endregion

        #region Public API
        public void SetDirection(float yawDegrees) => directionYaw = Mathf.Repeat(yawDegrees, 360f);
        #endregion

        #region Private API
        private static float Noise(float x, float y) => Mathf.Clamp01(Mathf.PerlinNoise(x, y));

        private void Push(float yaw, float gustiness) {
            if (windZone) {
                windZone.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                windZone.windMain = Speed * windZoneStrengthPerMs;
                windZone.windTurbulence = gustiness;
            }

            if (setShaderGlobals) Shader.SetGlobalVector(WindParamsId, new Vector4(Direction.x, Direction.z, Speed, GustFactor));
        }
        #endregion
    }
}