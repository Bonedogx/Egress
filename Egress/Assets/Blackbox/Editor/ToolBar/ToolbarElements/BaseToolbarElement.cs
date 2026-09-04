using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Toolbars;

namespace Blackbox.Editor.ToolBar.ToolbarElements {
    public abstract class BaseToolbarElement : IComparable<BaseToolbarElement> {
        protected abstract string Name { get; }
        protected virtual string Tooltip => string.Empty;

        // Set by ToolbarInitializer so the element can request a toolbar refresh
        internal Action RequestRefreshCallback { get; set; }
        
        internal string RefreshPath { get; set; }

        protected void RequestRefresh() {
            if(!string.IsNullOrEmpty(RefreshPath))
            MainToolbar.Refresh(RefreshPath);
        } 

        public virtual void OnInit() { }
        public virtual void OnPlayModeStateChanged(PlayModeStateChange state) { }

        // Replaces OnDrawInToolbar — return one or more MainToolbarElements
        public abstract IEnumerable<MainToolbarElement> GetDescriptors();

        public int CompareTo(BaseToolbarElement other) =>
            string.Compare(this.Name, other.Name, StringComparison.Ordinal);
    }
}