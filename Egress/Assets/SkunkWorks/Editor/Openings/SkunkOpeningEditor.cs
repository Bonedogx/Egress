using SkunkWorks.Runtime;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace SkunkWorks.Openings {
    /// <summary>
    /// Inspector for openings: the normal fields plus a button that refits the opening to the wall it's sitting in.
    /// </summary>
    [CustomEditor(typeof(SkunkOpening))]
    public sealed class SkunkOpeningEditor : Editor {
        public override VisualElement CreateInspectorGUI() {
            var root = new VisualElement();

            SerializedProperty iterator = serializedObject.GetIterator();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren)) {
                enterChildren = false;
                if (iterator.propertyPath == "m_Script") continue;
                root.Add(new PropertyField(iterator.Copy()));
            }

            var fitButton = new Button(FitSelected) { text = "Fit Depth To Wall" };
            fitButton.style.marginTop = 6;
            fitButton.tooltip = "Sets the depth to the thickness of the solid brush this opening is inside, centres it in the wall, and limits the cut to that wall (if enabled).";
            root.Add(fitButton);

            root.Bind(serializedObject);
            return root;
        }

        private void FitSelected() {
            foreach (Object inspected in targets) {
                if (inspected is SkunkOpening opening) OpeningFitter.FitToSurroundingWall(opening);
            }
        }
    }
}