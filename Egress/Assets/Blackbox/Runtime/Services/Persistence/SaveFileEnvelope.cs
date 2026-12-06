using System;
using System.IO;
using System.Security.Cryptography;

namespace Blackbox.Runtime.Services.Persistence {
    /// <summary>
    /// Packages save payloads in a versioned file format.
    /// Supports plaintext and encrypted payloads.
    /// </summary>
    public static class SaveFileEnvelope {
        #region Constants

        private static readonly byte[] Magic = {
            0x42, 0x42, 0x53, 0x46 // BBSF
        };

        private const byte FormatVersion = 1;

        private const byte PlaintextFlag = 0;
        private const byte EncryptedFlag = 1;

        private const int HeaderLength = 6;
        private const int ChecksumLength = 32;

        #endregion

        #region Encode

        public static byte[] Encode(byte[] data, bool encrypt, ISaveEncryption encryption) {
            if (data == null) {
                throw new ArgumentNullException(nameof(data));
            }

            byte[] payload;

            byte flags;

            if (encrypt) {
                if (encryption == null) {
                    throw new InvalidOperationException(
                        "Encryption is enabled but no encryption service was supplied."
                    );
                }

                payload = encryption.Encrypt(data);
                flags = EncryptedFlag;
            }
            else {
                payload = AppendChecksum(data);
                flags = PlaintextFlag;
            }

            byte[] result = new byte[HeaderLength + payload.Length];

            Buffer.BlockCopy(Magic, 0, result, 0, Magic.Length);

            result[4] = FormatVersion;
            result[5] = flags;

            Buffer.BlockCopy(payload, 0, result, HeaderLength, payload.Length);

            return result;
        }

        #endregion

        #region Decode

        public static byte[] Decode(byte[] fileData, ISaveEncryption encryption) {
            if (fileData == null) {
                throw new ArgumentNullException(nameof(fileData));
            }

            // Support the earlier experimental save formats.
            // These are temporary compatibility paths for .sav files.
            if (!HasMagic(fileData)) {
                if (HasLegacyEncryptedMagic(fileData)) {
                    if (encryption == null) {
                        throw new InvalidDataException(
                            "Legacy encrypted save requires an encryption service."
                        );
                    }

                    return encryption.Decrypt(fileData);
                }

                if (LooksLikeLegacyJson(fileData)) {
                    return fileData;
                }

                throw new InvalidDataException(
                    "Unrecognized save file format."
                );
            }

            if (fileData.Length < HeaderLength) {
                throw new InvalidDataException(
                    "Save file header is incomplete."
                );
            }

            if (fileData[4] != FormatVersion) {
                throw new NotSupportedException(
                    $"Unsupported save container version: {fileData[4]}"
                );
            }

            int payloadLength = fileData.Length - HeaderLength;

            byte[] payload = new byte[payloadLength];

            Buffer.BlockCopy(fileData, HeaderLength, payload, 0, payloadLength);

            switch (fileData[5]) {
                case PlaintextFlag:
                    return VerifyChecksum(payload);

                case EncryptedFlag:

                    if (encryption == null) {
                        throw new InvalidDataException(
                            "Encrypted save cannot be opened without an encryption service."
                        );
                    }

                    return encryption.Decrypt(payload);

                default:
                    throw new InvalidDataException(
                        "Unknown save encryption flag."
                    );
            }
        }

        #endregion

        #region Plaintext Checksum

        private static byte[] AppendChecksum(byte[] data) {
            byte[] checksum;

            using (SHA256 sha = SHA256.Create()) {
                checksum = sha.ComputeHash(data);
            }

            byte[] result = new byte[data.Length + ChecksumLength];

            Buffer.BlockCopy(data, 0, result, 0, data.Length
            );

            Buffer.BlockCopy(checksum, 0, result, data.Length, ChecksumLength);

            return result;
        }

        private static byte[] VerifyChecksum(byte[] payload) {
            if (payload.Length < ChecksumLength) {
                throw new InvalidDataException(
                    "Save checksum is missing."
                );
            }

            int dataLength = payload.Length - ChecksumLength;

            byte[] data = new byte[dataLength];

            byte[] suppliedChecksum = new byte[ChecksumLength];

            Buffer.BlockCopy(payload, 0, data, 0, dataLength);

            Buffer.BlockCopy(payload, dataLength, suppliedChecksum, 0, ChecksumLength);

            byte[] expectedChecksum;

            using (SHA256 sha = SHA256.Create()) {
                expectedChecksum = sha.ComputeHash(data);
            }

            if (!FixedTimeEquals(
                    expectedChecksum,
                    suppliedChecksum
                )) {
                throw new InvalidDataException(
                    "Save checksum verification failed."
                );
            }

            return data;
        }

        #endregion

        #region Format Detection

        private static bool HasMagic(byte[] data) {
            if (data.Length < Magic.Length) return false;

            for (int i = 0; i < Magic.Length; i++) {
                if (data[i] != Magic[i]) return false;
            }

            return true;
        }

        private static bool HasLegacyEncryptedMagic(byte[] data) {
            return data.Length >= 4 &&
                   data[0] == 0x42 &&
                   data[1] == 0x42 &&
                   data[2] == 0x53 &&
                   data[3] == 0x56; // BBSV
        }

        private static bool LooksLikeLegacyJson(byte[] data) {
            int index = 0;

            // Allow an optional UTF-8 BOM.
            if (data.Length >= 3 &&
                data[0] == 0xEF &&
                data[1] == 0xBB &&
                data[2] == 0xBF) {
                index = 3;
            }

            while (index < data.Length) {
                byte value = data[index];

                if (value != 0x20 &&
                    value != 0x09 &&
                    value != 0x0A &&
                    value != 0x0D) {
                    break;
                }

                index++;
            }

            return index < data.Length && data[index] == (byte)'{';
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
    }
}