using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.Core.Data {
    public sealed class ToolbarConfiguration : ScriptableObject {
        public List<ToolbarGroup> groups = new();
        public List<ToolboxShortcuts> toolboxShortcuts = new();
    }
}