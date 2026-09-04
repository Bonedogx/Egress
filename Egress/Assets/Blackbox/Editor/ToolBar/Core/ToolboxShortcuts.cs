using System;

namespace Blackbox.Editor.ToolBar.Core {
    [Serializable]
    public class ToolboxShortcuts {
        public string displayName = "New Shortcut";
        public string subMenuPath = "";
        public string menuItemPath = "Window/...";
        public bool isEnabled = true;
    }
}