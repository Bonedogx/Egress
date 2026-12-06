using UnityEngine;

namespace Blackbox.Runtime.Gameplay.Game {
    /// <summary>
    /// Thin Unity-side hook that resets <see cref="GameStateHandler"/>'s statics when Enter Play Mode
    /// options skip a domain reload. Keeps the handler itself free of Unity runtime attributes.
    /// </summary>
    internal static class GameStateUnityBootstrapper {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => GameStateHandler.Reset();
    }
}