using UnityEditor;
using UnityEditor.EditorTools;
using UnityEngine;

namespace Blackbox.Editor.SmartMouse {
    /// <summary>
    /// Custom Scene View tool - sits in the tool toolbar next to Move/Rotate/Scale/Rect/Transform.
    /// While active, dragging in the Scene view moves the current selection so it follows whatever
    /// surface is under the cursor, raycasting mesh triangles directly via MeshTriangleRaycaster (no
    /// MeshCollider required on the target surface).
    ///
    /// Multiple selected objects are dragged as a rigid group, keeping their relative layout around
    /// their shared pivot. Normal-alignment (reorienting up to the surface normal) only applies when
    /// exactly one object is selected, since rotating a whole group to match a surface normal has no
    /// single obviously-correct interpretation - extend UpdateDrag if a specific project needs one.
    /// </summary>
    [EditorTool("Smart Mouse: Surface Snap", typeof(Transform))]
    public class SmartMouseSurfaceSnapTool : EditorTool {
        #region Private Fields
        private static GUIContent cachedIcon;

        private Transform[] draggedTransforms;
        private Vector3[] relativeOffsets;
        private Quaternion[] initialRotations;

        private bool isDragging;
        private bool hasValidHit;
        private Vector3 lastHitPoint;
        private Vector3 lastHitNormal;

        private static readonly Color PreviewColor = new(0.4f, 1f, 0.55f, 1f);
        #endregion

        #region EditorTool API
        public override GUIContent toolbarIcon => cachedIcon ??= new GUIContent(
            EditorGUIUtility.IconContent("d_MoveTool").image,
            "Smart Mouse: drag the selection onto a surface (no collider required).");

        public override void OnToolGUI(EditorWindow window) {
            if (window is not SceneView) return;

            // Claims default control over empty space so a plain drag isn't swallowed by the Scene
            // view's own rubber-band selection while this tool is the active one.
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            HandleUtility.AddDefaultControl(controlId);

            Event e = Event.current;

            switch (e.type) {
                case EventType.MouseDown when e.button == 0 && !e.alt && !isDragging:
                    BeginDrag();
                    if (isDragging) GUIUtility.hotControl = controlId;
                    break;

                case EventType.MouseDrag when isDragging && GUIUtility.hotControl == controlId:
                    UpdateDrag(e.mousePosition);
                    e.Use();
                    SceneView.RepaintAll();
                    break;

                case EventType.MouseUp when isDragging && GUIUtility.hotControl == controlId:
                    EndDrag();
                    GUIUtility.hotControl = 0;
                    e.Use();
                    break;

                case EventType.Repaint when isDragging && hasValidHit:
                    DrawHitPreview();
                    break;
            }
        }
        #endregion

        #region Private API | Drag Lifecycle
        private void BeginDrag() {
            Transform[] selection = Selection.transforms;
            if (selection.Length == 0) return;

            draggedTransforms = selection;
            relativeOffsets = new Vector3[selection.Length];
            initialRotations = new Quaternion[selection.Length];

            Vector3 pivot = Vector3.zero;
            for (int i = 0; i < selection.Length; i++) pivot += selection[i].position;
            pivot /= selection.Length;

            for (int i = 0; i < selection.Length; i++) {
                relativeOffsets[i] = selection[i].position - pivot;
                initialRotations[i] = selection[i].rotation;
            }

            Undo.SetCurrentGroupName("Smart Mouse Surface Snap");
            Undo.RecordObjects(selection, "Smart Mouse Surface Snap");

            isDragging = true;
            hasValidHit = false;
        }

        private void UpdateDrag(Vector2 mouseScreenPosition) {
            if (draggedTransforms == null) return;
            if (!TryRaycastSurface(mouseScreenPosition, out Vector3 hitPoint, out Vector3 hitNormal)) {
                hasValidHit = false;
                return;
            }

            hasValidHit = true;
            lastHitPoint = hitPoint;
            lastHitNormal = hitNormal;

            Vector3 targetPivot = hitPoint + hitNormal * SmartMouseSettings.SurfaceOffset;
            bool alignSingle = SmartMouseSettings.AlignToNormal && draggedTransforms.Length == 1;

            for (int i = 0; i < draggedTransforms.Length; i++) {
                Transform t = draggedTransforms[i];
                if (t == null) continue;

                t.position = targetPivot + relativeOffsets[i];
                if (!alignSingle) continue;

                Vector3 forward = Vector3.ProjectOnPlane(initialRotations[i] * Vector3.forward, hitNormal);
                if (forward.sqrMagnitude < 0.0001f) {
                    forward = Vector3.ProjectOnPlane(initialRotations[i] * Vector3.right, hitNormal);
                }
                if (forward.sqrMagnitude > 0.0001f) {
                    t.rotation = Quaternion.LookRotation(forward.normalized, hitNormal);
                }
            }
        }

        private void EndDrag() {
            Undo.CollapseUndoOperations(Undo.GetCurrentGroup());
            isDragging = false;
            hasValidHit = false;
            draggedTransforms = null;
        }
        #endregion

        #region Private API | Raycasting
        private bool TryRaycastSurface(Vector2 mouseScreenPosition, out Vector3 point, out Vector3 normal) {
            point = default;
            normal = Vector3.up;

            Ray ray = HandleUtility.GUIPointToWorldRay(mouseScreenPosition);
            float closestDistance = float.MaxValue;
            bool found = false;

            foreach (HoverCandidate candidate in SmartMouseCandidateCache.Candidates) {
                if (candidate.GameObject == null || IsPartOfDragSelection(candidate.Transform)) continue;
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
                normal = hit.Normal;
                found = true;
            }

            return found;
        }

        // Excludes the dragged objects (and their children) from being valid drop surfaces, so a large
        // selected object can't snap onto its own mesh.
        private bool IsPartOfDragSelection(Transform candidateTransform) {
            if (draggedTransforms == null) return false;

            foreach (Transform dragged in draggedTransforms) {
                if (dragged == null) continue;
                if (candidateTransform == dragged || candidateTransform.IsChildOf(dragged)) return true;
            }

            return false;
        }
        #endregion

        #region Private API | Preview
        private void DrawHitPreview() {
            Handles.color = PreviewColor;
            float size = HandleUtility.GetHandleSize(lastHitPoint) * 0.3f;
            Handles.DrawWireDisc(lastHitPoint, lastHitNormal, size);
            Handles.DrawLine(lastHitPoint, lastHitPoint + lastHitNormal * size);
        }
        #endregion
    }
}