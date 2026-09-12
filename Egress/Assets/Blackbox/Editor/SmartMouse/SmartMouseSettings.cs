using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.SmartMouse {
    /// <summary>
    /// EditorPrefs-backed settings for hover selection. Kept separate from SmartMouseHoverSelector so
    /// future Smart Mouse features (Surface Snapping, extendable context menu) can share the same prefs file.
    /// </summary>
    public static class SmartMouseSettings {
        #region Private Constants
        private const string EnabledKey = "Blackbox.SmartMouse.HoverSelect.Enabled";
        private const string HoverKeyKey = "Blackbox.SmartMouse.HoverSelect.HoverKey";
        private const string MaxTrianglesKey = "Blackbox.SmartMouse.HoverSelect.MaxTriangles";
        private const string MaxDistanceKey = "Blackbox.SmartMouse.HoverSelect.MaxDistance";
        private const string AlignToNormalKey = "Blackbox.SmartMouse.SurfaceSnap.AlignToNormal";
        private const string SurfaceOffsetKey = "Blackbox.SmartMouse.SurfaceSnap.SurfaceOffset";
        private const string PhysicsDropMaxSecondsKey = "Blackbox.SmartMouse.PhysicsDrop.MaxSeconds";
        private const string PhysicsDropSleepThresholdKey = "Blackbox.SmartMouse.PhysicsDrop.SleepThreshold";
        #endregion

        #region Public API
        /// <summary>Master toggle - hover selection does nothing at all while this is false.</summary>
        public static bool HoverSelectEnabled {
            get => EditorPrefs.GetBool(EnabledKey, true);
            set => EditorPrefs.SetBool(EnabledKey, value);
        }

        /// <summary>Key that must be held for hover highlighting, scroll-cycling, and click-to-select to activate.</summary>
        public static KeyCode HoverKey {
            get => (KeyCode)EditorPrefs.GetInt(HoverKeyKey, (int)KeyCode.V);
            set => EditorPrefs.SetInt(HoverKeyKey, (int)value);
        }

        /// <summary>Meshes with more triangles than this are skipped by the raycaster as a perf guard.</summary>
        public static int MaxTriangleCount {
            get => EditorPrefs.GetInt(MaxTrianglesKey, 50000);
            set => EditorPrefs.SetInt(MaxTrianglesKey, value);
        }

        /// <summary>Candidates whose renderer bounds are farther than this from the ray origin are skipped.</summary>
        public static float MaxRaycastDistance {
            get => EditorPrefs.GetFloat(MaxDistanceKey, 500f);
            set => EditorPrefs.SetFloat(MaxDistanceKey, value);
        }

        /// <summary>Whether Surface Snap reorients the object's up-axis to the surface normal while dragging.
        /// Only applies when exactly one object is selected - see SmartMouseSurfaceSnapTool for why.</summary>
        public static bool AlignToNormal {
            get => EditorPrefs.GetBool(AlignToNormalKey, true);
            set => EditorPrefs.SetBool(AlignToNormalKey, value);
        }

        /// <summary>Distance to push the snapped position back along the surface normal - handy for
        /// avoiding z-fighting/clipping when an object's pivot sits at its base.</summary>
        public static float SurfaceOffset {
            get => EditorPrefs.GetFloat(SurfaceOffsetKey, 0f);
            set => EditorPrefs.SetFloat(SurfaceOffsetKey, value);
        }

        /// <summary>Physics Drop gives up and bakes in whatever position it has reached after this many
        /// simulated seconds, so an object that never settles (falls forever) doesn't hang the editor.</summary>
        public static float PhysicsDropMaxSeconds {
            get => EditorPrefs.GetFloat(PhysicsDropMaxSecondsKey, 8f);
            set => EditorPrefs.SetFloat(PhysicsDropMaxSecondsKey, Mathf.Max(0.1f, value));
        }

        /// <summary>Below this linear velocity (units/sec), a dropped Rigidbody counts as "at rest".</summary>
        public static float PhysicsDropSleepThreshold {
            get => EditorPrefs.GetFloat(PhysicsDropSleepThresholdKey, 0.05f);
            set => EditorPrefs.SetFloat(PhysicsDropSleepThresholdKey, Mathf.Max(0f, value));
        }
        #endregion

        #region Menu
        private const string ToggleMenuPath = "Tools/Blackbox/Smart Mouse/Toggle Hover Select";

        [MenuItem(ToggleMenuPath, false, 0)]
        private static void ToggleHoverSelect() => HoverSelectEnabled = !HoverSelectEnabled;

        [MenuItem(ToggleMenuPath, true)]
        private static bool ToggleHoverSelectValidate() {
            Menu.SetChecked(ToggleMenuPath, HoverSelectEnabled);
            return true;
        }
        #endregion
    }
}