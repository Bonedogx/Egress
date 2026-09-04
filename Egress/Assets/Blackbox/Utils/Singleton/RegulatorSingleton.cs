using UnityEngine;

namespace Blackbox.Utils.Singleton {
    public interface IFactory<T> where T : Component {
        
    }
    /// <summary>
    /// Persistent Regulator singleton, will destory any other older compoents of the same type (singleton) it finds on awake
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class RegulatorSingleton<T> : MonoBehaviour where T : Component {
        protected static T instance;
        
        public static bool HasInstance => instance != null;
        
        public float InitializedTime { get; private set; }

        public static T Instance {
            get {
                if (instance == null) {
                    instance = FindAnyObjectByType<T>();
                    if (instance == null) {
                        var go = new GameObject(typeof(T).Name);
                        go.hideFlags = HideFlags.HideAndDontSave;
                        instance = go.AddComponent<T>();
                    }
                }

                return instance;
            }
        }

        protected virtual void Awake() {
            InitializeSingleton();
        }

        protected virtual void InitializeSingleton() {
            if (!Application.isPlaying) return;
            InitializedTime = Time.time;
            DontDestroyOnLoad(gameObject);
            
            T[] oldInstances = FindObjectsByType<T>(FindObjectsInactive.Include);
            foreach (T old in oldInstances) {
                if (old.GetComponent<RegulatorSingleton<T>>().InitializedTime < InitializedTime) {
                    Destroy(old.gameObject);
                }
            }

            if (instance == null) {
                instance = this as T;
            }
        }
    }
        
}
