using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.ToolbarElements {
    internal sealed class ToolbarTimeSilder : BaseToolbarElement {
          private const float MinTimeScale = 0f;
           private const float MaxTimeScale = 10f;
           private const string ToolbarTimeSliderKey = "CustomToolbar.ToolbarTimeSlider.Value";

           private float _currentTimeScale;
           private GUIContent buttonContent;

           protected override string Name => "Timescale Slider";
           protected override string Tooltip => "Controls Time.timeScale to slow down or speed up the game.";

           public override void OnInit() {
                 _currentTimeScale   = EditorPrefs.GetFloat(ToolbarTimeSliderKey, 1.0f);
                 Time.timeScale = _currentTimeScale;
           }
           
           
           public override IEnumerable<MainToolbarElement> GetDescriptors() {
                 yield return new MainToolbarSlider(
                       new MainToolbarContent("Time", Tooltip),
                       _currentTimeScale, MinTimeScale, MaxTimeScale,
                       OnTimeScaleChanged) { enabled = EditorApplication.isPlaying };
           }
           
           
           private void OnTimeScaleChanged(float value) {
                 _currentTimeScale = value;
                 Time.timeScale    = _currentTimeScale;
                 EditorPrefs.SetFloat(ToolbarTimeSliderKey, _currentTimeScale);
           }

           public override void OnPlayModeStateChanged(PlayModeStateChange state) {
                 if (state is PlayModeStateChange.ExitingPlayMode or PlayModeStateChange.EnteredEditMode) {
                       _currentTimeScale = 1.0f;
                       Time.timeScale    = _currentTimeScale;
                       EditorPrefs.SetFloat(ToolbarTimeSliderKey, _currentTimeScale);
                 }

                 RequestRefresh();
           }
           
    }
}