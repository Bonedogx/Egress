using System.Collections.Generic;
using Blackbox.Core.Serialization;
using UnityEditor.Animations;
using UnityEngine;

[CreateAssetMenu(fileName = "PlayerAnimationData", menuName = "Scriptable Objects/PlayerAnimationData")]
public class PlayerAnimationData : ScriptableObject {
    #region Idle Clips
    [Header("Idle List")]
    [SerializeField] public Dictionary<string, AnimationClip> _idleClips = new();

    [SerializeField] public BlendTree _moveBlendTree = new();
    #endregion
}