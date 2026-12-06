using System.Collections.Generic;
using Blackbox.Core.Extensions;

namespace Blackbox.Core.Timers {
    public static class TimerManager {
        #region Private Lists
        private static readonly List<Timer> timers = new();
        private static readonly List<Timer> sweep = new();
        #endregion
        
        #region Public API
        public static void RegisterTimer(Timer timer) => timers.Add(timer);
        public static void DeregisterTimer(Timer timer) => timers.Remove(timer);

        public static void UpdateTimers() {
            if (timers.Count == 0) return;
            
            sweep.RefreshWith(timers);
            foreach (var timer in sweep) {
                timer.Tick();
            }
        }
        
        public static void Clear() {
            sweep.RefreshWith(timers);
            foreach (var timer in sweep) {
                timer.Dispose();
            }
            
            timers.Clear();
            sweep.Clear();
        }
        #endregion
    }
}