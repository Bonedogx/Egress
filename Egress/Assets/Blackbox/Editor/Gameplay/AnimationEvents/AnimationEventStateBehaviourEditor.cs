using System;
using System.Linq;
using Blackbox.Core.Logger;
using Blackbox.Runtime.Gameplay.AnimationEvents;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Blackbox.Editor.Gameplay.AnimationEvents {
    [CustomEditor(typeof(AnimationEventStateBehaviour))]
    public class AnimationEventStateBehaviourEditor : UnityEditor.Editor {
        #region Private Fields
        private AnimatorState matchedState;
        private float previewTime;
        private bool isPreviewing;
        private int selectedEventIndex;
        private GameObject deoptimizedTarget;
        #endregion
        
        #region Editor API
        public override void OnInspectorGUI() {
            DrawDefaultInspector();
            
            AnimationEventStateBehaviour stateBehaviour = (AnimationEventStateBehaviour)target;

            if (!Validate(stateBehaviour, out string errorMessage)) {
                EditorGUILayout.HelpBox(errorMessage, MessageType.Info);
                return;
            }

            if (stateBehaviour.events == null || stateBehaviour.events.Count == 0) {
                EditorGUILayout.HelpBox("Add at least one event entry above to preview.", MessageType.Info);
                return;
            }

            GUILayout.Space(10);

            string[] labels = stateBehaviour.events
                .Select((e, i) => string.IsNullOrEmpty(e.eventName) ? $"Event {i}" : e.eventName)
                .ToArray();
            selectedEventIndex = Mathf.Clamp(selectedEventIndex, 0, labels.Length - 1);
            selectedEventIndex = EditorGUILayout.Popup("Preview Event", selectedEventIndex, labels);

            BlendTreeAnimationEventEntry entry = stateBehaviour.events[selectedEventIndex];

            if (isPreviewing) {
                if (GUILayout.Button("Stop Preview Mode")) {
                    StopPreview();
                }
                else {
                    PreviewAnimationClip(entry);
                }
            }
            else if (GUILayout.Button("Start Preview Mode")) {
                StartPreview();
            }

            GUILayout.Label($"Previewing '{entry.eventName}' at {previewTime:F2}s", EditorStyles.helpBox);
        }
        #endregion
        
        #region Private API

        private void StartPreview() {
            isPreviewing = true;

            GameObject target = Selection.activeGameObject;
            if (target == null || !target.TryGetComponent(out Animator animator)) return;

            if (!animator.hasTransformHierarchy) {
                AnimatorUtility.DeoptimizeTransformHierarchy(target);
                deoptimizedTarget = target;
            }

            if (!AnimationMode.InAnimationMode()) {
                AnimationMode.StartAnimationMode();
            }
        }
        
        private void StopPreview() {
            isPreviewing = false;
            
            if (AnimationMode.InAnimationMode()) {
                AnimationMode.StopAnimationMode();
            }

            EnforceTPose();

            if (deoptimizedTarget != null) {
                AnimatorUtility.OptimizeTransformHierarchy(deoptimizedTarget, null);
                deoptimizedTarget = null;
            }
        }
        
        [MenuItem("GameObject/Enforce T-Pose", false, 0)]
        private static void EnforceTPose() {
            GameObject selectedGameObject = Selection.activeGameObject;
            if (!selectedGameObject.TryGetComponent(out Animator animator) || !animator.avatar) {
                return;
            }

            SkeletonBone[] skeletonBones = animator.avatar.humanDescription.skeleton;

            foreach (HumanBodyBones humanbbs in Enum.GetValues(typeof(HumanBodyBones))) {
                if (humanbbs == HumanBodyBones.LastBone) {
                    continue;
                }
                
                Transform boneTransform = animator.GetBoneTransform(humanbbs);
                if (!boneTransform) {
                    continue;
                }
                
                SkeletonBone skeletonBone = skeletonBones.FirstOrDefault(bull => bull.name == boneTransform.name);
                if (skeletonBone.name == null) {
                    continue;
                }

                if (humanbbs == HumanBodyBones.Hips) {
                    boneTransform.localPosition = skeletonBone.position;
                }

                boneTransform.localRotation = skeletonBone.rotation;
                
            }
            
            CustomLogger.Log(true, "T-Pose enforced successfully on" + selectedGameObject.name);
        }

        private void PreviewAnimationClip(BlendTreeAnimationEventEntry entry) {
            if (!AnimationMode.InAnimationMode()) {
                return;
            }
            
            AnimationClip clip = ResolveClipForEntry(matchedState, entry);
            if (clip == null) return;

            previewTime = entry.triggerTime * clip.length;
            
            AnimationMode.SampleAnimationClip(Selection.activeGameObject, clip, previewTime);
        }

        /// <summary>
        /// Resolves the AnimationClip to preview for a given entry. Plain states resolve directly;
        /// BlendTree states look up entry.targetClipName among the tree's children (falling back to
        /// the first child clip if targetClipName is unset, so preview still does something useful).
        /// </summary>
        private AnimationClip ResolveClipForEntry(AnimatorState state, BlendTreeAnimationEventEntry entry) {
            if (state == null) return null;

            if (state.motion is AnimationClip directClip) return directClip;

            if (state.motion is BlendTree blendTree) {
                AnimationClip resolved = FindClipInBlendTree(blendTree, entry.targetClipName);
                if (resolved == null && !string.IsNullOrEmpty(entry.targetClipName)) {
                    CustomLogger.LogWarning(true,
                        $"AnimationEventStateBehaviourEditor: no clip named '{entry.targetClipName}' found in BlendTree '{blendTree.name}'.");
                }
                return resolved;
            }

            return null;
        }

        private static AnimationClip FindClipInBlendTree(BlendTree blendTree, string targetClipName) {
            // No name given - fall back to the first direct clip found.
            if (string.IsNullOrEmpty(targetClipName)) {
                foreach (ChildMotion child in blendTree.children) {
                    if (child.motion is AnimationClip clip) return clip;
                    if (child.motion is BlendTree nested) {
                        AnimationClip found = FindClipInBlendTree(nested, targetClipName);
                        if (found != null) return found;
                    }
                }
                return null;
            }

            foreach (ChildMotion child in blendTree.children) {
                if (child.motion is AnimationClip clip && clip.name == targetClipName) return clip;
                if (child.motion is BlendTree nested) {
                    AnimationClip found = FindClipInBlendTree(nested, targetClipName);
                    if (found != null) return found;
                }
            }

            return null;
        }

        private bool Validate(AnimationEventStateBehaviour stateBehaviour, out string errorMessage) {
            AnimatorController animatorController = GetValidAnimatorController(out errorMessage);
            if (animatorController == null) {
                return false;
            }

            matchedState = null;
            foreach (AnimatorControllerLayer layer in animatorController.layers) {
                matchedState = FindState(layer.stateMachine, stateBehaviour);
                if (matchedState != null) break;
            }

            if (matchedState == null) {
                errorMessage = "This behaviour isn't on a state in the selected object's Animator Controller. " +
                               "Make sure it was added to a state (not a sub-state machine or layer) " +
                               "and that the selected object uses this controller.";
                return false;
            }

            if (matchedState.motion == null) {
                errorMessage = $"State '{matchedState.name}' has no Motion assigned. Assign an AnimationClip or BlendTree.";
                return false;
            }

            return true;
        }
        
        private static AnimatorState FindState(AnimatorStateMachine machine, StateMachineBehaviour behaviour) {
            foreach (ChildAnimatorState child in machine.states) {
                if (child.state.behaviours.Contains(behaviour)) return child.state;
            }

            foreach (ChildAnimatorStateMachine sub in machine.stateMachines) {
                AnimatorState found = FindState(sub.stateMachine, behaviour);
                if (found != null) return found;
            }

            return null;
        }

        private AnimatorController GetValidAnimatorController(out string errorMessage) {
            errorMessage = string.Empty;

            GameObject targetGameObject = Selection.activeGameObject;

            if (targetGameObject == null) {
                errorMessage = "Please select a GameObject with an Animator to preview.";
                return null;
            }
            
            Animator animator = targetGameObject.GetComponent<Animator>();
            if (animator == null) {
                errorMessage = "The selected GameObject does not have an Animator component attached...";
                return null;
            }
            
            AnimatorController animatorController = animator.runtimeAnimatorController as AnimatorController;
            if (animatorController == null) {
                errorMessage = "The Selected Animator does not have a valid AnimatorController...";
                return null;
            }
            
            return animatorController;
        }
        #endregion
    }
}