namespace Blackbox.Runtime.Gameplay.SaveLoadSystem {
    /// <summary>
    /// Connects a component to its persisted data instances. TData is the source of the truth - implementers read/write
    /// through the bound data directly rather than duplicating its fields as separate runtime states.
    /// </summary>
    /// <typeparam name="TData"></typeparam>
    public interface IBind<TData> where TData : class, ISaveable {
        void Bind(TData data);
    }
    
}