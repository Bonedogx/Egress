using Blackbox.Runtime.Services.Service_Locator;

namespace Blackbox.Runtime.Services.Bootstrapper {
    /// <summary>
    /// Implemented by the root MonoBehaviour of a system prefab (e.g. SoundManager).
    /// SystemsBootstrapper calls this right after instantiating the prefab so the
    /// system can register itself with the ServiceLocator however it needs to -
    /// typically as itself, or as an interface if you want swappable implementations.
    /// </summary>
    /// <example>
    /// <code>
    /// public class SoundManager : PersistentSingleton&lt;SoundManager&gt;, IGameSystem {
    ///     public void OnRegister(ServiceLocator locator) => locator.Register&lt;SoundManager&gt;(this);
    /// }
    /// </code>
    /// </example>
    public interface IGameSystem {
        void OnRegister(ServiceLocator locator);
    }
}