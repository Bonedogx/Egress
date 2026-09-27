using Blackbox.Attributes;
using Blackbox.Utils;
using UnityEngine;

namespace Egress.Scripts.Player {
    [CreateAssetMenu(fileName = "PlayerControllerData", menuName = "Egress/PlayerControllerData", order = 0)]
    public class PlayerControllerData : ScriptableObject {
        #region Inspector Fields
        [Title("Player Controller Data")]
        [Header("Movement Speeds Settings")]
        [Range(5f, 50f), SerializeField] private float walkSpeed;
        
        [Range(10f, 50f), SerializeField]
        private float sprintSpeed;
        
        [Range(2f, 25f), SerializeField] private float crouchSpeed;
        
        [Range(1f, 25f), SerializeField] private float coffinSpeed;
        
        [Range(10f, 30f), SerializeField] private float jumpForce;
        
        [Range(9.8f, 40f), SerializeField] private float fallSpeed;
        
        [Range(10f, 50f), SerializeField] private float grappleSpeed;
        
        [Range(1f, 30f), SerializeField] private float rotationSpeed = 12f;
        
        [Header("Input Buffer Settings")]
        [SerializeField] private TimedInputBuffer jumpBuffer;
        
        [SerializeField] private TimedInputBuffer dodgeBuffer;
        
        [SerializeField] private TimedInputBuffer stunBuffer;

        [Header("Sensors Data")] 
        [Header("Ground Sensor")]
        [SerializeField] private float groundCastLength = 1.1f;
        [SerializeField] private LayerMask groundLayerMask;
        [SerializeField] private RaycastSensor groundSensor;

        [Header("Animation Blend Settings")] [SerializeField]
        private float animWalkVelocity = 1f;

        [SerializeField] private float animRunVelocity = 2f;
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

        public float RotationSpeed { get => rotationSpeed;
            set => rotationSpeed = value; 
        }

        public float AnimWalkVelocity {
            get => animWalkVelocity;
            set => animWalkVelocity = value;
        }

        public float AnimRunVelocity {
            get => animRunVelocity;
            set => animRunVelocity = value;
        }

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
        public float GroundCastLength { get => groundCastLength; 
            set => groundCastLength = value; }
        public LayerMask GroundLayerMask { get => groundLayerMask; 
            set => groundLayerMask = value; }
        #endregion
    }
}