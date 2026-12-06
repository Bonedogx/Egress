using System;
using System.Collections.Generic;
using System.Linq;
using Blackbox.Core.Logger;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// Runs one phase at a time across all modules in Order. Registration changes made mid-frame take
    /// effect on the next frame (additions) or are skipped immediately (removals), so a callback can
    /// never corrupt the iteration. One module throwing does not stop the others.
    /// </summary>
    internal sealed class WeatherPipeline {
        private readonly List<IWeatherModule> registered = new();
        private readonly HashSet<IWeatherModule> removed = new();
        private IWeatherModule[] ordered = Array.Empty<IWeatherModule>();
        private bool dirty;

        public void Add(IWeatherModule module) {
            removed.Remove(module);
            registered.Add(module);
            dirty = true;
        }

        public void Remove(IWeatherModule module) {
            if (!registered.Remove(module)) return;
            removed.Add(module);
            dirty = true;
        }

        /// <summary>Re-sorts if modules changed. Call once at the start of a frame.</summary>
        public void Rebuild() {
            if (!dirty) return;
            ordered = registered.OrderBy(static m => m.Order).ToArray(); // OrderBy is stable
            removed.Clear();
            dirty = false;
        }

        public void Run(WeatherPhase phase, WeatherFrameContext context) {
            IWeatherModule[] snapshot = ordered;
            for (int i = 0; i < snapshot.Length; i++) {
                IWeatherModule module = snapshot[i];
                if (removed.Contains(module) || !module.IsActive) continue;

                try {
                    Dispatch(module, phase, context);
                } catch (Exception e) {
                    CustomLogger.LogError(true, $"Weather module '{module.GetType().Name}' threw in {phase}: {e.Message}");
                    Debug.LogException(e);
                }
            }
        }

        private static void Dispatch(IWeatherModule module, WeatherPhase phase, WeatherFrameContext context) {
            switch (phase) {
                case WeatherPhase.FrameReset: module.FrameReset(context); break;
                case WeatherPhase.UpdateWeatherWeights: module.UpdateWeatherWeights(context); break;
                case WeatherPhase.UpdateFXWeights: module.UpdateFXWeights(context); break;
                case WeatherPhase.PropagateVariables: module.PropagateVariables(context); break;
                case WeatherPhase.PostUpdate: module.PostUpdate(context); break;
            }
        }
    }
}