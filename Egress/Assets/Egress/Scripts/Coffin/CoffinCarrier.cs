using UnityEngine;

namespace Egress.Scripts.Coffin {
    [DisallowMultipleComponent]
    public class CoffinCarrier : MonoBehaviour {
        #region Inspector Fields
        [Header("Carry References")]
        [SerializeField] private Transform carrySocket;
        #endregion

        #region Private Fields
        private CoffinController _carriedCoffin;
        #endregion

        #region Properties
        public Transform CarrySocket => carrySocket;

        public CoffinController CarriedCoffin => _carriedCoffin;

        public bool HasCoffin => _carriedCoffin != null;

        public bool CanCarry =>
            carrySocket != null && !HasCoffin;
        #endregion

        #region Public API
        public bool TryClaim(CoffinController coffin) {
            if (coffin == null || !CanCarry)
                return false;

            _carriedCoffin = coffin;
            return true;
        }

        public void Release(CoffinController coffin) {
            if (_carriedCoffin != coffin)
                return;

            _carriedCoffin = null;
        }
        #endregion
    }
}