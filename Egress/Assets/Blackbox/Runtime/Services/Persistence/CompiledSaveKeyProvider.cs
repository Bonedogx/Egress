using System;
using System.Security.Cryptography;

namespace Blackbox.Runtime.Services.Persistence {

    /// <summary>
    /// Supplies a compiled master key for casual save protection.
    /// The key is shared by all builds of this game.
    /// </summary>
    public sealed class CompiledSaveKeyProvider : ISaveKeyProvider {

        private const byte KeyVersion1 = 1;

        // Replace with a unique 32-byte random key for your game.
        // Keep this value unchanged after releasing the game.
        private const string MasterKeyV1 =
            "HJfvMEUqkO4xVOJ2ccSUHaAHwjlU1HdHjrIUkYZbMvw=";

        public byte CurrentKeyVersion => KeyVersion1;

        public byte[] GetMasterKey(byte keyVersion) {

            switch (keyVersion) {

                case KeyVersion1:

                    byte[] key =
                        Convert.FromBase64String(MasterKeyV1);

                    if (key.Length != 32) {
                        throw new CryptographicException(
                            "Save master key must contain exactly 32 bytes."
                        );
                    }

                    return key;

                default:

                    throw new CryptographicException(
                        $"Unsupported save key version: {keyVersion}"
                    );
            }
        }
    }
}