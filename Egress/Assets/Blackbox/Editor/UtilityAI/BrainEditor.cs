using Blackbox.RunTime.Systems.UtilityAI;
using Blackbox.UtilityAI.Actions;
using Blackbox.UtilityAI.Considerations;
using UnityEditor;
using UnityEngine;

namespace Blackbox.UtilityAI.Editor {
    [CustomEditor(typeof(RunTime.Systems.UtilityAI.Brain))]
    public class BrainEditor : UnityEditor.Editor {
        #region Unity Lifecycle
        private void OnEnable() {
            this.RequiresConstantRepaint();
        }
        #endregion
            
        #region Public API
        public override void OnInspectorGUI() {
            base.OnInspectorGUI(); // Draw the default inspector

            RunTime.Systems.UtilityAI.Brain brain = (RunTime.Systems.UtilityAI.Brain)target;

            if (Application.isPlaying) {
                AIAction chosenAction = GetChosenAction(brain);

                if (chosenAction != null) {
                    EditorGUILayout.LabelField($"Current Chosen Action: {chosenAction.name}", EditorStyles.boldLabel);
                }
                
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Actions/Considerations", EditorStyles.boldLabel);


                foreach (AIAction action in brain.actions) {
                    float utility = action.CalculateUtility(brain.aiContext);
                    EditorGUILayout.LabelField($"Action: {action.name}, Utility: {utility:F2}");

                    // Draw the single consideration for the action
                    DrawConsideration(action.consideration, brain.aiContext, 1);
                }

                Repaint();
            } else {
                EditorGUILayout.HelpBox("Enter Play mode to view utility values.", MessageType.Info);
            }
        }
        #endregion
        
        #region Private API
        private void DrawConsideration(Consideration consideration, AIContext aiContext, int indentLevel) {
            EditorGUI.indentLevel = indentLevel;

            if (consideration is CompositeConsideration compositeConsideration) {
                EditorGUILayout.LabelField(
                    $"Composite Consideration: {compositeConsideration.name}, Operation: {compositeConsideration.operation}"
                );

                foreach (Consideration subConsideration in compositeConsideration.considerations) {
                    DrawConsideration(subConsideration, aiContext, indentLevel + 1);
                }
            } else {
                float value = consideration.Evaluate(aiContext);
                EditorGUILayout.LabelField($"Consideration: {consideration.name}, Value: {value:F2}");
            }

            EditorGUI.indentLevel = indentLevel - 1; // Reset indentation after drawing
        }

        private AIAction GetChosenAction(RunTime.Systems.UtilityAI.Brain brain) {
            float highestUtility = float.MinValue;
            AIAction chosenAction = null;

            foreach (var action in brain.actions) {
                float utility = action.CalculateUtility(brain.aiContext);
                if (utility > highestUtility) {
                    highestUtility = utility;
                    chosenAction = action;
                }
            }

            return chosenAction;
        }
        #endregion
    }
}