using SkunkWorks.Runtime;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace SkunkWorks.Booleans {
    /// <summary>
    /// The editor-only looks for special brushes: see-through red for cutters, blue for collision-only, green for triggers.
    /// Created in code and marked HideAndDontSave, so they are re-applied whenever a scene loads instead of being saved into scenes.
    /// </summary>
    internal static class BrushMaterials {
        private const string CutterName = "SkunkWorks Cutter";
        private const string CollisionName = "SkunkWorks Collision";
        private const string TriggerName = "SkunkWorks Trigger";

        private static Material _cutter;
        private static Material _collision;
        private static Material _trigger;

        public static Material Cutter() => _cutter != null ? _cutter : _cutter = GetOrCreate(CutterName, new Color(0.95f, 0.25f, 0.25f, 0.35f));
        public static Material Collision() => _collision != null ? _collision : _collision = GetOrCreate(CollisionName, new Color(0.3f, 0.6f, 1f, 0.3f));
        public static Material Trigger() => _trigger != null ? _trigger : _trigger = GetOrCreate(TriggerName, new Color(0.3f, 0.9f, 0.4f, 0.3f));

        public static bool IsSpecial(Material material) =>
            material != null && (material.name == CutterName || material.name == CollisionName || material.name == TriggerName);

        /// <summary>Makes the brush's material match its role, or back to default if it wore one of ours.</summary>
        public static void Apply(SkunkBrush brush) {
            if (!brush.TryGetComponent(out MeshRenderer meshRenderer)) return;

            Material desired = null;
            if (brush.Operation == BrushOperation.Subtract) desired = Cutter();
            else if (brush.Role == BrushRole.CollisionOnly) desired = Collision();
            else if (brush.Role == BrushRole.Trigger) desired = Trigger();

            Material current = meshRenderer.sharedMaterial;

            if (desired != null) {
                if (current != desired) meshRenderer.sharedMaterial = desired;
            }
            else if (current == null || IsSpecial(current)) {
                meshRenderer.sharedMaterial = BuiltinMaterials.defaultMaterial;
            }
        }

        private static Material GetOrCreate(string materialName, Color color) {
            // Survives domain reloads as a hidden object, so reuse it instead of leaking a new one each reload.
            foreach (Material existing in Resources.FindObjectsOfTypeAll<Material>()) {
                if (existing.name == materialName && (existing.hideFlags & HideFlags.DontSave) != 0) return existing;
            }

            return new Material(Shader.Find("Sprites/Default")) {
                name = materialName,
                hideFlags = HideFlags.HideAndDontSave,
                color = color
            };
        }
    }
}