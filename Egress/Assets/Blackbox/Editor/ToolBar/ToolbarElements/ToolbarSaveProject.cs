using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Toolbars;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.ToolbarElements {
    internal sealed class ToolbarSaveProject : BaseToolbarElement {
        private GUIContent buttonContent;

        protected override string Name => "Save Project";
        protected override string Tooltip => "Saves the current scene(s) and all modified assets in the project.";


        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            var icon = EditorGUIUtility.IconContent("d_SaveAs").image as Texture2D;
            yield return new MainToolbarButton(new MainToolbarContent(icon, Tooltip), () => {
                EditorSceneManager.SaveOpenScenes();
                AssetDatabase.SaveAssets();
            });
        }
    }
}