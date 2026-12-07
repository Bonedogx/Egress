using UnityEngine;

namespace Egress.Scripts.Player.Controller {
    public interface ICharacterMotor {
        /// <summary>
        /// Current runtime state of the character motor.
        /// </summary>
        CharacterMotorState State { get; }
        
        /// <summary>
        /// Supplies world-space movement input.
        /// Vector magnitude represents input strength (0–1).
        /// </summary>
        void SetMovementInput(Vector3 direction);

        /// <summary>
        /// Sets the world-space direction the character should face.
        /// </summary>
        void SetFacingDirection(Vector3 direction);

        /// <summary>
        /// Requests a jump.
        /// Returns false if jumping is currently unavailable.
        /// </summary>
        bool TryJump();
        
        /// <summary>
        /// Requests a change in crouching stance.
        /// Returns false if the requested stance cannot be applied.
        /// </summary>
        bool TrySetCrouched(bool crouched);
    }
}