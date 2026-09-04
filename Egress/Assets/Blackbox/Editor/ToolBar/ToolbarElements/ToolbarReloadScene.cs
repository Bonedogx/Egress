using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackbox.Editor.ToolBar.ToolbarElements {
    
    internal sealed class ToolbarReloadScene : BaseToolbarElement {
        private static GUIContent buttonContent;
        
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() {
            buttonContent = new GUIContent("Reload Scene");
        }

        protected override string Name => "Reload Scene";
        protected override string Tooltip => "Reloads the currently active scene (only in Play Mode).";
        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            var icon = EditorGUIUtility.IconContent("d_Refresh").image as Texture2D;
            yield return new MainToolbarButton(new MainToolbarContent(icon, Tooltip), () =>
                UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name)) {
                enabled = EditorApplication.isPlaying
            };
        }
        
        public override void OnPlayModeStateChanged(PlayModeStateChange state) => RequestRefresh();
    }
}