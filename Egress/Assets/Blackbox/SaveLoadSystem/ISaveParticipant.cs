using Blackbox.Persistence;

namespace Blackbox.SaveLoadSystem {
    /// <summary>
    /// Non-generic view of a SaveableEntity&lt;TData&gt;, used by SaveLoadSystem's registry.
    /// Lets the registry capture/restore any saveable type without a switch or reflection
    /// over concrete TData types - each participant knows how to serialize itself.
    /// </summary>
    public interface ISaveParticipant {
        SerializableGuid Id { get; }
        string TypeKey { get; }
        string CaptureJson(ISerializer serializer);
        void RestoreJson(string json, ISerializer serializer);
    }
}