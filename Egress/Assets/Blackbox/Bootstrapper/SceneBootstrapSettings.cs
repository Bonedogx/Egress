using System.IO;
using Blackbox.Attributes;
using Blackbox.SceneSystem;
using Blackbox.Utils;
using Blackbox.Utils.Extensions;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Bootstrapper {
    /// <summary>
    /// Determines what SceneBootstrapper loads additively when entering Play mode in the Editor.
    /// </summary>
    public enum BootstrapLoadMode { SingleScene, SceneGroup }

    /// <summary>
    /// Singleton settings asset that holds the scene reference(s) used by SceneBootstrapper.
    /// Replaces the old "first scene in Build Settings" convention with an explicit,
    /// drag-and-drop scene reference. Supports loading either a single bootstrap scene or
    /// an entire SceneGroup additively, chosen via LoadMode.
    /// </summary>
    public sealed class SceneBootstrapSettings : ScriptableObject {
        #region Inspector 
        [Title("Scene Bootstrap Settings")]
        
        [SerializeField] [Tooltip("This Settings either will load one scene or a scene group.")]
        private BootstrapLoadMode loadMode = BootstrapLoadMode.SingleScene;

        [SerializeField] 
        [ShowIf(nameof(loadMode), BootstrapLoadMode.SingleScene)]
        private SceneField bootstrapScene;
        
        [SerializeField]
        [ShowIf(nameof(loadMode), BootstrapLoadMode.SceneGroup)]
        private SceneGroup bootstrapSceneGroup;
        #endregion
        
        #region Public Feilds 
        public BootstrapLoadMode LoadMode => loadMode;
        public SceneField BootstrapScene => bootstrapScene;
        public SceneGroup BootstrapSceneGroup => bootstrapSceneGroup;
        #endregion
        
        #region Private Fields
        private static SceneBootstrapSettings instance;
        private const string AssetPath = "Assets/Settings/SceneBootstrapSettings.asset";
        #endregion
        
        #region API
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() {
            instance = null;
        }

        public static SceneBootstrapSettings Instance {
            get {
                if (instance == null) {
                    instance = AssetDatabase.LoadAssetAtPath<SceneBootstrapSettings>(AssetPath);

                    if (instance == null) {
                        instance = CreateInstance<SceneBootstrapSettings>();
                        Directory.CreateDirectory(Path.GetDirectoryName(AssetPath)!);
                        AssetDatabase.CreateAsset(instance, AssetPath);
                        AssetDatabase.SaveAssets();
                    }
                }

                return instance;
            }
        }

        [MenuItem("Bootstrapper/Select Settings Asset")]
        private static void SelectSettingsAsset() {
            Selection.activeObject = Instance;
            EditorGUIUtility.PingObject(Instance);
        }
        #endregion
    }
}