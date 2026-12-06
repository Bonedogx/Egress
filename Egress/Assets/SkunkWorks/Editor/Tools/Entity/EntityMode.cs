using SkunkWorks.Core;
using SkunkWorks.Entities;
using SkunkWorks.Grid;
using SkunkWorks.Tools.Brush;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkunkWorks.Tools.Entity {
    /// <summary>
    /// Places point entities. Pick the type in the SkunkWorks window (Entity section), then click in the Scene view:
    /// it lands on whatever surface is under the cursor, or on the grid plane if there isn't one, snapped to the grid.
    /// Trigger volumes are different: draw them with the Brush tool set to the Trigger role.
    /// </summary>
    public sealed class EntityMode : IToolMode, ISceneInputHandler, ISceneGizmoRenderer {
        public const string ModeId = "skunkworks.entity";

        private static readonly Color CursorColor = new(0.4f, 0.8f, 1f, 1f);

        private Vector3 hoverPoint;
        private bool hasHover;

        public string Id => ModeId;
        public string DisplayName => "Entity";
        public string Tooltip => "Click to place the entity type chosen in the window. Triggers are drawn as Trigger-role brushes.";
        public int Order => 50;

        public void OnEnter() => hasHover = false;
        public void OnExit() => hasHover = false;

        public void HandleInput(SceneView sceneView, Event e) {
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            sceneView.wantsMouseMove = true;

            switch (e.type) {
                case EventType.Layout:
                    HandleUtility.AddDefaultControl(controlId);
                    break;

                case EventType.MouseMove:
                    hasHover = TryGetPlacement(e.mousePosition, out hoverPoint);
                    sceneView.Repaint();
                    break;

                case EventType.MouseDown when e.button == 0 && !e.alt:
                    if (TryGetPlacement(e.mousePosition, out Vector3 point)) Place(point);
                    e.Use();
                    sceneView.Repaint();
                    break;
            }
        }

        public void DrawGizmos(SceneView sceneView) {
            if (!hasHover) return;

            Handles.color = CursorColor;
            float size = HandleUtility.GetHandleSize(hoverPoint) * 0.15f;
            Handles.DrawWireDisc(hoverPoint, Vector3.up, size);
            Handles.DrawLine(hoverPoint + Vector3.left * size, hoverPoint + Vector3.right * size);
            Handles.DrawLine(hoverPoint + Vector3.back * size, hoverPoint + Vector3.forward * size);

            EntityTypes.Info info = EntityTypes.Find(SkunkWorksSettings.instance.NewEntityType);
            if (info != null) Handles.Label(hoverPoint + Vector3.up * (size + 0.2f), info.DisplayName);
        }

        private static bool TryGetPlacement(Vector2 mousePosition, out Vector3 point) {
            SkunkWorksSettings settings = SkunkWorksSettings.instance;

            if (HandleUtility.PlaceObject(mousePosition, out Vector3 surfacePoint, out _)) {
                point = settings.Snap(surfacePoint);
                return true;
            }

            if (ScenePointer.TryGroundPoint(mousePosition, settings.PlaneHeight, out Vector3 groundPoint)) {
                point = settings.Snap(groundPoint);
                point.y = settings.PlaneHeight;
                return true;
            }

            point = default;
            return false;
        }

        private static void Place(Vector3 point) {
            EntityTypes.Info info = EntityTypes.Find(SkunkWorksSettings.instance.NewEntityType);
            if (info == null) {
                SkunkLog.Warning("No placeable entity types found. Entities need a [PointEntity(\"Name\")] attribute.");
                return;
            }

            var go = new GameObject(info.DisplayName);
            go.transform.position = point;

            StageUtility.PlaceGameObjectInCurrentStage(go);
            Undo.RegisterCreatedObjectUndo(go, $"Create {info.DisplayName}");
            Undo.AddComponent(go, info.Type);
            Selection.activeGameObject = go;
        }
    }
}