using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.SmartMouse {
    /// <summary>
    /// Drops the current selection under real PhysX simulation and bakes the settled transform back once
    /// everything comes to rest (or a timeout is hit). Unlike hover selection and surface snapping, this
    /// needs actual Colliders in the scene - PhysX itself requires them, so there's no collider-free path
    /// here the way MeshTriangleRaycaster gives the other two features.
    ///
    /// Any Rigidbody/Collider added purely for the simulation is removed afterward; anything an object
    /// already had is restored to its pre-drop state (kinematic/gravity flags) rather than left altered.
    /// </summary>
    public static class SmartMousePhysicsDrop {
        #region Private Nested Types
        private class DropState {
            public Transform Transform;
            public Rigidbody Rigidbody;
            public bool AddedRigidbody;
            public Collider AddedCollider;
            public bool OriginalIsKinematic;
            public bool OriginalUseGravity;
        }
        #endregion

        #region Private Constants
        private const float FixedTimestep = 1f / 60f;
        private const float MinSimulatedSecondsBeforeRestCheck = 0.1f; // Otherwise "at rest" trips instantly on frame 1.
        #endregion

        #region Menu
        [MenuItem("Tools/Blackbox/Smart Mouse/Physics Drop Selection")]
        private static void DropSelectionMenuItem() => DropSelection(Selection.transforms);

        [MenuItem("Tools/Blackbox/Smart Mouse/Physics Drop Selection", true)]
        private static bool DropSelectionValidate() => Selection.transforms.Length > 0;
        #endregion

        #region Public API
        /// <summary>Simulates gravity on every transform in the selection until it settles, then bakes the result in.</summary>
        public static void DropSelection(Transform[] selection) {
            if (selection == null || selection.Length == 0) return;

            var states = new List<DropState>(selection.Length);

            Undo.SetCurrentGroupName("Smart Mouse Physics Drop");
            int undoGroup = Undo.GetCurrentGroup();

            foreach (Transform t in selection) {
                if (t == null) continue;
                Undo.RecordObject(t, "Smart Mouse Physics Drop");
                states.Add(PrepareForSimulation(t));
            }

            SimulateUntilAtRestOrTimeout(states);

            foreach (DropState state in states) CleanUpSimulation(state);

            Undo.CollapseUndoOperations(undoGroup);
        }
        #endregion

        #region Private API | Preparation
        private static DropState PrepareForSimulation(Transform t) {
            var state = new DropState { Transform = t };

            if (!t.TryGetComponent<Collider>(out _)) {
                state.AddedCollider = AddBoundsCollider(t.gameObject);
            }

            if (!t.TryGetComponent(out Rigidbody rigidbody)) {
                rigidbody = Undo.AddComponent<Rigidbody>(t.gameObject);
                state.AddedRigidbody = true;
            }
            else {
                state.OriginalIsKinematic = rigidbody.isKinematic;
                state.OriginalUseGravity = rigidbody.useGravity;
            }

            rigidbody.isKinematic = false;
            rigidbody.useGravity = true;
            rigidbody.linearVelocity = Vector3.zero;
            rigidbody.angularVelocity = Vector3.zero;
            rigidbody.WakeUp();

            state.Rigidbody = rigidbody;
            return state;
        }

        // Fits a BoxCollider to the mesh's local bounds when possible, rather than leaving Unity's
        // context-free 1x1x1 default - matters for anything that isn't roughly cube-shaped.
        private static Collider AddBoundsCollider(GameObject go) {
            var box = Undo.AddComponent<BoxCollider>(go);

            if (go.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null) {
                Bounds localBounds = filter.sharedMesh.bounds;
                box.center = localBounds.center;
                box.size = localBounds.size;
            }

            return box;
        }
        #endregion

        #region Private API | Simulation
        private static void SimulateUntilAtRestOrTimeout(List<DropState> states) {
            SimulationMode previousMode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;

            float elapsed = 0f;
            float maxSeconds = SmartMouseSettings.PhysicsDropMaxSeconds;
            Physics.SyncTransforms();

            while (elapsed < maxSeconds) {
                Physics.Simulate(FixedTimestep);
                elapsed += FixedTimestep;

                if (elapsed >= MinSimulatedSecondsBeforeRestCheck && AllAtRest(states)) break;
            }

            Physics.simulationMode = previousMode;
        }

        private static bool AllAtRest(List<DropState> states) {
            float threshold = SmartMouseSettings.PhysicsDropSleepThreshold;
            float thresholdSqr = threshold * threshold;

            foreach (DropState state in states) {
                if (state.Rigidbody == null) continue;
                if (state.Rigidbody.linearVelocity.sqrMagnitude > thresholdSqr) return false;
            }

            return true;
        }
        #endregion

        #region Private API | Cleanup
        private static void CleanUpSimulation(DropState state) {
            if (state.Transform == null) return;

            if (state.AddedRigidbody && state.Rigidbody != null) {
                Undo.DestroyObjectImmediate(state.Rigidbody);
            }
            else if (state.Rigidbody != null) {
                state.Rigidbody.isKinematic = state.OriginalIsKinematic;
                state.Rigidbody.useGravity = state.OriginalUseGravity;
                state.Rigidbody.linearVelocity = Vector3.zero;
                state.Rigidbody.angularVelocity = Vector3.zero;
            }

            if (state.AddedCollider != null) Undo.DestroyObjectImmediate(state.AddedCollider);
        }
        #endregion
    }
}