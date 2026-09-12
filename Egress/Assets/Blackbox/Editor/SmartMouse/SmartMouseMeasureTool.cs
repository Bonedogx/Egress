using UnityEditor;
using UnityEditor.EditorTools;
using UnityEngine;

namespace Blackbox.Editor.SmartMouse {
    /// <summary>
    /// Scene View measuring tool - sits in the tool toolbar (not tied to any selection, so it's usable
    /// with nothing selected). Click a point, move the cursor to preview a live distance/angle readout
    /// to wherever it's currently pointing - raycasting mesh triangles directly via
    /// MeshTriangleRaycaster, same as hover selection, so no collider is required on the target
    /// surface - click again to lock the measurement. The next click after a locked measurement starts
    /// a fresh one; Escape clears whatever's currently showing.
    /// </summary>
    [EditorTool("Smart Mouse: Measure")]
    public class SmartMouseMeasureTool : EditorTool {
        #region Private Fields
        private static GUIContent cachedIcon;

        private bool hasStartPoint;
        private bool hasEndPoint;
        private Vector3 startPoint;
        private Vector3 endPoint;

        private static readonly Color LineColor = new(1f, 0.85f, 0.1f, 1f);
        private static readonly Color PointColor = Color.white;
        #endregion

        #region EditorTool API
        public override GUIContent toolbarIcon => cachedIcon ??= new GUIContent(
            EditorGUIUtility.IconContent("d_Grid.Default").image,
            "Smart Mouse: click two points to measure the distance between them.");

        public override void OnToolGUI(EditorWindow window) {
            if (window is not SceneView sceneView) return;

            sceneView.wantsMouseMove = true;
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            HandleUtility.AddDefaultControl(controlId);

            Event e = Event.current;

            switch (e.type) {
                case EventType.MouseMove when hasStartPoint && !hasEndPoint:
                    UpdatePreviewPoint(e.mousePosition);
                    sceneView.Repaint();
                    break;

                case EventType.MouseDown when e.button == 0 && !e.alt:
                    HandleClick(e.mousePosition);
                    e.Use();
                    sceneView.Repaint();
                    break;

                case EventType.KeyDown when e.keyCode == KeyCode.Escape:
                    ClearMeasurement();
                    e.Use();
                    sceneView.Repaint();
                    break;

                case EventType.Repaint:
                    DrawMeasurement();
                    break;
            }
        }
        #endregion

        #region Private API | Interaction
        private void HandleClick(Vector2 mouseScreenPosition) {
            if (!TryRaycast(mouseScreenPosition, out Vector3 hitPoint)) return;

            if (!hasStartPoint || hasEndPoint) {
                // Nothing going yet, or a previous measurement just finished - both cases start fresh.
                startPoint = hitPoint;
                endPoint = hitPoint;
                hasStartPoint = true;
                hasEndPoint = false;
            }
            else {
                endPoint = hitPoint;
                hasEndPoint = true;
            }
        }

        private void UpdatePreviewPoint(Vector2 mouseScreenPosition) {
            if (TryRaycast(mouseScreenPosition, out Vector3 hitPoint)) endPoint = hitPoint;
        }

        private void ClearMeasurement() {
            hasStartPoint = false;
            hasEndPoint = false;
        }
        #endregion

        #region Private API | Raycasting
        private bool TryRaycast(Vector2 mouseScreenPosition, out Vector3 point) {
            Ray ray = HandleUtility.GUIPointToWorldRay(mouseScreenPosition);

            if (TryRaycastCandidates(ray, out point)) return true;

            // No mesh under the cursor - fall back to a horizontal plane through the start point (or
            // world origin height before a measurement has begun) so the tool still gives feedback
            // over empty space instead of doing nothing.
            float planeHeight = hasStartPoint ? startPoint.y : 0f;
            var plane = new Plane(Vector3.up, new Vector3(0f, planeHeight, 0f));

            if (plane.Raycast(ray, out float enter)) {
                point = ray.GetPoint(enter);
                return true;
            }

            point = default;
            return false;
        }

        private static bool TryRaycastCandidates(Ray ray, out Vector3 point) {
            point = default;
            float closestDistance = float.MaxValue;
            bool found = false;

            foreach (HoverCandidate candidate in SmartMouseCandidateCache.Candidates) {
                if (candidate.GameObject == null) continue;
                if (!candidate.GameObject.TryGetComponent(out Renderer renderer)) continue;

                Bounds bounds = renderer.bounds;
                if (!bounds.IntersectRay(ray, out float boundsDistance) ||
                    boundsDistance > SmartMouseSettings.MaxRaycastDistance) {
                    continue;
                }

                if (!MeshTriangleRaycaster.Raycast(ray, candidate.Transform, candidate.Mesh,
                        SmartMouseSettings.MaxTriangleCount, out MeshRaycastHit hit) ||
                    hit.Distance >= closestDistance) {
                    continue;
                }

                closestDistance = hit.Distance;
                point = hit.Point;
                found = true;
            }

            return found;
        }
        #endregion

        #region Private API | Drawing
        private void DrawMeasurement() {
            if (!hasStartPoint) return;

            Handles.color = PointColor;
            DrawPointHandle(startPoint);
            DrawPointHandle(endPoint);

            Handles.color = LineColor;
            Handles.DrawLine(startPoint, endPoint);

            DrawReadout(startPoint, endPoint, hasEndPoint);
        }

        private static void DrawPointHandle(Vector3 point) {
            float size = HandleUtility.GetHandleSize(point) * 0.05f;
            Handles.SphereHandleCap(0, point, Quaternion.identity, size, EventType.Repaint);
        }

        private static void DrawReadout(Vector3 start, Vector3 end, bool isFinal) {
            Vector3 delta = end - start;
            float distance = delta.magnitude;
            float horizontalDistance = new Vector2(delta.x, delta.z).magnitude;
            float angleFromHorizontal = Mathf.Atan2(delta.y, horizontalDistance) * Mathf.Rad2Deg;

            string status = isFinal ? string.Empty : "  (previewing - click to lock)";
            string text = $"Distance: {distance:F3}\n" +
                           $"dX: {delta.x:F3}   dY: {delta.y:F3}   dZ: {delta.z:F3}\n" +
                           $"Angle from horizontal: {angleFromHorizontal:F1} deg{status}";

            Handles.Label((start + end) * 0.5f, text);
        }
        #endregion
    }
}