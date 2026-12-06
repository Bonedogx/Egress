using SkunkWorks.Core;
using SkunkWorks.Tools;
using UnityEditor;
using UnityEditor.ShortcutManagement;

namespace SkunkWorks.Shortcuts {
    /// <summary>
    /// Every SkunkWorks shortcut is bound to one of these contexts, so they only exist while the SkunkWorks tool is
    /// active and a Scene view is focused or hovered. Outside that, Unity, ProBuilder and Blackbox keys are untouched.
    /// </summary>
    public sealed class SkunkWorksShortcutContext : IShortcutContext {
        public bool active => IsSceneViewInUse();

        internal static bool IsSceneViewInUse() =>
            SkunkWorksTool.IsActive &&
            (EditorWindow.focusedWindow is SceneView || EditorWindow.mouseOverWindow is SceneView);
    }

    /// <summary>Narrower context for Esc / Enter: only active while a mode is mid-action (e.g. drawing a brush).</summary>
    public sealed class SkunkWorksPendingActionContext : IShortcutContext {
        public bool active => SkunkWorksShortcutContext.IsSceneViewInUse() && SkunkWorksSession.HasPendingAction;
    }

    [InitializeOnLoad]
    internal static class SkunkWorksShortcutRegistration {
        static SkunkWorksShortcutRegistration() {
            ShortcutManager.RegisterContext(new SkunkWorksShortcutContext());
            ShortcutManager.RegisterContext(new SkunkWorksPendingActionContext());
        }
    }
}
