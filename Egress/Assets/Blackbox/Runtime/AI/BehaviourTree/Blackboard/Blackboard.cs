using System;
using System.Collections.Generic;
using Blackbox.Core.Extensions;
using Blackbox.Core.Logger;

namespace Blackbox.Runtime.AI.BehaviourTree.Blackboard {
    [Serializable]
    public readonly struct BlackboardKey : IEquatable<BlackboardKey> {
        #region Private Fields
        private readonly string name;
        private readonly int hashedKey;
        #endregion
        
        #region Public Properties
        public string Name => name;
        #endregion
        
        #region Constructor | Blackboard Entry
        public BlackboardKey(string name) {
            this.name = name ?? string.Empty;
            hashedKey = this.name.ComputeFnv1Hash();
        }
        #endregion
        
        #region Public API
        public bool Equals(BlackboardKey other) =>
            hashedKey == other.hashedKey &&
            string.Equals(name, other.name, StringComparison.Ordinal);

        public override bool Equals(object obj) => obj is BlackboardKey other && Equals(other);
        public override int GetHashCode() => hashedKey;
        public override string ToString() => name;

        public static bool operator ==(BlackboardKey lhs, BlackboardKey rhs) => lhs.Equals(rhs);
        public static bool operator !=(BlackboardKey lhs, BlackboardKey rhs) => !lhs.Equals(rhs);
        #endregion
    }

    [Serializable]
    public class BlackboardEntry<T> {
        #region Public Fields
        public BlackboardKey Key { get; }
        public T Value { get; }
        public Type ValueType { get; }
        #endregion
        
        #region Constructor | Blackboard Entry
        public BlackboardEntry(BlackboardKey key, T value) {
            Key = key;
            Value = value;
            ValueType = typeof(T);
        }
        #endregion
        
        #region Public API
        public override bool Equals(object obj) => obj is BlackboardEntry<T> other && other.Key == Key;
        public override int GetHashCode() => Key.GetHashCode();
        #endregion
    }
    
    [Serializable]
    public class Blackboard {
        #region Private Fields
        private Dictionary<string, BlackboardKey> keyRegistry = new();
        private Dictionary<BlackboardKey, object> entries = new();
        #endregion
        
        #region Public API
        /// <summary>
        /// A list of Passed Actions 
        /// </summary>
        public List<Action> PassedActions { get; } = new();

        /// <summary>
        /// Adds an Action to Passed Actions
        /// </summary>
        /// <param name="action"></param>
        public void AddAction(Action action) {
            Preconditions.CheckNotNull(action);
            PassedActions.Add(action);
        }
        
        /// <summary>
        /// Clears Actions with a blackboard 
        /// </summary>
        public void ClearActions() => PassedActions.Clear();
        
        /// <summary>
        /// Only For Debug. Will Iterate on blackboard keys and Debug them out to the console
        /// </summary>
        public void Debug() {
            foreach (var entry in entries) {
                var entryType = entry.Value.GetType();

                if (entryType.IsGenericType && entryType.GetGenericTypeDefinition() == typeof(BlackboardEntry<>)) {
                    var valueProperty = entryType.GetProperty("Value");
                    if (valueProperty == null) continue;
                    var value = valueProperty.GetValue(entry.Value);
                    CustomLogger.Log(true,$"Key: {entry.Key}, Value: {value}");
                }
            }
        }
        
        /// <summary>
        /// Tries to get a value from a blackboard Key
        /// </summary>
        /// <param name="key">BlackboardKey</param>
        /// <param name="value">The value of the BlackboardKey [Float, Transforms, etc..]</param>
        /// <typeparam name="T">Blackboard Key Type</typeparam>
        /// <returns>Returns value of BlackboardKey</returns>
        public bool TryGetValue<T>(BlackboardKey key, out T value) {
            if (entries.TryGetValue(key, out var entry) && entry is BlackboardEntry<T> castedEntry) {
                value = castedEntry.Value;
                return true;
            }
            
            value = default;
            return false;
        }
        
        /// <summary>
        /// Sets value of a BlackboardKey
        /// </summary>
        /// <param name="key">BlackboardKey</param>
        /// <param name="value">The value of the BlackboardKey [Float, Transforms, etc..]</param>
        /// <typeparam name="T">BlackboardKey Type</typeparam>
        public void SetValue<T>(BlackboardKey key, T value) {
            entries[key] = new BlackboardEntry<T>(key, value);
        }
        
        /// <summary>
        /// Get or registers Blackboard Key. Will check to see if the key is null.
        /// If not then it will set the key as a new BlackboardKey, Register the Key and Return the Key
        /// </summary>
        /// <param name="keyName">String | name of key</param>
        /// <returns>New Blackboard Key with Key name</returns>
        public BlackboardKey GetOrRegisterKey(string keyName) {
            Preconditions.CheckNotNull(keyName);

            if (!keyRegistry.TryGetValue(keyName, out BlackboardKey key)) {
                key = new BlackboardKey(keyName);
                keyRegistry[keyName] = key;
            }
            
            return key;
        }
        
        public bool ContainsKey(BlackboardKey key) => entries.ContainsKey(key);
        
        public void Remove(BlackboardKey key) => entries.Remove(key);
        #endregion
    }
}