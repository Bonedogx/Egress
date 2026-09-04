using Blackbox.Attributes;
using Blackbox.Persistence;
using UnityEngine;

namespace Blackbox.SaveLoadSystem {
    /// <summary>
    /// Base class for any component whose state should persist across saves. TData is the
    /// source of truth for this entity's saved state - subclasses read and write through
    /// the `data` field directly rather than holding their own duplicate runtime fields.
    ///
    /// Self-registers with SaveLoadSystem on enable/disable, so adding a new saveable type
    /// never requires editing SaveLoadSystem.cs.
    ///
    /// KNOWN LIMITATION: Id is baked into the prefab's serialized data. Spawning multiple
    /// instances of the same prefab at runtime (pooled enemies, etc.) will give them all the
    /// same Id, which collides in the save registry. Call AssignNewId() right after
    /// Instantiate() for anything spawned at runtime rather than placed in the scene.
    /// </summary>
    /// <typeparam name="TData">Plain-data class describing what gets persisted. Must be [Serializable].</typeparam>
    public abstract class SaveableEntity<TData> : MonoBehaviour, IBind<TData>, ISaveParticipant where TData : ISaveable, new() {
        #region Inspector
        [SerializeField] private SerializableGuid id;
        #endregion
        
        #region Fields
        protected TData data;
        #endregion
        
        #region Properties
        public SerializableGuid Id => id;
        public string TypeKey => typeof(TData).Name;
        #endregion
        
        #region Unity Lifecycle
        protected virtual void Awake() => Bind(new TData { Id = id });

        protected virtual void OnEnable() {
            if (!Application.isPlaying) return;
            SaveLoadSystem.Instance.Register(this);
        }

        protected virtual void OnDisable() {
            if (!Application.isPlaying) return;
            SaveLoadSystem.Instance.Deregister(this);
        }
        
        protected virtual void OnValidate() {
            if (id == SerializableGuid.Empty) id = SerializableGuid.NewGuid();
        }
        
        protected virtual void Reset() => id = SerializableGuid.NewGuid();
        #endregion
        
        #region Public API
        /// <summary>
        /// Call after Instantiate() for runtime-spawned entities to avoid Id collisions with the source prefab.
        /// </summary>
        public void AssignNewId() {
            id = SerializableGuid.NewGuid();
            if (data != null) data.Id = id;
        }
        #endregion
        
        #region IBind
        public void Bind(TData data) {
            this.data = data;
            this.data.Id = id;
        }
        #endregion
        
        #region ISaveParticipant
        public string CaptureJson(ISerializer serializer) => serializer.Serialize(data);

        public void RestoreJson(string json, ISerializer serializer) {
            data = serializer.Deserialize<TData>(json);
            id = data.Id;
        }
        #endregion
        
        #region Editor
        [Button("Regenerate Id")]
        private void RegenerateId() => id = SerializableGuid.NewGuid();
        #endregion
    }
}