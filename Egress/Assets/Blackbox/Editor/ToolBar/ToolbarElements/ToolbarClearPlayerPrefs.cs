using System.Collections.Generic;
using Blackbox.Core.Logger;
using UnityEngine;
using UnityEditor;
using UnityEditor.Toolbars;

namespace Blackbox.Editor.ToolBar.ToolbarElements {
    internal sealed class ToolbarClearPlayerPrefs : BaseToolbarElement {
        private GUIContent _buttonContent;

        protected override string Name => "Clear PlayerPrefs";
        protected override string Tooltip => "Deletes all keys and values from PlayerPrefs. This cannot be undone.";
        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            var icon = EditorGUIUtility.IconContent("d_TreeEditor.Trash").image as Texture2D;
            yield return new MainToolbarButton(new MainToolbarContent(icon, Tooltip), () => {
                if (EditorUtility.DisplayDialog("Clear PlayerPrefs",
                        "Are you sure you want to delete all PlayerPrefs? This cannot be undone.",
                        "Yes, delete them", "Cancel")) {
                    PlayerPrefs.DeleteAll();
                    CustomLogger.Log(true,"PlayerPrefs cleared successfully.");
                }
            });
        }
    }
}