namespace Egress.Scripts.Interaction.Core {
    public readonly struct InteractionResult {
        public readonly bool Succeeded;
        public readonly string Message;

        private InteractionResult(bool succeeded, string message) {
            Succeeded = succeeded;
            Message = message;
        }

        public static InteractionResult Success(string message = "") {
            return new InteractionResult(true, message);
        }

        public static InteractionResult Failure(string message) {
            return new InteractionResult(false, message);
        }
    }
}