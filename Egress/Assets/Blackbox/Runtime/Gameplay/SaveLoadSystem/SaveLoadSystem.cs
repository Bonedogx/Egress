//CS: Making this Obsolete but keeping the script and it code just in case. Also do not complie and work as the saveload system has changed quite a bit. 

// using System;
// using System.Collections.Generic;
// using Blackbox.Core.Serialization;
// using Blackbox.Core.Singleton;
// using Blackbox.Runtime.Services.Persistence;
// using UnityEngine;
// using UnityEngine.SceneManagement;
//
// namespace Blackbox.Runtime.Gameplay.SaveLoadSystem {
//     [AddComponentMenu("Blackbox/Gameplay/SaveLoadSystem")]
//     public class SaveLoadSystem : PersistentSingleton<SaveLoadSystem> {
//         #region Inspector
//         [SerializeField] private GameData gameData;
//         #endregion 
//         
//         #region Private Fields
//         private ISerializer _serializer;
//         private IDataService _dataService;
//         private readonly HashSet<ISaveParticipant> _participants = new();
//         private bool _hasPendingRestore;
//         #endregion
//         
//         #region Unity Lifecycle
//
//         protected override void Awake() {
//             base.Awake();
//             _serializer = new JsonSerializer();
//             _dataService = new FileDataService(_serializer);
//         }
//
//         private void Start() {
//             NewGame();
//         }
//         
//         void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
//         void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
//
//         #endregion
//         
//         #region Public API
//         public void NewGame() {
//             gameData = new GameData {
//                 Name = "Game",
//                 CurrentLevelName = "Demo"
//             };
//             SceneManager.LoadScene(gameData.CurrentLevelName);
//         }
//
//         public void SaveGame() {
//             gameData.entries.Clear();
//
//             foreach (var participant in _participants) {
//                 gameData.entries.Add(new SaveDataEntry {
//                     Id = participant.Id,
//                     TypeName = participant.TypeKey,
//                     Json = participant.CaptureJson(_serializer)
//                 });
//             }
//
//             _dataService.Save(gameData);
//         }
//
//         public void LoadGame(string gameName) {
//             gameData = _dataService.Load(gameName);
//
//             if (String.IsNullOrWhiteSpace(gameData.CurrentLevelName)) {
//                 gameData.CurrentLevelName = "Demo";
//             }
//
//             _hasPendingRestore = true;
//             SceneManager.LoadScene(gameData.CurrentLevelName);
//         }
//         
//         public void ReloadGame() => LoadGame(gameData.Name);
//
//         public void DeleteGame(string gameName) => _dataService.Delete(gameName);
//
//         /// <summary>
//         /// Called by SaveableEntity instances on OnEnable/OnDisable. Self-registration means
//         /// adding a new saveable type never requires touching this class.
//         /// </summary>
//         public void Register(ISaveParticipant participant) => _participants.Add(participant);
//         public void Deregister(ISaveParticipant participant) => _participants.Remove(participant);
//         #endregion
//         
//         #region Private API
//
//         private void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
//             if (scene.name == "MainMenu") return;
//             if (!_hasPendingRestore) return;
//
//             _hasPendingRestore = false;
//             RestoreParticipants();
//         }
//
//         private void RestoreParticipants() {
//             var entriesById = new Dictionary<SerializableGuid, SaveDataEntry>();
//             foreach (var entry in gameData.entries) {
//                 entriesById[entry.Id] = entry; // assumes unique Ids - see SaveableEntity's duplicate-Id caveat
//             }
//
//             foreach (var participant in _participants) {
//                 if (entriesById.TryGetValue(participant.Id, out var entry)) {
//                     participant.RestoreJson(entry.Json, _serializer);
//                 }
//             }
//         }
//         #endregion
//     }
// }