using System;
using System.Collections.Generic;

namespace Blackbox.SaveLoadSystem {
    [Serializable]
    public class GameData {
        public string Name;
        public string CurrentLevelName;
        public List<SaveDataEntry> Entries = new();
    }

    [Serializable]
    public class SaveDataEntry {
        public SerializableGuid Id;
        public string TypeName;
        public string Json;
    }
}