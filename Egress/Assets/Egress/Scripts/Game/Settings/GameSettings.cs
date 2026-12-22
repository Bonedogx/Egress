using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Egress.Scripts.UI {
    /// <summary>
    /// Player settings persisted in PlayerPrefs and applied immediately on change.
    /// <para>
    /// Audio: master volume drives <see cref="AudioListener.volume"/>; music and SFX volumes are
    /// stored here so the audio owner can read them (mixer wiring is deliberately out of scope).
    /// Video: fullscreen, resolution, vsync, quality level and FPS cap apply directly to Unity's
    /// display/quality settings. Gameplay: mouse sensitivity and invert-Y are stored for the
    /// player/camera code to consume - Unity has no global setting for either.
    /// </para>
    /// </summary>
    [AutoStaticsCleanup]
    public static class GameSettings {
        #region Preference Keys

        // Audio
        private const string MasterVolumeKey = "settings_master_volume";
        private const string MusicVolumeKey = "settings_music_volume";
        private const string SfxVolumeKey = "settings_sfx_volume";

        // Video
        private const string FullscreenKey = "settings_fullscreen";
        private const string ResolutionWidthKey = "settings_resolution_width";
        private const string ResolutionHeightKey = "settings_resolution_height";
        private const string VsyncKey = "settings_vsync";
        private const string QualityLevelKey = "settings_quality_level";
        private const string FpsCapKey = "settings_fps_cap";

        // Gameplay
        private const string MouseSensitivityKey = "settings_mouse_sensitivity";
        private const string InvertYKey = "settings_invert_y";

        #endregion

        #region Defaults

        private const float DefaultVolume = 0.75f;
        private const bool DefaultFullscreen = true;
        private const int DefaultWidth = 1920;
        private const int DefaultHeight = 1080;
        private const bool DefaultVsync = false;
        private const int DefaultFpsCap = 0; // 0 = uncapped
        private const float DefaultMouseSensitivity = 1f;
        private const bool DefaultInvertY = false;

        private const float MinMouseSensitivity = 0.1f;
        private const float MaxMouseSensitivity = 3f;

        #endregion

        #region Private Fields

        private static bool _loaded;

        private static float _masterVolume = DefaultVolume;
        private static float _musicVolume = DefaultVolume;
        private static float _sfxVolume = DefaultVolume;
        private static float _mouseSensitivity = DefaultMouseSensitivity;
        private static bool _invertY = DefaultInvertY;

        #endregion

        #region Audio Properties

        /// <summary>0..1, applied to <see cref="AudioListener.volume"/> on change.</summary>
        public static float MasterVolume {
            get {
                EnsureLoaded();
                return _masterVolume;
            }
            set {
                EnsureLoaded();
                _masterVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MasterVolumeKey, _masterVolume);
                AudioListener.volume = _masterVolume;
            }
        }

        /// <summary>0..1. Stored for the audio owner to consume; no mixer is touched here yet.</summary>
        public static float MusicVolume {
            get {
                EnsureLoaded();
                return _musicVolume;
            }
            set {
                EnsureLoaded();
                _musicVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicVolumeKey, _musicVolume);
            }
        }

        /// <summary>0..1. Stored for the audio owner to consume; no mixer is touched here yet.</summary>
        public static float SfxVolume {
            get {
                EnsureLoaded();
                return _sfxVolume;
            }
            set {
                EnsureLoaded();
                _sfxVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(SfxVolumeKey, _sfxVolume);
            }
        }

        #endregion

        #region Video Properties

        /// <summary>Toggles <see cref="Screen.fullScreen"/> at runtime and persists the choice.</summary>
        public static bool Fullscreen {
            get {
                EnsureLoaded();
                return Screen.fullScreen;
            }
            set {
                EnsureLoaded();
                Screen.fullScreen = value;
                PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
            }
        }

        /// <summary>Current display width in pixels (live value from the display).</summary>
        public static int ResolutionWidth => Screen.width;

        /// <summary>Current display height in pixels (live value from the display).</summary>
        public static int ResolutionHeight => Screen.height;

        /// <summary>
        /// Persists and applies a resolution. Use this (instead of the width/height properties)
        /// when both change together, e.g. from a resolution dropdown.
        /// </summary>
        public static void SetResolution(int width, int height) {
            EnsureLoaded();

            PlayerPrefs.SetInt(ResolutionWidthKey, width);
            PlayerPrefs.SetInt(ResolutionHeightKey, height);

            ApplyResolution(width, height);
        }

        /// <summary>Toggles <see cref="QualitySettings.vSyncCount"/> between 0 and 1 and persists the choice.</summary>
        public static bool Vsync {
            get {
                EnsureLoaded();
                return QualitySettings.vSyncCount > 0;
            }
            set {
                EnsureLoaded();
                QualitySettings.vSyncCount = value ? 1 : 0;
                PlayerPrefs.SetInt(VsyncKey, value ? 1 : 0);
            }
        }

        /// <summary>
        /// Index into <see cref="QualitySettings.levels"/>, applied with expensive changes enabled
        /// and persisted.
        /// </summary>
        public static int QualityLevel {
            get {
                EnsureLoaded();
                return QualitySettings.GetQualityLevel();
            }
            set {
                EnsureLoaded();

                int clamped = Mathf.Clamp(value, 0, QualitySettings.GetQualityLevel() - 1);
                QualitySettings.SetQualityLevel(clamped, applyExpensiveChanges: true);
                PlayerPrefs.SetInt(QualityLevelKey, clamped);
            }
        }

        /// <summary>
        /// 0 = uncapped; otherwise a target frame rate applied to
        /// <see cref="Application.targetFrameRate"/>.
        /// </summary>
        public static int FpsCap {
            get {
                EnsureLoaded();
                return Application.targetFrameRate < 0 ? 0 : Application.targetFrameRate;
            }
            set {
                EnsureLoaded();

                int capped = Mathf.Max(0, value);
                Application.targetFrameRate = capped > 0 ? capped : -1;
                PlayerPrefs.SetInt(FpsCapKey, capped);
            }
        }

        #endregion

        #region Gameplay Properties

        /// <summary>
        /// Mouse look multiplier (clamped 0.1..3). Unity has no global sensitivity setting -
        /// the player/camera code reads this and scales raw mouse delta by it.
        /// </summary>
        public static float MouseSensitivity {
            get {
                EnsureLoaded();
                return _mouseSensitivity;
            }
            set {
                EnsureLoaded();
                _mouseSensitivity = Mathf.Clamp(value, MinMouseSensitivity, MaxMouseSensitivity);
                PlayerPrefs.SetFloat(MouseSensitivityKey, _mouseSensitivity);
            }
        }

        /// <summary>Invert vertical mouse look. Stored for the camera code to consume.</summary>
        public static bool InvertY {
            get {
                EnsureLoaded();
                return _invertY;
            }
            set {
                EnsureLoaded();
                _invertY = value;
                PlayerPrefs.SetInt(InvertYKey, value ? 1 : 0);
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Restores every setting to its default and applies it. Quality is intentionally left
        /// alone - the right level depends on the user's GPU.
        /// </summary>
        public static void ResetToDefaults() {
            MasterVolume = DefaultVolume;
            MusicVolume = DefaultVolume;
            SfxVolume = DefaultVolume;

            Fullscreen = DefaultFullscreen;
            SetResolution(DefaultWidth, DefaultHeight);
            Vsync = DefaultVsync;
            FpsCap = DefaultFpsCap;

            MouseSensitivity = DefaultMouseSensitivity;
            InvertY = DefaultInvertY;
        }

        #endregion

        #region Private API

        private static void EnsureLoaded() {
            if (_loaded)
                return;

            _loaded = true;

            _masterVolume = PlayerPrefs.GetFloat(MasterVolumeKey, DefaultVolume);
            _musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, DefaultVolume);
            _sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, DefaultVolume);
            _mouseSensitivity = PlayerPrefs.GetFloat(MouseSensitivityKey, DefaultMouseSensitivity);
            _invertY = PlayerPrefs.GetInt(InvertYKey, DefaultInvertY ? 1 : 0) == 1;

            AudioListener.volume = _masterVolume;

            if (PlayerPrefs.HasKey(FullscreenKey))
                Screen.fullScreen = PlayerPrefs.GetInt(FullscreenKey) == 1;

            if (PlayerPrefs.HasKey(VsyncKey))
                QualitySettings.vSyncCount = PlayerPrefs.GetInt(VsyncKey) == 1 ? 1 : 0;

            if (PlayerPrefs.HasKey(QualityLevelKey)) {
                int quality = Mathf.Clamp(PlayerPrefs.GetInt(QualityLevelKey), 0, QualitySettings.GetQualityLevel() - 1);
                QualitySettings.SetQualityLevel(quality, applyExpensiveChanges: true);
            }

            if (PlayerPrefs.HasKey(FpsCapKey)) {
                int cap = Mathf.Max(0, PlayerPrefs.GetInt(FpsCapKey));
                Application.targetFrameRate = cap > 0 ? cap : -1;
            }

            // Only override the display mode when a resolution was actually saved.
            if (PlayerPrefs.HasKey(ResolutionWidthKey) && PlayerPrefs.HasKey(ResolutionHeightKey)) {
                SetResolution(PlayerPrefs.GetInt(ResolutionWidthKey, DefaultWidth),
                              PlayerPrefs.GetInt(ResolutionHeightKey, DefaultHeight));
            }
        }

        /// <summary>
        /// Applies a resolution only when the display actually supports it, so a stale or
        /// impossible saved value can never leave the game stuck on a bad mode.
        /// </summary>
        private static void ApplyResolution(int width, int height) {
            foreach (Resolution resolution in Screen.resolutions) {
                if (resolution.width == width && resolution.height == height) {
                    Screen.SetResolution(width, height, Screen.fullScreen);
                    return;
                }
            }
        }

        #endregion
    }
}