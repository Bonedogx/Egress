using System.Collections.Generic;
using Blackbox.Attributes;
using Blackbox.Logger;
using Blackbox.Service_Locator;
using UnityEngine;
using UnityUtiles;

namespace Blackbox.Bootstrapper {
    /// <summary>
    /// Place this in the boot scene alongside ServiceLocatorGlobal. Instantiates every
    /// prefab in GameSystemsConfig, in order, and lets each one register itself with
    /// the global ServiceLocator via IGameSystem.OnRegister.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class SystemsBootstrapper : PersistentSingleton<SystemsBootstrapper> {
        #region Inspector Feilds
        [Title("SystemBootstrapper")]
        [LabelText("Game System Config Reference")]
        [SerializeField] private GameSystemsConfig config;
        #endregion
        
        #region Private Fields
        private readonly List<IGameSystem> systems = new();
        #endregion
        
        #region Public Fields
        public bool IsInitialized { get; private set; }
        public IReadOnlyList<IGameSystem> Systems => systems;
        #endregion
        
        #region Unity Lifecycle
        protected override void Awake() {
            base.Awake();
            InitializeSystems();
        }
        #endregion
        
        #region Private API
        private void InitializeSystems() {
            if (config == null) {
                CustomLogger.LogError(true, "SystemsBootstrapper: No GameSystemsConfig assigned.");
                return;
            }

            ServiceLocator locator = ServiceLocator.Global;

            foreach (GameObject prefab in config.systemPrefabs) {
                if (prefab == null) continue;

                GameObject instance = Instantiate(prefab, transform);
                instance.name = prefab.name; // strip "(Clone)"

                if (instance.TryGetComponent(out IGameSystem system)) {
                    system.OnRegister(locator);
                    systems.Add(system);
                } else {
                    CustomLogger.LogWarning(true,
                        $"SystemsBootstrapper: '{prefab.name}' has no component implementing IGameSystem - skipped.");
                }
            }

            IsInitialized = true;
            CustomLogger.Log(true, $"SystemsBootstrapper: {systems.Count} system(s) initialized and registered.");
        }
        #endregion
    }
}