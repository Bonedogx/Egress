using System.Collections.Generic;
using SkunkWorks.Runtime;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace SkunkWorks.Entities {
    /// <summary>
    /// UI Toolkit inspector for all entities: the entity's own fields, then an Outputs list where each row picks an output,
    /// a target entity, an input on that target (the dropdown lists only that entity's real inputs), a parameter, a delay
    /// and a fire-once flag - Hammer's Outputs tab.
    /// </summary>
    [CustomEditor(typeof(SkunkEntity), true)]
    public sealed class SkunkEntityEditor : Editor {
        public override VisualElement CreateInspectorGUI() {
            var root = new VisualElement();

            SerializedProperty iterator = serializedObject.GetIterator();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren)) {
                enterChildren = false;
                if (iterator.propertyPath == "m_Script" || iterator.propertyPath == "connections") continue;
                root.Add(new PropertyField(iterator.Copy()));
            }

            var connections = new VisualElement();
            root.Add(connections);
            RebuildConnections(connections);

            root.Bind(serializedObject);
            return root;
        }

        private void RebuildConnections(VisualElement container) {
            container.Clear();

            var entity = (SkunkEntity)target;
            if (entity.OutputNames.Count == 0) return; // Nothing to connect: this entity only receives inputs.

            SerializedProperty list = serializedObject.FindProperty("connections");

            var title = new Label("OUTPUTS (I/O)");
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.marginTop = 8;
            container.Add(title);

            for (int i = 0; i < list.arraySize; i++) container.Add(BuildRow(list, i, container, entity));

            var addButton = new Button(() => AddConnection(list, container, entity)) { text = "+ Add Output" };
            addButton.style.marginTop = 4;
            container.Add(addButton);
        }

        private VisualElement BuildRow(SerializedProperty list, int index, VisualElement container, SkunkEntity entity) {
            SerializedProperty element = list.GetArrayElementAtIndex(index);
            SerializedProperty outputProperty = element.FindPropertyRelative("outputName");
            SerializedProperty targetProperty = element.FindPropertyRelative("target");

            var row = new VisualElement();
            row.style.marginTop = 4;
            row.style.paddingTop = 4;
            row.style.paddingBottom = 4;
            row.style.paddingLeft = 6;
            row.style.paddingRight = 6;
            row.style.backgroundColor = new StyleColor(new Color(0.5f, 0.5f, 0.5f, 0.12f));

            var outputs = new List<string>(entity.OutputNames);
            if (string.IsNullOrEmpty(outputProperty.stringValue) && outputs.Count > 0) {
                outputProperty.stringValue = outputs[0];
                serializedObject.ApplyModifiedProperties();
            }

            var outputField = new DropdownField("Output", outputs, Mathf.Max(0, outputs.IndexOf(outputProperty.stringValue)));
            outputField.BindProperty(outputProperty);
            row.Add(outputField);

            var targetField = new ObjectField("Target") { objectType = typeof(SkunkEntity), allowSceneObjects = true };
            targetField.BindProperty(targetProperty);
            row.Add(targetField);

            var inputField = new DropdownField("Input", InputsOf(targetProperty.objectReferenceValue as SkunkEntity), 0);
            inputField.BindProperty(element.FindPropertyRelative("inputName"));
            row.Add(inputField);

            // Re-list the inputs whenever the target changes, so you can only pick inputs that target actually has.
            targetField.RegisterValueChangedCallback(evt => inputField.choices = InputsOf(evt.newValue as SkunkEntity));

            var parameterField = new TextField("Parameter");
            parameterField.BindProperty(element.FindPropertyRelative("parameter"));
            row.Add(parameterField);

            var delayField = new FloatField("Delay (s)");
            delayField.BindProperty(element.FindPropertyRelative("delay"));
            row.Add(delayField);

            var onceToggle = new Toggle("Fire once");
            onceToggle.BindProperty(element.FindPropertyRelative("fireOnce"));
            row.Add(onceToggle);

            var removeButton = new Button(() => RemoveConnection(list, index, container, entity)) { text = "Remove" };
            row.Add(removeButton);

            return row;
        }

        private static List<string> InputsOf(SkunkEntity entity) =>
            entity != null ? new List<string>(entity.InputNames) : new List<string>();

        private void AddConnection(SerializedProperty list, VisualElement container, SkunkEntity entity) {
            serializedObject.Update();
            list.InsertArrayElementAtIndex(list.arraySize);

            // A new array element starts as a copy of the previous one, so reset every field.
            SerializedProperty added = list.GetArrayElementAtIndex(list.arraySize - 1);
            added.FindPropertyRelative("outputName").stringValue = entity.OutputNames.Count > 0 ? entity.OutputNames[0] : string.Empty;
            added.FindPropertyRelative("target").objectReferenceValue = null;
            added.FindPropertyRelative("inputName").stringValue = string.Empty;
            added.FindPropertyRelative("parameter").stringValue = string.Empty;
            added.FindPropertyRelative("delay").floatValue = 0f;
            added.FindPropertyRelative("fireOnce").boolValue = false;

            serializedObject.ApplyModifiedProperties();
            RebuildConnections(container);
        }

        private void RemoveConnection(SerializedProperty list, int index, VisualElement container, SkunkEntity entity) {
            serializedObject.Update();
            list.DeleteArrayElementAtIndex(index);
            serializedObject.ApplyModifiedProperties();
            RebuildConnections(container);
        }
    }
}