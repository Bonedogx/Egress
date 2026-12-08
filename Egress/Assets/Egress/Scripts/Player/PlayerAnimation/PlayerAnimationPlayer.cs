
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Egress.Scripts.Player.PlayerAnimation {
    [RequireComponent(typeof(Animator))]
    public class PlayerAnimationPlayer : MonoBehaviour {
        #region Inspector Fields

        [Header("References")]
        [SerializeField] private PlayerAnimationLibrary animationLibrary;

        [Header("Playback")]
        [SerializeField, Min(0f)] private float defaultCrossFadeDuration = 0.2f;
        [SerializeField] private bool disableRootMotion = true;

        #endregion

        #region Private Fields

        private Animator _animator;

        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;

        private AnimationClipPlayable[] _clipPlayables = new AnimationClipPlayable[2];

        private bool[] _slotActive = new bool[2];

        private int _currentSlot = -1;
        private PlayerAnimationId? _currentAnimation;

        private bool _isFading;
        private float _fadeDuration;
        private float _fadeElapsed;
        private int _fadeFromSlot;
        private int _fadeToSlot;
        
        private bool[] _slotLoops = new bool[2];
        #endregion

        #region Properties

        public PlayerAnimationId? CurrentAnimation => _currentAnimation;
        public bool IsPlaying => _currentSlot >= 0 && _slotActive[_currentSlot];

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            _animator = GetComponent<Animator>();

            if (disableRootMotion)
                _animator.applyRootMotion = false;
        }

        private void OnEnable() {
            CreateGraph();
        }

        private void Update() {
            UpdateCrossFade(Time.deltaTime);
            UpdateLooping();
        }

        private void OnDisable() {
            DestroyGraph();
        }

        private void OnDestroy() {
            DestroyGraph();
        }

        #endregion

        #region Graph

        private void CreateGraph() {
            if (_graph.IsValid() || _animator == null)
                return;

            _graph = PlayableGraph.Create("Player Animation Graph");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

            _mixer = AnimationMixerPlayable.Create(_graph, 2, true);

            AnimationPlayableOutput output = 
                AnimationPlayableOutput.Create(_graph, "Player Animation Output", _animator);

            output.SetSourcePlayable(_mixer);

            _graph.Play();
        }

        private void DestroyGraph() {
            if (_graph.IsValid())
                _graph.Destroy();

            _currentSlot = -1;
            _currentAnimation = null;
            _isFading = false;

            _slotActive[0] = false;
            _slotActive[1] = false;
        }

        #endregion

        #region Playback

        public bool Play(PlayerAnimationId id) {
            return Play(id, defaultCrossFadeDuration, 1f);
        }

        public bool Play(
            PlayerAnimationId id,
            float crossFadeDuration
        ) {
            return Play(id, crossFadeDuration, 1f);
        }

        public bool Play(
            PlayerAnimationId id,
            float crossFadeDuration,
            float playbackSpeed
        ) {
            if (!_graph.IsValid())
                return false;

            if (animationLibrary == null) {
                Debug.LogError("PlayerAnimationLibrary is missing.", this);
                return false;
            }

            if (!animationLibrary.TryGetAnimation(id, out AnimationClip clip, out bool loop)) {
                Debug.LogWarning($"Animation '{id}' was not found in the library.", this);

                return false;
            }

            if (clip == null)
                return false;

            if (playbackSpeed <= 0f)
                playbackSpeed = 1f;

            // Avoid restarting the same animation unnecessarily.
            if (_currentAnimation == id && IsPlaying)
                return true;

            // Resolve any existing transition before starting another.
            ResolveCurrentFade();

            int targetSlot = _currentSlot < 0
                ? 0
                : 1 - _currentSlot;

            DestroySlot(targetSlot);

            AnimationClipPlayable playable =
                AnimationClipPlayable.Create(_graph, clip);

            
            playable.SetSpeed(playbackSpeed);
            playable.SetTime(0);
            playable.SetDuration(clip.length);
            playable.SetApplyFootIK(true);
            playable.SetApplyPlayableIK(false);
            
            _slotLoops[targetSlot] = loop;

            _graph.Connect(playable, 0, _mixer, targetSlot);

            _clipPlayables[targetSlot] = playable;
            _slotActive[targetSlot] = true;

            _mixer.SetInputWeight(targetSlot, 0f);

            if (_currentSlot < 0 || crossFadeDuration <= 0f) {
                DestroySlot(_currentSlot);

                _mixer.SetInputWeight(targetSlot, 1f);

                _currentSlot = targetSlot;
                _currentAnimation = id;
                _isFading = false;

                return true;
            }

            _fadeFromSlot = _currentSlot;
            _fadeToSlot = targetSlot;

            _fadeDuration = crossFadeDuration;
            _fadeElapsed = 0f;

            _isFading = true;

            _currentSlot = targetSlot;
            _currentAnimation = id;

            return true;
        }

        public void Stop() {
            if (!_graph.IsValid())
                return;

            DestroySlot(0);
            DestroySlot(1);

            _currentSlot = -1;
            _currentAnimation = null;
            _isFading = false;
        }

        #endregion

        #region Crossfade

        private void UpdateCrossFade(float deltaTime) {
            if (!_isFading)
                return;

            _fadeElapsed += deltaTime;

            float progress = Mathf.Clamp01(
                _fadeElapsed / _fadeDuration
            );

            _mixer.SetInputWeight(
                _fadeFromSlot,
                1f - progress
            );

            _mixer.SetInputWeight(
                _fadeToSlot,
                progress
            );

            if (progress < 1f)
                return;

            _mixer.SetInputWeight(_fadeToSlot, 1f);
            _mixer.SetInputWeight(_fadeFromSlot, 0f);

            DestroySlot(_fadeFromSlot);

            _isFading = false;
        }

        private void ResolveCurrentFade() {
            if (!_isFading)
                return;

            // Keep whichever animation currently has the greater weight.
            int dominantSlot = _mixer.GetInputWeight(0) >=
                               _mixer.GetInputWeight(1)
                ? 0
                : 1;

            int unusedSlot = 1 - dominantSlot;

            DestroySlot(unusedSlot);

            _mixer.SetInputWeight(dominantSlot, 1f);

            _currentSlot = dominantSlot;
            _isFading = false;
        }
        
        private void UpdateLooping() {
            for (int i = 0; i < _clipPlayables.Length; i++) {
                if (!_slotActive[i] || !_clipPlayables[i].IsValid())
                    continue;

                if (!_slotLoops[i])
                    continue;

                AnimationClipPlayable playable = _clipPlayables[i];

                if (playable.GetTime() >= playable.GetAnimationClip().length) {
                    playable.SetTime(0);
                }
            }
        }

        #endregion

        #region Helpers

        private void DestroySlot(int slot) {
            if (slot < 0 || slot > 1)
                return;

            if (_slotActive[slot]) {
                _graph.Disconnect(_mixer, slot);

                if (_clipPlayables[slot].IsValid())
                    _graph.DestroyPlayable(_clipPlayables[slot]);
            }

            _slotActive[slot] = false;
            _mixer.SetInputWeight(slot, 0f);
        }

        #endregion
    }
}
