using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.SmartMouse {
    /// <summary>
    /// Scene View hover selection. Hold <see cref="SmartMouseSettings.HoverKey"/> to highlight whatever
    /// mesh is under the cursor (raycast directly against triangles, no collider needed), scroll to cycle
    /// through everything stacked underneath the cursor, and click to select the highlighted object.
    /// </summary>
    [InitializeOnLoad]
    public static class SmartMouseHoverSelector {
        #region Private Fields
        private static readonly List<IHoverCandidateProvider> providers = new() {
            new MeshFilterHoverCandidateProvider()
        };

        private static List<HoverCandidate> candidates = new();
        private static readonly List<MeshRaycastHit> hoverStack = new();

        private static int stackIndex;
        private static bool hoverKeyHeld;
        private static GameObject lastTopHit;

        private static readonly Color HighlightColor = new(0.4f, 0.85f, 1f, 1f);
        #endregion

        #region Static Constructor
        static SmartMouseHoverSelector() {
            SceneView.duringSceneGui -= OnSceneGUI;
            SceneView.duringSceneGui += OnSceneGUI;

            EditorApplication.hierarchyChanged -= RefreshCandidates;
            EditorApplication.hierarchyChanged += RefreshCandidates;

            EditorApplication.focusChanged -= OnEditorFocusChanged;
            EditorApplication.focusChanged += OnEditorFocusChanged;

            RefreshCandidates();
        }
        #endregion

        #region Public API
        /// <summary>True while SmartMouseSettings.HoverKey is currently held in a Scene view. Read by SmartMouseOverlay.</summary>
        public static bool IsHoverKeyHeld => hoverKeyHeld;

        /// <summary>The current distance-sorted stack of everything under the cursor. Read by SmartMouseOverlay.</summary>
        public static IReadOnlyList<MeshRaycastHit> CurrentHoverStack => hoverStack;

        /// <summary>Index into <see cref="CurrentHoverStack"/> of the currently highlighted/selectable hit.</summary>
        public static int CurrentStackIndex => stackIndex;
        #endregion

        #region Private API | Scene GUI
        private static void OnSceneGUI(SceneView sceneView) {
            if (!SmartMouseSettings.HoverSelectEnabled) return;

            sceneView.wantsMouseMove = true;
            Event e = Event.current;

            TrackHoverKeyState(e, sceneView);
            if (!hoverKeyHeld) return;

            switch (e.type) {
                case EventType.MouseMove:
                    UpdateHoverStack(e.mousePosition);
                    sceneView.Repaint();
                    break;

                case EventType.ScrollWheel when hoverStack.Count > 1:
                    CycleStack(e.delta.y > 0f ? 1 : -1);
                    e.Use();
                    sceneView.Repaint();
                    break;

                case EventType.MouseDown when e.button == 0 && hoverStack.Count > 0:
                    Selection.activeGameObject = hoverStack[stackIndex].GameObject;
                    e.Use();
                    break;

                case EventType.Repaint:
                    DrawHighlight();
                    break;
            }
        }

        private static void TrackHoverKeyState(Event e, SceneView sceneView) {
            if (e.type == EventType.KeyDown && e.keyCode == SmartMouseSettings.HoverKey) {
                hoverKeyHeld = true;
                sceneView.Repaint();
            }
            else if (e.type == EventType.KeyUp && e.keyCode == SmartMouseSettings.HoverKey) {
                hoverKeyHeld = false;
                ClearStack();
                sceneView.Repaint();
            }
        }

        private static void OnEditorFocusChanged(bool focused) {
            if (focused) return;
            hoverKeyHeld = false; // Avoid a "stuck" held key if focus is lost mid-press (e.g. alt-tab).
            ClearStack();
        }
        #endregion

        #region Private API | Raycasting
        private static void UpdateHoverStack(Vector2 mouseScreenPosition) {
            Ray ray = HandleUtility.GUIPointToWorldRay(mouseScreenPosition);
            hoverStack.Clear();

            foreach (HoverCandidate candidate in candidates) {
                if (candidate.GameObject == null) continue; // Destroyed since the cache was built.
                if (!candidate.GameObject.TryGetComponent(out Renderer renderer)) continue;

                Bounds bounds = renderer.bounds;
                if (!bounds.IntersectRay(ray, out float boundsDistance) ||
                    boundsDistance > SmartMouseSettings.MaxRaycastDistance) {
                    continue;
                }

                if (MeshTriangleRaycaster.Raycast(ray, candidate.Transform, candidate.Mesh,
                        SmartMouseSettings.MaxTriangleCount, out MeshRaycastHit hit)) {
                    hoverStack.Add(hit);
                }
            }

            hoverStack.Sort(static (a, b) => a.Distance.CompareTo(b.Distance));

            GameObject newTopHit = hoverStack.Count > 0 ? hoverStack[0].GameObject : null;
            if (newTopHit != lastTopHit) stackIndex = 0; // Only reset the cycle position when the nearest hit actually changes.
            lastTopHit = newTopHit;

            if (hoverStack.Count > 0) stackIndex = Mathf.Clamp(stackIndex, 0, hoverStack.Count - 1);
        }

        private static void CycleStack(int direction) {
            if (hoverStack.Count == 0) return;
            stackIndex = (stackIndex + direction + hoverStack.Count) % hoverStack.Count;
        }

        private static void ClearStack() {
            hoverStack.Clear();
            stackIndex = 0;
            lastTopHit = null;
        }
        #endregion

        #region Private API | Candidate Cache
        private static void RefreshCandidates() {
            candidates = providers.SelectMany(static provider => provider.GetCandidates()).ToList();
        }
        #endregion

        #region Private API | Highlight Drawing
        private static void DrawHighlight() {
            if (hoverStack.Count == 0) return;

            MeshRaycastHit hit = hoverStack[stackIndex];
            if (hit.GameObject == null) return;
            if (!hit.GameObject.TryGetComponent(out Renderer renderer)) return;

            Handles.color = HighlightColor;
            Handles.DrawWireCube(renderer.bounds.center, renderer.bounds.size);

            Handles.color = Color.white;
            Handles.SphereHandleCap(0, hit.Point, Quaternion.identity,
                HandleUtility.GetHandleSize(hit.Point) * 0.05f, EventType.Repaint);

            string label = hoverStack.Count > 1
                ? $"{hit.GameObject.name}  ({stackIndex + 1}/{hoverStack.Count})"
                : hit.GameObject.name;

            Handles.Label(renderer.bounds.center + Vector3.up * (renderer.bounds.extents.y + 0.15f), label);
        }
        #endregion
    }
}