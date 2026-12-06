using SkunkWorks.Core;
using SkunkWorks.Grid;
using SkunkWorks.Tools;
using SkunkWorks.Tools.Brush;
using SkunkWorks.Tools.Entity;
using SkunkWorks.Tools.Opening;
using SkunkWorks.Tools.Surface;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace SkunkWorks.Shortcuts {
    /// <summary>
    /// Shortcut definitions. Rules: always use a SkunkWorks context, never ship a global default binding,
    /// never read raw key events in a tool mode (Blackbox's Smart Mouse hold-key is raw, so it can't be audited).
    /// All of these are rebindable in Edit > Shortcuts under "SkunkWorks".
    /// </summary>
    internal static class SkunkWorksShortcuts {
        [Shortcut("SkunkWorks/Grid/Decrease Grid Size", typeof(SkunkWorksShortcutContext), KeyCode.LeftBracket)]
        private static void DecreaseGrid() => SkunkWorksSettings.instance.DecreaseGrid();

        [Shortcut("SkunkWorks/Grid/Increase Grid Size", typeof(SkunkWorksShortcutContext), KeyCode.RightBracket)]
        private static void IncreaseGrid() => SkunkWorksSettings.instance.IncreaseGrid();

        [Shortcut("SkunkWorks/Grid/Toggle Snap", typeof(SkunkWorksShortcutContext), KeyCode.Backslash)]
        private static void ToggleSnap() => SkunkWorksSettings.instance.ToggleSnap();

        [Shortcut("SkunkWorks/Mode/Brush", typeof(SkunkWorksShortcutContext), KeyCode.Alpha1)]
        private static void ModeBrush() => SkunkWorksSession.SetActiveMode(BrushMode.ModeId);

        [Shortcut("SkunkWorks/Mode/Select", typeof(SkunkWorksShortcutContext), KeyCode.Alpha2)]
        private static void ModeSelect() => SkunkWorksSession.SetActiveMode(SelectMode.ModeId);

        [Shortcut("SkunkWorks/Mode/Clip", typeof(SkunkWorksShortcutContext), KeyCode.Alpha3)]
        private static void ModeClip() => SkunkWorksSession.SetActiveMode(ClipMode.ModeId);

        [Shortcut("SkunkWorks/Mode/Carve", typeof(SkunkWorksShortcutContext), KeyCode.Alpha4)]
        private static void ModeCarve() => SkunkWorksSession.SetActiveMode(CarveMode.ModeId);

        [Shortcut("SkunkWorks/Mode/Surface", typeof(SkunkWorksShortcutContext), KeyCode.Alpha5)]
        private static void ModeSurface() => SkunkWorksSession.SetActiveMode(SurfaceMode.ModeId);

        [Shortcut("SkunkWorks/Mode/Entity", typeof(SkunkWorksShortcutContext), KeyCode.Alpha6)]
        private static void ModeEntity() => SkunkWorksSession.SetActiveMode(EntityMode.ModeId);

        [Shortcut("SkunkWorks/Mode/Opening", typeof(SkunkWorksShortcutContext), KeyCode.Alpha7)]
        private static void ModeOpening() => SkunkWorksSession.SetActiveMode(OpeningMode.ModeId);

        [Shortcut("SkunkWorks/Brush/Toggle Add / Subtract", typeof(SkunkWorksShortcutContext), KeyCode.B)]
        private static void ToggleBrushOperation() => SkunkWorksSettings.instance.ToggleNewBrushOperation();

        [Shortcut("SkunkWorks/Brush/Cycle Geometry / Collision / Trigger", typeof(SkunkWorksShortcutContext), KeyCode.C)]
        private static void ToggleBrushRole() => SkunkWorksSettings.instance.ToggleNewBrushRole();

        [Shortcut("SkunkWorks/Plane/Raise Plane", typeof(SkunkWorksShortcutContext), KeyCode.PageUp)]
        private static void RaisePlane() => SkunkWorksSettings.instance.RaisePlane();

        [Shortcut("SkunkWorks/Plane/Lower Plane", typeof(SkunkWorksShortcutContext), KeyCode.PageDown)]
        private static void LowerPlane() => SkunkWorksSettings.instance.LowerPlane();

        [Shortcut("SkunkWorks/Plane/Reset Plane", typeof(SkunkWorksShortcutContext), KeyCode.Home)]
        private static void ResetPlane() => SkunkWorksSettings.instance.ResetPlane();

        [Shortcut("SkunkWorks/Plane/Set Plane From Surface", typeof(SkunkWorksShortcutContext), KeyCode.P)]
        private static void PickPlane() => PlanePicker.RequestPick();

        [Shortcut("SkunkWorks/Mode/Cancel Action", typeof(SkunkWorksPendingActionContext), KeyCode.Escape)]
        private static void CancelAction() => SkunkWorksSession.CancelPendingAction();

        [Shortcut("SkunkWorks/Mode/Confirm Action", typeof(SkunkWorksPendingActionContext), KeyCode.Return)]
        private static void ConfirmAction() => SkunkWorksSession.ConfirmPendingAction();
    }
}