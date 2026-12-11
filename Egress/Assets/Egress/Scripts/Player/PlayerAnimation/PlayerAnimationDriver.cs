using System;
using Egress.Scripts.Player.Controller;
using TMPro;
using UnityEngine;

namespace Egress.Scripts.Player.PlayerAnimation {
    [RequireComponent(typeof(Animator))]
    public class PlayerAnimationDriver : MonoBehaviour {
        #region Inspector Fields
        
        [SerializeField] private float crossFadeDuration = 0.2f;
        
        #endregion
        
        #region Private Fields

        private Animator _animator;
        private PlayerController _playerController;
        #endregion
        
        #region Animation Hashes

        private int MoveBlendHash = Animator.StringToHash("Base Layer.Move Blend Tree");
        private int Idle1Hash = Animator.StringToHash("Idle1");
        private int Idle2Hash = Animator.StringToHash("Idle2");
        private int Idle3Hash = Animator.StringToHash("Idle3");
        private int WallMantleHash = Animator.StringToHash("WallMantle");
        private int VaultingJump1Hash = Animator.StringToHash("VaultingJump1");
        private int VaultingJump2Hash = Animator.StringToHash("VaultingJump2");
        private int VaultingJump3Hash = Animator.StringToHash("VaultingJump3");
        private int RunToStop = Animator.StringToHash("RunToStop");
        private int QuickRollHash = Animator.StringToHash("QuickRoll");
        private int DropKickHash = Animator.StringToHash("DropKick");
        private int FlipKickHash = Animator.StringToHash("FlipKick");
        private int WallKickHash = Animator.StringToHash("WallKick");
        private int FlyingPunchHash = Animator.StringToHash("FlyingPunch");
        private int InvertedDoubleKickHash = Animator.StringToHash("InvertedDoubleKick");
        private int SwimmingHash = Animator.StringToHash("Swimming");
        private int SpinFlipKickHash = Animator.StringToHash("SpinFlipKick");
        private int FallingToStop = Animator.StringToHash("FallingToStop");
        private int CrouchCoverToStandingHash = Animator.StringToHash("CrouchCoverToStanding");
        private int StandingCoverToStandingHash = Animator.StringToHash("StandingCoverToStanding");
        private int FallingIdleHash = Animator.StringToHash("FallingIdle");
        private int JumpingUpHash = Animator.StringToHash("JumpingUp");
        #endregion
        
        #region Unity Lifecycle

        private void Awake() {
            _animator = GetComponent<Animator>();
        }

        private void Start() {
            _playerController = GetComponentInParent<PlayerController>();
            CrossFadeTo(Idle1Hash);
        }

        private void Update() {
            
        }
        #endregion
        
        #region Private API

        private void CrossFadeTo(int animationHash) {
            _animator.CrossFade(animationHash, crossFadeDuration);
            
        }

        private void PlayClip(int clipHash) {
            _animator.Play(clipHash);
        }
        
        #endregion
    }
}