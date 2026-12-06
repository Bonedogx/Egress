using System.Collections.Generic;
using Blackbox.Runtime.Gameplay.SaveLoadSystem;

namespace Blackbox.Runtime.Services.Persistence {
    public interface IDataService {
        void Save(GameData data, bool overwrite = true);
        GameData Load(string name);
        void Delete(string name);
        void DeleteAll();
        IEnumerable<string> ListSaves();
    }
}