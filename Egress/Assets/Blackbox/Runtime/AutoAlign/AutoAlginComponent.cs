#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace Blackbox.Runtime.AutoAlign {
    [ExecuteInEditMode]
    public class AutoAlginComponent : MonoBehaviour {
#if UNITY_EDITOR
        #region Public Fields
        [System.Serializable]
        public struct NormalAngleFields {
            public bool alignNormal;
        }

        public NormalAngleFields normalAngle;

        [HideInInspector] public Vector2 sceneViewMousePosition;
        [HideInInspector] public bool inMoveMode;

        #endregion

        #region Unity Lifecycle

        public void Update() {
            if (normalAngle.alignNormal && inMoveMode)
                AlignNormal();
        }

        #endregion

        #region Private API

        private void AlignNormal() {
            var cam = SceneView.GetAllSceneCameras()[0];
            var raycast = cam.ScreenPointToRay(sceneViewMousePosition);
            var rayHits = Physics.RaycastAll(raycast);
            System.Array.Sort(rayHits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in rayHits) {
                if (hit.collider.transform != transform && !hit.collider.transform.IsChildOf(transform)) {
                    transform.position = hit.point;
                    transform.up = hit.normal;
                    return;
                }
            }
        }

        #endregion

#endif
    }
}