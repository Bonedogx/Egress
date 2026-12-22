#if UNITY_EDITOR
using System.Collections.Generic;
using Blackbox.Runtime.Gameplay.SaveLoadSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Blackbox.Editor.Gameplay.SaveLoadSystem {
    public static class SaveableEntityIdValidator {
        [MenuItem("Tools/Blackbox/Save System/Validate Legacy SaveableEntity IDs")]
        private static void ValidateSceneIds() {
            SaveableEntityBase[] entities =
                Object.FindObjectsByType<SaveableEntityBase>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None
                );

            var usedIds = new HashSet<Blackbox.Core.Serialization.SerializableGuid>();

            int repairedCount = 0;

            foreach (SaveableEntityBase entity in entities) {
                if (usedIds.Add(entity.Id)) {
                    continue;
                }

                Undo.RecordObject(entity, "Regenerate Duplicate Save ID");

                // Generate an ID that has not already been used.
                do {
                    entity.RegenerateIdForEditor();
                } while (!usedIds.Add(entity.Id));

                EditorUtility.SetDirty(entity);

                if (entity.gameObject.scene.IsValid()) {
                    EditorSceneManager.MarkSceneDirty(
                        entity.gameObject.scene
                    );
                }

                repairedCount++;
            }

            Debug.Log(
                $"Save ID validation complete. " +
                $"Found and repaired {repairedCount} duplicate IDs."
            );
        }
    }
}

#endif