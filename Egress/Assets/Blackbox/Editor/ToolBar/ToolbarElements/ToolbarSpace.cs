using System.Collections.Generic;
using UnityEditor.Toolbars;

namespace Blackbox.Editor.ToolBar.ToolbarElements {
    internal sealed class ToolbarSpace : BaseToolbarElement {
        protected override string Name => "Layout Space";
        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            yield break;
        }
    }
}