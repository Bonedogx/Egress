using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    /// <summary>How a channel mixes weighted values. Implement this to add a new value type.</summary>
    public interface IWeatherBlender<T> {
        T Zero { get; }
        T AddScaled(T accumulator, T value, float scale);
        T Scale(T value, float scale);
    }

    /// <summary>Ready-made blenders for the supported value types.</summary>
    public static class WeatherBlenders {
        [AutoStaticsCleanup]
        public static readonly IWeatherBlender<float> Float = new FloatBlender();
        [AutoStaticsCleanup]
        public static readonly IWeatherBlender<Vector3> Vector3 = new Vector3Blender();

        /// <summary>Blends component-wise in whatever colour space the inputs are in (no gamma conversion).</summary>
        public static readonly IWeatherBlender<Color> Color = new ColorBlender();

        private sealed class FloatBlender : IWeatherBlender<float> {
            public float Zero => 0f;
            public float AddScaled(float acc, float value, float scale) => acc + value * scale;
            public float Scale(float value, float scale) => value * scale;
        }

        private sealed class Vector3Blender : IWeatherBlender<Vector3> {
            public Vector3 Zero => UnityEngine.Vector3.zero;
            public Vector3 AddScaled(Vector3 acc, Vector3 value, float scale) => acc + value * scale;
            public Vector3 Scale(Vector3 value, float scale) => value * scale;
        }

        private sealed class ColorBlender : IWeatherBlender<Color> {
            public Color Zero => new Color(0f, 0f, 0f, 0f);
            public Color AddScaled(Color acc, Color value, float scale) => acc + value * scale;
            public Color Scale(Color value, float scale) => value * scale;
        }
    }

    /// <summary>
    /// Identifies one blended value (temperature, fog colour...). A channel is a stateless key: create it
    /// once (usually as a static readonly field) and share it. The per-frame state lives in the hub's
    /// <see cref="WeatherVariableStore"/>, so the same channel works in several hubs.
    /// </summary>
    public abstract class WeatherChannel {
        public string Name { get; }

        protected WeatherChannel(string name) => Name = name;

        public static WeatherChannel<float> Float(string name, float defaultValue) =>
            new WeatherChannel<float>(name, defaultValue, WeatherBlenders.Float);

        public static WeatherChannel<Color> Color(string name, Color defaultValue) =>
            new WeatherChannel<Color>(name, defaultValue, WeatherBlenders.Color);

        public static WeatherChannel<Vector3> Vector3(string name, Vector3 defaultValue) =>
            new WeatherChannel<Vector3>(name, defaultValue, WeatherBlenders.Vector3);

        public override string ToString() => Name;
    }

    public sealed class WeatherChannel<T> : WeatherChannel {
        /// <summary>What the channel resolves to when nothing (or too little weight) contributes.</summary>
        public T Default { get; }

        public IWeatherBlender<T> Blender { get; }

        public WeatherChannel(string name, T defaultValue, IWeatherBlender<T> blender) : base(name) {
            Default = defaultValue;
            Blender = blender;
        }
    }
}