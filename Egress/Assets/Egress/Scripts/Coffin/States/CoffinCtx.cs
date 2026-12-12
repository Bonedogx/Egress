namespace Egress.Scripts.Coffin.States {
    public class CoffinCtx {
        #region References
        public readonly CoffinController Controller;
        public readonly CoffinMotor Motor;
        #endregion

        #region Constructor
        public CoffinCtx(CoffinController controller, CoffinMotor motor) {
            Controller = controller;
            Motor = motor;
        }
        #endregion
    }
}