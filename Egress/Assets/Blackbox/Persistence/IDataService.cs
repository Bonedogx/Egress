using System.Collections.Generic;
using Blackbox.SaveLoadSystem;

namespace Blackbox.Persistence {
    public interface IDataService {
        void Save(GameData data, bool overwrite = true);
        GameData Load(string name);
        void Delete(string name);
        void DeleteAll(string name);
        IEnumerable<string> ListSaves();
    }
}