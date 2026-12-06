using Blackbox.Core.Serialization;
using Blackbox.Runtime.Services.Persistence;

namespace Blackbox.Runtime.Gameplay.SaveLoadSystem {

    /// <summary>
    /// Non-generic representation of an entire saveable scene entity.
    /// </summary>
    public interface ISaveParticipant {

        SerializableGuid Id { get; }

        string TypeKey { get; }

        int DataVersion { get; }

        string CaptureJson(ISerializer serializer);

        void RestoreJson(
            string json,
            ISerializer serializer,
            int savedVersion
        );
    }
}