namespace Blackbox.Runtime.Services.EventBus {
    /// <summary>
    /// Interface for events routed through EventBus&lt;T&gt;.
    /// Use this for gloabal, decoupled broadcasts where the publisher and subscriber have not direct reference to each other
    /// (e.g a UI element bound to a specific HealthComponent).
    /// </summary>
    public interface IEvent { }
}