using System;
using System.Collections;
using System.Collections.Generic;
using Blackbox.Logger;
using UnityEngine;

namespace Blackbox.Serialization {
    /// <summary>
    /// Unity cannot natively serialize Dictionary&lt;TKey,TValue&gt; - this wraps one behind two
    /// parallel Lists (which Unity's serializer can handle) and rebuilds the runtime dictionary on
    /// deserialize via ISerializationCallbackReceiver. TKey/TValue must themselves be
    /// Unity-serializable (primitives, structs, UnityEngine.Object references, or [Serializable]
    /// classes). Duplicate or null keys are dropped on deserialize with a console warning rather
    /// than throwing, since Inspector edits routinely pass through an invalid intermediate state.
    /// </summary>
    [Serializable]
    public class SerializableDictionary<TKey, TValue> : IDictionary<TKey, TValue>, ISerializationCallbackReceiver {
        #region Inspector Fields
        [SerializeField] private List<TKey> keys = new();
        [SerializeField] private List<TValue> values = new();
        #endregion
        
        #region Private Fields
        private readonly Dictionary<TKey, TValue> dictionary = new();
        #endregion
        
        #region ISerializationCallbackReceiver
        public void OnBeforeSerialize() {
            keys.Clear();
            values.Clear();
            foreach (KeyValuePair<TKey, TValue> pair in dictionary) {
                keys.Add(pair.Key);
                values.Add(pair.Value);
            }
        }

        public void OnAfterDeserialize() {
            dictionary.Clear();
            int count = Mathf.Min(keys.Count, values.Count);

            for (int i = 0; i < count; i++) {
                if (keys[i] == null || dictionary.ContainsKey(keys[i])) {
                    CustomLogger.LogWarning(true, $"SerializableDictionary: duplicate or null key '{keys[i]}' skipped on deserialize.");
                    continue;
                }

                dictionary.Add(keys[i], values[i]);
            }
        }
        #endregion

        #region IDictionary Implementation
        public TValue this[TKey key] {
            get => dictionary[key];
            set => dictionary[key] = value;
        }

        public ICollection<TKey> Keys => dictionary.Keys;
        public ICollection<TValue> Values => dictionary.Values;
        public int Count => dictionary.Count;
        public bool IsReadOnly => false;

        public void Add(TKey key, TValue value) => dictionary.Add(key, value);
        public void Add(KeyValuePair<TKey, TValue> item) => dictionary.Add(item.Key, item.Value);
        public void Clear() => dictionary.Clear();
        public bool Contains(KeyValuePair<TKey, TValue> item) => ((IDictionary<TKey, TValue>)dictionary).Contains(item);
        public bool ContainsKey(TKey key) => dictionary.ContainsKey(key);
        public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex) => ((IDictionary<TKey, TValue>)dictionary).CopyTo(array, arrayIndex);
        public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator() => dictionary.GetEnumerator();
        public bool Remove(TKey key) => dictionary.Remove(key);
        public bool Remove(KeyValuePair<TKey, TValue> item) => ((IDictionary<TKey, TValue>)dictionary).Remove(item);
        public bool TryGetValue(TKey key, out TValue value) => dictionary.TryGetValue(key, out value);
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        #endregion
    }
}