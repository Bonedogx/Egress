using System;
using System.Collections.Generic;
using Blackbox.Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityUtiles;

namespace Blackbox.SaveLoadSystem {
    public class SaveLoadSystem : PersistentSingleton<SaveLoadSystem> {
        #region Inspector
        [SerializeField] private GameData gameData;
        #endregion 
        
        #region Private Fields
        private ISerializer serializer;
        private IDataService dataService;
        private readonly HashSet<ISaveParticipant> participants = new();
        private bool hasPendingRestore;
        #endregion
        
        #region Unity Lifecycle

        protected override void Awake() {
            base.Awake();
            serializer = new JsonSerializer();
            dataService = new FileDataService(serializer);
        }

        private void Start() {
            NewGame();
        }
        
        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        #endregion
        
        #region Public API
        public void NewGame() {
            gameData = new GameData {
                Name = "Game",
                CurrentLevelName = "Demo"
            };
            SceneManager.LoadScene(gameData.CurrentLevelName);
        }

        public void SaveGame() {
            gameData.Entries.Clear();

            foreach (var participant in participants) {
                gameData.Entries.Add(new SaveDataEntry {
                    Id = participant.Id,
                    TypeName = participant.TypeKey,
                    Json = participant.CaptureJson(serializer)
                });
            }

            dataService.Save(gameData);
        }

        public void LoadGame(string gameName) {
            gameData = dataService.Load(gameName);

            if (String.IsNullOrWhiteSpace(gameData.CurrentLevelName)) {
                gameData.CurrentLevelName = "Demo";
            }

            hasPendingRestore = true;
            SceneManager.LoadScene(gameData.CurrentLevelName);
        }
        
        public void ReloadGame() => LoadGame(gameData.Name);

        public void DeleteGame(string gameName) => dataService.Delete(gameName);

        /// <summary>
        /// Called by SaveableEntity instances on OnEnable/OnDisable. Self-registration means
        /// adding a new saveable type never requires touching this class.
        /// </summary>
        public void Register(ISaveParticipant participant) => participants.Add(participant);
        public void Deregister(ISaveParticipant participant) => participants.Remove(participant);
        #endregion
        
        #region Private API

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
            if (scene.name == "MainMenu") return;
            if (!hasPendingRestore) return;

            hasPendingRestore = false;
            RestoreParticipants();
        }

        private void RestoreParticipants() {
            var entriesById = new Dictionary<SerializableGuid, SaveDataEntry>();
            foreach (var entry in gameData.Entries) {
                entriesById[entry.Id] = entry; // assumes unique Ids - see SaveableEntity's duplicate-Id caveat
            }

            foreach (var participant in participants) {
                if (entriesById.TryGetValue(participant.Id, out var entry)) {
                    participant.RestoreJson(entry.Json, serializer);
                }
            }
        }
        #endregion
    }
}