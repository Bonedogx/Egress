namespace Blackbox.Runtime.Services.Persistence {

    public interface ISaveEncryption {

        byte[] Encrypt(byte[] data);

        byte[] Decrypt(byte[] encryptedData);

        /// <summary>
        /// Determines whether the supplied file uses
        /// this encryption format.
        /// </summary>
        bool IsEncrypted(byte[] data);
    }
}