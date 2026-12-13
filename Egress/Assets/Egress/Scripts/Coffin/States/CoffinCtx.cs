namespace Egress.Scripts.Coffin.States {
    public class CoffinCtx {
        #region References
        public readonly CoffinController Controller;
        public readonly CoffinMotor Motor;
        #endregion

        #region Carry State
        public CoffinCarrier Carrier { get; private set; }

        public bool CarryRequested { get; private set; }
        public bool DropRequested { get; private set; }
        public bool IsAttached { get; private set; }

        public void RequestCarry(CoffinCarrier carrier) {
            if (carrier == null)
                return;

            Carrier = carrier;
            CarryRequested = true;
        }

        public void RequestDrop(CoffinCarrier carrier) {
            if (carrier == null || Carrier != carrier || !IsAttached)
                return;

            DropRequested = true;
        }

        public void ConsumeCarryRequest() {
            CarryRequested = false;
        }

        public void ConsumeDropRequest() {
            DropRequested = false;
        }

        public void SetAttached(bool attached) {
            IsAttached = attached;
        }

        public void ClearCarrier() {
            Carrier = null;
            CarryRequested = false;
            DropRequested = false;
            IsAttached = false;
        }
        #endregion

        #region Constructor
        public CoffinCtx(CoffinController controller, CoffinMotor motor) {
            Controller = controller;
            Motor = motor;
        }
        #endregion
    }
}