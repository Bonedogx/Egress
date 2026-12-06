using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.Audio.Zones {
    /// <summary>EditorPrefs-backed settings shared by every AudioZone's Drawing Mode.</summary>
    public static class AudioZoneDrawSettings {
        private const string Prefix = "Blackbox.AudioZone.Draw.";

        /// <summary>Hold the mouse down and drag to lay points continuously.</summary>
        public static bool FreehandMode {
            get => EditorPrefs.GetBool(Prefix + "Freehand", false);
            set => EditorPrefs.SetBool(Prefix + "Freehand", value);
        }

        /// <summary>Minimum distance (metres) between points laid down in Freehand Mode.</summary>
        public static float FreehandSpacing {
            get => EditorPrefs.GetFloat(Prefix + "FreehandSpacing", 0.5f);
            set => EditorPrefs.SetFloat(Prefix + "FreehandSpacing", Mathf.Max(0.05f, value));
        }

        /// <summary>Place points on mesh triangles (no collider needed).</summary>
        public static bool DrawOnMesh {
            get => EditorPrefs.GetBool(Prefix + "OnMesh", true);
            set => EditorPrefs.SetBool(Prefix + "OnMesh", value);
        }

        /// <summary>Place points on colliders. Colliders win over meshes when both are enabled.</summary>
        public static bool DrawOnCollider {
            get => EditorPrefs.GetBool(Prefix + "OnCollider", true);
            set => EditorPrefs.SetBool(Prefix + "OnCollider", value);
        }

        /// <summary>Metres added above the surface a point lands on.</summary>
        public static float HeightOffset {
            get => EditorPrefs.GetFloat(Prefix + "HeightOffset", 0f);
            set => EditorPrefs.SetFloat(Prefix + "HeightOffset", value);
        }
    }
}