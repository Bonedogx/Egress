using System;
using System.Collections.Generic;
using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    /// <summary>World values an ambience layer can react to. All are 0-1 except where noted.</summary>
    public enum AmbienceSource {
        /// <summary>0 at night, 1 in full daylight.</summary>
        Daylight,
        /// <summary>1 - Daylight.</summary>
        Night,
        /// <summary>Wind speed divided by the module's reference speed, clamped to 0-1.</summary>
        WindSpeed,
        Wetness,
        SnowCover,
        CloudCoverage,
        /// <summary>0 = midnight, 0.5 = noon.</summary>
        TimeOfDay
    }

    /// <summary>Maps one world value to a volume multiplier through a curve (x = value, y = multiplier).</summary>
    [Serializable]
    public class AmbienceDriver {
        public AmbienceSource Source = AmbienceSource.Daylight;
        public AnimationCurve Curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
    }

    /// <summary>A looping sound whose volume is its base volume times every driver's curve value.</summary>
    [Serializable]
    public class AmbienceLayer {
        public AudioClip Clip;
        [Range(0f, 1f)] public float Volume = 1f;
        [Tooltip("No drivers = always on at the base volume.")]
        public List<AmbienceDriver> Drivers = new();
    }

    /// <summary>
    /// A set of ambient sound beds (birds by day, crickets at night, wind that follows wind speed...).
    /// An asset so biomes (M5) can swap in their own.
    /// </summary>
    [CreateAssetMenu(fileName = "AmbienceProfile", menuName = "Blackbox/Weather/Ambience Profile")]
    public class AmbienceProfile : ScriptableObject {
        [Title("Ambience")]
        [SerializeField] private List<AmbienceLayer> layers = new();

        public IReadOnlyList<AmbienceLayer> Layers => layers;
    }
}