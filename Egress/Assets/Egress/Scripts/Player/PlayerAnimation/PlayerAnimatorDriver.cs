using Egress.Scripts.Player.Controller;
using JetBrains.Annotations;
using UnityEngine;

namespace Egress.Scripts.Player.PlayerAnimation {
    public class PlayerAnimatorDriver : MonoBehaviour{
        #region Inspector Fields

        [SerializeField] private float crossFadeDuration = 0.25f;
        [SerializeField] private float movementDamping = 0.1f;
        [SerializeField] private float verticalVelocityDamping = 0.05f;

        #endregion
        
        #region Private Fields
        private Animator _animator;
        private PlayerController _controller;
        private PlayerCtx Context => _controller.Context;
        
        // Parameters
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        
        //Lose Animations
        private static readonly int Idle1Hash = Animator.StringToHash("Idle1");
        private static readonly int Idle2Hash = Animator.StringToHash("Idle2");
        private static readonly int Idle3Hash = Animator.StringToHash("Idle3");
        private static readonly int WallMantleHash = Animator.StringToHash("WallMantle");
        private static readonly int VaultingJump1Hash = Animator.StringToHash("VaultingJump1");
        private static readonly int VaultingJump2Hash = Animator.StringToHash("VaultingJump2");
        private static readonly int RunToStopHash = Animator.StringToHash("RunToStop");
        private static readonly int QuickRollHash = Animator.StringToHash("QuickRoll");
        private static readonly int DropKickHash = Animator.StringToHash("DropKick");
        private static readonly int FlipKickHash = Animator.StringToHash("FlipKick");
        private static readonly int WallKickHash = Animator.StringToHash("WallKick");
        private static readonly int FlyingPunchHash = Animator.StringToHash("FlyingPunch");
        private static readonly int InvertedDoubleKick = Animator.StringToHash("InvertedDoubleKick");
        private static readonly int SwimmingHash = Animator.StringToHash("Swimming");
        private static readonly int SpinFlipKickHash = Animator.StringToHash("SpinFlipKick");
        private static readonly int FallingToStopHash = Animator.StringToHash("FallingToStop");
        private static readonly int FallingToRollHash = Animator.StringToHash("FallingToRoll");
        private static readonly int CrouchCoverToStandingHash = Animator.StringToHash("CrouchCoverToStanding");
        private static readonly int StandingCoverToStandingHash = Animator.StringToHash("StandingCoverToStanding");
        private static readonly int FallingIdleHash = Animator.StringToHash("FallingIdle");
        private static readonly int JumpingUpHash = Animator.StringToHash("JumpingUp");
        
        // Blend Trees
        private static readonly int MoveBlendTreeHash = Animator.StringToHash("Base Layer.Move Blend Tree");
        private static readonly int CrouchCoverBlendTreeHash = Animator.StringToHash("Base Layer.Crouch Cover Blend Tree");
        private static readonly int StandingCoverBlendTreeHash = Animator.StringToHash("Base Layer.Standing Cover Blend Tree");

        #endregion
        
        #region Unity Lifecycle

        private void Awake() {
            _animator = GetComponent<Animator>();
            _controller = GetComponentInParent<PlayerController>();
        }

        private void Update() {
            
        }
        
        #endregion
    }
}