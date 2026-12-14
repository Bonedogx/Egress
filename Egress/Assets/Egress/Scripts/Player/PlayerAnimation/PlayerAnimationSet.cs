using UnityEngine;

namespace Egress.Scripts.Player.PlayerAnimation {
    [CreateAssetMenu(menuName = "Egress/Player/Animation Set", fileName = "PlayerAnimationSet")]
    public class PlayerAnimationSet : ScriptableObject{
        #region Locomotion

        [Header("Locomotion - Idles")] 
        public AnimationClip idle1;
        public AnimationClip idle2;
        public AnimationClip idle3;

        [Header("Locomotion - Walking")] 
        public AnimationClip walkForward;
        public AnimationClip walkLeft;
        public AnimationClip walkRight;
        
        [Header("Locomotion - Running")]
        public AnimationClip runForward;
        public AnimationClip runLeft;
        public AnimationClip runRight;
        
        [Header("Locomotion - Crouching")]
        public AnimationClip crouchIdle;
        public AnimationClip crouchWalk;
        
        [Header("Locomotion - Sliding")]
        public AnimationClip slideStart;
        public AnimationClip slideLoop;
        public AnimationClip slideExit;

        [Header("Locomotion - Airborne")]
        public AnimationClip jumping;
        public AnimationClip falling;

        [Header("Locomotion - Traversal")]
        public AnimationClip mantle;
        
        [Header("Combat")]
        public AnimationClip attack;
        [Range(0f, 1f)]
        [Tooltip("Normalized point in the attack animation when the hit is checked.")]
        public float attackImpactTime = 0.45f;
        
        [Header("Death")]
        public AnimationClip death;
        #endregion
    }
}