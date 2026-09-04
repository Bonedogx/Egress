using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.ToolbarElements {
    internal sealed class ToolbarEnterPlayMode : BaseToolbarElement {
        private List<(string name, EnterPlayModeOptions? value)> _availableOptions;
        private int _selectedOptionIndex;

        protected override string Name    => "Play Mode Options";
        protected override string Tooltip => "Configure 'Enter Play Mode' settings (Domain/Scene Reload).";

        public override void OnInit() {
            _availableOptions = new List<(string, EnterPlayModeOptions?)> { ("Default", null) };

            foreach (EnterPlayModeOptions option in Enum.GetValues(typeof(EnterPlayModeOptions))) {
                if (option == EnterPlayModeOptions.None ||
                    option.ToString() == "DisableSceneBackupUnlessDirty") continue;
                _availableOptions.Add((option.ToString(), option));
            }

            _selectedOptionIndex = EditorSettings.enterPlayModeOptionsEnabled
                ? _availableOptions.FindIndex(x => x.value == EditorSettings.enterPlayModeOptions)
                : 0;

            if (_selectedOptionIndex < 0) _selectedOptionIndex = 0;
        }

        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            string label = _availableOptions[_selectedOptionIndex].name;
            yield return new MainToolbarDropdown(
                new MainToolbarContent(label, Tooltip),
                rect => {
                    var menu = new GenericMenu();
                    for (int i = 0; i < _availableOptions.Count; i++) {
                        int   index  = i;
                        var   option = _availableOptions[i];
                        menu.AddItem(new GUIContent(option.name), _selectedOptionIndex == index, () => {
                            _selectedOptionIndex = index;
                            if (option.value == null)
                                EditorSettings.enterPlayModeOptionsEnabled = false;
                            else {
                                EditorSettings.enterPlayModeOptionsEnabled = true;
                                EditorSettings.enterPlayModeOptions        = option.value.Value;
                            }
                            RequestRefresh();
                        });
                    }
                    menu.DropDown(rect);
                });
        }
    }
}