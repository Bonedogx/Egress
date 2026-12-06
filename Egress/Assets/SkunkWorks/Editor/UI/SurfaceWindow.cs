using System.Collections.Generic;
using SkunkWorks.Tools.Surface;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.UIElements;

namespace SkunkWorks.UI {
    /// <summary>
    /// Face edit sheet. Shows the settings of the first selected face and writes any change to every selected face.
    /// Opens automatically when Surface mode starts, or from Tools > SkunkWorks > Open Surface Panel.
    /// </summary>
    public sealed class SurfaceWindow : EditorWindow {
        #region Private Fields
        private Label _selectionLabel;
        private VisualElement _editRoot;
        private FloatField _shiftU, _shiftV, _scaleU, _scaleV, _rotationField;
        private Toggle _worldAlignToggle, _flipUToggle, _flipVToggle, _swapToggle;
        private Button _pasteButton;
        private ObjectField _materialField;
        #endregion
        
        #region Static API
        [MenuItem("Tools/SkunkWorks/Open Surface Panel")]
        private static void Open() {
            var window = GetWindow<SurfaceWindow>();
            window.titleContent = new GUIContent("Surface");
            window.minSize = new Vector2(240f, 460f);
        }
        #endregion
        
        #region GUI API
        private void CreateGUI() {
            VisualElement root = rootVisualElement;
            var tree = AssetLocator.Load<VisualTreeAsset>("SurfaceWindow");
            if (tree == null) {
                root.Add(new HelpBox("SurfaceWindow.uxml could not be found.", HelpBoxMessageType.Error));
                return;
            }

            tree.CloneTree(root);

            _selectionLabel = root.Q<Label>("selectionLabel");
            _editRoot = root.Q("editRoot");
            _shiftU = root.Q<FloatField>("shiftU");
            _shiftV = root.Q<FloatField>("shiftV");
            _scaleU = root.Q<FloatField>("scaleU");
            _scaleV = root.Q<FloatField>("scaleV");
            _rotationField = root.Q<FloatField>("rotationField");
            _worldAlignToggle = root.Q<Toggle>("worldAlignToggle");
            _flipUToggle = root.Q<Toggle>("flipUToggle");
            _flipVToggle = root.Q<Toggle>("flipVToggle");
            _swapToggle = root.Q<Toggle>("swapToggle");
            _pasteButton = root.Q<Button>("pasteButton");

            _materialField = new ObjectField("Material") { objectType = typeof(Material), allowSceneObjects = false };
            root.Q("materialHolder").Add(_materialField);

            _shiftU.RegisterValueChangedCallback(e => SurfaceEditor.SetShift(e.newValue, null));
            _shiftV.RegisterValueChangedCallback(e => SurfaceEditor.SetShift(null, e.newValue));
            _scaleU.RegisterValueChangedCallback(e => SurfaceEditor.SetScale(e.newValue, null));
            _scaleV.RegisterValueChangedCallback(e => SurfaceEditor.SetScale(null, e.newValue));
            _rotationField.RegisterValueChangedCallback(e => SurfaceEditor.SetRotation(e.newValue));
            root.Q<Button>("rotateMinusButton").clicked += () => SurfaceEditor.AddRotation(-90f);
            root.Q<Button>("rotatePlusButton").clicked += () => SurfaceEditor.AddRotation(90f);

            _worldAlignToggle.RegisterValueChangedCallback(e => SurfaceEditor.SetWorldSpace(e.newValue));
            _flipUToggle.RegisterValueChangedCallback(e => SurfaceEditor.SetFlipU(e.newValue));
            _flipVToggle.RegisterValueChangedCallback(e => SurfaceEditor.SetFlipV(e.newValue));
            _swapToggle.RegisterValueChangedCallback(e => SurfaceEditor.SetSwap(e.newValue));
            root.Q<Button>("fitButton").clicked += () => SurfaceEditor.SetFill(AutoUnwrapSettings.Fill.Fit);
            root.Q<Button>("tileButton").clicked += () => SurfaceEditor.SetFill(AutoUnwrapSettings.Fill.Tile);

            root.Q<Button>("applyMaterialButton").clicked += () => SurfaceEditor.ApplyMaterial(_materialField.value as Material);
            root.Q<Button>("copyButton").clicked += SurfaceEditor.CopyFromFirst;
            _pasteButton.clicked += SurfaceEditor.PasteToSelection;
            root.Q<Button>("resetButton").clicked += SurfaceEditor.ResetSurface;

            Subscribe();
            Refresh();
        }
        #endregion
        
        #region Unity Lifecycle
        private void OnDisable() => Unsubscribe();
        private void OnDestroy() => Unsubscribe();
        #endregion
        
        #region Private API
        private void Subscribe() {
            Unsubscribe();
            SurfaceSelection.Changed += Refresh;
        }

        private void Unsubscribe() => SurfaceSelection.Changed -= Refresh;

        private void Refresh() {
            if (_selectionLabel == null) return;

            var entries = SurfaceSelection.Entries;
            bool hasSelection = entries.Count > 0;

            _editRoot.SetEnabled(hasSelection);
            _pasteButton.SetEnabled(hasSelection && SurfaceEditor.HasCopy);

            if (!hasSelection) {
                _selectionLabel.text = "No faces selected. Use Surface mode and click a brush face.";
                return;
            }

            var brushes = new HashSet<ProBuilderMesh>();
            foreach (SurfaceSelection.Entry entry in entries) brushes.Add(entry.Mesh);
            _selectionLabel.text = $"{entries.Count} face(s) on {brushes.Count} brush(es). Showing the first face's values; edits apply to all.";

            AutoUnwrapSettings settings = entries[0].Face.uv;
            _shiftU.SetValueWithoutNotify(settings.offset.x);
            _shiftV.SetValueWithoutNotify(settings.offset.y);
            _scaleU.SetValueWithoutNotify(settings.scale.x);
            _scaleV.SetValueWithoutNotify(settings.scale.y);
            _rotationField.SetValueWithoutNotify(settings.rotation);
            _worldAlignToggle.SetValueWithoutNotify(settings.useWorldSpace);
            _flipUToggle.SetValueWithoutNotify(settings.flipU);
            _flipVToggle.SetValueWithoutNotify(settings.flipV);
            _swapToggle.SetValueWithoutNotify(settings.swapUV);
        }
        #endregion
    }
}