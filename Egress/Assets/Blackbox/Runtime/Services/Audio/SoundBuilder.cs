using Blackbox.Core.Logger;
using UnityEngine;

namespace Blackbox.Runtime.Services.Audio {
    public class SoundBuilder {
        #region Private Fields
        private readonly BBSoundManager _bbSoundManager;
        private Vector3 position = Vector3.zero;
        private bool randomPitch;
        #endregion
        
        #region Constructors
        public SoundBuilder(BBSoundManager bbSoundManager) {
            this._bbSoundManager = bbSoundManager;
        }

        public SoundBuilder WithPosition(Vector3 position) {
            this.position = position;
            return this;
        }

        public SoundBuilder WithRandomPitch() {
            this.randomPitch = true;
            return this;
        }

        public void Play(SoundData soundData) {
            if (soundData == null) {
                CustomLogger.LogError(true,"SoundData is null");
                return;
            }
            
            if (!_bbSoundManager.CanPlaySound(soundData)) return;
            
            SoundEmitter soundEmitter = _bbSoundManager.Get();
            soundEmitter.Initialize(soundData);
            soundEmitter.transform.position = position;
            soundEmitter.transform.parent = _bbSoundManager.transform;

            if (randomPitch) {
                soundEmitter.WithRandomPitch();
            }

            if (soundData.frequentSound) {
                soundEmitter.Node = _bbSoundManager.FrequentSoundEmitters.AddLast(soundEmitter);
            }
            
            soundEmitter.Play();
        }
        #endregion
    }
}