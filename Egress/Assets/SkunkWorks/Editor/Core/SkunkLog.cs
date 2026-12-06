using UnityEngine;

namespace SkunkWorks.Core {
    /// <summary>Minimal logging abstraction so SkunkWorks never depends on a specific logger (Blackbox, etc.).</summary>
    public interface ILogSink {
        void Info(string message);
        void Warning(string message);
        void Error(string message);
    }

    public static class SkunkLog {
        private static ILogSink _sink = new UnityLogSink();

        public static void SetSink(ILogSink newSink) => _sink = newSink ?? new UnityLogSink();

        public static void Info(string message) => _sink.Info(message);
        public static void Warning(string message) => _sink.Warning(message);
        public static void Error(string message) => _sink.Error(message);

        private sealed class UnityLogSink : ILogSink {
            public void Info(string message) => Debug.Log($"[SkunkWorks] {message}");
            public void Warning(string message) => Debug.LogWarning($"[SkunkWorks] {message}");
            public void Error(string message) => Debug.LogError($"[SkunkWorks] {message}");
        }
    }
}
