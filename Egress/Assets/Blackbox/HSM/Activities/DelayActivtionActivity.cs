using System;
using System.Threading;
using System.Threading.Tasks;
using Blackbox.HSM.Core;

namespace Blackbox.HSM.Activities {
    public class DelayActivationActivity : Activity {
        #region Public Fields
        public float seconds = 0.2f;
        #endregion
        
        #region Public API | Activate Async
        /// <summary>
        /// Delays an activity within HSM. Default wait time is 0.2f. 
        /// </summary>
        /// <param name="ct">Async Cancellation Token</param>
        public override async Task ActivateAsync(CancellationToken ct) {
            await Task.Delay(TimeSpan.FromSeconds(seconds), ct);
            await base.ActivateAsync(ct);
        }
        #endregion
    }
}
