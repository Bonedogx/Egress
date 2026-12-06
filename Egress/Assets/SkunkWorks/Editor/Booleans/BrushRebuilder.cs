using System.Collections.Generic;
using SkunkWorks.Core;
using SkunkWorks.Grid;
using SkunkWorks.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace SkunkWorks.Booleans {
    /// <summary>
    /// Keeps boolean cuts in sync with the brushes. Every 0.1s it compares each brush against a snapshot
    /// (bounds, operation, vertex count); whatever changed - moved, resized, created, deleted, disabled, flipped
    /// between Add/Subtract - marks a region dirty, and only the brushes touching that region are re-evaluated.
    /// The solid's own mesh is never modified; the cut lives in a hidden child (SkunkCutResult) and the solid's
    /// renderer is switched off while a cut exists.
    /// </summary>
    [InitializeOnLoad]
    public static class BrushRebuilder {
        private const double PollInterval = 0.1;
        private const string ResultName = "~SkunkCutResult";

        private readonly struct Snapshot {
            public readonly Bounds Bounds;
            public readonly BrushOperation Operation;
            public readonly BrushRole Role;
            public readonly bool Collides;
            public readonly int VertexCount;

            public Snapshot(SkunkBrush brush) {
                Bounds = BrushBounds.World(brush);
                Operation = brush.Operation;
                Role = brush.Role;
                Collides = brush.Collides;
                VertexCount = brush.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null
                    ? filter.sharedMesh.vertexCount
                    : 0;
            }

            public bool Matches(Snapshot other) =>
                Operation == other.Operation &&
                Role == other.Role &&
                Collides == other.Collides &&
                VertexCount == other.VertexCount &&
                (Bounds.center - other.Bounds.center).sqrMagnitude < 1e-10f &&
                (Bounds.size - other.Bounds.size).sqrMagnitude < 1e-10f;
        }

        private static readonly Dictionary<SkunkBrush, Snapshot> Known = new();
        private static double _nextPoll;
        private static bool _needsBaseline = true;
        private static bool _warnedNoSolver;
        private static readonly List<GameObject> PreviousSelection = new();
        private static readonly List<SkunkBrush> Invalidated = new();

        /// <summary>The active boolean backend. Registered by a solver assembly (see ProBuilderCsg).</summary>
        public static IBooleanSolver Solver { get; set; }

        static BrushRebuilder() {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorSceneManager.sceneOpened += (_, _) => _needsBaseline = true;
            EditorSceneManager.sceneSaving += (_, _) => ApplyAllViewStates(forceCut: true);
            EditorSceneManager.sceneSaved += _ => ApplyAllViewStates(forceCut: false);
            Selection.selectionChanged += OnSelectionChanged;
            SkunkWorksSettings.Changed += OnSettingsChanged;
        }

        /// <summary>
        /// Forces this brush (and every solid its bounds touch) to be re-evaluated on the next poll, even though its bounds didn't change.
        /// Used by edits the snapshot can't see, such as UV or material changes.
        /// </summary>
        public static void Invalidate(SkunkBrush brush) {
            if (brush != null) Invalidated.Add(brush);
        }

        [MenuItem("Tools/SkunkWorks/Rebuild All Cuts")]
        public static void RebuildAll() {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Poll(forceAll: true);
        }

        #region Polling
        private static void Tick() {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.timeSinceStartup < _nextPoll) return;

            _nextPoll = EditorApplication.timeSinceStartup + PollInterval;
            Poll(forceAll: false);
        }

        private static void Poll(bool forceAll) {
            if (_needsBaseline) {
                TakeBaseline();
                if (!forceAll) return;
            }

            var dirtyRegions = new List<Bounds>();
            var changedOperation = new List<SkunkBrush>();

            foreach (SkunkBrush brush in SkunkBrush.Active) {
                if (brush == null) continue;

                var current = new Snapshot(brush);
                if (!Known.TryGetValue(brush, out Snapshot previous)) {
                    dirtyRegions.Add(current.Bounds);
                }
                else if (!previous.Matches(current)) {
                    dirtyRegions.Add(previous.Bounds);
                    dirtyRegions.Add(current.Bounds);
                    if (previous.Operation != current.Operation || previous.Role != current.Role) changedOperation.Add(brush);
                }
                else {
                    continue;
                }

                Known[brush] = current;
            }

            CollectRemoved(dirtyRegions);

            foreach (SkunkBrush invalidated in Invalidated) {
                if (invalidated != null) dirtyRegions.Add(BrushBounds.World(invalidated));
            }

            Invalidated.Clear();

            if (!forceAll && dirtyRegions.Count == 0) return;

            foreach (SkunkBrush brush in changedOperation) ApplyOperationVisuals(brush);

            var candidates = new List<SkunkBrush>();
            foreach (SkunkBrush brush in SkunkBrush.Active) {
                if (brush == null) continue;
                if (forceAll || TouchesAny(BrushBounds.World(brush), dirtyRegions)) candidates.Add(brush);
            }

            foreach (SkunkBrush brush in candidates) {
                if (brush.Operation == BrushOperation.Add && brush.Role == BrushRole.Geometry) RebuildSolid(brush);
                else ClearResult(brush);
            }
        }

        private static void TakeBaseline() {
            Known.Clear();
            foreach (SkunkBrush brush in SkunkBrush.Active) {
                if (brush == null) continue;
                Known[brush] = new Snapshot(brush);
                BrushMaterials.Apply(brush); // The special materials aren't saved with scenes.
                ApplyViewState(brush); // A scene saved while a solid was selected would otherwise load showing its uncut mesh.
            }

            _needsBaseline = false;
        }

        private static void CollectRemoved(List<Bounds> dirtyRegions) {
            List<SkunkBrush> gone = null;

            foreach (KeyValuePair<SkunkBrush, Snapshot> pair in Known) {
                if (pair.Key == null || !pair.Key.isActiveAndEnabled) {
                    (gone ??= new List<SkunkBrush>()).Add(pair.Key);
                    dirtyRegions.Add(pair.Value.Bounds);
                }
            }

            if (gone == null) return;
            foreach (SkunkBrush brush in gone) Known.Remove(brush);
        }

        private static bool TouchesAny(Bounds bounds, List<Bounds> regions) {
            foreach (Bounds region in regions) {
                if (BrushBounds.Overlaps(bounds, region)) return true;
            }

            return false;
        }
        #endregion

        #region Rebuild
        private static void RebuildSolid(SkunkBrush solid) {
            Bounds solidBounds = BrushBounds.World(solid);
            var cutters = new List<GameObject>();

            foreach (SkunkBrush other in SkunkBrush.Active) {
                if (other == null || other == solid || other.Operation != BrushOperation.Subtract || !other.Affects(solid)) continue;
                if (BrushBounds.Overlaps(solidBounds, BrushBounds.World(other))) cutters.Add(other.gameObject);
            }

            if (cutters.Count == 0) {
                ClearResult(solid);
                return;
            }

            if (Solver == null) {
                if (!_warnedNoSolver) {
                    SkunkLog.Warning("No boolean solver registered, so cuts can't be built. Is the SkunkWorks.Editor.ProBuilderCsg assembly compiling?");
                    _warnedNoSolver = true;
                }

                return;
            }

            BooleanResult result = Solver.Subtract(solid.gameObject, cutters);
            if (result == null) {
                ClearResult(solid);
                return;
            }

            ApplyResult(solid, result);
        }

        private static void ApplyResult(SkunkBrush solid, BooleanResult result) {
            Transform holder = FindResultTransform(solid.transform);
            MeshFilter filter;
            MeshRenderer meshRenderer;

            if (holder == null) {
                var go = new GameObject(ResultName);
                go.transform.SetParent(solid.transform, false);
                go.layer = solid.gameObject.layer;
                go.AddComponent<SkunkCutResult>();
                filter = go.AddComponent<MeshFilter>();
                meshRenderer = go.AddComponent<MeshRenderer>();
                go.hideFlags = HideFlags.HideInHierarchy;
            }
            else {
                filter = holder.GetComponent<MeshFilter>();
                meshRenderer = holder.GetComponent<MeshRenderer>();
            }

            DestroyOwnedMesh(filter.sharedMesh);
            result.Mesh.name = "SkunkWorks Cut";
            filter.sharedMesh = result.Mesh;
            meshRenderer.sharedMaterials = FitMaterials(result);

            ApplyViewState(solid);
            BrushColliders.Apply(solid, refresh: true);
            MarkSceneDirty(solid);
        }

        private static void ClearResult(SkunkBrush brush) {
            Transform holder = FindResultTransform(brush.transform);
            if (holder != null) {
                if (holder.TryGetComponent(out MeshFilter filter)) DestroyOwnedMesh(filter.sharedMesh);
                Object.DestroyImmediate(holder.gameObject);
                MarkSceneDirty(brush);
            }

            SetRawVisible(brush, true);
            BrushColliders.Apply(brush, refresh: true);
        }

        private static Transform FindResultTransform(Transform parent) {
            foreach (Transform child in parent) {
                if (child.TryGetComponent(out SkunkCutResult _)) return child;
            }

            return null;
        }

        private static Material[] FitMaterials(BooleanResult result) {
            int count = Mathf.Max(1, result.Mesh.subMeshCount);
            if (result.Materials != null && result.Materials.Length == count) return result.Materials;

            Material fallback = result.Materials != null && result.Materials.Length > 0
                ? result.Materials[0]
                : BuiltinMaterials.defaultMaterial;

            var fitted = new Material[count];
            for (int i = 0; i < count; i++) fitted[i] = fallback;
            return fitted;
        }

        private static void DestroyOwnedMesh(Mesh mesh) {
            if (mesh != null && !AssetDatabase.Contains(mesh)) Object.DestroyImmediate(mesh);
        }

        private static void SetRawVisible(SkunkBrush brush, bool visible) {
            if (brush.TryGetComponent(out MeshRenderer meshRenderer) && meshRenderer.enabled != visible) {
                meshRenderer.enabled = visible;
            }
        }

        private static void MarkSceneDirty(SkunkBrush brush) {
            if (!Application.isPlaying) EditorSceneManager.MarkSceneDirty(brush.gameObject.scene);
        }

        /// <summary>Cutters get the red look, collision-only brushes the blue look; anything else goes back to the default material.</summary>
        private static void ApplyOperationVisuals(SkunkBrush brush) => BrushMaterials.Apply(brush);

        #region Cut / uncut view state
        /// <summary>
        /// A solid with a cut shows either its cut result (normal) or its raw mesh (while selected, so ProBuilder edits are
        /// visible). forceCut ignores selection - used before saving and entering play mode so the cut is what gets serialized.
        /// </summary>
        private static void ApplyViewState(SkunkBrush brush, bool forceCut = false) {
            Transform holder = FindResultTransform(brush.transform);
            if (holder == null) {
                SetRawVisible(brush, true);
                return;
            }

            bool editingRaw = !forceCut &&
                              SkunkWorksSettings.instance.ShowUncutWhenSelected &&
                              Selection.Contains(brush.gameObject);
            bool showCut = !editingRaw;

            SetRawVisible(brush, !showCut);
            if (holder.TryGetComponent(out MeshRenderer resultRenderer) && resultRenderer.enabled != showCut) {
                resultRenderer.enabled = showCut;
            }
        }

        private static void ApplyAllViewStates(bool forceCut) {
            foreach (SkunkBrush brush in SkunkBrush.Active) {
                if (brush != null) ApplyViewState(brush, forceCut);
            }
        }

        private static void OnSelectionChanged() {
            RedirectResultSelection();

            var affected = new HashSet<GameObject>(PreviousSelection);
            PreviousSelection.Clear();
            foreach (GameObject selected in Selection.gameObjects) {
                affected.Add(selected);
                PreviousSelection.Add(selected);
            }

            foreach (GameObject go in affected) {
                if (go != null && go.TryGetComponent(out SkunkBrush brush)) ApplyViewState(brush);
            }
        }

        private static void OnSettingsChanged() {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) ApplyAllViewStates(forceCut: false);
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state) {
            _needsBaseline = true;
            if (state == PlayModeStateChange.ExitingEditMode) ApplyAllViewStates(forceCut: true);
            else if (state == PlayModeStateChange.EnteredEditMode) ApplyAllViewStates(forceCut: false);
        }
        #endregion

        /// <summary>The cut mesh is generated, so clicking it selects the solid that owns it instead.</summary>
        private static void RedirectResultSelection() {
            GameObject selected = Selection.activeGameObject;
            if (selected == null || selected.transform.parent == null) return;
            if (selected.TryGetComponent(out SkunkCutResult _)) Selection.activeGameObject = selected.transform.parent.gameObject;
        }
        #endregion
    }
}