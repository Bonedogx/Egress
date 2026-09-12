using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blackbox.Editor.SmartMouse {
    /// <summary>
    /// Scene View overlay for Smart Mouse - docks in the Scene view's overlay toolbar alongside the
    /// built-in Grid and Snap / Gizmos / Camera overlays. Shown collapsed as an icon by default;
    /// clicking it expands a dropdown panel with hover-selection settings and a live status line.
    /// Visibility/position is controlled the same way as any other overlay, via the Scene view's
    /// Overlays menu (the chevron in its top-right corner) or by dragging it off the toolbar.
    /// </summary>
    [Overlay(typeof(SceneView), OverlayId, "Smart Mouse", defaultDisplay = true)]
    public class SmartMouseOverlay : Overlay {
        #region Public Constants
        public const string OverlayId = "Blackbox.SmartMouse.Overlay";
        #endregion

        #region Private Fields
        private Label statusLabel;
        #endregion

        #region Overlay API
        public override VisualElement CreatePanelContent() {
            var root = new VisualElement {
                style = {
                    minWidth = 240,
                    paddingLeft = 6, paddingRight = 6,
                    paddingTop = 4, paddingBottom = 4
                }
            };

            root.Add(new Label("Smart Mouse - Hover Select") {
                style = { unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 4 }
            });

            var enabledToggle = new Toggle("Enabled") { value = SmartMouseSettings.HoverSelectEnabled };
            enabledToggle.RegisterValueChangedCallback(evt => SmartMouseSettings.HoverSelectEnabled = evt.newValue);
            root.Add(enabledToggle);

            var hoverKeyField = new EnumField("Hold Key", SmartMouseSettings.HoverKey);
            hoverKeyField.RegisterValueChangedCallback(evt => SmartMouseSettings.HoverKey = (KeyCode)evt.newValue);
            root.Add(hoverKeyField);

            var maxTrianglesField = new IntegerField("Max Triangles/Mesh") { value = SmartMouseSettings.MaxTriangleCount };
            maxTrianglesField.RegisterValueChangedCallback(evt =>
                SmartMouseSettings.MaxTriangleCount = Mathf.Max(0, evt.newValue));
            root.Add(maxTrianglesField);

            var maxDistanceField = new FloatField("Max Raycast Distance") { value = SmartMouseSettings.MaxRaycastDistance };
            maxDistanceField.RegisterValueChangedCallback(evt =>
                SmartMouseSettings.MaxRaycastDistance = Mathf.Max(0f, evt.newValue));
            root.Add(maxDistanceField);

            statusLabel = new Label {
                style = { marginTop = 6, unityFontStyleAndWeight = FontStyle.Italic, whiteSpace = WhiteSpace.Normal }
            };
            root.Add(statusLabel);

            // Polls rather than pushing events, since hover state changes every mouse-move frame in
            // the Scene view and this panel only needs to feel "live", not be perfectly in sync.
            root.schedule.Execute(RefreshStatusLabel).Every(150);
            RefreshStatusLabel();

            return root;
        }

        /// <summary>
        /// Icon shown when the overlay is collapsed to a toolbar button. Swap the icon name for custom
        /// art once it exists - this uses a built-in editor icon as a placeholder.
        /// </summary>
        public Texture2D CollapsedIcon => EditorGUIUtility.IconContent("d_ViewToolMove").image as Texture2D;
        #endregion

        #region Private API
        private void RefreshStatusLabel() {
            if (statusLabel == null) return;

            if (!SmartMouseSettings.HoverSelectEnabled) {
                statusLabel.text = "Disabled";
            }
            else if (!SmartMouseHoverSelector.IsHoverKeyHeld) {
                statusLabel.text = $"Hold '{SmartMouseSettings.HoverKey}' in the Scene view to hover-select";
            }
            else if (SmartMouseHoverSelector.CurrentHoverStack.Count == 0) {
                statusLabel.text = "Holding key - nothing under cursor";
            }
            else {
                MeshRaycastHit hit = SmartMouseHoverSelector.CurrentHoverStack[SmartMouseHoverSelector.CurrentStackIndex];
                statusLabel.text = hit.GameObject != null
                    ? $"Hovering: {hit.GameObject.name}  ({SmartMouseHoverSelector.CurrentStackIndex + 1}/{SmartMouseHoverSelector.CurrentHoverStack.Count})"
                    : string.Empty;
            }
        }
        #endregion
    }
}