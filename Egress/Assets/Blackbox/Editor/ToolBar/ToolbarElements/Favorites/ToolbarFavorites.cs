using System.Collections.Generic;
using Blackbox.Editor.ToolBar.ToolbarElements.Favorites.Window;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.ToolbarElements.Favorites {
    internal sealed class ToolbarFavorites : BaseToolbarElement {
        private GUIContent buttonContent;

        protected override string Name => "Favorites";
        protected override string Tooltip => "Quick access to favorite assets and folders.";
        
        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            var icon = EditorGUIUtility.IconContent("d_Favorite Icon").image as Texture2D;
            yield return new MainToolbarButton(
                new MainToolbarContent(icon, Tooltip),
                FavoritesWindow.ShowWindow);
        }
    }
}