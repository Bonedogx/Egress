using System;
using System.Threading;
using System.Threading.Tasks;
using Blackbox.Runtime.Gameplay.Game;

namespace Blackbox.Runtime.Gameplay.Actions {
    /// <summary>
    /// Base class for actions. Metadata lives in public fields so JsonUtility can serialize it; derived
    /// actions add their payload as public/[SerializeField] fields. Marked [Serializable].
    /// </summary>
    [Serializable]
    public abstract class GameAction : IGameAction {
        #region Serialized Metadata
        public string actorId = "System";
        public long sequence;
        public int priority;
        #endregion

        #region Constructors
        protected GameAction() { }

        protected GameAction(string actorId, int priority = 0) {
            this.actorId = actorId;
            this.priority = priority;
        }
        #endregion

        #region IGameAction
        public virtual string ActionType => GetType().Name;
        public string ActorId => actorId;

        public long Sequence {
            get => sequence;
            set => sequence = value;
        }

        public int Priority => priority;
        public virtual bool BypassesPause => false;

        public virtual bool CanExecute(GameState currentState) => true;
        public abstract Task ExecuteAsync(ActionContext context, CancellationToken ct);
        #endregion
    }
}