namespace Blackbox.Runtime.Services.Persistence {

    /// <summary>
    /// Provides versioned master keys for save encryption.
    /// </summary>
    public interface ISaveKeyProvider {

        byte CurrentKeyVersion { get; }

        byte[] GetMasterKey(byte keyVersion);
    }
}