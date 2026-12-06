using SkunkWorks.Core;
using SkunkWorks.Tools.Brush;
using UnityEditor;

namespace SkunkWorks.Tools {
    /// <summary>
    /// Normal Unity selection plus brush editing handles: a move handle and a square handle on every face of the
    /// selected brush for grid-snapped resizing. Unity's own transform tools aren't active while the SkunkWorks tool is.
    /// </summary>
    public sealed class SelectMode : IToolMode, ISceneHandlesDrawer {
        public const string ModeId = "skunkworks.select";

        public string Id => ModeId;
        public string DisplayName => "Select";
        public string Tooltip => "Select brushes. Drag the face handles to resize, the arrows to move (grid-snapped).";
        public int Order => 10;

        public void OnEnter() { }
        public void OnExit() => BrushResizeHandles.EndGesture();

        public void DoHandles(SceneView sceneView) => BrushResizeHandles.Draw();
    }
}
