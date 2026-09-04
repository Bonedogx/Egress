using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.Toolbars;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.ToolbarElements {
    internal sealed class ToolbarRecompile : BaseToolbarElement {
        private GUIContent buttonContent;

        protected override string Name => "Recompile Scripts";
        protected override string Tooltip => "Request a manual script compilation.";
        
        public override void OnInit() {
            CompilationPipeline.compilationStarted  -= OnCompilationChanged;
            CompilationPipeline.compilationFinished -= OnCompilationChanged;
            CompilationPipeline.compilationStarted  += OnCompilationChanged;
            CompilationPipeline.compilationFinished += OnCompilationChanged;
        }
        
        private void OnCompilationChanged(object _) => RequestRefresh();
        
        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            var icon = EditorGUIUtility.IconContent("d_debug").image as Texture2D;
            yield return new MainToolbarButton(new MainToolbarContent(icon, Tooltip),
                CompilationPipeline.RequestScriptCompilation) {
                enabled = !EditorApplication.isCompiling &&
                          !EditorApplication.isPlayingOrWillChangePlaymode
            };
        }
        
        public override void OnPlayModeStateChanged(PlayModeStateChange state) => RequestRefresh();
    }
}