namespace Blackbox.Runtime.AI.UtilityAI.Actions {
    /// <summary>
    /// High-level intent selected by the Utility AI Brain each frame (via the
    /// goal-setting AIActions) and consumed by the Behavior Tree's GoalGate
    /// strategy to decide which branch executes.
    ///
    /// Default(EnemyGoal) == Idle, so Context.GetData&lt;EnemyGoal&gt;("Goal")
    /// returns Idle before the Brain has run for the first time.
    /// </summary>

    public enum EnemyGoal {
        Idle, Patrol,  Investigate, Engage, StealV, Retreat, Dead
    }
}