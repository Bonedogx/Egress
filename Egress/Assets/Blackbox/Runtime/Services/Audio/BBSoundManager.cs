using System.Collections.Generic;
using Blackbox.Core.Attributes;
using Blackbox.Core.Logger;
using Blackbox.Core.Singleton;
using Blackbox.Runtime.Services.Bootstrapper;
using Blackbox.Runtime.Services.Service_Locator;
using UnityEngine;
using UnityEngine.Pool;

namespace Blackbox.Runtime.Services.Audio {
    [AddComponentMenu("Blackbox/Audio/Sound Manager")]
    public class BBSoundManager : PersistentSingleton<BBSoundManager>, IGameSystem {
        #region Inspector Fields
        [Header("Sound Manager")]
        [Title("Settings")]
        [SerializeField, LabelText("Sound Emitter Prefab Reference")] 
        private SoundEmitter soundEmitterPrefab;
        
        [SerializeField, LabelText("Collection Check"), 
         Tooltip("If Checked true, collection checks are performed when an instance of the Prefab is returned to the pool." +
                 " If False no Collection checks are performed.")]
        private bool collectionCheck = true;
        
        [SerializeField, LabelText("Default Capacity Of Object Pool"),
         Tooltip("The default capacity of the pool at creation | Default is 10 Sound Emitter Prefabs made at Start")] 
        private int defaultCapacity = 10;
        
        [SerializeField, LabelText("Max Pool Size"),Tooltip("The maximum number of sound emitters per object.")]
        private int maxPoolSize = 100;
        
        [SerializeField, LabelText("Max Sound Instances"), Tooltip("The maximum number of sound emitters per object allowed to be spawned.")]
        private int maxSoundInstances = 50;
        
        [SerializeField, LabelText("Show Debug Logs"), Tooltip("If true, debug logs are logged.")]
        private bool showDebugLogs = true;
        #endregion
        
        #region Private Fields
        private IObjectPool<SoundEmitter> soundEmitterPool;
        private readonly List<SoundEmitter> activeSoundEmitters = new();
        public readonly LinkedList<SoundEmitter> FrequentSoundEmitters = new();
        #endregion
        
        #region Unity Lifecycle
        private void Start() {
            InitializePool();
        }

        private void OnDestroy() {
            StopAll();
        }

        #endregion
        
        #region Sound Builder Class Constructor
        public SoundBuilder CreateSoundBuilder() => new SoundBuilder(this);
        #endregion
        
        #region Public API
        public bool CanPlaySound(SoundData data) {
            if (!data.frequentSound) return true;

            if (FrequentSoundEmitters.Count >= maxSoundInstances) {
                try {
                    FrequentSoundEmitters.First.Value.Stop();
                    return true;
                } catch {
                    CustomLogger.Log(showDebugLogs,"SoundEmitter is already released");
                }
                return false;
            }
            return true;
        }
        
        public SoundEmitter Get() {
            return soundEmitterPool.Get();
        }

        public void ReturnToPool(SoundEmitter soundEmitter) {
            soundEmitterPool.Release(soundEmitter);
        }

        public void StopAll() {
			LinkedList<SoundEmitter> tempList = new LinkedList<SoundEmitter>(activeSoundEmitters);

			foreach (var soundEmitter in tempList)
            {
                soundEmitter.Stop();
            }

            FrequentSoundEmitters.Clear();
        }
        #endregion
        
        #region Private API
        private void InitializePool() {
            soundEmitterPool = new ObjectPool<SoundEmitter>(
                CreateSoundEmitter,
                OnTakeFromPool,
                OnReturnedToPool,
                OnDestroyPoolObject,
                collectionCheck,
                defaultCapacity,
                maxPoolSize);
        }

        private SoundEmitter CreateSoundEmitter() {
            var soundEmitter = Instantiate(soundEmitterPrefab);
            soundEmitter.gameObject.SetActive(false);
            return soundEmitter;
        }

        private void OnTakeFromPool(SoundEmitter soundEmitter) {
            soundEmitter.gameObject.SetActive(true);
            activeSoundEmitters.Add(soundEmitter);
        }

        private void OnReturnedToPool(SoundEmitter soundEmitter) {
            if (soundEmitter.Node != null) {
                FrequentSoundEmitters.Remove(soundEmitter.Node);
                soundEmitter.Node = null;
            }
            soundEmitter.gameObject.SetActive(false);
            activeSoundEmitters.Remove(soundEmitter);
        }

        private void OnDestroyPoolObject(SoundEmitter soundEmitter) => Destroy(soundEmitter.gameObject);
        
        #endregion
        
        #region IGameSystem Implementation
        public void OnRegister(ServiceLocator locator) {
            locator.Register(this);
        }
        #endregion
    }
}