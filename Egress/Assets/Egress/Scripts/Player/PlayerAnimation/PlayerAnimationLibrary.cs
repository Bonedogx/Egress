
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Egress.Scripts.Player.PlayerAnimation {
    [CreateAssetMenu(fileName = "PlayerAnimationLibrary", menuName = "Egress/Player/Animation Library")]
    public class PlayerAnimationLibrary : ScriptableObject {
        [Serializable]
        public class AnimationEntry {
            [SerializeField] private PlayerAnimationId id;
            [SerializeField] private AnimationClip clip;
            [SerializeField] private bool loop = true;

            public PlayerAnimationId Id => id;
            public AnimationClip Clip => clip;
            public bool Loop => loop;
        }

        [Header("Animations")]
        [SerializeField] private List<AnimationEntry> animations = new();

        private Dictionary<PlayerAnimationId, AnimationEntry> _lookup;

        private void OnEnable() {
            BuildLookup();
        }

        private void OnValidate() {
            BuildLookup();
        }

        private void BuildLookup() {
            _lookup = new Dictionary<PlayerAnimationId, AnimationEntry>();

            foreach (AnimationEntry entry in animations) {
                if (entry == null || entry.Clip == null)
                    continue;

                if (_lookup.ContainsKey(entry.Id)) { Debug.LogWarning($"Duplicate animation ID '{entry.Id}' in {name}.", this);

                    continue;
                }

                _lookup.Add(entry.Id, entry);
            }
        }

        public bool TryGetAnimation(
            PlayerAnimationId id,
            out AnimationClip clip,
            out bool loop
        ) {
            EnsureLookup();

            if (_lookup.TryGetValue(id, out AnimationEntry entry)) {
                clip = entry.Clip;
                loop = entry.Loop;
                return true;
            }

            clip = null;
            loop = false;
            return false;
        }

        public AnimationClip GetClip(PlayerAnimationId id) {
            EnsureLookup();

            return _lookup.TryGetValue(id, out AnimationEntry entry)
                ? entry.Clip
                : null;
        }

        private void EnsureLookup() {
            if (_lookup == null)
                BuildLookup();
        }
    }
}
