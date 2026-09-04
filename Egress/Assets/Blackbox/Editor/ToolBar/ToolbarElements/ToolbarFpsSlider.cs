using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.ToolbarElements {
    internal sealed class ToolbarFpsSlider : BaseToolbarElement {
        private const int MinFpsValue = 0;
        private const int MaxFpsValue = 600;
        private const string ToolbarFpsSliderKey = "CustomToolbar.ToolbarFpsSlider.Value";

        private int _currentFps;

        private int currentFPS;
        private GUIContent buttonContent;

        protected override string Name => "FPS Slider";
        protected override string Tooltip => "Controls Application.targetFrameRate. Set to 0 for unlimited FPS.";
        
        public override void OnInit() {
            _currentFps = EditorPrefs.GetInt(ToolbarFpsSliderKey, 0);
            Application.targetFrameRate = _currentFps == MinFpsValue ? -1 : _currentFps;
        }
        
        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            string label = _currentFps == MinFpsValue ? "FPS (∞)" : $"FPS: {_currentFps}";
            yield return new MainToolbarSlider(
                new MainToolbarContent(label, Tooltip),
                _currentFps, MinFpsValue, MaxFpsValue,
                OnFpsChanged, true);  // true = round to integer
        }
        

        private void OnFpsChanged(float value) {
            _currentFps = (int)value;
            Application.targetFrameRate = _currentFps == MinFpsValue ? -1 : _currentFps;
            EditorPrefs.SetInt(ToolbarFpsSliderKey, _currentFps);
            RequestRefresh();  // updates the label
        }
        
    }
}