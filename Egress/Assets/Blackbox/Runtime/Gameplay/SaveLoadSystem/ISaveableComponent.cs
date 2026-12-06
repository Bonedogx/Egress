using Blackbox.Runtime.Services.Persistence;

namespace Blackbox.Runtime.Gameplay.SaveLoadSystem {

    /// <summary>
    /// Implemented by any component that wants to persist its state.
    /// </summary>
    public interface ISaveableComponent {

        /// <summary>
        /// Unique identifier for this component on its GameObject.
        /// Multiple GameObjects can use the same SaveKey.
        /// </summary>
        string SaveKey { get; }

        /// <summary>
        /// Stable identifier representing this component's data type.
        /// Do not base this on the class name.
        /// </summary>
        string TypeKey { get; }

        /// <summary>
        /// Version of this component's saved data structure.
        /// </summary>
        int DataVersion { get; }

        /// <summary>
        /// Captures this component's current state.
        /// </summary>
        string CaptureJson(ISerializer serializer);

        /// <summary>
        /// Restores this component's state.
        /// </summary>
        void RestoreJson(
            string json,
            ISerializer serializer,
            int savedVersion
        );
    }
}