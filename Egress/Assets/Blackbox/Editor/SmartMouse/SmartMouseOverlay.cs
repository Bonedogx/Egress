using System.Collections.Generic;
using UnityEditor;
using UnityEditor.EditorTools;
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
        private Button dropButton;
        private Button distributeButton;
        private int alignAxis;
        private bool distributeByEdges = true;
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

            root.Add(new VisualElement { style = { height = 1, marginTop = 6, marginBottom = 6, backgroundColor = new Color(0f, 0f, 0f, 0.25f) } });
            root.Add(new Label("Surface Snap") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 4 } });

            var alignToggle = new Toggle("Align To Normal") { value = SmartMouseSettings.AlignToNormal };
            alignToggle.RegisterValueChangedCallback(evt => SmartMouseSettings.AlignToNormal = evt.newValue);
            root.Add(alignToggle);

            var offsetField = new FloatField("Surface Offset") { value = SmartMouseSettings.SurfaceOffset };
            offsetField.RegisterValueChangedCallback(evt => SmartMouseSettings.SurfaceOffset = evt.newValue);
            root.Add(offsetField);

            root.Add(new VisualElement { style = { height = 1, marginTop = 6, marginBottom = 6, backgroundColor = new Color(0f, 0f, 0f, 0.25f) } });
            root.Add(new Label("Physics Drop") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 4 } });

            var maxSecondsField = new FloatField("Max Simulated Seconds") { value = SmartMouseSettings.PhysicsDropMaxSeconds };
            maxSecondsField.RegisterValueChangedCallback(evt => SmartMouseSettings.PhysicsDropMaxSeconds = evt.newValue);
            root.Add(maxSecondsField);

            var sleepThresholdField = new FloatField("Sleep Velocity Threshold") { value = SmartMouseSettings.PhysicsDropSleepThreshold };
            sleepThresholdField.RegisterValueChangedCallback(evt => SmartMouseSettings.PhysicsDropSleepThreshold = evt.newValue);
            root.Add(sleepThresholdField);

            dropButton = new Button(() => SmartMousePhysicsDrop.DropSelection(Selection.transforms)) {
                text = "Drop Selected Now",
                style = { marginTop = 4 }
            };
            root.Add(dropButton);

            root.Add(new VisualElement { style = { height = 1, marginTop = 6, marginBottom = 6, backgroundColor = new Color(0f, 0f, 0f, 0.25f) } });
            root.Add(new Label("Align & Distribute") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 4 } });

            var axisGroup = new RadioButtonGroup("Axis", new List<string> { "X", "Y", "Z" }) { value = alignAxis };
            axisGroup.RegisterValueChangedCallback(evt => alignAxis = evt.newValue);
            root.Add(axisGroup);

            var alignRow = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 4 } };
            alignRow.Add(new Button(() => SmartMouseAlignDistribute.Align(
                    Selection.transforms, alignAxis, SmartMouseAlignDistribute.AlignMode.Min))
                { text = "Min", style = { flexGrow = 1 } });
            alignRow.Add(new Button(() => SmartMouseAlignDistribute.Align(
                    Selection.transforms, alignAxis, SmartMouseAlignDistribute.AlignMode.Center))
                { text = "Center", style = { flexGrow = 1 } });
            alignRow.Add(new Button(() => SmartMouseAlignDistribute.Align(
                    Selection.transforms, alignAxis, SmartMouseAlignDistribute.AlignMode.Max))
                { text = "Max", style = { flexGrow = 1 } });
            root.Add(alignRow);

            var edgesToggle = new Toggle("Distribute By Bounds Edges") {
                value = distributeByEdges,
                tooltip = "On: equal gaps between object bounds (accounts for size). Off: equal spacing between pivots."
            };
            edgesToggle.RegisterValueChangedCallback(evt => distributeByEdges = evt.newValue);
            root.Add(edgesToggle);

            distributeButton = new Button(() => SmartMouseAlignDistribute.Distribute(
                    Selection.transforms, alignAxis, distributeByEdges))
                { text = "Distribute", style = { marginTop = 4 } };
            root.Add(distributeButton);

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
        public new Texture2D CollapsedIcon => EditorGUIUtility.IconContent("d_ViewToolMove").image as Texture2D;
        #endregion

        #region Private API
        private void RefreshStatusLabel() {
            if (statusLabel == null) return;

            string hoverLine;
            if (!SmartMouseSettings.HoverSelectEnabled) {
                hoverLine = "Hover Select: disabled";
            }
            else if (!SmartMouseHoverSelector.IsHoverKeyHeld) {
                hoverLine = $"Hold '{SmartMouseSettings.HoverKey}' to hover-select";
            }
            else if (SmartMouseHoverSelector.CurrentHoverStack.Count == 0) {
                hoverLine = "Holding key - nothing under cursor";
            }
            else {
                MeshRaycastHit hit = SmartMouseHoverSelector.CurrentHoverStack[SmartMouseHoverSelector.CurrentStackIndex];
                hoverLine = hit.GameObject != null
                    ? $"Hovering: {hit.GameObject.name}  ({SmartMouseHoverSelector.CurrentStackIndex + 1}/{SmartMouseHoverSelector.CurrentHoverStack.Count})"
                    : string.Empty;
            }

            bool surfaceSnapActive = ToolManager.activeToolType == typeof(SmartMouseSurfaceSnapTool);
            string toolLine = surfaceSnapActive ? "Surface Snap tool is active" : "Surface Snap tool not selected";

            statusLabel.text = $"{hoverLine}\n{toolLine}";

            if (dropButton != null) dropButton.SetEnabled(Selection.transforms.Length > 0);
            if (distributeButton != null) distributeButton.SetEnabled(Selection.transforms.Length >= 3);
        }
        #endregion
    }
}