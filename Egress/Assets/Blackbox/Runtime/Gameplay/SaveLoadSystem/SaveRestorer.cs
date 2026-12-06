
using System;
using System.Collections.Generic;
using Blackbox.Core.Serialization;
using Blackbox.Runtime.Services.Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackbox.Runtime.Gameplay.SaveLoadSystem {

    /// <summary>
    /// Restores saved scene entities using their persistent GUIDs.
    /// </summary>
    public sealed class SaveRestorer {

        private readonly SaveRegistry _registry;
        private readonly ISerializer _serializer;

        public SaveRestorer(
            SaveRegistry registry,
            ISerializer serializer
        ) {
            _registry = registry ??
                throw new ArgumentNullException(nameof(registry));

            _serializer = serializer ??
                throw new ArgumentNullException(nameof(serializer));
        }

        public void Restore(GameData gameData, Scene scene) {

            if (gameData == null) {
                throw new ArgumentNullException(nameof(gameData));
            }

            if (gameData.Entries == null) {
                Debug.LogWarning("Save contains no entity entries.");
                return;
            }

            var entriesById =
                new Dictionary<SerializableGuid, SaveDataEntry>();

            // Build a lookup from the saved entity GUIDs.
            foreach (SaveDataEntry entry in gameData.Entries) {

                if (entry == null) continue;

                if (entry.id == SerializableGuid.Empty) {
                    Debug.LogWarning("Skipping save entry with empty GUID.");
                    continue;
                }

                if (entriesById.ContainsKey(entry.id)) {

                    Debug.LogError(
                        $"Duplicate entity GUID in save: " +
                        $"{entry.id.ToHexString()}"
                    );

                    continue;
                }

                entriesById.Add(entry.id, entry);
            }

            var restoredIds = new HashSet<SerializableGuid>();

            // Get entities that belong to the loaded scene.
            foreach (ISaveParticipant participant
                     in _registry.GetParticipants(scene)) {

                if (!entriesById.TryGetValue(
                    participant.Id,
                    out SaveDataEntry entry)) {

                    // New scene objects retain their default state.
                    continue;
                }

                if (!string.Equals(
                    participant.TypeKey,
                    entry.typeKey,
                    StringComparison.Ordinal)) {

                    Debug.LogError(
                        $"Entity type mismatch: {participant.Id}\n" +
                        $"Saved: {entry.typeKey}\n" +
                        $"Current: {participant.TypeKey}"
                    );

                    continue;
                }

                try {

                    participant.RestoreJson(
                        entry.json,
                        _serializer,
                        entry.dataVersion
                    );

                    restoredIds.Add(entry.id);
                }
                catch (Exception exception) {

                    Debug.LogError(
                        $"Failed to restore entity " +
                        $"{entry.id.ToHexString()}.\n{exception}"
                    );
                }
            }

            // Report saved entities that were not found in the scene.
            foreach (SaveDataEntry entry in gameData.Entries) {

                if (entry == null) continue;

                if (!restoredIds.Contains(entry.id)) {

                    Debug.LogWarning(
                        $"Saved entity {entry.id.ToHexString()} " +
                        "was not restored. It may no longer exist " +
                        "in the scene or may have an incompatible type."
                    );
                }
            }
        }
    }
}
