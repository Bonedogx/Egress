using System;
using System.Collections.Generic;
using UnityEditor;

namespace SkunkWorks.Core {
    /// <summary>
    /// Owns which tool mode is selected and whether the SkunkWorks tool is currently live.
    /// UI and the EditorTool both talk to this; neither knows about the other.
    /// </summary>
    public static class SkunkWorksSession {
        private const string ActiveModeKey = "SkunkWorks.Session.ActiveMode";

        private static IReadOnlyList<IToolMode> _modes;
        private static IToolMode _active;

        public static event Action ActiveModeChanged;

        public static bool IsLive { get; private set; }
        public static IReadOnlyList<IToolMode> Modes => _modes ??= ToolModeRegistry.CreateAll();

        public static IToolMode ActiveMode {
            get {
                _active ??= ResolveInitialMode();
                return _active;
            }
        }

        public static bool HasPendingAction => (ActiveMode as IInteractiveMode)?.HasPendingAction ?? false;

        public static void CancelPendingAction() => (ActiveMode as IInteractiveMode)?.Cancel();
        public static void ConfirmPendingAction() => (ActiveMode as IInteractiveMode)?.Confirm();

        /// <summary>Called by the EditorTool when it becomes active. Safe to call repeatedly.</summary>
        public static void BeginSession() {
            if (IsLive) return;
            IsLive = true;
            ActiveMode?.OnEnter();
        }

        /// <summary>Called by the EditorTool when it is deactivated.</summary>
        public static void EndSession() {
            if (!IsLive) return;
            IsLive = false;
            _active?.OnExit();
        }

        public static void SetActiveMode(string id) {
            IToolMode next = Find(id);
            if (next == null || next == ActiveMode) return;

            if (IsLive) _active.OnExit();
            _active = next;
            SessionState.SetString(ActiveModeKey, next.Id);
            if (IsLive) next.OnEnter();

            ActiveModeChanged?.Invoke();
        }

        private static IToolMode ResolveInitialMode() {
            string savedId = SessionState.GetString(ActiveModeKey, string.Empty);
            return Find(savedId) ?? (Modes.Count > 0 ? Modes[0] : null);
        }

        private static IToolMode Find(string id) {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (IToolMode mode in Modes) {
                if (mode.Id == id) return mode;
            }

            return null;
        }
    }
}
