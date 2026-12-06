using Blackbox.Core.Serialization;
using Blackbox.Runtime.Services.Persistence;
using UnityEngine;

namespace Blackbox.Runtime.Gameplay.SaveLoadSystem {
    /// <summary>
    /// Non-generic base class for all savable scene entities.
    /// Handles persistent identity and provides a common
    /// component type for scene discovery.
    /// </summary>
    public abstract class SaveableEntityBase : MonoBehaviour, ISaveParticipant {
        #region Inspector Fields

        [SerializeField] private SerializableGuid id;

        #endregion

        #region Public Properties

        public SerializableGuid Id {
            get {
                EnsureId();
                return id;
            }
        }

        public string TypeKey { get; }

        public abstract int DataVersion { get; }

        #endregion

        #region Unity Lifecycle

        protected virtual void Awake() {
            EnsureId();
        }

        protected virtual void OnValidate() {
            EnsureId();
        }

        #endregion

        #region Identity API

        private void EnsureId() {
            if (id == SerializableGuid.Empty) {
                id = SerializableGuid.NewGuid();
            }
        }

        /// <summary>
        /// Manually generates a new identity for this entity.
        /// Use the editor context menu when necessary.
        /// </summary>
        [ContextMenu("Regenerate Save ID")]
        private void RegenerateId() {
            id = SerializableGuid.NewGuid();

#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

#if UNITY_EDITOR

        public void RegenerateIdForEditor() {
            id = SerializableGuid.NewGuid();
        }

#endif

        #endregion

        #region ISaveParticipant Implementation

        public abstract string CaptureJson(ISerializer serializer);

        public abstract void RestoreJson(
            string json,
            ISerializer serializer,
            int savedVersion
        );

        #endregion
    }
}