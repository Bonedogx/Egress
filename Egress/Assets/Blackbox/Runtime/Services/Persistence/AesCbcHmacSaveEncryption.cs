
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Blackbox.Runtime.Services.Persistence {

    /// <summary>
    /// AES-256-CBC encryption with HMAC-SHA256 authentication.
    ///
    /// File format:
    /// [Magic 4]
    /// [Format Version 1]
    /// [Key Version 1]
    /// [IV 16]
    /// [Ciphertext]
    /// [HMAC 32]
    /// </summary>
    public sealed class AesCbcHmacSaveEncryption : ISaveEncryption {

        #region Private Constants

        private const byte FormatVersion = 1;

        private const int IvLength = 16;
        private const int TagLength = 32;
        private const int BlockLength = 16;

        private const int HeaderLength = 4 + 1 + 1 + IvLength;

        private const int MaximumFileSize = 128 * 1024 * 1024;

        private static readonly byte[] Magic = {
            0x42, 0x42, 0x53, 0x56
        };

        private const string EncryptionContext = "Blackbox.Save.AES256CBC.v1";

        private const string AuthenticationContext = "Blackbox.Save.HMACSHA256.v1";

        #endregion

        #region Dependencies

        private readonly ISaveKeyProvider _keyProvider;

        public AesCbcHmacSaveEncryption(
            ISaveKeyProvider keyProvider
        ) {
            _keyProvider = keyProvider ??
                throw new ArgumentNullException(nameof(keyProvider));
        }

        #endregion

        #region Encrypt

        public byte[] Encrypt(byte[] data) {

            if (data == null) {
                throw new ArgumentNullException(nameof(data));
            }

            byte keyVersion = _keyProvider.CurrentKeyVersion;

            byte[] masterKey =
                _keyProvider.GetMasterKey(keyVersion);

            byte[] encryptionKey = null;
            byte[] authenticationKey = null;

            try {

                ValidateMasterKey(masterKey);

                encryptionKey = DeriveKey(masterKey, EncryptionContext);

                authenticationKey = DeriveKey(masterKey, AuthenticationContext);

                // Generate a new cryptographically random IV.
                byte[] iv = GenerateRandomBytes(IvLength);

                // Encrypt the original save data.
                byte[] ciphertext = EncryptAes(data, encryptionKey, iv);

                // Construct the encrypted file header.
                byte[] output = new byte[
                    HeaderLength + ciphertext.Length + TagLength
                ];

                Buffer.BlockCopy(Magic, 0, output, 0, Magic.Length);

                output[4] = FormatVersion;
                output[5] = keyVersion;

                Buffer.BlockCopy(iv, 0, output, 6, IvLength);

                Buffer.BlockCopy(ciphertext, 0, output,
                    HeaderLength, ciphertext.Length);

                // Authenticate header, IV and ciphertext.
                byte[] tag = ComputeHmac
                (authenticationKey, output, 
                    output.Length - TagLength);

                Buffer.BlockCopy(
                    tag, 0, output, 
                    output.Length - TagLength, TagLength
                );

                return output;
            }
            finally {

                ClearKey(masterKey);
                ClearKey(encryptionKey);
                ClearKey(authenticationKey);
            }
        }

        #endregion

        #region Decrypt

        public byte[] Decrypt(byte[] encryptedData) {

            if (encryptedData == null) {
                throw new ArgumentNullException(nameof(encryptedData));
            }

            if (encryptedData.Length < HeaderLength + BlockLength + TagLength ||
                encryptedData.Length > MaximumFileSize) {

                throw new InvalidDataException(
                    "Invalid or unsupported save file size."
                );
            }

            ValidateHeader(encryptedData);

            byte keyVersion = encryptedData[5];

            byte[] masterKey =
                _keyProvider.GetMasterKey(keyVersion);

            byte[] encryptionKey = null;
            byte[] authenticationKey = null;

            try {

                ValidateMasterKey(masterKey);

                encryptionKey = DeriveKey(
                    masterKey,
                    EncryptionContext
                );

                authenticationKey = DeriveKey(
                    masterKey,
                    AuthenticationContext
                );

                int tagOffset = encryptedData.Length - TagLength;

                int ciphertextLength =
                    tagOffset - HeaderLength;

                if (ciphertextLength <= 0 ||
                    ciphertextLength % BlockLength != 0) {

                    throw new InvalidDataException(
                        "Invalid encrypted payload."
                    );
                }

                // Calculate the expected authentication tag.
                byte[] expectedTag = ComputeHmac(
                    authenticationKey,
                    encryptedData,
                    tagOffset
                );

                byte[] suppliedTag = new byte[TagLength];

                Buffer.BlockCopy(
                    encryptedData,
                    tagOffset,
                    suppliedTag,
                    0,
                    TagLength
                );

                // Reject modified or corrupted files before decrypting.
                if (!FixedTimeEquals(expectedTag, suppliedTag)) {

                    throw new CryptographicException(
                        "Save authentication failed. " +
                        "The save may have been modified or corrupted."
                    );
                }

                // Extract the initialization vector.
                byte[] iv = new byte[IvLength];

                Buffer.BlockCopy(
                    encryptedData,
                    6,
                    iv,
                    0,
                    IvLength
                );

                // Extract the ciphertext.
                byte[] ciphertext = new byte[ciphertextLength];

                Buffer.BlockCopy(
                    encryptedData,
                    HeaderLength,
                    ciphertext,
                    0,
                    ciphertextLength
                );

                return DecryptAes(
                    ciphertext,
                    encryptionKey,
                    iv
                );
            }
            finally {

                ClearKey(masterKey);
                ClearKey(encryptionKey);
                ClearKey(authenticationKey);
            }
        }

        public bool IsEncrypted(byte[] data) {

            if (data == null || data.Length < Magic.Length) {
                return false;
            }

            for (int i = 0; i < Magic.Length; i++) {

                if (data[i] != Magic[i]) {
                    return false;
                }
            }

            return true;
        }

        #endregion

        #region AES

        private static byte[] EncryptAes(
            byte[] data,
            byte[] key,
            byte[] iv
        ) {

            using (Aes aes = Aes.Create()) {

                aes.KeySize = 256;
                aes.BlockSize = 128;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                aes.Key = key;
                aes.IV = iv;

                using (ICryptoTransform encryptor =
                       aes.CreateEncryptor()) {

                    return encryptor.TransformFinalBlock(
                        data,
                        0,
                        data.Length
                    );
                }
            }
        }

        private static byte[] DecryptAes(
            byte[] ciphertext,
            byte[] key,
            byte[] iv
        ) {

            using (Aes aes = Aes.Create()) {

                aes.KeySize = 256;
                aes.BlockSize = 128;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                aes.Key = key;
                aes.IV = iv;

                using (ICryptoTransform decryptor =
                       aes.CreateDecryptor()) {

                    return decryptor.TransformFinalBlock(
                        ciphertext,
                        0,
                        ciphertext.Length
                    );
                }
            }
        }

        #endregion

        #region Key Derivation

        private static byte[] DeriveKey(
            byte[] masterKey,
            string context
        ) {

            byte[] contextBytes = Encoding.UTF8.GetBytes(context);

            using (var hmac = new HMACSHA256(masterKey)) {

                return hmac.ComputeHash(contextBytes);
            }
        }

        private static void ValidateMasterKey(byte[] key) {

            if (key == null || key.Length != 32) {

                throw new CryptographicException(
                    "Master key must contain exactly 32 bytes."
                );
            }
        }

        #endregion

        #region Authentication

        private static byte[] ComputeHmac(
            byte[] key,
            byte[] data,
            int length
        ) {

            using (var hmac = new HMACSHA256(key)) {

                return hmac.ComputeHash(data, 0, length);
            }
        }

        private static bool FixedTimeEquals(
            byte[] a,
            byte[] b
        ) {

            if (a == null || b == null || a.Length != b.Length) {
                return false;
            }

            int difference = 0;

            for (int i = 0; i < a.Length; i++) {
                difference |= a[i] ^ b[i];
            }

            return difference == 0;
        }

        #endregion

        #region Header

        private static void ValidateHeader(byte[] data) {

            for (int i = 0; i < Magic.Length; i++) {

                if (data[i] != Magic[i]) {

                    throw new InvalidDataException(
                        "Invalid save file identifier."
                    );
                }
            }

            if (data[4] != FormatVersion) {

                throw new NotSupportedException(
                    $"Unsupported encryption format version: {data[4]}"
                );
            }
        }

        #endregion

        #region Random

        private static byte[] GenerateRandomBytes(int length) {

            byte[] bytes = new byte[length];

            using (RandomNumberGenerator rng =
                   RandomNumberGenerator.Create()) {

                rng.GetBytes(bytes);
            }

            return bytes;
        }

        #endregion

        #region Cleanup

        private static void ClearKey(byte[] key) {

            if (key == null) return;

            Array.Clear(key, 0, key.Length);
        }

        #endregion
    }
}
