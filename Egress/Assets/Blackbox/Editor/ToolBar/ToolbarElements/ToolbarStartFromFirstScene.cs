using System.Collections.Generic;
using Blackbox.Editor.ToolBar.Utils;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackbox.Editor.ToolBar.ToolbarElements {
    internal sealed class ToolbarStartFromFirstScene : BaseToolbarElement {
        protected override string Name => "Start From First Scene";

        protected override string Tooltip =>
            "Saves changes, starts Play Mode from the first scene in Build Settings, and returns to the original scene on exit.";

        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            bool canStart = !EditorApplication.isPlayingOrWillChangePlaymode &&
                            SceneUtility.GetBuildIndexByScenePath(
                                SceneUtility.GetScenePathByBuildIndex(0)) != -1;

            var icon = EditorGUIUtility.IconContent("d_PlayButton@2x").image as Texture2D;
            yield return new MainToolbarButton(new MainToolbarContent(icon, Tooltip), 
                SceneAssetsUtils.StartPlayModeFromFirstScene) { enabled = canStart };
            
        }
        
        public override void OnPlayModeStateChanged(PlayModeStateChange state) => RequestRefresh();
    }
}