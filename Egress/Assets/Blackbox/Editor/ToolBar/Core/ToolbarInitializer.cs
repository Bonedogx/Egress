using System;
using System.Collections.Generic;
using System.Linq;
using Blackbox.Core.Logger;
using Blackbox.Editor.ToolBar.Core.Data;
using Blackbox.Editor.ToolBar.Settings;
using Blackbox.Editor.ToolBar.ToolbarElements;
using Blackbox.Editor.ToolBar.Utils;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.Core {
    [InitializeOnLoad]
    public static class ToolbarInitializer {
        public const string LeftGroupPath  = "CustomToolbar/Left";
        public const string RightGroupPath = "CustomToolbar/Right";

        private static readonly List<BaseToolbarElement> LeftElements  = new();
        private static readonly List<BaseToolbarElement> RightElements = new();

        static ToolbarInitializer() {
            CreateElementsFromConfig(ToolbarSettings.Instance);
            SubscribeToEditorEvents();
            EditorApplication.playModeStateChanged += HandlePlayModeStateChange;
        }

        // ── New API entry points ──────────────────────────────────────────

        [MainToolbarElement(LeftGroupPath, defaultDockPosition = MainToolbarDockPosition.Left)]
        static IEnumerable<MainToolbarElement> CreateLeftToolbarElements() {
            foreach (BaseToolbarElement element in LeftElements)
                foreach (MainToolbarElement item in element.GetDescriptors())
                    yield return item;
        }

        [MainToolbarElement(RightGroupPath, defaultDockPosition = MainToolbarDockPosition.Right)]
        static IEnumerable<MainToolbarElement> CreateRightToolbarElements() {
            foreach (BaseToolbarElement element in RightElements)
                foreach (MainToolbarElement item in element.GetDescriptors())
                    yield return item;
        }

        // ── Internals (mostly unchanged) ─────────────────────────────────

        private static void CreateElementsFromConfig(ToolbarConfiguration config) {
            if (config == null) return;

            foreach (ToolbarGroup group in config.groups.Where(static g => g.isEnabled)) {
                List<BaseToolbarElement> targetList = group.side == ToolbarSide.Left ? LeftElements : RightElements;
                string refreshPath = group.side == ToolbarSide.Left ? LeftGroupPath : RightGroupPath;

                foreach (ToolbarElement elementConfig in group.elements.Where(static e => e.isEnabled)) {
                    var type = Type.GetType(elementConfig.name);
                    if (type == null) {
                        CustomLogger.LogError(true, "Count not resolve type: " + elementConfig.name);
                        continue;
                    }

                    var instance = (BaseToolbarElement)Activator.CreateInstance(type);
                    // Give each element a way to refresh its side of the toolbar
                    instance.RequestRefreshCallback = () => MainToolbar.Refresh(refreshPath);
                    targetList.Add(instance);
                }
            }
        }

        private static void SubscribeToEditorEvents() {
            List<BaseToolbarElement> allElements = LeftElements.Concat(RightElements).ToList();
            if (!allElements.Any()) return;

            allElements.ForEach(static e => e.OnInit());

            EditorApplication.playModeStateChanged += state => {
                allElements.ForEach(e => e.OnPlayModeStateChanged(state));
                // Refresh both sides so enabled/displayed states update
                MainToolbar.Refresh(path: LeftGroupPath);
                MainToolbar.Refresh(RightGroupPath);
            };
        }

        private static void HandlePlayModeStateChange(PlayModeStateChange state) {
            if (state == PlayModeStateChange.EnteredEditMode)
                SceneAssetsUtils.RestoreSceneAfterPlay();
        }
    }
}