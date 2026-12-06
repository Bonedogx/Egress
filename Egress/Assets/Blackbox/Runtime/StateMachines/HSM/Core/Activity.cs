using System.Threading;
using System.Threading.Tasks;
using Blackbox.Core.Logger;

namespace Blackbox.Runtime.StateMachines.HSM.Core {
    // Activity Mode State
    public enum ActivityMode{ Inactive, Activating, Active, Deactivating }
    
    // Interface with the mode and Cancellation tokens for active and deactivated
    public interface IActivity {
        ActivityMode Mode { get; }
        Task ActivateAsync(CancellationToken ct);
        Task DeactivateAsync(CancellationToken ct);
    }
    
    /// <summary>
    /// Inherits IActivity and makes the calculation token methods into virtual tasks 
    /// </summary>
    public abstract class Activity : IActivity{
        #region Public Fields
        public ActivityMode Mode { get; protected set; } = ActivityMode.Inactive;
        #endregion
        
        #region Public API | Async Tasks
        public virtual async Task ActivateAsync(CancellationToken ct) {
            if (Mode != ActivityMode.Inactive) return;
            
            Mode = ActivityMode.Activating;
            await Task.CompletedTask;
            Mode = ActivityMode.Active;
            CustomLogger.Log(true,$"Activated {GetType().Name} (mode={Mode})");
        }

        public virtual async Task DeactivateAsync(CancellationToken ct) {
            if (Mode != ActivityMode.Active) return;
            
            Mode = ActivityMode.Deactivating;
            await Task.CompletedTask;
            Mode = ActivityMode.Inactive;
            CustomLogger.Log(true,$"Deactivated {GetType().Name} (mode={Mode})");
        }
        #endregion
    }
}