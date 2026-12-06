#if UNITY_EDITOR
using System.Collections.Generic;
using Blackbox.Core.Serialization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Blackbox.Runtime.Gameplay.SaveLoadSystem.Editor {

    public static class SaveIdentityValidator {

        [MenuItem("Tools/Blackbox/Save System/Validate Scene IDs")]
        private static void ValidateSceneIds() {

            SaveIdentity[] identities =
                Object.FindObjectsByType<SaveIdentity>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None
                );

            var usedIds = new HashSet<SerializableGuid>();

            int repairedCount = 0;

            foreach (SaveIdentity identity in identities) {

                if (identity == null) continue;

                if (!identity.gameObject.scene.IsValid() ||
                    !identity.gameObject.scene.isLoaded) {
                    continue;
                }

                SerializableGuid id = identity.Id;

                if (id != SerializableGuid.Empty && usedIds.Add(id)) {
                    continue;
                }

                Undo.RecordObject(
                    identity,
                    "Regenerate Save Identity"
                );

                do {
                    identity.RegenerateIdForEditor();
                }
                while (!usedIds.Add(identity.Id));

                EditorUtility.SetDirty(identity);

                EditorSceneManager.MarkSceneDirty(
                    identity.gameObject.scene
                );

                repairedCount++;
            }

            Debug.Log(
                $"Save identity validation completed. " +
                $"Repaired {repairedCount} duplicate or empty IDs."
            );
        }
    }
}

#endif