using UnityEditor;
using UnityEngine;

namespace SkunkWorks.Core {
    /// <summary>
    /// A SkunkWorks tool mode (Select, Brush, Clip, Vertex...). Implement this on any class with a public
    /// parameterless constructor and it is discovered automatically - no core code needs editing.
    /// </summary>
    public interface IToolMode {
        string Id { get; }
        string DisplayName { get; }
        string Tooltip { get; }
        int Order { get; }

        /// <summary>Called when this mode becomes live (tool active + mode selected).</summary>
        void OnEnter();

        /// <summary>Called when this mode stops being live.</summary>
        void OnExit();
    }

    /// <summary>Optional: the mode wants Scene view input events (everything except Repaint).</summary>
    public interface ISceneInputHandler {
        void HandleInput(SceneView sceneView, Event e);
    }

    /// <summary>Optional: the mode draws Scene view visuals (called on Repaint).</summary>
    public interface ISceneGizmoRenderer {
        void DrawGizmos(SceneView sceneView);
    }

    /// <summary>Optional: the mode draws interactive Handles (sliders, position handles). Called on EVERY Scene view event, including Layout and Repaint.</summary>
    public interface ISceneHandlesDrawer {
        void DoHandles(SceneView sceneView);
    }

    /// <summary>
    /// Optional: the mode has multi-step actions (e.g. drawing a brush) that can be cancelled or confirmed.
    /// Esc / Enter shortcuts are only live while HasPendingAction is true, so they never steal keys when idle.
    /// </summary>
    public interface IInteractiveMode {
        bool HasPendingAction { get; }
        void Cancel();
        void Confirm();
    }
}
