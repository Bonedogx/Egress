using SkunkWorks.Grid;
using SkunkWorks.Core;
using SkunkWorks.Openings;
using SkunkWorks.Runtime;
using SkunkWorks.Tools.Brush;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkunkWorks.Tools.Opening {
    /// <summary>
    /// Drop doors and windows onto walls. Pick a preset (or your own opening prefab) in the window, hover a wall to see
    /// the footprint, and click. The opening is aligned to the wall, snapped to the grid, and (if enabled) fitted to the wall's
    /// thickness so it cuts through and stops. Move or delete the opening afterward and the wall follows.
    /// </summary>
    public sealed class OpeningMode : IToolMode, ISceneInputHandler, ISceneGizmoRenderer {
        public const string ModeId = "skunkworks.opening";

        private static readonly Color PreviewColor = new(0.95f, 0.25f, 0.25f, 1f);

        private FaceHit _hover;
        private bool _hasHover;

        public string Id => ModeId;
        public string DisplayName => "Opening";
        public string Tooltip => "Hover a wall and click to place the door/window chosen in the window.";
        public int Order => 60;

        public void OnEnter() => _hasHover = false;
        public void OnExit() => _hasHover = false;

        #region Input
        public void HandleInput(SceneView sceneView, Event e) {
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            sceneView.wantsMouseMove = true;

            switch (e.type) {
                case EventType.Layout:
                    HandleUtility.AddDefaultControl(controlId);
                    break;

                case EventType.MouseMove:
                    _hasHover = BrushPicker.TryPickFace(e.mousePosition, out _hover);
                    sceneView.Repaint();
                    break;

                case EventType.MouseDown when e.button == 0 && !e.alt:
                    if (BrushPicker.TryPickFace(e.mousePosition, out FaceHit hit)) Place(hit);
                    e.Use();
                    sceneView.Repaint();
                    break;
            }
        }
        #endregion

        #region Rendering
        public void DrawGizmos(SceneView sceneView) {
            if (!_hasHover) return;

            GetFootprint(out Vector3 size, out SkunkOpening.PivotMode pivot);

            Vector3 position = SkunkWorksSettings.instance.Snap(_hover.Point);
            Quaternion rotation = Quaternion.LookRotation(_hover.Normal, UpFor(_hover.Normal));
            Vector3 center = new(0f, pivot == SkunkOpening.PivotMode.BottomCenter ? size.y * 0.5f : 0f, 0f);

            Matrix4x4 previousMatrix = Handles.matrix;
            Color previousColor = Handles.color;
            Handles.matrix = Matrix4x4.TRS(position, rotation, Vector3.one);
            Handles.color = PreviewColor;
            Handles.DrawWireCube(center, size);
            Handles.matrix = previousMatrix;
            Handles.color = previousColor;
        }

        /// <summary>Size and pivot of what will be placed: the chosen prefab's opening if there is one, otherwise the preset.</summary>
        private static void GetFootprint(out Vector3 size, out SkunkOpening.PivotMode pivot) {
            SkunkWorksSettings settings = SkunkWorksSettings.instance;
            SkunkOpening prefabOpening = settings.OpeningPrefab != null
                ? settings.OpeningPrefab.GetComponentInChildren<SkunkOpening>(true)
                : null;

            if (prefabOpening != null) {
                size = prefabOpening.Size;
                pivot = prefabOpening.Pivot;
                return;
            }

            OpeningFactory.GetPreset(settings.OpeningPreset, out _, out size, out pivot);
        }
        #endregion

        #region Placement
        private static void Place(FaceHit hit) {
            SkunkWorksSettings settings = SkunkWorksSettings.instance;

            GameObject go = settings.OpeningPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(settings.OpeningPrefab)
                : OpeningFactory.Create(settings.OpeningPreset);

            if (go == null) return;

            go.transform.rotation = Quaternion.LookRotation(hit.Normal, UpFor(hit.Normal));
            go.transform.position = settings.Snap(hit.Point);

            StageUtility.PlaceGameObjectInCurrentStage(go);
            Undo.RegisterCreatedObjectUndo(go, $"Place {go.name}");

            SkunkOpening opening = go.GetComponentInChildren<SkunkOpening>();
            if (opening == null) {
                SkunkLog.Warning($"'{go.name}' has no SkunkOpening component, so it won't cut anything. Add one and a cutter child.");
            }
            else if (settings.OpeningFitDepth && opening.FitDepthToWall) {
                OpeningFitter.Fit(opening, hit.Solid);
            }

            Selection.activeGameObject = go;
        }

        /// <summary>LookRotation breaks when the surface normal is parallel to up (floors and ceilings), so use forward as up there.</summary>
        private static Vector3 UpFor(Vector3 normal) =>
            Mathf.Abs(Vector3.Dot(normal, Vector3.up)) > 0.99f ? Vector3.forward : Vector3.up;
        #endregion
    }
}