using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.Audio.Zones {
    /// <summary>
    /// A zone's serialized point list (stored in the zone's local space) exposed in world space.
    /// Edits go through SerializedProperty so undo/redo and scene dirtying come for free.
    /// </summary>
    internal sealed class AudioZonePointList {
        private readonly SerializedProperty property;
        private readonly Transform space;

        public AudioZonePointList(SerializedProperty property, Transform space) {
            this.property = property;
            this.space = space;
        }

        public int Count => property.arraySize;

        public Vector3 GetWorld(int index) => space.TransformPoint(property.GetArrayElementAtIndex(index).vector3Value);

        public void SetWorld(int index, Vector3 world) =>
            property.GetArrayElementAtIndex(index).vector3Value = space.InverseTransformPoint(world);

        public int Insert(int index, Vector3 world) {
            property.InsertArrayElementAtIndex(index);
            SetWorld(index, world);
            return index;
        }

        public int Add(Vector3 world) => Insert(Count, world);

        public void RemoveAt(int index) => property.DeleteArrayElementAtIndex(index);

        public void Clear() => property.ClearArray();
    }
}