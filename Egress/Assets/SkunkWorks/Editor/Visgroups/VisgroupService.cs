using System.Collections.Generic;
using System.Linq;
using SkunkWorks.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkunkWorks.Visgroups {
    /// <summary>All visgroup operations: membership (stored on a VisgroupMember component per object) and visibility (Unity's SceneVisibilityManager).</summary>
    internal static class VisgroupService {
        /// <summary>Every custom group in the loaded scenes and the objects in it, sorted by name.</summary>
        public static SortedDictionary<string, List<GameObject>> CollectGroups() {
            var groups = new SortedDictionary<string, List<GameObject>>();

            foreach (VisgroupMember member in Object.FindObjectsByType<VisgroupMember>(FindObjectsInactive.Include)) {
                foreach (string groupName in member.Groups) {
                    if (!groups.TryGetValue(groupName, out List<GameObject> list)) groups[groupName] = list = new List<GameObject>();
                    list.Add(member.gameObject);
                }
            }

            return groups;
        }

        public static int AddTo(string group, IEnumerable<GameObject> objects) {
            int added = 0;

            foreach (GameObject go in objects) {
                if (go == null) continue;

                VisgroupMember member = go.GetComponent<VisgroupMember>();
                if (member == null) member = Undo.AddComponent<VisgroupMember>(go);
                else Undo.RecordObject(member, "Add to Visgroup");

                if (member.Add(group)) added++;
                EditorUtility.SetDirty(member);
            }

            return added;
        }

        public static void RemoveFrom(string group, IEnumerable<GameObject> objects) {
            foreach (GameObject go in objects) {
                if (go == null || !go.TryGetComponent(out VisgroupMember member)) continue;

                Undo.RecordObject(member, "Remove from Visgroup");
                member.Remove(group);

                if (member.Groups.Count == 0) Undo.DestroyObjectImmediate(member);
                else EditorUtility.SetDirty(member);
            }
        }

        public static void Delete(string group, IEnumerable<GameObject> members) => RemoveFrom(group, members.ToList());

        public static void SetVisible(IEnumerable<GameObject> objects, bool visible) {
            GameObject[] array = objects.Where(go => go != null).ToArray();
            if (array.Length == 0) return;

            if (visible) SceneVisibilityManager.instance.Show(array, true);
            else SceneVisibilityManager.instance.Hide(array, true);
        }

        public static bool IsAnyVisible(IEnumerable<GameObject> objects) {
            foreach (GameObject go in objects) {
                if (go != null && !SceneVisibilityManager.instance.IsHidden(go)) return true;
            }

            return false;
        }

        public static bool IsAllVisible(IEnumerable<GameObject> objects) {
            foreach (GameObject go in objects) {
                if (go != null && SceneVisibilityManager.instance.IsHidden(go)) return false;
            }

            return true;
        }
    }
}