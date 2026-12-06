using Blackbox.Core.Serialization;
using UnityEngine;

namespace Blackbox.Runtime.Gameplay.SaveLoadSystem {

    /// <summary>
    /// Provides a persistent GUID for a scene GameObject.
    /// Contains no serialization or save-management logic.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SaveIdentity : MonoBehaviour {

        #region Inspector

        [SerializeField, HideInInspector]
        private SerializableGuid id;

        #endregion

        #region Properties

        public SerializableGuid Id {
            get{ EnsureId(); return id; }
        }

        public bool HasValidId => id != SerializableGuid.Empty;

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            EnsureId();
        }

        private void OnValidate() {

#if UNITY_EDITOR
            if (UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this)) {
                return;
            }
#endif

            if (gameObject.scene.IsValid() &&
                gameObject.scene.isLoaded) {

                EnsureId();
            }
        }

        #endregion

        #region Identity

        private void EnsureId() {

            if (id != SerializableGuid.Empty) return;

            id = SerializableGuid.NewGuid();

#if UNITY_EDITOR

            if (!Application.isPlaying &&
                gameObject.scene.IsValid()) {

                UnityEditor.EditorUtility.SetDirty(this);

                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                    gameObject.scene
                );
            }

#endif
        }

        [ContextMenu("Regenerate Save ID")]
        private void RegenerateId() {

            id = SerializableGuid.NewGuid();

#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

#if UNITY_EDITOR

        /// <summary>
        /// Editor-only access used by the duplicate ID validator.
        /// </summary>
        public void RegenerateIdForEditor() {
            RegenerateId();
        }

#endif

        #endregion
    }
}