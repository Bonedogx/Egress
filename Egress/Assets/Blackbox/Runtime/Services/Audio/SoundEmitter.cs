using System.Collections;
using System.Collections.Generic;
using Blackbox.Core.Extensions;
using UnityEngine;

namespace Blackbox.Runtime.Services.Audio {
    [AddComponentMenu("Blackbox/Audio/Sound Emitter")]
    public class SoundEmitter : MonoBehaviour {
        #region Public Fields
        public SoundData Data { get; private set; }
        public LinkedListNode<SoundEmitter> Node { get; set; }
        #endregion
        
        #region Private Fields
        private AudioSource audioSource;
        private Coroutine playingCoroutine;
        #endregion 
        
        #region Unity Lifecycle
        private void Awake() {
            // Ensures that the Sound Emitter Prefab is able to have an AudioSource
            audioSource = gameObject.GetOrAdd<AudioSource>();
        }
        #endregion
        
        #region Public API
        public void Initialize(SoundData data) {
            Data = data;
            audioSource.clip = data.clip;
            audioSource.outputAudioMixerGroup = data.mixerGroup;
            audioSource.loop = data.loop;
            audioSource.playOnAwake = data.playOnAwake;
            
            audioSource.mute = data.mute;
            audioSource.bypassEffects = data.bypassEffects;
            audioSource.bypassListenerEffects = data.bypassListenerEffects;
            audioSource.bypassReverbZones = data.bypassReverbZones;
            
            audioSource.priority = data.priority;
            audioSource.volume = data.volume;
            audioSource.pitch = data.pitch;
            audioSource.panStereo = data.panStereo;
            audioSource.spatialBlend = data.spatialBlend;
            audioSource.reverbZoneMix = data.reverbZoneMix;
            audioSource.dopplerLevel = data.dopplerLevel;
            audioSource.spread = data.spread;
            
            audioSource.minDistance = data.minDistance;
            audioSource.maxDistance = data.maxDistance;
            
            audioSource.ignoreListenerVolume = data.ignoreListenerVolume;
            audioSource.ignoreListenerPause = data.ignoreListenerPause;
            
            audioSource.rolloffMode = data.rolloffMode;
        }
        
        /// <summary>
        /// Play Sound Emitter
        /// </summary>
        public void Play() {
            if (playingCoroutine != null) {
                StopCoroutine(playingCoroutine);
            }
            
            audioSource.Play();
            playingCoroutine = StartCoroutine(WaitForSoundToEnd());
        }
        
        /// <summary>
        /// Stops Sound Emitter
        /// </summary>
        public void Stop() {
            if (playingCoroutine != null) {
                StopCoroutine(playingCoroutine);
                playingCoroutine = null;
            }
            
            audioSource.Stop();
            BBSoundManager.Instance.ReturnToPool(this);
        }
        /// <summary>
        /// Plays Sound Emitter with a Random Pitch within range.
        /// Will play the sound randomly within that range inputted. 
        /// </summary>
        /// <param name="min">Min value of range of pitch</param>
        /// <param name="max">Max value of range of pitch</param>
        public void WithRandomPitch(float min = -0.05f, float max = 0.05f) {
            audioSource.pitch += Random.Range(min, max);
        }
        #endregion
        
        #region Private API
        /// <summary>
        /// Coroutine that will wait until sound stops playing. Will Auto call Stop(); function with audio sound is done playing. 
        /// </summary>
        /// <returns></returns>
        private IEnumerator WaitForSoundToEnd() {
            yield return new WaitWhile(() => audioSource.isPlaying);
            Stop();
        }
        #endregion
    }
}