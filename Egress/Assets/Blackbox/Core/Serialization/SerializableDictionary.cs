using System;
using System.Collections;
using System.Collections.Generic;
using Blackbox.Core.Logger;
using UnityEngine;

namespace Blackbox.Core.Serialization {
    /// <summary>
    /// Unity cannot natively serialize Dictionary&lt;TKey,TValue&gt; - this wraps one behind two
    /// parallel Lists (which Unity's serializer can handle) and rebuilds the runtime dictionary on
    /// deserialize via ISerializationCallbackReceiver. TKey/TValue must themselves be
    /// Unity-serializable (primitives, structs, UnityEngine.Object references, or [Serializable]
    /// classes). Duplicate or null keys are dropped on deserialize with a console warning rather
    /// than throwing, since Inspector edits routinely pass through an invalid intermediate state.
    /// </summary>
    [Serializable]
    [Obsolete("Unity now has a serialized dictionary by adding the [SerializeField] to a regular dictionary")]
    public class SerializableDictionary<TKey, TValue> : IDictionary<TKey, TValue>, ISerializationCallbackReceiver {
        #region Inspector Fields
        [SerializeField] private List<TKey> keys = new();
        [SerializeField] private List<TValue> values = new();
        #endregion
        
        #region Private Fields
        private readonly Dictionary<TKey, TValue> _dictionary = new();
        #endregion
        
        #region ISerializationCallbackReceiver
        public void OnBeforeSerialize() {
            keys.Clear();
            values.Clear();
            foreach (KeyValuePair<TKey, TValue> pair in _dictionary) {
                keys.Add(pair.Key);
                values.Add(pair.Value);
            }
        }

        public void OnAfterDeserialize() {
            _dictionary.Clear();
            int count = Mathf.Min(keys.Count, values.Count);

            for (int i = 0; i < count; i++) {
                if (keys[i] == null || _dictionary.ContainsKey(keys[i])) {
                    CustomLogger.LogWarning(true, $"SerializableDictionary: duplicate or null key '{keys[i]}' skipped on deserialize.");
                    continue;
                }

                _dictionary.Add(keys[i], values[i]);
            }
        }
        #endregion

        #region IDictionary Implementation
        public TValue this[TKey key] {
            get => _dictionary[key];
            set => _dictionary[key] = value;
        }

        public ICollection<TKey> Keys => _dictionary.Keys;
        public ICollection<TValue> Values => _dictionary.Values;
        public int Count => _dictionary.Count;
        public bool IsReadOnly => false;

        public void Add(TKey key, TValue value) => _dictionary.Add(key, value);
        public void Add(KeyValuePair<TKey, TValue> item) => _dictionary.Add(item.Key, item.Value);
        public void Clear() => _dictionary.Clear();
        public bool Contains(KeyValuePair<TKey, TValue> item) => ((IDictionary<TKey, TValue>)_dictionary).Contains(item);
        public bool ContainsKey(TKey key) => _dictionary.ContainsKey(key);
        public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex) => ((IDictionary<TKey, TValue>)_dictionary).CopyTo(array, arrayIndex);
        public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator() => _dictionary.GetEnumerator();
        public bool Remove(TKey key) => _dictionary.Remove(key);
        public bool Remove(KeyValuePair<TKey, TValue> item) => ((IDictionary<TKey, TValue>)_dictionary).Remove(item);
        public bool TryGetValue(TKey key, out TValue value) => _dictionary.TryGetValue(key, out value);
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        #endregion
    }
}