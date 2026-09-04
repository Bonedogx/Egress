using System;
using System.Collections.Generic;
using Blackbox.UtilityAI.Brain;
using Blackbox.Utils.Extensions;
using UnityEngine;
using UnityEngine.AI;

namespace Blackbox.RunTime.Systems.UtilityAI {
    [Serializable]
    public class AIContext {
        #region Public Fields
        public Brain brain;
        public NavMeshAgent agent;
        public Transform target;
        public Sensor sensor;
        #endregion
        
        #region Private Fields
        private readonly Dictionary<string, object> data = new();
        #endregion
        
        #region Public API
        public AIContext(Brain brain) {
            Preconditions.CheckNotNull(brain, nameof(brain));
            
            this.brain = brain;
            this.agent = brain.gameObject.GetOrAdd<NavMeshAgent>();
            this.sensor = brain.gameObject.GetOrAdd<Sensor>();
        }
        
        public T GetData<T>(string key) => data.TryGetValue(key, out var value) ? (T)value : default;
        public void SetData(string key, object value) => data[key] = value;
        #endregion
    }
}