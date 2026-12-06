using System;
using System.Collections.Generic;
using SkunkWorks.Booleans;
using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;
using Object = UnityEngine.Object;

namespace SkunkWorks.Tools.Surface {
    /// <summary>
    /// All per-face UV and material edits. Every edit is one undo step, rebuilds the ProBuilder mesh, and tells BrushRebuilder
    /// to redo the cut so a cut solid picks up the new UVs/material (the boolean copies them from the raw mesh).
    /// </summary>
    [InitializeOnLoad]
    internal static class SurfaceEditor {
        private static AutoUnwrapSettings? copiedSettings;
        private static Material copiedMaterial;

        public static bool HasCopy => copiedSettings.HasValue;

        static SurfaceEditor() => Undo.undoRedoPerformed += OnUndoRedo;

        #region UV settings
        public static void SetShift(float? u, float? v) => Modify("Shift UV", s => {
            Vector2 offset = s.offset;
            if (u.HasValue) offset.x = u.Value;
            if (v.HasValue) offset.y = v.Value;
            s.offset = offset;
            return s;
        });

        public static void SetScale(float? u, float? v) => Modify("Scale UV", s => {
            Vector2 scale = s.scale;
            if (u.HasValue) scale.x = u.Value;
            if (v.HasValue) scale.y = v.Value;
            s.scale = scale;
            return s;
        });

        public static void SetRotation(float degrees) => Modify("Rotate UV", s => {
            s.rotation = degrees;
            return s;
        });

        public static void AddRotation(float degrees) => Modify("Rotate UV", s => {
            s.rotation = Mathf.Repeat(s.rotation + degrees, 360f);
            return s;
        });

        public static void SetFlipU(bool value) => Modify("Flip UV", s => {
            s.flipU = value;
            return s;
        });

        public static void SetFlipV(bool value) => Modify("Flip UV", s => {
            s.flipV = value;
            return s;
        });

        public static void SetSwap(bool value) => Modify("Swap UV", s => {
            s.swapUV = value;
            return s;
        });

        /// <summary>World-space UVs tile seamlessly across touching brushes, the way Hammer's world alignment does.</summary>
        public static void SetWorldSpace(bool value) => Modify("UV Alignment", s => {
            s.useWorldSpace = value;
            return s;
        });

        public static void SetFill(AutoUnwrapSettings.Fill fill) => Modify("UV Fill", s => {
            s.fill = fill;
            return s;
        });

        public static void ResetSurface() => Modify("Reset UV", s => {
            s.offset = Vector2.zero;
            s.scale = Vector2.one;
            s.rotation = 0f;
            s.flipU = false;
            s.flipV = false;
            s.swapUV = false;
            s.fill = AutoUnwrapSettings.Fill.Tile;
            return s;
        });
        #endregion

        #region Material / copy / paste
        public static void ApplyMaterial(Material material) => ApplyMaterialTo(SurfaceSelection.Entries, material);

        public static void CopyFromFirst() {
            var entries = SurfaceSelection.Entries;
            if (entries.Count == 0) return;

            copiedSettings = entries[0].Face.uv;
            copiedMaterial = MaterialOf(entries[0]);
            SurfaceSelection.RaiseChanged(); // Lets the panel enable its Paste button.
        }

        public static void PasteToSelection() => PasteTo(SurfaceSelection.Entries);

        public static void PasteToFace(FacePick pick) => PasteTo(new[] { new SurfaceSelection.Entry(pick) });

        private static void PasteTo(IReadOnlyList<SurfaceSelection.Entry> targets) {
            if (!copiedSettings.HasValue) return;

            AutoUnwrapSettings settings = copiedSettings.Value;
            ModifyEntries(targets, "Paste Surface", _ => settings);
            if (copiedMaterial != null) ApplyMaterialTo(targets, copiedMaterial);
        }

        private static void ApplyMaterialTo(IReadOnlyList<SurfaceSelection.Entry> targets, Material material) {
            if (material == null || targets.Count == 0) return;

            RecordMeshes(targets, "Apply Material");

            var facesByMesh = new Dictionary<ProBuilderMesh, List<Face>>();
            foreach (SurfaceSelection.Entry entry in targets) {
                if (!facesByMesh.TryGetValue(entry.Mesh, out List<Face> faces)) facesByMesh[entry.Mesh] = faces = new List<Face>();
                faces.Add(entry.Face);
            }

            foreach (KeyValuePair<ProBuilderMesh, List<Face>> pair in facesByMesh) pair.Key.SetMaterial(pair.Value, material);

            Commit(targets);
        }

        private static Material MaterialOf(SurfaceSelection.Entry entry) {
            if (!entry.Mesh.TryGetComponent(out MeshRenderer meshRenderer)) return null;

            Material[] materials = meshRenderer.sharedMaterials;
            int index = entry.Face.submeshIndex;
            return index >= 0 && index < materials.Length ? materials[index] : null;
        }
        #endregion

        #region Plumbing
        private static void Modify(string label, Func<AutoUnwrapSettings, AutoUnwrapSettings> change) =>
            ModifyEntries(SurfaceSelection.Entries, label, change);

        private static void ModifyEntries(IReadOnlyList<SurfaceSelection.Entry> targets, string label,
            Func<AutoUnwrapSettings, AutoUnwrapSettings> change) {
            if (targets.Count == 0) return;

            RecordMeshes(targets, label);
            for (int i = 0; i < targets.Count; i++) targets[i].Face.uv = change(targets[i].Face.uv);
            Commit(targets);
        }

        /// <summary>Records the ProBuilder data, the generated Unity mesh and the renderer so one Ctrl+Z restores everything.</summary>
        private static void RecordMeshes(IReadOnlyList<SurfaceSelection.Entry> targets, string label) {
            var objects = new List<Object>();
            var seen = new HashSet<ProBuilderMesh>();

            foreach (SurfaceSelection.Entry entry in targets) {
                if (!seen.Add(entry.Mesh)) continue;

                objects.Add(entry.Mesh);
                if (entry.Mesh.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null) objects.Add(filter.sharedMesh);
                if (entry.Mesh.TryGetComponent(out MeshRenderer meshRenderer)) objects.Add(meshRenderer);
            }

            Undo.RecordObjects(objects.ToArray(), label);
        }

        private static void Commit(IReadOnlyList<SurfaceSelection.Entry> targets) {
            var done = new HashSet<ProBuilderMesh>();

            foreach (SurfaceSelection.Entry entry in targets) {
                if (!done.Add(entry.Mesh)) continue;

                entry.Mesh.ToMesh();
                entry.Mesh.Refresh();
                BrushRebuilder.Invalidate(entry.Brush);
            }

            SurfaceSelection.RaiseChanged();
        }

        private static void OnUndoRedo() {
            foreach (SurfaceSelection.Entry entry in SurfaceSelection.Entries) BrushRebuilder.Invalidate(entry.Brush);
            SurfaceSelection.RaiseChanged();
        }
        #endregion
    }
}