using System.Collections.Generic;
using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.Services.Bootstrapper {
    /// <summary>
    /// Ordered list of system prefabs to spawn at boot. Reorder by dragging entries
    /// in the Inspector - order here is the instantiation/registration order.
    /// Lives outside the package folder if you want project-specific prefabs kept separate.
    /// </summary>
    [CreateAssetMenu(fileName = "GameSystemsConfig", menuName = "Blackbox/Bootstrap/Game Systems Config")]
    public class GameSystemsConfig : ScriptableObject {
        [Title("Game Systems Config")]
        [LabelText("Game System Prefabs List")]
        [Tooltip("Root of each prefab must implement IGameSystem. Instantiated in list order.")]
        public List<GameObject> systemPrefabs = new();
    }
}