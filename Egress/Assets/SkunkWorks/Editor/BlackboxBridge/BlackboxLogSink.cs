using Blackbox.Core.Logger;
using SkunkWorks.Core;
using UnityEditor;

namespace SkunkWorks.BlackboxBridge {
    /// <summary>
    /// Routes SkunkWorks logging through Blackbox's CustomLogger so console output matches the rest of the
    /// project (colour-coded tag). This whole folder is optional: delete it and SkunkWorks falls back to Debug.Log.
    /// </summary>
    internal sealed class BlackboxLogSink : ILogSink {
        private const string Tag = "SkunkWorks"; // CustomLogger derives its tag from a file path, so we pass a plain name.

        public void Info(string message) => CustomLogger.Log(true, message, Tag);
        public void Warning(string message) => CustomLogger.LogWarning(true, message, Tag);
        public void Error(string message) => CustomLogger.LogError(true, message, Tag);
    }

    [InitializeOnLoad]
    internal static class BlackboxBridgeBootstrap {
        static BlackboxBridgeBootstrap() => SkunkLog.SetSink(new BlackboxLogSink());
    }
    
}
