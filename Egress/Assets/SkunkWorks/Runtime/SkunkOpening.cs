using UnityEngine;

namespace SkunkWorks.Runtime {
    /// <summary>
    /// Put this on the root of a door/window prefab. It drives a child Subtract brush (the "cutter", a 1x1x1 ProBuilder box)
    /// by scaling it to <see cref="Size"/>: width along X, height along Y, depth (the tunnel through the wall) along Z.
    /// Drop the prefab on a wall and the cutter carves the opening; move the prefab and the opening follows.
    /// Visuals (frame, glass, door leaf) are just other children - SkunkWorks only cares about the cutter.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SkunkOpening : MonoBehaviour {
        public enum PivotMode {
            /// <summary>The prefab origin is the middle of the opening (windows).</summary>
            Center,
            /// <summary>The prefab origin is the middle of the opening's bottom edge (doors, so they sit on the floor).</summary>
            BottomCenter
        }

        [Tooltip("The child Subtract brush that does the cutting. It must be a 1x1x1 box; this component scales it.")]
        [SerializeField] private Transform cutter;

        [Tooltip("Opening size in metres: X = width, Y = height, Z = depth through the wall.")]
        [SerializeField] private Vector3 size = new(1f, 2f, 0.5f);

        [SerializeField] private PivotMode pivot = PivotMode.BottomCenter;

        [Tooltip("When placed with the Opening tool (or Fit Depth To Wall), set the depth to the wall's thickness.")]
        [SerializeField] private bool fitDepthToWall = true;

        [Tooltip("When fitting, only cut the wall the opening was placed on instead of everything it overlaps.")]
        [SerializeField] private bool restrictToWall = true;

        [Tooltip("How far the cutter pokes out of both wall faces, so the cut never leaves a thin skin.")]
        [SerializeField, Min(0f)] private float overshoot = 0.05f;

        public Transform Cutter => cutter;
        public Vector3 Size => size;
        public PivotMode Pivot => pivot;
        public bool FitDepthToWall => fitDepthToWall;
        public bool RestrictToWall => restrictToWall;
        public float Overshoot => overshoot;

        public void Configure(Vector3 newSize, PivotMode newPivot, Transform cutterTransform) {
            size = newSize;
            pivot = newPivot;
            cutter = cutterTransform;
            Apply();
        }

        public void SetDepth(float depth) {
            size.z = Mathf.Max(0.01f, depth);
            Apply();
        }

        /// <summary>Pushes size and pivot onto the cutter's transform.</summary>
        public void Apply() {
            if (cutter == null) return;

            size = Vector3.Max(size, Vector3.one * 0.01f);
            cutter.localRotation = Quaternion.identity;
            cutter.localScale = size;
            cutter.localPosition = new Vector3(0f, pivot == PivotMode.BottomCenter ? size.y * 0.5f : 0f, 0f);
        }

        private void OnValidate() => Apply();
    }
}