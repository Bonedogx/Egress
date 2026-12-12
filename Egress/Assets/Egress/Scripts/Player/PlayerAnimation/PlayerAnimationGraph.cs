using Blackbox.Core.Logger;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Egress.Scripts.Player.PlayerAnimation {
    public class PlayerAnimationGraph {
        private PlayableGraph _graph;
        private AnimationMixerPlayable _rootMixer;

        private Animator _animator;
        
        public bool IsValid => _graph.IsValid();

        public void Initialize(Animator animator) {
            if (animator == null) {
                CustomLogger.LogError(true, "PlayerAnimationGraph requires an Animator");
                return;
            }
            
            _animator = animator;
            
            _graph = PlayableGraph.Create("Player Animation Graph");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

            _rootMixer = AnimationMixerPlayable.Create(_graph, 1);

            AnimationPlayableOutput output
                = AnimationPlayableOutput.Create(_graph, "Player Animation Output", _animator);
            
            output.SetSourcePlayable(_rootMixer);
            
            _graph.Play();
        }

        public void Dispose() {
            if (_graph.IsValid()) {
                _graph.Destroy();
            }
            
            _animator = null;
        }
    }
}