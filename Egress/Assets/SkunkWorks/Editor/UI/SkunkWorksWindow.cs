using System.Collections.Generic;
using SkunkWorks.Booleans;
using SkunkWorks.Entities;
using SkunkWorks.Core;
using SkunkWorks.Grid;
using SkunkWorks.Openings;
using SkunkWorks.Runtime;
using SkunkWorks.Tools;
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace SkunkWorks.UI {
    /// <summary>
    /// Main SkunkWorks panel. Pure view: reads from SkunkWorksSession / SkunkWorksSettings and forwards
    /// clicks to them. Mode buttons are generated from the registry, so new modes appear without touching this file.
    /// </summary>
    public sealed class SkunkWorksWindow : EditorWindow {
        private const string ModeActiveClass = "sw-mode-button--active";
        private const string ToolOnClass = "sw-tool-button--on";

        private readonly Dictionary<string, Button> _modeButtons = new();

        private Button _toolButton;
        private Label _gridSizeLabel;
        private Label _statusLabel;
        private Toggle _snapToggle;
        private FloatField _planeField;
        private Button _opAddButton;
        private Button _opSubtractButton;
        private Toggle _uncutToggle;
        private Button _roleGeometryButton;
        private Button _roleCollisionButton;
        private Toggle _collidesToggle;
        private Button _roleTriggerButton;
        private DropdownField _entityTypeDropdown;
        private DropdownField _openingPresetDropdown;
        private ObjectField _openingPrefabField;
        private Toggle _openingFitToggle;

        [MenuItem("Tools/SkunkWorks/Open Window")]
        private static void Open() {
            var window = GetWindow<SkunkWorksWindow>();
            window.titleContent = new GUIContent("SkunkWorks");
            window.minSize = new Vector2(240f, 840f);
        }

        [MenuItem("Tools/SkunkWorks/Activate Tool")]
        private static void ActivateTool() => ToolManager.SetActiveTool<SkunkWorksTool>();

        private void CreateGUI() {
            VisualElement root = rootVisualElement;
            var tree = AssetLocator.Load<VisualTreeAsset>("SkunkWorksWindow");
            if (tree == null) {
                root.Add(new HelpBox("SkunkWorksWindow.uxml could not be found.", HelpBoxMessageType.Error));
                return;
            }

            tree.CloneTree(root);

            _toolButton = root.Q<Button>("toolButton");
            _gridSizeLabel = root.Q<Label>("gridSizeLabel");
            _statusLabel = root.Q<Label>("statusLabel");
            _snapToggle = root.Q<Toggle>("snapToggle");

            _planeField = root.Q<FloatField>("planeField");
            _opAddButton = root.Q<Button>("opAddButton");
            _opSubtractButton = root.Q<Button>("opSubtractButton");
            _opAddButton.clicked += () => SkunkWorksSettings.instance.SetNewBrushOperation(BrushOperation.Add);
            _opSubtractButton.clicked += () => SkunkWorksSettings.instance.SetNewBrushOperation(BrushOperation.Subtract);
            root.Q<Button>("rebuildButton").clicked += BrushRebuilder.RebuildAll;
            _roleGeometryButton = root.Q<Button>("roleGeometryButton");
            _roleCollisionButton = root.Q<Button>("roleCollisionButton");
            _collidesToggle = root.Q<Toggle>("collidesToggle");
            _roleTriggerButton = root.Q<Button>("roleTriggerButton");
            _roleTriggerButton.clicked += () => SkunkWorksSettings.instance.SetNewBrushRole(BrushRole.Trigger);

            _entityTypeDropdown = root.Q<DropdownField>("entityTypeDropdown");
            var entityNames = new List<string>();
            foreach (EntityTypes.Info info in EntityTypes.All) entityNames.Add(info.DisplayName);
            _entityTypeDropdown.choices = entityNames;
            _entityTypeDropdown.RegisterValueChangedCallback(evt => {
                EntityTypes.Info chosen = EntityTypes.FindByDisplayName(evt.newValue);
                if (chosen != null) SkunkWorksSettings.instance.SetNewEntityType(chosen.Type.FullName);
            });
            _roleGeometryButton.clicked += () => SkunkWorksSettings.instance.SetNewBrushRole(BrushRole.Geometry);
            _roleCollisionButton.clicked += () => SkunkWorksSettings.instance.SetNewBrushRole(BrushRole.CollisionOnly);
            _collidesToggle.RegisterValueChangedCallback(evt => SkunkWorksSettings.instance.SetNewBrushCollides(evt.newValue));
            _openingPresetDropdown = root.Q<DropdownField>("openingPresetDropdown");
            _openingPresetDropdown.choices = new List<string> { nameof(OpeningPreset.Door), nameof(OpeningPreset.Window) };
            _openingPresetDropdown.RegisterValueChangedCallback(evt => {
                if (System.Enum.TryParse(evt.newValue, out OpeningPreset preset)) SkunkWorksSettings.instance.SetOpeningPreset(preset);
            });

            _openingPrefabField = new ObjectField("Prefab") {
                objectType = typeof(GameObject),
                allowSceneObjects = false,
                tooltip = "Optional: your own opening prefab (root has a SkunkOpening). Leave empty to use the preset."
            };
            _openingPrefabField.RegisterValueChangedCallback(evt => SkunkWorksSettings.instance.SetOpeningPrefab(evt.newValue as GameObject));
            root.Q("openingPrefabHolder").Add(_openingPrefabField);

            _openingFitToggle = root.Q<Toggle>("openingFitToggle");
            _openingFitToggle.RegisterValueChangedCallback(evt => SkunkWorksSettings.instance.SetOpeningFitDepth(evt.newValue));

            _uncutToggle = root.Q<Toggle>("uncutToggle");
            _uncutToggle.RegisterValueChangedCallback(evt => SkunkWorksSettings.instance.SetShowUncutWhenSelected(evt.newValue));

            _toolButton.clicked += ToggleTool;
            root.Q<Button>("planeDownButton").clicked += () => SkunkWorksSettings.instance.LowerPlane();
            root.Q<Button>("planeUpButton").clicked += () => SkunkWorksSettings.instance.RaisePlane();
            root.Q<Button>("planeResetButton").clicked += () => SkunkWorksSettings.instance.ResetPlane();
            _planeField.RegisterValueChangedCallback(evt => SkunkWorksSettings.instance.SetPlaneHeight(evt.newValue));
            root.Q<Button>("gridDownButton").clicked += () => SkunkWorksSettings.instance.DecreaseGrid();
            root.Q<Button>("gridUpButton").clicked += () => SkunkWorksSettings.instance.IncreaseGrid();
            _snapToggle.RegisterValueChangedCallback(evt => SkunkWorksSettings.instance.SetSnapEnabled(evt.newValue));

            BuildModeButtons(root.Q("modeList"));
            Subscribe();
            RefreshGrid();
            RefreshModes();
            RefreshTool();
        }

        private void OnDisable() => Unsubscribe();
        private void OnDestroy() => Unsubscribe();

        private void Subscribe() {
            Unsubscribe();
            SkunkWorksSettings.Changed += RefreshGrid;
            SkunkWorksSession.ActiveModeChanged += RefreshModes;
            ToolManager.activeToolChanged += RefreshTool;
        }

        private void Unsubscribe() {
            SkunkWorksSettings.Changed -= RefreshGrid;
            SkunkWorksSession.ActiveModeChanged -= RefreshModes;
            ToolManager.activeToolChanged -= RefreshTool;
        }

        private void BuildModeButtons(VisualElement list) {
            _modeButtons.Clear();

            if (SkunkWorksSession.Modes.Count == 0) {
                list.Add(new Label("No tool modes registered."));
                return;
            }

            foreach (IToolMode mode in SkunkWorksSession.Modes) {
                string modeId = mode.Id;
                var button = new Button(() => OnModeClicked(modeId)) { text = mode.DisplayName, tooltip = mode.Tooltip };
                button.AddToClassList("sw-mode-button");
                list.Add(button);
                _modeButtons[modeId] = button;
            }
        }

        private static void OnModeClicked(string modeId) {
            SkunkWorksSession.SetActiveMode(modeId);
            if (!SkunkWorksTool.IsActive) ToolManager.SetActiveTool<SkunkWorksTool>();
        }

        private static void ToggleTool() {
            if (SkunkWorksTool.IsActive) ToolManager.RestorePreviousPersistentTool();
            else ToolManager.SetActiveTool<SkunkWorksTool>();
        }

        private void RefreshGrid() {
            if (_gridSizeLabel == null) return;
            SkunkWorksSettings settings = SkunkWorksSettings.instance;
            _gridSizeLabel.text = $"{GridMath.Format(settings.GridSize)} units";
            _snapToggle.SetValueWithoutNotify(settings.SnapEnabled);
            _planeField.SetValueWithoutNotify(settings.PlaneHeight);
            RefreshOperation(settings);
        }

        private void RefreshOperation(SkunkWorksSettings settings) {
            if (_opAddButton == null) return;
            _uncutToggle.SetValueWithoutNotify(settings.ShowUncutWhenSelected);
            _collidesToggle.SetValueWithoutNotify(settings.NewBrushCollides);
            _roleGeometryButton.EnableInClassList(ModeActiveClass, settings.NewBrushRole == BrushRole.Geometry);
            _roleCollisionButton.EnableInClassList(ModeActiveClass, settings.NewBrushRole == BrushRole.CollisionOnly);
            _roleTriggerButton.EnableInClassList(ModeActiveClass, settings.NewBrushRole == BrushRole.Trigger);

            EntityTypes.Info currentEntity = EntityTypes.Find(settings.NewEntityType);
            if (currentEntity != null) _entityTypeDropdown.SetValueWithoutNotify(currentEntity.DisplayName);

            _openingPresetDropdown.SetValueWithoutNotify(settings.OpeningPreset.ToString());
            _openingPrefabField.SetValueWithoutNotify(settings.OpeningPrefab);
            _openingFitToggle.SetValueWithoutNotify(settings.OpeningFitDepth);
            _opAddButton.EnableInClassList(ModeActiveClass, settings.NewBrushOperation == BrushOperation.Add);
            _opSubtractButton.EnableInClassList(ModeActiveClass, settings.NewBrushOperation == BrushOperation.Subtract);
        }

        private void RefreshModes() {
            string activeId = SkunkWorksSession.ActiveMode?.Id;
            foreach (KeyValuePair<string, Button> pair in _modeButtons) {
                pair.Value.EnableInClassList(ModeActiveClass, pair.Key == activeId);
            }
        }

        private void RefreshTool() {
            if (_toolButton == null) return;
            bool active = SkunkWorksTool.IsActive;
            _toolButton.text = active ? "Deactivate Tool" : "Activate Tool";
            _toolButton.EnableInClassList(ToolOnClass, active);
            _statusLabel.text = active
                ? "Tool active. Brush: drag a base, then click to set height. [ ] grid size, \\ snap, Esc cancels. P / PgUp / PgDn set the plane height. B toggles Add/Subtract."
                : "Tool inactive. SkunkWorks shortcuts only exist while the tool is active.";
        }
    }
}