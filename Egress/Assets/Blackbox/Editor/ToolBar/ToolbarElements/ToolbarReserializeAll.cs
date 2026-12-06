using System.Collections.Generic;
using Blackbox.Core.Logger;
using Blackbox.Editor.ToolBar.Utils;
using UnityEditor;
using UnityEngine;
using UnityEditor.Toolbars;

namespace Blackbox.Editor.ToolBar.ToolbarElements {
    internal sealed class ToolbarReserializeAll : BaseToolbarElement {
        private GUIContent buttonContent;

        protected override string Name => "Reserialize All Assets";

        protected override string Tooltip =>
            "Forces a re-serialization of all assets in the project. Useful after a Unity upgrade or to fix serialization errors.";

        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            var icon = EditorGUIUtility.IconContent("d_Refresh").image as Texture2D;
            yield return new MainToolbarButton(new MainToolbarContent(icon, Tooltip), () => {
                CustomLogger.Log(true,"Starting to force reserialize all assets...");
                SerializeAssetsUtils.ForceReserializeAllAssets();
            }) { enabled = !EditorApplication.isPlayingOrWillChangePlaymode };
        }
        
        public override void OnPlayModeStateChanged(PlayModeStateChange state) => RequestRefresh();
    }
}