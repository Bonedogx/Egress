using System.Collections.Generic;
using System.Linq;
using Blackbox.Editor.ToolBar.ToolbarElements.SceneBookmarks.Data;
using Blackbox.Editor.ToolBar.ToolbarElements.SceneBookmarks.Window;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.ToolbarElements.SceneBookmarks {
    internal sealed class ToolbarSceneBookmarks : BaseToolbarElement {
        protected override string Name    => "Scene Bookmarks";
        protected override string Tooltip => "Quickly access saved scene view bookmarks.";

        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            var icon = EditorGUIUtility.IconContent("d_CameraPreview").image as Texture2D;
            yield return new MainToolbarDropdown(
                new MainToolbarContent(icon, Tooltip),
                rect => BuildBookmarksMenu().DropDown(rect));
        }

        private static GenericMenu BuildBookmarksMenu() {
            var menu     = new GenericMenu();
            var manager  = SceneBookmarksManager.Instance;
            var groups   = manager.GetCurrentSceneGroups();
            var bookmarks = manager.GetCurrentSceneBookmarks();
            var rootBookmarks = bookmarks.Where(static b => string.IsNullOrEmpty(b.groupId)).ToList();

            bool hasItems = false;

            foreach (BookmarkGroup group in groups) {
                var groupBookmarks = bookmarks.Where(b => b.groupId == group.id).ToList();
                foreach (SceneBookmark bookmark in groupBookmarks) {
                    menu.AddItem(new GUIContent($"{group.name}/{bookmark.name}"), false,
                        () => SceneBookmarksWindow.GoToBookmark(bookmark));
                    hasItems = true;
                }
            }

            if (rootBookmarks.Count > 0) {
                if (hasItems) menu.AddSeparator("");
                foreach (SceneBookmark bookmark in rootBookmarks) {
                    menu.AddItem(new GUIContent(bookmark.name), false,
                        () => SceneBookmarksWindow.GoToBookmark(bookmark));
                }
            }

            if (!hasItems)
                menu.AddDisabledItem(new GUIContent("No bookmarks for this scene"));

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Manage Bookmarks..."), false, SceneBookmarksWindow.ShowWindow);

            return menu;
        }
    }
}