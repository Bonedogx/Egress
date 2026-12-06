using System;
using System.Collections.Generic;
using Blackbox.Core.Attributes;
using Blackbox.Core.Logger;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// The visible atmosphere: sun and moon position and light, sky colours, clouds, ambient light and fog.
    /// Reads time of day and the blended weather channels, then pushes results to scene lights,
    /// RenderSettings and a skybox material. Runs in PropagateVariables at Order 10, after climate and
    /// wind, so it can use their results.
    /// </summary>
    /// <remarks>
    /// Sky modes: Procedural drives the Blackbox/Weather/StylizedSky shader; MaterialBindings drives any
    /// skybox material you assign via the binding list (plus presets for Unity's built-in skyboxes). The
    /// module always works on a runtime copy, never your material asset. Ambient uses Trilight mode so
    /// no GI update is needed. Written for URP.
    /// </remarks>
    [RequiresWeatherModule(typeof(TimeModule))]
    [AddComponentMenu("Blackbox/Weather/Modules/Atmosphere Module")]
    public class AtmosphereModule : WeatherModule {
        private const string ProceduralShaderName = "Blackbox/Weather/StylizedSky";

        #region Shader Property IDs
        private static readonly int TopColorId = Shader.PropertyToID("_TopColor");
        private static readonly int HorizonColorId = Shader.PropertyToID("_HorizonColor");
        private static readonly int BottomColorId = Shader.PropertyToID("_BottomColor");
        private static readonly int SunDirectionId = Shader.PropertyToID("_SunDirection");
        private static readonly int SunColorId = Shader.PropertyToID("_SunColor");
        private static readonly int MoonDirectionId = Shader.PropertyToID("_MoonDirection");
        private static readonly int MoonColorId = Shader.PropertyToID("_MoonColor");
        private static readonly int CloudColorId = Shader.PropertyToID("_CloudColor");
        private static readonly int CloudShadeColorId = Shader.PropertyToID("_CloudShadeColor");
        private static readonly int CloudCoverageId = Shader.PropertyToID("_CloudCoverage");
        private static readonly int CloudOffsetId = Shader.PropertyToID("_CloudOffset");
        private static readonly int StarsIntensityId = Shader.PropertyToID("_StarsIntensity");
        #endregion

        #region Inspector
        [Title("Sun And Moon")]
        [SerializeField] private Light sunLight;
        [SerializeField] private Light moonLight;
        [SerializeField, Range(0f, 360f), Tooltip("Rotates the sun's path around the vertical axis. 0 = the sun rises towards +X.")]
        private float sunYaw;
        [SerializeField, Range(-60f, 60f), Tooltip("Tilts the sun's path. Positive leans the noon sun towards +Z.")]
        private float orbitTilt = 20f;
        [SerializeField, Min(0f)] private float sunIntensity = 1.2f;
        [SerializeField, Tooltip("Sun light colour by elevation: left = horizon, right = overhead.")]
        private Gradient sunColorByElevation = MakeGradient(
            (0f, new Color(1f, 0.5f, 0.22f)), (0.25f, new Color(1f, 0.82f, 0.6f)), (1f, new Color(1f, 0.97f, 0.9f)));
        [SerializeField, Min(0f)] private float moonIntensity = 0.12f;
        [SerializeField] private Color moonColor = new Color(0.6f, 0.7f, 1f);
        [SerializeField, Range(-0.5f, 0.5f), Tooltip("Sun elevation (-1..1) where daylight starts to fade in.")]
        private float daylightFadeStart = -0.1f;
        [SerializeField, Range(-0.5f, 0.5f), Tooltip("Sun elevation where daylight is full.")]
        private float daylightFadeEnd = 0.2f;
        [SerializeField, Range(0f, 1f), Tooltip("How much full cloud cover dims direct sunlight.")]
        private float cloudSunDimming = 0.6f;

        [Title("Sky")]
        [SerializeField] private SkyMode skyMode = SkyMode.Procedural;
        [SerializeField, Tooltip("Procedural: optional material using the StylizedSky shader (style settings live on it). Bindings: the skybox material to drive.")]
        private Material skyMaterial;
        [SerializeField, Tooltip("Sky colours by sun elevation: left = sun straight down, middle = horizon, right = overhead.")]
        private Gradient skyTopByElevation = MakeGradient(
            (0f, new Color(0.01f, 0.02f, 0.07f)), (0.42f, new Color(0.08f, 0.1f, 0.26f)), (0.5f, new Color(0.28f, 0.33f, 0.6f)),
            (0.65f, new Color(0.22f, 0.5f, 0.88f)), (1f, new Color(0.2f, 0.5f, 0.95f)));
        [SerializeField] private Gradient skyHorizonByElevation = MakeGradient(
            (0f, new Color(0.04f, 0.05f, 0.12f)), (0.46f, new Color(0.25f, 0.18f, 0.35f)), (0.5f, new Color(0.95f, 0.55f, 0.4f)),
            (0.58f, new Color(0.7f, 0.8f, 0.9f)), (1f, new Color(0.65f, 0.82f, 0.98f)));
        [SerializeField] private Gradient skyBottomByElevation = MakeGradient(
            (0f, new Color(0.02f, 0.02f, 0.05f)), (0.5f, new Color(0.25f, 0.2f, 0.2f)), (1f, new Color(0.35f, 0.4f, 0.45f)));
        [SerializeField] private Color cloudDayColor = Color.white;
        [SerializeField] private Color cloudNightColor = new Color(0.12f, 0.13f, 0.22f);
        [SerializeField, Min(0f), Tooltip("Cloud drift without wind.")] private float cloudScrollSpeed = 0.01f;
        [SerializeField, Min(0f), Tooltip("Extra cloud drift per m/s of wind.")] private float windScrollScale = 0.003f;
        [SerializeField, Range(0f, 2f)] private float starsIntensity = 1f;
        [SerializeField, Range(0f, 1f), Tooltip("How grey the sky turns under full cloud cover.")] private float overcastDesaturation = 0.7f;
        [SerializeField, Range(0f, 1f), Tooltip("How much darker the sky and clouds get under full cloud cover.")] private float overcastDarkening = 0.4f;

        [Title("Material Bindings (MaterialBindings mode)")]
        [SerializeField] private SkyMaterialPreset preset = SkyMaterialPreset.None;
        [SerializeField] private List<SkyMaterialBinding> bindings = new();
        [SerializeField, Min(0f)] private float nightExposure = 0.08f;
        [SerializeField, Min(0f)] private float dayExposure = 1.15f;

        [Title("Ambient")]
        [SerializeField, Min(0f)] private float ambientDayMultiplier = 1f;
        [SerializeField, Min(0f)] private float ambientNightMultiplier = 0.25f;

        [Title("Fog")]
        [SerializeField] private bool manageFog = true;
        [SerializeField, Min(0f), Tooltip("Fog density with no fog in the weather.")] private float baseFogDensity;
        [SerializeField, Min(0f), Tooltip("Fog density at FogDensity channel = 1 (exponential squared).")] private float maxFogDensity = 0.04f;
        [SerializeField, Range(0f, 1f)] private float nightFogBrightness = 0.15f;
        [SerializeField, Range(0f, 1f), Tooltip("Blend of fog colour towards the sky's horizon colour.")] private float fogFollowsSky = 0.5f;
        #endregion

        #region Private Fields
        private TimeModule time;
        private Material originalSkybox;
        private Material skyInstance;
        private readonly List<SkyMaterialBinding> activeBindings = new();
        private int[] bindingIds = Array.Empty<int>();
        private bool[] bindingValid = Array.Empty<bool>();
        private float exposure;
        private float sunIntensityNow;
        private float cloudCoverageNow;
        private Color cloudColorNow;
        private Color cloudShadeNow;
        private Color fogColorNow;
        #endregion

        #region Public State
        public override int Order => 10;

        /// <summary>Unit vector towards the sun / moon.</summary>
        public Vector3 SunDirection { get; private set; } = Vector3.up;
        public Vector3 MoonDirection { get; private set; } = Vector3.down;
        /// <summary>Sun height, -1 (straight down) to 1 (overhead).</summary>
        public float SunElevation { get; private set; }
        /// <summary>0 at night, 1 in full daylight, with soft dawn and dusk.</summary>
        public float DaylightFactor { get; private set; }
        public float MoonVisibility { get; private set; }
        /// <summary>0-1 measure of how overcast the sky is.</summary>
        public float Overcast { get; private set; }
        public Color SunColor { get; private set; } = Color.white;
        public Color SkyTop { get; private set; }
        public Color SkyHorizon { get; private set; }
        public Color SkyBottom { get; private set; }
        public Vector2 CloudOffset { get; private set; }
        public SkyMode Mode => skyMode;
        #endregion

        #region Unity Lifecycle
        private void OnValidate() {
            if (daylightFadeEnd < daylightFadeStart + 0.05f) daylightFadeEnd = daylightFadeStart + 0.05f;
        }
        #endregion

        #region WeatherModule
        protected override void OnAttached() {
            time = Hub.GetModule<TimeModule>();
            originalSkybox = RenderSettings.skybox;
            if (sunLight) RenderSettings.sun = sunLight;
            RebuildSky();
        }

        protected override void OnDetached() {
            DestroySky();
            if (skyMode != SkyMode.Off) RenderSettings.skybox = originalSkybox;
            time = null;
        }

        protected override void OnPropagateVariables(WeatherFrameContext context) {
            WeatherVariableStore variables = Hub.Variables;
            cloudCoverageNow = Mathf.Clamp01(variables.Get(WeatherChannels.CloudCoverage));
            BiomeModifiers biome = Hub.TryGetModule(out BiomeModule biomes) ? biomes.Modifiers : BiomeModifiers.Identity;
            Color tint = MultiplyRgb(variables.Get(WeatherChannels.SkyTint), biome.SkyTint);
            float sunMultiplier = Mathf.Max(0f, variables.Get(WeatherChannels.SunIntensity)) * biome.SunIntensityMultiplier;

            UpdateSun();
            Overcast = Smooth01(Mathf.InverseLerp(0.4f, 1f, cloudCoverageNow));
            UpdateSkyColors(tint);
            UpdateLights(sunMultiplier);
            UpdateClouds(context.DeltaTime);
            ApplyFog(variables, biome);
            ApplyAmbient();
            ApplySky();
        }
        #endregion

#if UNITY_EDITOR
        private void OnDrawGizmosSelected() {
            if (Hub == null) return;

            Vector3 origin = transform.position;
            Gizmos.color = new Color(1f, 0.85f, 0.2f);
            Gizmos.DrawLine(origin, origin + SunDirection * 6f);
            Gizmos.DrawWireSphere(origin + SunDirection * 6f, 0.4f);

            Gizmos.color = new Color(0.6f, 0.7f, 1f);
            Gizmos.DrawLine(origin, origin + MoonDirection * 6f);
            Gizmos.DrawWireSphere(origin + MoonDirection * 6f, 0.3f);
        }
#endif

        #region Public API
        public void SetSkyMode(SkyMode mode) {
            if (skyMode == mode) return;
            skyMode = mode;
            if (Hub != null) RebuildSky();
        }

        /// <summary>Swaps the sky material (a copy is used) and rebuilds the bindings.</summary>
        public void SetSkyMaterial(Material material) {
            skyMaterial = material;
            if (Hub != null) RebuildSky();
        }

        /// <summary>Re-reads the binding list and preset after editing them from code.</summary>
        public void RefreshBindings() {
            if (skyInstance != null) BuildBindings();
        }
        #endregion

        #region Sun, Lights, Colours
        private void UpdateSun() {
            float angle = SunPath.AngleDegrees(time.TimeOfDay, time.SunriseHour, time.SunsetHour);
            SunDirection = SunPath.ToSun(angle, sunYaw, orbitTilt);
            MoonDirection = -SunDirection;
            SunElevation = SunDirection.y;

            DaylightFactor = Smooth01(Mathf.InverseLerp(daylightFadeStart, daylightFadeEnd, SunElevation));
            MoonVisibility = Smooth01(Mathf.InverseLerp(-0.05f, 0.2f, MoonDirection.y)) * (1f - DaylightFactor);
            SunColor = sunColorByElevation.Evaluate(Mathf.Clamp01(SunElevation));
        }

        private void UpdateSkyColors(Color tint) {
            float t = SunElevation * 0.5f + 0.5f;
            SkyTop = Shade(skyTopByElevation.Evaluate(t), tint);
            SkyHorizon = Shade(skyHorizonByElevation.Evaluate(t), tint);
            SkyBottom = Shade(skyBottomByElevation.Evaluate(t), tint);

            Color cloud = Color.Lerp(cloudNightColor, cloudDayColor, DaylightFactor);
            float warm = (1f - Mathf.Clamp01(SunElevation * 3f)) * DaylightFactor; // low sun warms the clouds
            cloud = Color.Lerp(cloud, cloud * SunColor, warm);
            cloud *= 1f - overcastDarkening * Overcast * 0.8f;
            cloud.a = 1f;
            cloudColorNow = cloud;

            Color shade = Color.Lerp(cloud * 0.6f, SkyTop, 0.25f);
            shade.a = 1f;
            cloudShadeNow = shade;

            exposure = Mathf.Lerp(nightExposure, dayExposure, DaylightFactor) * (1f - overcastDarkening * Overcast * 0.6f);
        }

        private Color Shade(Color color, Color tint) {
            color.r *= tint.r;
            color.g *= tint.g;
            color.b *= tint.b;

            float gray = color.grayscale;
            Color grey = new Color(gray, gray, gray, 1f);
            Color result = Color.Lerp(color, grey, Overcast * overcastDesaturation) * (1f - overcastDarkening * Overcast);
            result.a = 1f;
            return result;
        }

        private void UpdateLights(float sunMultiplier) {
            sunIntensityNow = sunIntensity * sunMultiplier * DaylightFactor * Mathf.Lerp(1f, 1f - cloudSunDimming, cloudCoverageNow);

            if (sunLight) {
                sunLight.intensity = sunIntensityNow;
                sunLight.color = SunColor;
                sunLight.transform.rotation = LookAlong(-SunDirection);
                sunLight.enabled = sunIntensityNow > 0.001f;
            }

            if (moonLight) {
                float intensity = moonIntensity * MoonVisibility * (1f - cloudCoverageNow * 0.5f);
                moonLight.intensity = intensity;
                moonLight.color = moonColor;
                moonLight.transform.rotation = LookAlong(-MoonDirection);
                moonLight.enabled = intensity > 0.001f;
            }
        }

        private void UpdateClouds(float deltaTime) {
            var drift = new Vector2(cloudScrollSpeed, 0f);
            if (Hub.TryGetModule(out WindModule wind))
                drift += new Vector2(wind.Direction.x, wind.Direction.z) * (wind.Speed * windScrollScale);

            CloudOffset += drift * deltaTime;
        }
        #endregion

        #region Ambient And Fog
        private void ApplyAmbient() {
            float multiplier = Mathf.Lerp(ambientNightMultiplier, ambientDayMultiplier, DaylightFactor);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = SkyTop * multiplier;
            RenderSettings.ambientEquatorColor = SkyHorizon * multiplier;
            RenderSettings.ambientGroundColor = SkyBottom * multiplier;
        }

        private void ApplyFog(WeatherVariableStore variables, BiomeModifiers biome) {
            Color channelColor = MultiplyRgb(variables.Get(WeatherChannels.FogColor), biome.FogTint)
                                 * Mathf.Lerp(nightFogBrightness, 1f, DaylightFactor);
            fogColorNow = Color.Lerp(channelColor, SkyHorizon, fogFollowsSky);
            fogColorNow.a = 1f;

            if (!manageFog) return;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColorNow;
            RenderSettings.fogDensity = baseFogDensity
                                        + Mathf.Clamp01(variables.Get(WeatherChannels.FogDensity) + biome.FogDensityOffset) * maxFogDensity;
        }
        #endregion

        #region Sky Material
        private void RebuildSky() {
            DestroySky();

            if (skyMode == SkyMode.Off) return;

            if (skyMaterial != null) {
                skyInstance = new Material(skyMaterial) { name = skyMaterial.name + " (Weather)" };
            } else if (skyMode == SkyMode.Procedural) {
                Shader shader = Shader.Find(ProceduralShaderName);
                if (shader == null) {
                    CustomLogger.LogError(true,
                        $"AtmosphereModule: shader '{ProceduralShaderName}' not found. Assign a material using it, or add the shader to Always Included Shaders.");
                    return;
                }

                skyInstance = new Material(shader) { name = "Stylized Sky (Weather)" };
            } else {
                CustomLogger.LogError(true, "AtmosphereModule: MaterialBindings mode needs a Sky Material.");
                return;
            }

            if (!Application.isPlaying) skyInstance.hideFlags = HideFlags.HideAndDontSave; // editor preview copy
            RenderSettings.skybox = skyInstance;
            if (skyMode == SkyMode.MaterialBindings) BuildBindings();
        }

        private void DestroySky() {
            if (skyInstance == null) return;
            if (RenderSettings.skybox == skyInstance) RenderSettings.skybox = originalSkybox;

            if (Application.isPlaying) Object.Destroy(skyInstance);
            else Object.DestroyImmediate(skyInstance);
            skyInstance = null;
        }

        private void BuildBindings() {
            activeBindings.Clear();
            switch (preset) {
                case SkyMaterialPreset.UnityProceduralSkybox:
                    activeBindings.Add(new SkyMaterialBinding("_SkyTint", SkyBindingSource.SkyTint, 0.5f));
                    activeBindings.Add(new SkyMaterialBinding("_Exposure", SkyBindingSource.Exposure));
                    break;
                case SkyMaterialPreset.UnityCubemap:
                    activeBindings.Add(new SkyMaterialBinding("_Tint", SkyBindingSource.SkyTint, 0.5f));
                    activeBindings.Add(new SkyMaterialBinding("_Exposure", SkyBindingSource.Exposure));
                    break;
            }

            activeBindings.AddRange(bindings);

            bindingIds = new int[activeBindings.Count];
            bindingValid = new bool[activeBindings.Count];
            for (int i = 0; i < activeBindings.Count; i++) {
                string property = activeBindings[i].Property;
                if (string.IsNullOrEmpty(property)) continue;

                bindingIds[i] = Shader.PropertyToID(property);
                bindingValid[i] = skyInstance.HasProperty(bindingIds[i]);
                if (!bindingValid[i])
                    CustomLogger.LogWarning(true, $"AtmosphereModule: sky material '{skyInstance.name}' has no property '{property}'; binding skipped.");
            }
        }

        private void ApplySky() {
            if (skyInstance == null) return;

            if (skyMode == SkyMode.Procedural) {
                skyInstance.SetColor(TopColorId, SkyTop);
                skyInstance.SetColor(HorizonColorId, SkyHorizon);
                skyInstance.SetColor(BottomColorId, SkyBottom);

                skyInstance.SetVector(SunDirectionId, SunDirection);
                Color sun = SunColor;
                sun.a = DaylightFactor;
                skyInstance.SetColor(SunColorId, sun);

                skyInstance.SetVector(MoonDirectionId, MoonDirection);
                Color moon = moonColor;
                moon.a = MoonVisibility;
                skyInstance.SetColor(MoonColorId, moon);

                skyInstance.SetColor(CloudColorId, cloudColorNow);
                skyInstance.SetColor(CloudShadeColorId, cloudShadeNow);
                skyInstance.SetFloat(CloudCoverageId, cloudCoverageNow);
                skyInstance.SetVector(CloudOffsetId, new Vector4(CloudOffset.x, CloudOffset.y, 0f, 0f));
                skyInstance.SetFloat(StarsIntensityId, StarsIntensityNow());
            } else if (skyMode == SkyMode.MaterialBindings) {
                ApplyBindings();
            }
        }

        private void ApplyBindings() {
            for (int i = 0; i < activeBindings.Count; i++) {
                if (!bindingValid[i]) continue;

                SkyMaterialBinding binding = activeBindings[i];
                int id = bindingIds[i];
                switch (SkyBindingSources.KindOf(binding.Source)) {
                    case SkyBindingKind.Float:
                        skyInstance.SetFloat(id, FloatOf(binding.Source) * binding.Multiplier);
                        break;
                    case SkyBindingKind.Color:
                        Color color = ColorOf(binding.Source);
                        color.r *= binding.Multiplier;
                        color.g *= binding.Multiplier;
                        color.b *= binding.Multiplier;
                        skyInstance.SetColor(id, color);
                        break;
                    default:
                        skyInstance.SetVector(id, VectorOf(binding.Source));
                        break;
                }
            }
        }

        private float StarsIntensityNow() => starsIntensity * (1f - DaylightFactor) * (1f - Overcast);

        private float FloatOf(SkyBindingSource source) {
            switch (source) {
                case SkyBindingSource.DaylightFactor: return DaylightFactor;
                case SkyBindingSource.Exposure: return exposure;
                case SkyBindingSource.SunElevation: return SunElevation;
                case SkyBindingSource.SunIntensity: return sunIntensityNow;
                case SkyBindingSource.CloudCoverage: return cloudCoverageNow;
                case SkyBindingSource.Overcast: return Overcast;
                case SkyBindingSource.StarsIntensity: return StarsIntensityNow();
                case SkyBindingSource.MoonVisibility: return MoonVisibility;
                default: return 0f;
            }
        }

        private Color ColorOf(SkyBindingSource source) {
            switch (source) {
                case SkyBindingSource.SkyTint: return Hub.Variables.Get(WeatherChannels.SkyTint);
                case SkyBindingSource.SkyTop: return SkyTop;
                case SkyBindingSource.SkyHorizon: return SkyHorizon;
                case SkyBindingSource.SkyBottom: return SkyBottom;
                case SkyBindingSource.SunColor: return SunColor;
                case SkyBindingSource.CloudColor: return cloudColorNow;
                case SkyBindingSource.FogColor: return fogColorNow;
                default: return Color.white;
            }
        }

        private Vector4 VectorOf(SkyBindingSource source) {
            switch (source) {
                case SkyBindingSource.SunDirection: return SunDirection;
                case SkyBindingSource.MoonDirection: return MoonDirection;
                case SkyBindingSource.CloudOffset: return new Vector4(CloudOffset.x, CloudOffset.y, 0f, 0f);
                default: return Vector4.zero;
            }
        }
        #endregion

        #region Helpers
        private static float Smooth01(float x) => x * x * (3f - 2f * x);

        private static Color MultiplyRgb(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a);

        // LookRotation degenerates when looking straight up or down; fall back to another up vector there.
        private static Quaternion LookAlong(Vector3 direction) =>
            Quaternion.LookRotation(direction, Mathf.Abs(direction.y) > 0.99f ? Vector3.forward : Vector3.up);

        private static Gradient MakeGradient(params (float time, Color color)[] keys) {
            var colorKeys = new GradientColorKey[keys.Length];
            for (int i = 0; i < keys.Length; i++) colorKeys[i] = new GradientColorKey(keys[i].color, keys[i].time);

            var gradient = new Gradient();
            gradient.SetKeys(colorKeys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }
        #endregion
    }
}