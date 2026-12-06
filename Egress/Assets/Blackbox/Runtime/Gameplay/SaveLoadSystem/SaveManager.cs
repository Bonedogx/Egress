
using System;
using System.Collections.Generic;
using System.Globalization;
using Blackbox.Core.Singleton;
using Blackbox.Runtime.Services.Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackbox.Runtime.Gameplay.SaveLoadSystem {

    [AddComponentMenu("Blackbox/Gameplay/SaveManager")]
    public sealed class SaveManager : PersistentSingleton<SaveManager> {

        #region Inspector

        [Header("Security")]

        [SerializeField]
        [Tooltip("Encrypt new save files using AES-256-CBC and HMAC-SHA256.")]
        private bool encryptSaveFiles = false;

        #endregion

        #region Private Fields

        private ISerializer _serializer;

        private IDataService _dataService;

        private SaveRegistry _registry;

        private SaveRestorer _restorer;

        private GameData _currentGameData;

        private GameData _pendingRestoreData;

        #endregion

        #region Properties

        public bool EncryptSaveFiles => encryptSaveFiles;

        public bool HasActiveGame => _currentGameData != null;

        public string CurrentSaveName =>
            _currentGameData?.saveName;

        #endregion

        #region Unity Lifecycle

        protected override void Awake() {

            base.Awake();

            InitializeDependencies();
        }

        private void OnEnable() {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable() {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        #endregion

        #region Initialization

        private void InitializeDependencies() {

            _serializer = new JsonSerializer();

            // Always provide the encryption implementation.
            // This allows older encrypted saves to load even
            // when encryption for new saves is disabled.
            ISaveKeyProvider keyProvider =
                new CompiledSaveKeyProvider();

            ISaveEncryption encryption =
                new AesCbcHmacSaveEncryption(keyProvider);

            _dataService = new FileDataService(
                _serializer,
                encryption,
                encryptSaveFiles
            );

            _registry = new SaveRegistry();

            _restorer = new SaveRestorer(
                _registry,
                _serializer
            );
        }

        #endregion

        #region New Game

        /// <summary>
        /// Starts a new game session and loads the starting scene.
        /// </summary>
        public void NewGame(
            string saveName,
            string startingScene
        ) {

            if (string.IsNullOrWhiteSpace(saveName)) {
                throw new ArgumentException(
                    "Save name cannot be empty.",
                    nameof(saveName)
                );
            }

            if (string.IsNullOrWhiteSpace(startingScene)) {
                throw new ArgumentException(
                    "Starting scene cannot be empty.",
                    nameof(startingScene)
                );
            }

            ValidateScene(startingScene);

            _currentGameData = new GameData {
                saveName = saveName,
                currentScene = startingScene
            };

            _pendingRestoreData = null;

            SceneManager.LoadScene(
                startingScene,
                LoadSceneMode.Single
            );
        }

        #endregion

        #region Save Game

        /// <summary>
        /// Saves the currently active gameplay scene.
        /// </summary>
        public void SaveGame() {

            if (_currentGameData == null) {
                throw new InvalidOperationException(
                    "There is no active game session to save."
                );
            }

            Scene activeScene = SceneManager.GetActiveScene();

            if (!activeScene.IsValid() || !activeScene.isLoaded) {
                throw new InvalidOperationException(
                    "There is no valid active scene to save."
                );
            }

            // Refresh scene discovery before capturing.
            _registry.RefreshLoadedScenes();

            // Capture into a fresh snapshot.
            var entries = new List<SaveDataEntry>();

            foreach (ISaveParticipant participant
                     in _registry.GetParticipants(activeScene)) {

                entries.Add(new SaveDataEntry {

                    id = participant.Id,

                    typeKey = participant.TypeKey,

                    dataVersion = participant.DataVersion,

                    json = participant.CaptureJson(_serializer)
                });
            }

            GameData saveSnapshot = new GameData {

                formatVersion = GameData.CurrentFormatVersion,

                saveName = _currentGameData.saveName,

                currentScene = activeScene.name,

                lastSavedUtc = DateTime.UtcNow.ToString(
                    "O",
                    CultureInfo.InvariantCulture
                ),

                Entries = entries
            };

            // Only update the current session after storage succeeds.
            _dataService.Save(saveSnapshot, true);

            _currentGameData = saveSnapshot;

            Debug.Log(
                $"Saved '{saveSnapshot.saveName}'. " +
                $"Scene: {activeScene.name}. " +
                $"Entities: {entries.Count}."
            );
        }

        #endregion

        #region Load Game

        /// <summary>
        /// Loads an existing save slot.
        /// Restoration happens after the saved scene loads.
        /// </summary>
        public void LoadGame(string saveName) {

            if (string.IsNullOrWhiteSpace(saveName)) {
                throw new ArgumentException(
                    "Save name cannot be empty.",
                    nameof(saveName)
                );
            }

            GameData loadedData = _dataService.Load(saveName);

            ValidateGameData(loadedData);

            if (string.IsNullOrWhiteSpace(loadedData.saveName)) {
                loadedData.saveName = saveName;
            }

            ValidateScene(loadedData.currentScene);

            _pendingRestoreData = loadedData;

            try {

                SceneManager.LoadScene(
                    loadedData.currentScene,
                    LoadSceneMode.Single
                );
            }
            catch {

                _pendingRestoreData = null;

                throw;
            }
        }

        /// <summary>
        /// Reloads the currently active save slot.
        /// </summary>
        public void ReloadGame() {

            if (_currentGameData == null) {
                throw new InvalidOperationException(
                    "There is no active game session."
                );
            }

            LoadGame(_currentGameData.saveName);
        }

        #endregion

        #region Scene Restoration

        private void OnSceneLoaded(
            Scene scene,
            LoadSceneMode mode
        ) {

            // Rebuild the registry after every scene load.
            _registry.RefreshLoadedScenes();

            if (_pendingRestoreData == null) {
                return;
            }

            // Ignore unrelated additive scene loads.
            if (!string.Equals(
                scene.name,
                _pendingRestoreData.currentScene,
                StringComparison.Ordinal
            )) {
                return;
            }

            GameData restoreData = _pendingRestoreData;

            _pendingRestoreData = null;

            _restorer.Restore(restoreData, scene);

            _currentGameData = restoreData;

            Debug.Log(
                $"Restored '{restoreData.saveName}' " +
                $"in scene '{scene.name}'."
            );
        }

        #endregion

        #region Save Management

        public void DeleteGame(string saveName) {

            _dataService.Delete(saveName);

            if (_currentGameData != null &&
                string.Equals(
                    _currentGameData.saveName,
                    saveName,
                    StringComparison.Ordinal
                )) {

                _currentGameData = null;
            }
        }

        public void DeleteAllSaves() {

            _dataService.DeleteAll();

            _currentGameData = null;

            _pendingRestoreData = null;
        }

        public IEnumerable<string> GetSaveNames() {
            return _dataService.ListSaves();
        }

        #endregion

        #region Validation

        private static void ValidateGameData(GameData data) {

            if (data == null) {
                throw new InvalidOperationException(
                    "Loaded game data is null."
                );
            }

            if (data.formatVersion != GameData.CurrentFormatVersion) {
                throw new NotSupportedException(
                    $"Save format version {data.formatVersion} " +
                    $"is not supported. Expected version " +
                    $"{GameData.CurrentFormatVersion}."
                );
            }

            if (string.IsNullOrWhiteSpace(data.currentScene)) {
                throw new InvalidOperationException(
                    "Save data does not contain a valid scene."
                );
            }

            if (data.Entries == null) {
                data.Entries = new List<SaveDataEntry>();
            }
        }

        private static void ValidateScene(string sceneName) {

            if (!Application.CanStreamedLevelBeLoaded(sceneName)) {
                throw new InvalidOperationException(
                    $"Scene '{sceneName}' cannot be loaded. " +
                    "Check that it is available in the project's build configuration."
                );
            }
        }

        #endregion
    }
}
