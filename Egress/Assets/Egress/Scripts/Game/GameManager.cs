using Blackbox.Runtime.Gameplay.Game;
using Blackbox.Runtime.Services.Bootstrapper;
using Blackbox.Runtime.Services.Service_Locator;
using UnityEngine;

namespace Egress.Scripts.Game {
    public class GameManager :  MonoBehaviour, IGameSystem {
        #region Inspector Fields

        [Header("Boot Settings")]
        [Tooltip("State entered on play if nothing has claimed a state yet.")]
        [SerializeField]
        private GameState bootState = GameState.Loading;
        
        
        #endregion
        
        #region IGameSystem Implementation
        public void OnRegister(ServiceLocator locator) {
            locator.Register(this);
        }
        #endregion
    }
}