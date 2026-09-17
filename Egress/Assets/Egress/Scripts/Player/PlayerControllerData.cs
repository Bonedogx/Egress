using Blackbox.Attributes;
using Blackbox.Utils;
using UnityEngine;

namespace Egress.Scripts.Player {
    [CreateAssetMenu(fileName = "PlayerControllerData", menuName = "Egress/PlayerControllerData", order = 0)]
    public class PlayerControllerData : ScriptableObject {
        #region Inspector Fields
        [Title("Player Controller Data")]
        [Header("Movement Speeds Settings")]
        [LabelText("Walking Speed")]
        [Range(5f, 50f), SerializeField] private float walkSpeed;
        
        [LabelText("Sprinting Speed")]
        [Range(10f, 50f), SerializeField]
        private float sprintSpeed;
        
        [LabelText("Crouching Speed")]
        [Range(2f, 25f), SerializeField] private float crouchSpeed;
        
        [LabelText("Coffin Speed")]
        [Range(1f, 25f), SerializeField] private float coffinSpeed;
        
        [LabelText("Jump Force")]
        [Range(10f, 30f), SerializeField] private float jumpForce;
        
        [LabelText("Falling Speed")]
        [Range(9.8f, 40f), SerializeField] private float fallSpeed;
        
        [LabelText("Grapple Speed")]
        [Range(10f, 50f), SerializeField] private float grappleSpeed;
        
        [Header("Input Buffer Settings")]
        [LabelText("Jump Buffer")]
        [SerializeField] private TimedInputBuffer jumpBuffer;
        
        [LabelText("Dodge Buffer")]
        [SerializeField] private TimedInputBuffer dodgeBuffer;
        
        [LabelText("Stun Buffer")]
        [SerializeField] private TimedInputBuffer stunBuffer;

        [Header("Sensors")] 
        [SerializeField] private RaycastSensor groundSensor;
        #endregion
        
        #region Public Properties
        
        //Fixed Variable Getters
        public float WalkingSpeed { get => walkSpeed;
            set => walkSpeed = value; }
        public float SprintSpeed { get => sprintSpeed;
            set => sprintSpeed = value; }
        public float CrouchSpeed { get => crouchSpeed;
            set => crouchSpeed = value; }
        public float CoffinSpeed { get => coffinSpeed;
            set => coffinSpeed = value; }
        public float JumpForce { get => jumpForce;
            set => jumpForce = value; }
        public float FallSpeed { get => fallSpeed;
            set => fallSpeed = value; }
        public float GrappleSpeed { get => grappleSpeed;
            set => grappleSpeed = value; }
        
        // Buffers Getters 
        public TimedInputBuffer JumpBuffer { get => jumpBuffer;
            set => jumpBuffer = value; }
        public TimedInputBuffer DodgeBuffer { get => dodgeBuffer;
            set => dodgeBuffer = value; }
        public TimedInputBuffer StunBuffer { get => stunBuffer;
            set => stunBuffer = value; }
        
        // Sensors Getters
        public RaycastSensor GroundSensor { get => groundSensor;
            set => groundSensor = value; }
        #endregion
    }
}