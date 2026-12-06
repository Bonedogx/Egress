using System;
using System.Collections.Generic;
using Blackbox.Core.Attributes;
using Blackbox.Core.Logger;
using Blackbox.Runtime.Services.Bootstrapper;
using Blackbox.Runtime.Services.Service_Locator;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// Central coordinator of the weather system. Owns the registered modules, validates their
    /// dependencies/conflicts, and drives the five-phase frame pipeline. Holds no weather logic itself.
    /// </summary>
    /// <remarks>
    /// Auto-tick mode: phases 1-4 run in Update, PostUpdate runs in LateUpdate. Manual mode: call
    /// <see cref="Tick"/> yourself (runs all five). Registration: put this on a prefab in your
    /// GameSystemsConfig, or place it in a scene - it then registers itself with ServiceLocator.Global in
    /// Start if nothing else did.
    /// </remarks>
    [DefaultExecutionOrder(-40)]
    [DisallowMultipleComponent]
    [AddComponentMenu("Blackbox/Weather/Weather Hub")]
    public class WeatherHub : MonoBehaviour, IGameSystem {
        #region Inspector
        [Title("Weather Hub")]
        [LabelText("Auto Tick")]
        [Tooltip("On: the hub runs the pipeline every frame. Off: call Tick(deltaTime) yourself.")]
        [SerializeField] private bool autoTick = true;

        [LabelText("Register With Service Locator")]
        [Tooltip("If no ServiceLocator registration happened by Start, register this hub automatically.")]
        [SerializeField] private bool registerWithServiceLocator = true;

        [LabelText("Log Registration")]
        [SerializeField] private bool logRegistration = true;
        #endregion

        #region Private Fields
        private readonly WeatherPipeline pipeline = new WeatherPipeline();
        private readonly List<IWeatherModule> modules = new();
        private readonly Dictionary<Type, IWeatherModule> lookupCache = new();
        private WeatherFrameContext currentFrame;
        private bool frameOpen;
        #endregion

        #region Public State
        public IReadOnlyList<IWeatherModule> Modules => modules;

        /// <summary>Weighted, per-frame blended values shared by all modules.</summary>
        public WeatherVariableStore Variables { get; } = new WeatherVariableStore();

        /// <summary>Frames simulated so far. Starts at 0; the first frame is 1.</summary>
        public int FrameIndex { get; private set; }

        /// <summary>True while the editor is previewing the system outside Play mode (see BeginPreview).</summary>
        public bool IsPreviewing { get; private set; }

        /// <summary>While true, the auto-tick hub skips frames (time stands still). Manual Tick is unaffected.</summary>
        public bool IsPaused { get; set; }

        public event Action<IWeatherModule> ModuleRegistered;
        public event Action<IWeatherModule> ModuleUnregistered;

        /// <summary>Raised after every module has finished the given phase.</summary>
        public event Action<WeatherPhase> PhaseCompleted;
        #endregion

        #region Unity Lifecycle
        private void Awake() => RegisterModules(GetComponentsInChildren<WeatherModule>(true));

        private void Start() {
            if (!registerWithServiceLocator) return;
            if (!ServiceLocator.Global.TryGet(out WeatherHub _)) ServiceLocator.Global.Register(this);
        }

        private void Update() {
            if (!autoTick || IsPaused) return;
            BeginFrame(Time.deltaTime);
        }

        private void LateUpdate() {
            if (!autoTick) return;
            EndFrame();
        }

        private void OnDestroy() => ShutdownModules();
        #endregion

        #region Editor Preview
        /// <summary>
        /// Editor tooling: registers the child modules outside Play mode so the editor can drive them with
        /// <see cref="Tick"/>. Particles, audio and screen volumes stay off. The editor must call
        /// <see cref="EndPreview"/> (and restore scene lighting) when done.
        /// </summary>
        public void BeginPreview() {
            if (Application.isPlaying || IsPreviewing) return;
            IsPreviewing = true;
            RegisterModules(GetComponentsInChildren<WeatherModule>(true));
        }

        public void EndPreview() {
            if (!IsPreviewing) return;
            ShutdownModules();
            Variables.Reset();
            IsPreviewing = false;
        }
        #endregion

        #region IGameSystem
        public void OnRegister(ServiceLocator locator) => locator.Register(this);
        #endregion

        #region Frame Driving
        /// <summary>Runs all five phases for one frame. Intended for manual-tick mode, tests and editor preview.</summary>
        public void Tick(float deltaTime) {
            BeginFrame(deltaTime);
            EndFrame();
        }

        private void BeginFrame(float deltaTime) {
            pipeline.Rebuild();
            currentFrame = new WeatherFrameContext(deltaTime, ++FrameIndex);
            frameOpen = true;

            Variables.BeginFrame();
            RunPhase(WeatherPhase.FrameReset);
            RunPhase(WeatherPhase.UpdateWeatherWeights);
            RunPhase(WeatherPhase.UpdateFXWeights);
            Variables.Resolve();
            RunPhase(WeatherPhase.PropagateVariables);
        }

        private void EndFrame() {
            if (!frameOpen) return;
            frameOpen = false;
            RunPhase(WeatherPhase.PostUpdate);
        }

        private void RunPhase(WeatherPhase phase) {
            pipeline.Run(phase, currentFrame);
            PhaseCompleted?.Invoke(phase);
        }
        #endregion

        #region Module Lookup
        /// <summary>Finds the first registered module assignable to T (concrete type, base class or interface).</summary>
        public bool TryGetModule<T>(out T module) where T : class {
            Type type = typeof(T);
            if (!lookupCache.TryGetValue(type, out IWeatherModule found)) {
                found = null;
                foreach (IWeatherModule candidate in modules) {
                    if (candidate is T) { found = candidate; break; }
                }
                lookupCache[type] = found;
            }

            module = found as T;
            return module != null;
        }

        /// <exception cref="InvalidOperationException">No registered module matches T.</exception>
        public T GetModule<T>() where T : class {
            if (TryGetModule(out T module)) return module;
            throw new InvalidOperationException($"WeatherHub '{name}' has no module of type {typeof(T).FullName}.");
        }
        #endregion

        #region Module Registration
        /// <summary>Creates a child GameObject holding a new T and registers it. Returns null if it was rejected.</summary>
        public T AddModule<T>() where T : WeatherModule {
            var child = new GameObject(typeof(T).Name);
            child.transform.SetParent(transform, false);
            var module = child.AddComponent<T>();

            if (RegisterModule(module)) return module;
            Destroy(child);
            return null;
        }

        public bool RegisterModule(IWeatherModule module) => RegisterModules(new[] { module }) == 1;

        /// <summary>
        /// Validates and registers modules as a batch, so modules that require each other can arrive
        /// together. Returns how many were accepted. Rejected modules are logged and left unregistered.
        /// </summary>
        public int RegisterModules(IEnumerable<IWeatherModule> incoming) {
            var accepted = new List<IWeatherModule>();
            foreach (IWeatherModule module in incoming) {
                if (module == null || modules.Contains(module) || accepted.Contains(module)) continue;
                accepted.Add(module);
            }

            RejectInvalid(accepted);

            foreach (IWeatherModule module in accepted) {
                modules.Add(module);
                pipeline.Add(module);
            }

            lookupCache.Clear();
            foreach (IWeatherModule module in accepted) module.Attach(this);

            foreach (IWeatherModule module in accepted) {
                CustomLogger.Log(logRegistration, $"Registered weather module '{module.GetType().Name}'.");
                ModuleRegistered?.Invoke(module);
            }

            return accepted.Count;
        }

        /// <summary>Removes a module. Refused (returns false) if another module still requires it and nothing else provides it.</summary>
        public bool UnregisterModule(IWeatherModule module) {
            if (module == null || !modules.Contains(module)) return false;

            foreach (IWeatherModule other in modules) {
                if (ReferenceEquals(other, module)) continue;
                foreach (Type required in WeatherModuleRules.GetRequired(other.GetType())) {
                    if (!required.IsInstanceOfType(module) || HasProvider(required, module, null)) continue;
                    CustomLogger.LogError(true,
                        $"Cannot unregister '{module.GetType().Name}': '{other.GetType().Name}' requires it.");
                    return false;
                }
            }

            modules.Remove(module);
            pipeline.Remove(module);
            lookupCache.Clear();
            module.Detach();
            ModuleUnregistered?.Invoke(module);
            return true;
        }

        private void ShutdownModules() {
            for (int i = modules.Count - 1; i >= 0; i--) {
                IWeatherModule module = modules[i];
                pipeline.Remove(module);
                module.Detach();
            }

            modules.Clear();
            lookupCache.Clear();
            frameOpen = false;
        }
        #endregion

        #region Validation
        // Repeats until stable: rejecting one module can break another module's requirement.
        private void RejectInvalid(List<IWeatherModule> incoming) {
            bool removedAny;
            do {
                removedAny = false;
                for (int i = incoming.Count - 1; i >= 0; i--) {
                    if (IsValid(incoming[i], incoming, out string reason)) continue;

                    CustomLogger.LogError(true, $"WeatherHub rejected module '{incoming[i].GetType().Name}': {reason}");
                    incoming.RemoveAt(i);
                    removedAny = true;
                }
            } while (removedAny);
        }

        private bool IsValid(IWeatherModule candidate, List<IWeatherModule> incoming, out string reason) {
            Type type = candidate.GetType();

            foreach (Type required in WeatherModuleRules.GetRequired(type)) {
                if (HasProvider(required, candidate, incoming)) continue;
                reason = $"requires {required.Name}, which is not registered.";
                return false;
            }

            foreach (Type conflict in WeatherModuleRules.GetConflicts(type)) {
                if (!HasProvider(conflict, candidate, incoming)) continue;
                reason = $"conflicts with {conflict.Name}.";
                return false;
            }

            // An already-registered module may declare a conflict with the newcomer.
            foreach (IWeatherModule existing in modules) {
                foreach (Type conflict in WeatherModuleRules.GetConflicts(existing.GetType())) {
                    if (!conflict.IsAssignableFrom(type)) continue;
                    reason = $"registered module '{existing.GetType().Name}' conflicts with it.";
                    return false;
                }
            }

            reason = null;
            return true;
        }

        private bool HasProvider(Type required, IWeatherModule exclude, List<IWeatherModule> incoming) {
            foreach (IWeatherModule module in modules)
                if (!ReferenceEquals(module, exclude) && required.IsInstanceOfType(module)) return true;

            if (incoming != null) {
                foreach (IWeatherModule module in incoming)
                    if (!ReferenceEquals(module, exclude) && required.IsInstanceOfType(module)) return true;
            }

            return false;
        }
        #endregion
    }
}