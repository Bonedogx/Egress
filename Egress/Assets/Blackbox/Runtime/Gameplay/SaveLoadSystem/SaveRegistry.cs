
using System;
using System.Collections.Generic;
using Blackbox.Core.Serialization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackbox.Runtime.Gameplay.SaveLoadSystem {

    /// <summary>
    /// Discovers and manages saveable scene entities.
    /// </summary>
    public sealed class SaveRegistry {

        #region Fields

        private readonly Dictionary<SerializableGuid, SaveableEntity>
            _entities = new();

        #endregion

        #region Properties

        public int Count => _entities.Count;

        #endregion

        #region Registration

        /// <summary>
        /// Creates and registers a SaveableEntity from a SaveIdentity.
        /// </summary>
        public bool Register(SaveIdentity identity) {

            if (identity == null) {
                Debug.LogError(
                    "Cannot register a null SaveIdentity."
                );

                return false;
            }

            if (!identity.HasValidId) {
                Debug.LogError(
                    $"SaveIdentity on '{identity.name}' has no valid ID.",
                    identity
                );

                return false;
            }

            SaveableEntity entity;

            try {
                entity = new SaveableEntity(identity);
            }
            catch (System.Exception exception) {

                Debug.LogError(
                    $"Failed to create SaveableEntity for '{identity.name}'.\n" +
                    exception,
                    identity
                );

                return false;
            }

            if (entity.ComponentCount == 0) {
                Debug.LogWarning(
                    $"'{identity.name}' has a SaveIdentity but no " +
                    "ISaveableComponent implementations.",
                    identity
                );

                return false;
            }

            if (_entities.TryGetValue(entity.Id, out SaveableEntity existing)) {

                if (ReferenceEquals(existing.Identity, identity)) {
                    return true;
                }

                Debug.LogError(
                    $"Duplicate Save ID detected: {entity.Id.ToHexString()}\n" +
                    $"Existing Entity: {existing.Name}\n" +
                    $"Duplicate Entity: {entity.Name}",
                    identity
                );

                return false;
            }

            _entities.Add(entity.Id, entity);

            return true;
        }

        /// <summary>
        /// Removes an entity from the registry.
        /// </summary>
        public bool Unregister(SaveIdentity identity) {

            if (identity == null) return false;

            if (!_entities.TryGetValue(
                identity.Id,
                out SaveableEntity existing
            )) {
                return false;
            }

            if (!ReferenceEquals(existing.Identity, identity)) {
                return false;
            }

            return _entities.Remove(identity.Id);
        }

        #endregion

        #region Scene Discovery

        /// <summary>
        /// Discovers saveable entities in a loaded scene.
        /// Inactive GameObjects are included.
        /// </summary>
        public void RegisterScene(Scene scene) {

            if (!scene.IsValid() || !scene.isLoaded) {
                Debug.LogWarning(
                    "Cannot register entities from an invalid or unloaded scene."
                );

                return;
            }

            GameObject[] roots = scene.GetRootGameObjects();

            foreach (GameObject root in roots) {

                SaveIdentity[] identities =
                    root.GetComponentsInChildren<SaveIdentity>(true);

                foreach (SaveIdentity identity in identities) {
                    Register(identity);
                }
            }
        }

        /// <summary>
        /// Rebuilds the registry using all currently loaded scenes.
        /// </summary>
        public void RefreshLoadedScenes() {

            Clear();

            for (int i = 0; i < SceneManager.sceneCount; i++) {

                Scene scene = SceneManager.GetSceneAt(i);

                RegisterScene(scene);
            }
        }

        #endregion

        #region Lookup

        public bool TryGet(
            SerializableGuid id,
            out SaveableEntity entity
        ) {
            return _entities.TryGetValue(id, out entity);
        }

        /// <summary>
        /// Gets all currently registered entities.
        /// Returns a new list rather than exposing the internal dictionary.
        /// </summary>
        public List<ISaveParticipant> GetParticipants() {

            var participants = new List<ISaveParticipant>();

            RemoveDestroyedEntities();

            foreach (SaveableEntity entity in _entities.Values) {
                participants.Add(entity);
            }

            return participants;
        }

        /// <summary>
        /// Gets registered entities belonging to one scene.
        /// </summary>
        [Obsolete("Obsolete")]
        public List<ISaveParticipant> GetParticipants(Scene scene) {

            var participants = new List<ISaveParticipant>();

            RemoveDestroyedEntities();

            foreach (SaveableEntity entity in _entities.Values) {

                if (entity.SceneHandle != scene.handle) continue;

                participants.Add(entity);
            }

            return participants;
        }

        #endregion

        #region Cleanup

        private void RemoveDestroyedEntities() {

            var destroyedIds = new List<SerializableGuid>();

            foreach (var entry in _entities) {

                if (!entry.Value.IsValid) {
                    destroyedIds.Add(entry.Key);
                }
            }

            foreach (SerializableGuid id in destroyedIds) {
                _entities.Remove(id);
            }
        }

        public void Clear() {
            _entities.Clear();
        }

        #endregion
    }
}
