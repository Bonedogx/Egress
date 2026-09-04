using System;
using System.Collections.Generic;
using System.Linq;
using Blackbox.Utils;
using Blackbox.Utils.Extensions;
using JetBrains.Annotations;

namespace Blackbox.SceneSystem {
    [Serializable]
    public class SceneGroup {
        #region Public Fields
        public string groupName = "New Scene Group";
        public List<SceneData> Scenes;
        #endregion
        
        #region Public API | FindSceneNameByType
        public string FindSceneNameByType(SceneType sceneType) {
            return Scenes.FirstOrDefault(scene => scene.sceneType == sceneType)?.Reference.SceneName;
        }
        #endregion
    }
    
    [Serializable]
    public class SceneData {
        #region Public Fields
        public SceneField Reference;
        public string Name => Reference.SceneName;
        public SceneType sceneType;
        #endregion
    }
    
    [PublicAPI]
    public enum SceneState {
        UnSafe = 0,
        Regular = 1,
        Addressable = 2
    }
}