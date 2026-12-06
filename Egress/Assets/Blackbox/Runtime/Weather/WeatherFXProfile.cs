using System;
using System.Collections.Generic;
using Blackbox.Core.Attributes;
using UnityEngine;
using UnityEngine.Rendering;

namespace Blackbox.Runtime.Weather {
    /// <summary>A particle prefab (rain, snow, leaves...) that fades in with the weather.</summary>
    [Serializable]
    public class ParticleFXLayer {
        [Tooltip("Prefab containing one or more ParticleSystems. Emission rates scale with the weather weight.")]
        public GameObject Prefab;
        [Range(0f, 1f), Tooltip("Strength of this layer when the weather is fully active.")]
        public float Intensity = 1f;
        [Tooltip("Follow the FX module's follow target (or the main camera), so rain stays around the player.")]
        public bool FollowTarget = true;
        [Tooltip("Offset from the follow target, for example a few metres above for rain.")]
        public Vector3 Offset = new Vector3(0f, 12f, 0f);
    }

    /// <summary>A looping sound that fades in with the weather.</summary>
    [Serializable]
    public class AudioFXLayer {
        public AudioClip Clip;
        [Range(0f, 1f)] public float Volume = 1f;
    }

    /// <summary>A URP post-processing profile blended in with the weather (colour grading, vignette, ...).</summary>
    [Serializable]
    public class VolumeFXLayer {
        public VolumeProfile Profile;
        [Range(0f, 1f)] public float Weight = 1f;
    }

    /// <summary>
    /// Everything the player sees and hears for one kind of weather beyond sky and lighting. Layers that
    /// share the same prefab, clip or volume profile across several weather profiles are merged, so
    /// switching between two rainy weathers does not restart the rain.
    /// </summary>
    [CreateAssetMenu(fileName = "WeatherFXProfile", menuName = "Blackbox/Weather/Weather FX Profile")]
    public class WeatherFXProfile : ScriptableObject {
        [Title("Particles")]
        [SerializeField] private List<ParticleFXLayer> particles = new();

        [Title("Audio")]
        [SerializeField] private List<AudioFXLayer> audio = new();

        [Title("Screen (URP Volume)")]
        [SerializeField] private List<VolumeFXLayer> volumes = new();

        public IReadOnlyList<ParticleFXLayer> Particles => particles;
        public IReadOnlyList<AudioFXLayer> Audio => audio;
        public IReadOnlyList<VolumeFXLayer> Volumes => volumes;
    }
}