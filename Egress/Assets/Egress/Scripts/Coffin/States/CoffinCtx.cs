namespace Egress.Scripts.Coffin.States {
    public class CoffinCtx {
        #region References
        public readonly CoffinController Controller;
        public readonly CoffinMotor Motor;
        #endregion

        #region Carrier
        public CoffinCarrier Carrier { get; private set; }
        #endregion

        #region Carry State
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
        #endregion

        #region Drag State
        public bool DragRequested { get; private set; }
        public bool StopDragRequested { get; private set; }
        public bool IsTethered { get; private set; }

        public void RequestDrag(CoffinCarrier carrier) {
            if (carrier == null)
                return;

            Carrier = carrier;
            DragRequested = true;
        }

        public void RequestStopDragging(CoffinCarrier carrier) {
            if (carrier == null ||
                Carrier != carrier ||
                (!DragRequested && !IsTethered))
                return;

            StopDragRequested = true;
        }

        public void ConsumeDragRequest() {
            DragRequested = false;
        }

        public void ConsumeStopDragRequest() {
            StopDragRequested = false;
        }

        public void SetTethered(bool tethered) {
            IsTethered = tethered;
        }
        #endregion

        #region Shared Cleanup
        public void ClearCarrier() {
            Carrier = null;

            CarryRequested = false;
            DropRequested = false;
            IsAttached = false;

            DragRequested = false;
            StopDragRequested = false;
            IsTethered = false;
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