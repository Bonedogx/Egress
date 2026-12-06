using System;
using System.Collections.Generic;
using Blackbox.Runtime.Services.Persistence;

namespace Blackbox.Runtime.Gameplay.SaveLoadSystem {
    [Serializable]
    public class GameData {

        public const int CurrentFormatVersion = 1;

        public int formatVersion = CurrentFormatVersion;

        public string saveName;

        public string currentScene;

        public string lastSavedUtc;

        public List<SaveDataEntry> Entries = new();
    }
}