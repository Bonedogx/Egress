using Blackbox.Logger;
using UnityEngine;

namespace Blackbox.Audio {
    public class SoundBuilder {
        #region Private Fields
        private readonly SoundManager soundManager;
        private Vector3 position = Vector3.zero;
        private bool randomPitch;
        #endregion
        
        #region Constructors
        public SoundBuilder(SoundManager soundManager) {
            this.soundManager = soundManager;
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
            
            if (!soundManager.CanPlaySound(soundData)) return;
            
            SoundEmitter soundEmitter = soundManager.Get();
            soundEmitter.Initialize(soundData);
            soundEmitter.transform.position = position;
            soundEmitter.transform.parent = soundManager.transform;

            if (randomPitch) {
                soundEmitter.WithRandomPitch();
            }

            if (soundData.frequentSound) {
                soundEmitter.Node = soundManager.FrequentSoundEmitters.AddLast(soundEmitter);
            }
            
            soundEmitter.Play();
        }
        #endregion
    }
}