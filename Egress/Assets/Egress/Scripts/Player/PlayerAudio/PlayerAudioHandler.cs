using Blackbox.Core.Logger;
using Blackbox.Runtime.Services.Audio;
using Blackbox.Runtime.Services.Service_Locator;
using UnityEngine;

namespace Egress.Scripts.Player.PlayerAudio {
    public class PlayerAudioHandler : MonoBehaviour {
        #region Inspector Fields

        [Header("FootSteps")] [SerializeField] private SoundData footStep;
        
        [Header("Punches")] [SerializeField] private SoundData punch;

        [Header("Debug")] [SerializeField] private bool showLogs = false;

        #endregion

        #region Public API

        public void FootStepAudio() {
            PlaySFX(footStep);
        }
        
        public void PunchAudio(){
            PlaySFX(punch);
        }

        #endregion


        #region Private API

        private void PlaySFX(SoundData sound) {
            
            ServiceLocator.Global.Get(out BBSoundManager soundManager);

            if (soundManager.CanPlaySound(sound)) {
                soundManager.CreateSoundBuilder().WithPosition(transform.position).WithRandomPitch().Play(sound);
            }
        }
        
        #endregion
    }
}