using System;
using System.Collections.Generic;
using Blackbox.Core.Logger;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// Collects weighted contributions to named channels during a frame and resolves them into one value
    /// per channel. Owned by <see cref="WeatherHub"/>, which clears it before FrameReset and resolves it
    /// between UpdateFXWeights and PropagateVariables.
    /// </summary>
    /// <remarks>
    /// Blend rule: resolved = (sum(value * weight) + default * max(0, 1 - sum(weights))) / max(1, sum(weights)).
    /// Weights totalling less than 1 let the channel default fill the rest; more than 1 are normalised.
    /// Read <see cref="Get{T}"/> any time: before the frame's resolve it returns the previous frame's value,
    /// which is stable and order-independent. Contribute only in UpdateWeatherWeights / UpdateFXWeights.
    /// </remarks>
    public sealed class WeatherVariableStore {
        private abstract class Slot {
            public abstract void Clear();
            public abstract void Resolve();
        }

        private sealed class Slot<T> : Slot {
            private readonly WeatherChannel<T> channel;
            private T sum;
            private float weight;

            public T Value { get; private set; }

            public Slot(WeatherChannel<T> channel) {
                this.channel = channel;
                Value = channel.Default;
                sum = channel.Blender.Zero;
            }

            public void Add(T value, float w) {
                sum = channel.Blender.AddScaled(sum, value, w);
                weight += w;
            }

            public override void Clear() {
                sum = channel.Blender.Zero;
                weight = 0f;
            }

            public override void Resolve() {
                IWeatherBlender<T> blender = channel.Blender;
                float fill = Math.Max(0f, 1f - weight);
                T total = blender.AddScaled(sum, channel.Default, fill);
                Value = blender.Scale(total, 1f / Math.Max(1f, weight));
            }
        }

        private readonly Dictionary<WeatherChannel, Slot> slots = new();
        private bool resolved;
        private bool warnedLate;

        /// <summary>Forgets every channel and value (editor preview teardown).</summary>
        public void Reset() {
            slots.Clear();
            resolved = false;
            warnedLate = false;
        }

        /// <summary>Starts a frame: drops last frame's contributions (resolved values stay readable).</summary>
        public void BeginFrame() {
            foreach (Slot slot in slots.Values) slot.Clear();
            resolved = false;
            warnedLate = false;
        }

        /// <summary>Resolves every channel. Called by the hub; contributions after this are ignored this frame.</summary>
        public void Resolve() {
            foreach (Slot slot in slots.Values) slot.Resolve();
            resolved = true;
        }

        /// <summary>Adds a weighted value. Non-positive or non-finite weights are ignored.</summary>
        public void Contribute<T>(WeatherChannel<T> channel, T value, float weight = 1f) {
            if (channel == null) throw new ArgumentNullException(nameof(channel));
            if (!(weight > 0f) || float.IsInfinity(weight)) return;

            if (resolved) {
                if (!warnedLate) {
                    CustomLogger.LogWarning(true,
                        $"Contribution to '{channel.Name}' came after the frame was resolved and was ignored. Contribute in UpdateWeatherWeights or UpdateFXWeights.");
                    warnedLate = true;
                }
                return;
            }

            GetSlot(channel).Add(value, weight);
        }

        /// <summary>The resolved value, or the channel default if nothing has ever contributed or resolved.</summary>
        public T Get<T>(WeatherChannel<T> channel) {
            if (channel == null) throw new ArgumentNullException(nameof(channel));
            return slots.TryGetValue(channel, out Slot slot) ? ((Slot<T>)slot).Value : channel.Default;
        }

        private Slot<T> GetSlot<T>(WeatherChannel<T> channel) {
            if (slots.TryGetValue(channel, out Slot slot)) return (Slot<T>)slot;

            var created = new Slot<T>(channel);
            slots.Add(channel, created);
            return created;
        }
    }
}