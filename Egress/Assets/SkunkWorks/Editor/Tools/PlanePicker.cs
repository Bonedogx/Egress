using SkunkWorks.Core;
using SkunkWorks.Grid;
using UnityEditor;
using UnityEngine;

namespace SkunkWorks.Tools {
    /// <summary>
    /// Sets the grid plane height from the surface under the cursor (e.g. the top of an existing brush).
    /// Shortcuts only request a pick; the tool runs it during a GUI event, because HandleUtility.PlaceObject needs a GUI context.
    /// </summary>
    internal static class PlanePicker {
        private static Vector2 lastMousePosition;
        private static bool hasMouse;
        private static bool pickRequested;

        public static void TrackMouse(Event e) {
            if (!e.isMouse) return;
            lastMousePosition = e.mousePosition;
            hasMouse = true;
        }

        public static void RequestPick() {
            pickRequested = true;
            SceneView.RepaintAll();
        }

        /// <summary>Call from the tool on Layout events.</summary>
        public static void ProcessRequest(Event e) {
            if (!pickRequested || e.type != EventType.Layout) return;
            pickRequested = false;

            if (!hasMouse) {
                SkunkLog.Info("Move the mouse over the Scene view first, then press the plane-pick shortcut.");
                return;
            }

            if (!HandleUtility.PlaceObject(lastMousePosition, out Vector3 position, out _)) {
                SkunkLog.Info("No surface under the cursor to take a plane height from.");
                return;
            }

            SkunkWorksSettings.instance.SetPlaneHeight(position.y);
        }
    }
}
