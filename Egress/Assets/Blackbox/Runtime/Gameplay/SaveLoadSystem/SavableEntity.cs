using System;
using System.Collections.Generic;

namespace Blackbox.Runtime.Gameplay.SaveLoadSystem {

    [Serializable]
    public class SaveableEntityData {
        public List<SaveableComponentEntry> Components = new();
    }

    [Serializable]
    public class SaveableComponentEntry {
        public string SaveKey;
        public string TypeKey;
        public int DataVersion;
        public string Json;
    }
}