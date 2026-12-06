using System;
using System.Collections.Generic;
using Blackbox.Core.Extensions;
using UnityEngine;
using UnityEngine.AI;

namespace Blackbox.Runtime.AI.UtilityAI.Brain {
    [Serializable]
    public class AIContext {
        #region Public Fields
        public NavMeshAgent agent;
        public Transform target;
        public Sensor sensor;
        #endregion
        
        #region Private Fields
        private readonly Dictionary<Type, object> _stores = new();
        #endregion
        
        #region Public API
        public AIContext(Brain brain) {
            Preconditions.CheckNotNull(brain, nameof(brain));
            
            this.agent = brain.gameObject.GetOrAdd<NavMeshAgent>();
            this.sensor = brain.gameObject.GetOrAdd<Sensor>();
        }
        
        public T GetData<T>(string key) => Store<T>().TryGetValue(key, out var value) ? value : default;
        public void SetData<T>(string key, T value) => Store<T>()[key] = value;
        #endregion
        
        #region Private API

        private Dictionary<string, T> Store<T>() {
            if (_stores.TryGetValue(typeof(T), out var store)) {
                return (Dictionary<string, T>)store;
            }
            
            var created = new Dictionary<string, T>();
            _stores[typeof(T)] = created;
            return created;
        }
        
        #endregion
    }
}