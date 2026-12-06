namespace Blackbox.Runtime.Gameplay.Springs.Runtime {
    /// <summary>
    /// Implemented by spring behaviours that can be "bumped" with an impulse of velocity
    /// (e.g. a button that jiggles when hovered) without changing their current target.
    /// </summary>
    /// <typeparam name="T">The value type being nudged (Vector2, Vector3, Quaternion, etc.).</typeparam>
    /// <example>
    /// <code>
    /// // Give the object a one-off shove without changing where it's springing to.
    /// (springBehaviour as INudgeable&lt;Vector3&gt;)?.Nudge(new Vector3(0, 500, 0));
    /// </code>
    /// </example>
    public interface INudgeable<T> {
        void Nudge(T amount);
    }
    /// <summary>
    /// Implemented by spring behaviors that can be told to animate towards a new target value.
    /// </summary>
    /// <typeparam name="T">The value type being sprung to (Vector2, Vector3, Quaternion, etc.).</typeparam>
    /// <example>
    /// <code>
    /// // Spring the object towards a new position.
    /// (springBehaviour as ISpringTo&lt;Vector3&gt;)?.SpringTo(targetPosition);
    /// </code>
    /// </example>
    public interface ISpringTo<T> {
        void SpringTo(T targetPosition);
    }
}