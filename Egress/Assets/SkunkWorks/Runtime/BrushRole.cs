namespace SkunkWorks.Runtime {
    /// <summary>
    /// Geometry is normal visible level geometry. CollisionOnly is an invisible-in-game blocker (Hammer's player-clip brush).
    /// Trigger is an invisible-in-game volume that fires events when something enters it (a TriggerVolume entity).
    /// </summary>
    public enum BrushRole {
        Geometry,
        CollisionOnly,
        Trigger
    }
}