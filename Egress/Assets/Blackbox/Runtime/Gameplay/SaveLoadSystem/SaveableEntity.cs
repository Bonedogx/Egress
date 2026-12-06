
using System;
using System.Collections.Generic;
using Blackbox.Core.Serialization;
using Blackbox.Runtime.Services.Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackbox.Runtime.Gameplay.SaveLoadSystem {

    /// <summary>
    /// Plain C# representation of a saveable GameObject.
    /// Coordinates all ISaveableComponent implementations
    /// attached to the same GameObject as SaveIdentity.
    /// </summary>
    public sealed class SaveableEntity : ISaveParticipant {

        #region Constants

        private const string EntityTypeKey =
            "blackbox.scene-entity";

        private const int EntityDataVersion = 1;

        #endregion

        #region Fields

        private readonly SaveIdentity _identity;

        private readonly List<ISaveableComponent> _components = new();

        #endregion

        #region Properties

        public SerializableGuid Id =>
            IsValid ? _identity.Id : SerializableGuid.Empty;

        public string TypeKey => EntityTypeKey;

        public int DataVersion => EntityDataVersion;

        public bool IsValid => _identity != null;

        public SaveIdentity Identity => _identity;

        public string Name =>
            IsValid ? _identity.gameObject.name : "Missing Entity";

        [Obsolete("Obsolete")]
        public int SceneHandle =>
            IsValid ? _identity.gameObject.scene.handle : -1;

        public int ComponentCount => _components.Count;

        #endregion

        #region Constructor

        public SaveableEntity(SaveIdentity identity) {

            if (identity == null) {
                throw new ArgumentNullException(nameof(identity));
            }

            _identity = identity;

            DiscoverComponents();

            ValidateComponents();
        }

        #endregion

        #region Component Discovery

        /// <summary>
        /// Finds every saveable component attached to this GameObject.
        /// Disabled components are included.
        /// </summary>
        private void DiscoverComponents() {

            _components.Clear();

            MonoBehaviour[] behaviours =
                _identity.GetComponents<MonoBehaviour>();

            foreach (MonoBehaviour behaviour in behaviours) {

                if (behaviour == null) continue;

                if (behaviour is ISaveableComponent saveable) {
                    _components.Add(saveable);
                }
            }
        }

        #endregion

        #region Validation

        /// <summary>
        /// Ensures all components have valid and unique SaveKeys.
        /// </summary>
        private void ValidateComponents() {

            var usedKeys = new HashSet<string>(
                StringComparer.Ordinal
            );

            foreach (ISaveableComponent component in _components) {

                if (IsDestroyed(component)) continue;

                if (string.IsNullOrWhiteSpace(component.SaveKey)) {
                    throw new InvalidOperationException(
                        $"A saveable component on '{Name}' " +
                        "has an empty SaveKey."
                    );
                }

                if (string.IsNullOrWhiteSpace(component.TypeKey)) {
                    throw new InvalidOperationException(
                        $"Saveable component '{component.SaveKey}' " +
                        $"on '{Name}' has an empty TypeKey."
                    );
                }

                if (component.DataVersion < 1) {
                    throw new InvalidOperationException(
                        $"Saveable component '{component.SaveKey}' " +
                        "has an invalid DataVersion."
                    );
                }

                if (!usedKeys.Add(component.SaveKey)) {
                    throw new InvalidOperationException(
                        $"Duplicate SaveKey '{component.SaveKey}' " +
                        $"found on '{Name}'."
                    );
                }
            }
        }

        private static bool IsDestroyed(
            ISaveableComponent component
        ) {
            return component is UnityEngine.Object unityObject &&
                   unityObject == null;
        }

        private void RemoveDestroyedComponents() {

            _components.RemoveAll(IsDestroyed);
        }

        #endregion

        #region Capture

        public string CaptureJson(ISerializer serializer) {

            if (serializer == null) {
                throw new ArgumentNullException(nameof(serializer));
            }

            if (!IsValid) {
                throw new InvalidOperationException(
                    "Cannot capture a destroyed SaveableEntity."
                );
            }

            RemoveDestroyedComponents();

            ValidateComponents();

            var data = new SaveableEntityData();

            foreach (ISaveableComponent component in _components) {

                data.Components.Add(new SaveableComponentEntry {

                    SaveKey = component.SaveKey,

                    TypeKey = component.TypeKey,

                    DataVersion = component.DataVersion,

                    Json = component.CaptureJson(serializer)
                });
            }

            return serializer.Serialize(data);
        }

        #endregion

        #region Restore

        public void RestoreJson(
            string json,
            ISerializer serializer,
            int savedVersion
        ) {

            if (serializer == null) {
                throw new ArgumentNullException(nameof(serializer));
            }

            if (!IsValid) {
                throw new InvalidOperationException(
                    "Cannot restore a destroyed SaveableEntity."
                );
            }

            if (savedVersion != EntityDataVersion) {
                throw new NotSupportedException(
                    $"Unsupported entity data version: {savedVersion}."
                );
            }

            SaveableEntityData data =
                serializer.Deserialize<SaveableEntityData>(json);

            if (data == null || data.Components == null) {
                throw new InvalidOperationException(
                    $"Invalid entity data for '{Name}'."
                );
            }

            RemoveDestroyedComponents();

            ValidateComponents();

            var entriesByKey =
                new Dictionary<string, SaveableComponentEntry>(
                    StringComparer.Ordinal
                );

            foreach (SaveableComponentEntry entry in data.Components) {

                if (entry == null) continue;

                if (string.IsNullOrWhiteSpace(entry.SaveKey)) {
                    throw new InvalidOperationException(
                        $"An entry on '{Name}' has an empty SaveKey."
                    );
                }

                if (!entriesByKey.TryAdd(entry.SaveKey, entry)) {
                    throw new InvalidOperationException(
                        $"Duplicate saved SaveKey '{entry.SaveKey}' " +
                        $"found on '{Name}'."
                    );
                }
            }

            var restoredKeys = new HashSet<string>(
                StringComparer.Ordinal
            );

            foreach (ISaveableComponent component in _components) {

                if (!entriesByKey.TryGetValue(
                    component.SaveKey,
                    out SaveableComponentEntry entry
                )) {
                    // New components retain their default state.
                    continue;
                }

                if (!string.Equals(
                    component.TypeKey,
                    entry.TypeKey,
                    StringComparison.Ordinal
                )) {

                    Debug.LogError(
                        $"Save type mismatch on '{Name}'.\n" +
                        $"SaveKey: {component.SaveKey}\n" +
                        $"Saved Type: {entry.TypeKey}\n" +
                        $"Current Type: {component.TypeKey}",
                        _identity
                    );

                    continue;
                }

                component.RestoreJson(
                    entry.Json,
                    serializer,
                    entry.DataVersion
                );

                restoredKeys.Add(component.SaveKey);
            }

            // Saved components that no longer exist in the scene.
            foreach (SaveableComponentEntry entry in data.Components) {

                if (entry == null) continue;

                if (!restoredKeys.Contains(entry.SaveKey)) {

                    Debug.LogWarning(
                        $"Saved component '{entry.SaveKey}' on '{Name}' " +
                        "could not be restored. It may have been removed.",
                        _identity
                    );
                }
            }
        }

        #endregion
    }
}
