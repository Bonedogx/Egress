using Blackbox.Core.Attributes;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// Plays the particles, sounds and screen effects of whatever weather is active. In UpdateFXWeights it
    /// turns the active profiles' weights into per-layer weights (merging layers that share an asset); in
    /// PropagateVariables it applies them with a short fade; in PostUpdate it moves followed particles to
    /// the follow target. Runs at Order 20.
    /// </summary>
    /// <remarks>
    /// To slant rain with the wind, give the prefab's particle systems the External Forces module and
    /// assign a WindZone to the WindModule.
    /// </remarks>
    [RequiresWeatherModule(typeof(WeatherProfileModule))]
    [AddComponentMenu("Blackbox/Weather/Modules/Weather FX Module")]
    public class WeatherFXModule : WeatherModule {
        #region Inspector
        [Title("Follow")]
        [SerializeField, Tooltip("Particles with Follow Target on stay around this object. Empty = the main camera.")]
        private Transform followTarget;

        [Title("Blending")]
        [SerializeField, Min(0f), Tooltip("Seconds for a layer to fade fully in or out. Smooths snaps and short weather changes. 0 = none.")]
        private float fadeSeconds = 1.5f;

        [Title("Audio")]
        [SerializeField] private AudioMixerGroup mixerGroup;
        [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;

        [Title("Screen")]
        [SerializeField, Tooltip("Priority of the weather Volumes. Higher wins over your own volumes.")]
        private float volumePriority = 10f;
        #endregion

        #region Private Fields
        private WeatherProfileModule profiles;
        private Transform root;
        private ParticleFXRunner particles;
        private AudioFXRunner audio;
        private VolumeFXRunner volumes;
        private Camera cachedCamera;
        #endregion

        #region Public State
        public override int Order => 20;
        public float MasterVolume { get => masterVolume; set => masterVolume = Mathf.Clamp01(value); }
        public Transform FollowTarget { get => followTarget; set => followTarget = value; }
        #endregion

        #region WeatherModule
        protected override void OnAttached() {
            profiles = Hub.GetModule<WeatherProfileModule>();
            if (!Application.isPlaying) return; // edit-mode preview skips particles, audio and volumes

            root = new GameObject("Weather FX").transform;
            root.SetParent(transform, false);
            particles = new ParticleFXRunner(root);
            audio = new AudioFXRunner(root);
            volumes = new VolumeFXRunner(root);
        }

        protected override void OnDetached() {
            particles?.Dispose();
            audio?.Dispose();
            volumes?.Dispose();
            particles = null;
            audio = null;
            volumes = null;

            if (root != null) {
                if (Application.isPlaying) Object.Destroy(root.gameObject);
                else Object.DestroyImmediate(root.gameObject);
            }

            root = null;
            profiles = null;
        }

        protected override void OnUpdateFXWeights(WeatherFrameContext context) {
            if (particles == null) return;
            particles.BeginFrame();
            audio.BeginFrame();
            volumes.BeginFrame();

            var active = profiles.EffectiveProfiles;
            for (int i = 0; i < active.Count; i++) {
                WeatherFXProfile fx = active[i].Profile.FX;
                if (fx == null) continue;
                float weight = active[i].Weight;

                for (int p = 0; p < fx.Particles.Count; p++) particles.Accumulate(fx.Particles[p], weight);
                for (int a = 0; a < fx.Audio.Count; a++) {
                    AudioFXLayer layer = fx.Audio[a];
                    if (layer != null) audio.Accumulate(layer.Clip, weight * layer.Volume);
                }
                for (int v = 0; v < fx.Volumes.Count; v++) volumes.Accumulate(fx.Volumes[v], weight);
            }
        }

        protected override void OnPropagateVariables(WeatherFrameContext context) {
            if (particles == null) return;
            particles.Apply(context.DeltaTime, fadeSeconds);
            audio.Apply(context.DeltaTime, fadeSeconds, masterVolume, mixerGroup);
            volumes.Apply(context.DeltaTime, fadeSeconds, volumePriority);
        }

        protected override void OnPostUpdate(WeatherFrameContext context) => particles?.Follow(ResolveTarget());
        #endregion

        #region Private API
        private Transform ResolveTarget() {
            if (followTarget) return followTarget;
            if (!cachedCamera) cachedCamera = Camera.main;
            return cachedCamera ? cachedCamera.transform : null;
        }
        #endregion
    }
}