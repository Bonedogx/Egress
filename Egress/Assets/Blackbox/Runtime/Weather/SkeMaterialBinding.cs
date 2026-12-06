using System;

namespace Blackbox.Runtime.Weather {
    public enum SkyMode {
        /// <summary>The module leaves the skybox alone.</summary>
        Off,
        /// <summary>Drives the Blackbox/Weather/StylizedSky shader (or a material using it).</summary>
        Procedural,
        /// <summary>Drives any skybox material through the binding list.</summary>
        MaterialBindings
    }

    /// <summary>Ready-made bindings for Unity's built-in skybox shaders.</summary>
    public enum SkyMaterialPreset { None, UnityProceduralSkybox, UnityCubemap }

    public enum SkyBindingSource {
        // Floats
        DaylightFactor, Exposure, SunElevation, SunIntensity, CloudCoverage, Overcast, StarsIntensity, MoonVisibility,
        // Colors
        SkyTint, SkyTop, SkyHorizon, SkyBottom, SunColor, CloudColor, FogColor,
        // Vectors
        SunDirection, MoonDirection, CloudOffset
    }

    public enum SkyBindingKind { Float, Color, Vector }

    public static class SkyBindingSources {
        public static SkyBindingKind KindOf(SkyBindingSource source) {
            switch (source) {
                case SkyBindingSource.SkyTint:
                case SkyBindingSource.SkyTop:
                case SkyBindingSource.SkyHorizon:
                case SkyBindingSource.SkyBottom:
                case SkyBindingSource.SunColor:
                case SkyBindingSource.CloudColor:
                case SkyBindingSource.FogColor:
                    return SkyBindingKind.Color;
                case SkyBindingSource.SunDirection:
                case SkyBindingSource.MoonDirection:
                case SkyBindingSource.CloudOffset:
                    return SkyBindingKind.Vector;
                default:
                    return SkyBindingKind.Float;
            }
        }
    }

    /// <summary>Writes one weather value into one material property each frame.</summary>
    [Serializable]
    public class SkyMaterialBinding {
        public string Property;
        public SkyBindingSource Source;
        [UnityEngine.Tooltip("Scales float values and the RGB of colors. Ignored for vectors.")]
        public float Multiplier = 1f;

        public SkyMaterialBinding() { }

        public SkyMaterialBinding(string property, SkyBindingSource source, float multiplier = 1f) {
            Property = property;
            Source = source;
            Multiplier = multiplier;
        }
    }
}