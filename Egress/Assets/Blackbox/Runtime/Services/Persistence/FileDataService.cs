
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Blackbox.Runtime.Gameplay.SaveLoadSystem;
using UnityEngine;

namespace Blackbox.Runtime.Services.Persistence {

    /// <summary>
    /// Handles save-file persistence.
    /// Supports both encrypted and unencrypted save files.
    /// </summary>
    public sealed class FileDataService : IDataService {

        #region Constants

        private const string FileExtension = ".sav";

        private const long MaximumSaveSize =
            128L * 1024L * 1024L;

        #endregion

        #region Fields

        private readonly ISerializer _serializer;
        private readonly ISaveEncryption _encryption;

        private readonly string _dataPath;

        private readonly bool _encryptNewSaves;

        #endregion

        #region Constructor

        public FileDataService(
            ISerializer serializer,
            ISaveEncryption encryption,
            bool encryptNewSaves = false
        ) {

            _serializer = serializer ??
                throw new ArgumentNullException(nameof(serializer));

            _encryption = encryption ??
                throw new ArgumentNullException(nameof(encryption));

            _encryptNewSaves = encryptNewSaves;

            _dataPath = Application.persistentDataPath;
        }

        #endregion

        #region Save

        public void Save(GameData data, bool overwrite = true) {

            if (data == null) {
                throw new ArgumentNullException(nameof(data));
            }

            string fileLocation = GetPathToFile(data.saveName);

            Directory.CreateDirectory(_dataPath);

            if (!overwrite && File.Exists(fileLocation)) {
                throw new IOException(
                    $"Save '{data.saveName}' already exists."
                );
            }

            // Serialize the complete save.
            string json = _serializer.Serialize(data);

            byte[] bytes = Encoding.UTF8.GetBytes(json);

            // Optionally encrypt the serialized data.
            if (_encryptNewSaves) {
                bytes = _encryption.Encrypt(bytes);
            }

            // Write the resulting save file.
            File.WriteAllBytes(fileLocation, bytes);
        }

        #endregion

        #region Load

        public GameData Load(string name) {

            string fileLocation = GetPathToFile(name);

            if (!File.Exists(fileLocation)) {
                throw new FileNotFoundException(
                    $"Save '{name}' was not found.",
                    fileLocation
                );
            }

            var fileInfo = new FileInfo(fileLocation);

            if (fileInfo.Length > MaximumSaveSize) {
                throw new InvalidDataException(
                    "Save file exceeds the maximum supported size."
                );
            }

            byte[] bytes = File.ReadAllBytes(fileLocation);

            // Determine the file format independently of the
            // current project encryption setting.
            if (_encryption.IsEncrypted(bytes)) {
                bytes = _encryption.Decrypt(bytes);
            }

            string json = Encoding.UTF8.GetString(bytes);

            GameData data =
                _serializer.Deserialize<GameData>(json);

            if (data == null) {
                throw new InvalidDataException(
                    $"Failed to deserialize save '{name}'."
                );
            }

            return data;
        }

        #endregion

        #region Delete

        public void Delete(string name) {

            string fileLocation = GetPathToFile(name);

            if (File.Exists(fileLocation)) {
                File.Delete(fileLocation);
            }
        }

        public void DeleteAll() {

            if (!Directory.Exists(_dataPath)) {
                return;
            }

            foreach (string filePath in Directory.GetFiles(
                _dataPath,
                "*" + FileExtension,
                SearchOption.TopDirectoryOnly
            )) {
                File.Delete(filePath);
            }
        }

        #endregion

        #region List Saves

        public IEnumerable<string> ListSaves() {

            if (!Directory.Exists(_dataPath)) {
                yield break;
            }

            foreach (string path in Directory.EnumerateFiles(
                _dataPath,
                "*" + FileExtension,
                SearchOption.TopDirectoryOnly
            )) {

                if (string.Equals(
                    Path.GetExtension(path),
                    FileExtension,
                    StringComparison.OrdinalIgnoreCase
                )) {

                    yield return Path.GetFileNameWithoutExtension(path);
                }
            }
        }

        #endregion

        #region Private API

        private string GetPathToFile(string fileName) {

            if (string.IsNullOrWhiteSpace(fileName)) {
                throw new ArgumentException(
                    "A valid save name must be provided.",
                    nameof(fileName)
                );
            }

            if (fileName == "." ||
                fileName == ".." ||
                fileName.Contains("/") ||
                fileName.Contains("\\") ||
                fileName.IndexOfAny(
                    Path.GetInvalidFileNameChars()
                ) >= 0) {

                throw new ArgumentException(
                    "Save name contains invalid characters.",
                    nameof(fileName)
                );
            }

            return Path.Combine(
                _dataPath,
                fileName + FileExtension
            );
        }

        #endregion
    }
}
