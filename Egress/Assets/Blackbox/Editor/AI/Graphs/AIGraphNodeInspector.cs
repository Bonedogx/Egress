using System;
using Blackbox.Runtime.AI.Graphs;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blackbox.Editor.AI.Graphs {
    public class AIGraphNodeInspector : VisualElement {
        #region Private Fields
        private SerializedObject serializedGraph;

        private readonly Label titleLabel;
        private readonly Label typeLabel;
        private readonly VisualElement settingsContainer;
        private readonly Action onSettingsChanged;
        #endregion
        
        #region Constructor
        public AIGraphNodeInspector(Action onSettingsChanged = null) {
            this.onSettingsChanged = onSettingsChanged;
            style.width = 280;
            style.minWidth = 240;
            style.flexShrink = 0;
            style.paddingLeft = 10;
            style.paddingRight = 10;
            style.paddingTop = 10;
            style.paddingBottom = 10;

            style.borderLeftWidth = 1;
            style.borderLeftColor =
                new Color(0.25f, 0.25f, 0.25f, 1f);

            titleLabel = new Label("Node Inspector") {
                style = {
                    unityFontStyleAndWeight = FontStyle.Bold,
                    fontSize = 14
                }
            };

            typeLabel = new Label("Select a node to inspect its settings.") {
                style = {
                    color = new Color(0.65f, 0.65f, 0.65f),
                    whiteSpace = WhiteSpace.Normal,
                    marginTop = 6,
                    marginBottom = 10
                }
            };

            settingsContainer = new VisualElement {
                style = {
                    flexGrow = 1
                }
            };

            Add(titleLabel);
            Add(typeLabel);
            Add(settingsContainer);
        }
        #endregion
        
        #region Public API
        public void ClearSelection() {
            serializedGraph = null;

            titleLabel.text = "Node Inspector";
            typeLabel.text = "Select a node to inspect its settings.";
            
            settingsContainer.Unbind();
            settingsContainer.Clear();
        }

        public void ShowNode(
            AIGraphAsset asset,
            AIGraphNodeData nodeData) {
            if (asset == null || nodeData == null) {
                ClearSelection();
                return;
            }
            
            settingsContainer.Unbind();
            settingsContainer.Clear();

            serializedGraph = new SerializedObject(asset);
            serializedGraph.Update();

            titleLabel.text = nodeData.DisplayName;
            typeLabel.text = $"Type: {nodeData.TypeId}";

            SerializedProperty nodesProperty =
                serializedGraph.FindProperty("nodes");

            if (nodesProperty == null) {
                ShowError("Could not find graph node data.");
                return;
            }

            SerializedProperty settingsProperty = null;

            for (int i = 0; i < nodesProperty.arraySize; i++) {
                SerializedProperty element =
                    nodesProperty.GetArrayElementAtIndex(i);

                SerializedProperty idProperty =
                    element.FindPropertyRelative("id");

                if (idProperty == null ||
                    idProperty.stringValue != nodeData.Id)
                    continue;

                settingsProperty =
                    element.FindPropertyRelative("settings");

                break;
            }

            if (settingsProperty == null) {
                ShowError("Could not find node settings.");
                return;
            }

            if (settingsProperty.managedReferenceValue == null) {
                ShowError(
                    "This node does not have a settings instance.");

                return;
            }

            PropertyField settingsField = new(
                settingsProperty,
                "Settings");

            settingsContainer.Add(settingsField);

            settingsField.Bind(serializedGraph);
            
            settingsContainer.TrackSerializedObjectValue(serializedGraph, _ => onSettingsChanged?.Invoke());
        }
        #endregion
        
        #region Private API
        private void ShowError(string message) {
            HelpBox helpBox = new(
                message,
                HelpBoxMessageType.Warning);

            settingsContainer.Add(helpBox);
        }
        #endregion
    }
}