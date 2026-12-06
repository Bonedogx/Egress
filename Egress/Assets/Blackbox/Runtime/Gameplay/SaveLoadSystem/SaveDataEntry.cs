using System;
using Blackbox.Core.Serialization;

namespace Blackbox.Runtime.Services.Persistence {
    [Serializable]
    public class SaveDataEntry {
        public SerializableGuid id;
        public string typeKey;
        public int dataVersion;
        public string json;
    }
}