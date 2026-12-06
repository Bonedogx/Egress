using Blackbox.Core.Serialization;

namespace Blackbox.Runtime.Gameplay.SaveLoadSystem {
    public interface ISaveable {
        SerializableGuid Id { get; set; }
    }
}