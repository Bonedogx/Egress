using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Blackbox.Editor.Weather {
    /// <summary>
    /// Remembers the scene's lighting state (skybox, ambient, fog, directional lights) before an edit-mode
    /// preview so it can be put back exactly. RenderSettings belong to the scene and would otherwise be
    /// saved with the preview's values.
    /// </summary>
    internal sealed class WeatherPreviewSnapshot {
        private struct LightState {
            public Light Light;
            public Quaternion Rotation;
            public float Intensity;
            public Color Color;
            public bool Enabled;
        }

        private readonly List<LightState> lights = new();
        private Material skybox;
        private Light sun;
        private AmbientMode ambientMode;
        private Color ambientSky, ambientEquator, ambientGround, ambientLight;
        private float ambientIntensity;
        private bool fog;
        private FogMode fogMode;
        private Color fogColor;
        private float fogDensity;

        public static WeatherPreviewSnapshot Capture() {
            var snapshot = new WeatherPreviewSnapshot {
                skybox = RenderSettings.skybox,
                sun = RenderSettings.sun,
                ambientMode = RenderSettings.ambientMode,
                ambientSky = RenderSettings.ambientSkyColor,
                ambientEquator = RenderSettings.ambientEquatorColor,
                ambientGround = RenderSettings.ambientGroundColor,
                ambientLight = RenderSettings.ambientLight,
                ambientIntensity = RenderSettings.ambientIntensity,
                fog = RenderSettings.fog,
                fogMode = RenderSettings.fogMode,
                fogColor = RenderSettings.fogColor,
                fogDensity = RenderSettings.fogDensity
            };

            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include)) {
                if (light.type != LightType.Directional) continue;
                snapshot.lights.Add(new LightState {
                    Light = light,
                    Rotation = light.transform.rotation,
                    Intensity = light.intensity,
                    Color = light.color,
                    Enabled = light.enabled
                });
            }

            return snapshot;
        }

        public void Restore() {
            RenderSettings.skybox = skybox;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;
            RenderSettings.ambientLight = ambientLight;
            RenderSettings.ambientIntensity = ambientIntensity;
            RenderSettings.fog = fog;
            RenderSettings.fogMode = fogMode;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;

            foreach (LightState state in lights) {
                if (state.Light == null) continue;
                state.Light.transform.rotation = state.Rotation;
                state.Light.intensity = state.Intensity;
                state.Light.color = state.Color;
                state.Light.enabled = state.Enabled;
            }
        }
    }
}