using System.Collections.Generic;
using Blackbox.Core.Extensions;
using Blackbox.Core.Singleton;
using Blackbox.Runtime.Services.Bootstrapper;
using Blackbox.Runtime.Services.Service_Locator;
using UnityEngine;
using UnityEngine.Audio;

namespace Blackbox.Runtime.Services.Audio {
    [AddComponentMenu("Blackbox/Audio/Music Manager")]
    public class BBMusicManager : PersistentSingleton<MonoBehaviour>, IGameSystem {
        #region Inspector Fields
        [SerializeField] private List<AudioClip> initialPlaylist;
        [SerializeField] private AudioMixerGroup musicMixerGroup;
        #endregion
        
        #region Private Fields
        private const float crossFadeTime = 1.0f;
        private float fading;
        private AudioSource current;
        private AudioSource previous;
        private readonly Queue<AudioClip> playlist = new();
        #endregion
        
        #region Unity Lifecycle
        private void Start() {
            foreach (var clip in initialPlaylist) {
                AddToPlaylist(clip);
            }
        }
        
        private void Update() {
            HandleCrossFade();

            if (current && !current.isPlaying && playlist.Count > 0) {
                PlayNextTrack();
            }
        }
        #endregion
        
        #region Public API
        public void AddToPlaylist(AudioClip clip) {
            playlist.Enqueue(clip);
            if (current == null && previous == null) {
                PlayNextTrack();
            }
        }

        public void Clear() => playlist.Clear();

        public void PlayNextTrack() {
            if (playlist.TryDequeue(out AudioClip nextTrack)) {
                Play(nextTrack);
            }
        }

        public void Play(AudioClip clip) {
            if (current && current.clip == clip) return;

            if (previous) {
                Destroy(previous);
                previous = null;
            }

            previous = current;

            current = gameObject.GetOrAdd<AudioSource>();
            current.clip = clip;
            current.outputAudioMixerGroup = musicMixerGroup; // Set mixer group
            current.loop = false; // For playlist functionality, we want tracks to play once
            current.volume = 0;
            current.bypassListenerEffects = true;
            current.Play();

            fading = 0.001f;
        }
        #endregion
        
        #region Private API
        private void HandleCrossFade() {
            if (fading <= 0f) return;
            
            fading += Time.deltaTime;

            float fraction = Mathf.Clamp01(fading / crossFadeTime);

            // Logarithmic fade
            float logFraction = fraction.ToLogarithmicFraction();

            if (previous) previous.volume = 1.0f - logFraction;
            if (current) current.volume = logFraction;

            if (fraction >= 1) {
                fading = 0.0f;
                if (previous) {
                    Destroy(previous);
                    previous = null;
                }
            }
        }
        #endregion
        
        #region IGameSystem Implementation
        public void OnRegister(ServiceLocator locator) {
            locator.Register(this);
        }
        #endregion
    }
}
