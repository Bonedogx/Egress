namespace Blackbox.Runtime.Gameplay.Springs {
    /// <summary>
    /// Base class for a single damped spring value of type <typeparamref name="T"/> (e.g. float, Vector2, Vector3).
    /// A spring smoothly animates from <see cref="StartValue"/> towards <see cref="EndValue"/> over time,
    /// overshooting and settling like a physical spring instead of moving in a straight line.
    /// </summary>
    /// <typeparam name="T">The value type being sprung (float, Vector2, Vector3, etc.).</typeparam>
    /// <example>
    /// <code>
    /// FloatSpring spring = new FloatSpring { Damping = 26f, Stiffness = 170f };
    /// spring.UpdateEndValue(targetValue);
    ///
    /// // Every frame:
    /// float current = spring.Evaluate(Time.deltaTime);
    /// </code>
    /// </example>

    public abstract class BaseSpring<T> {
        #region Public Fields
        public virtual float Damping { get; set; } = 26f;
        public virtual float Mass { get; set; } = 1f;
        public virtual float Stiffness { get; set; } = 170f;
        public virtual T StartValue { get; set; }
        public virtual T EndValue { get; set; }
        public virtual T InitialVelocity { get; set; }
        public virtual T CurrentValue { get; set; }
        public virtual T CurrentVelocity { get; set; }
        #endregion
        
        #region Public API
        /// <summary>
        /// Resets all values to initial states.
        /// </summary>
        public abstract void Reset();

        /// <summary>
        /// Updates the end value in the middle of motion or the peak of the spring.
        /// This uses the CurrentVelocity and smoothly interpolates the passed through value. 
        /// </summary>
        /// <param name="value">End Value</param>
        public virtual void UpdateEndValue(T value) => UpdateEndValue(value, CurrentVelocity);

        /// <summary>
        /// Updates the end value in the middle of the motion but using a new velcoity.
        /// </summary>
        /// <param name="value">End value</param>
        /// <param name="velocity">New velocity</param>
        public abstract void UpdateEndValue(T value, T velocity);

        /// <summary>
        /// Advances a step by DeltaTime.
        /// </summary>
        /// <param name="deltaTime">Delta Time since previous frame</param>
        /// <returns>Returns Evaluated Value</returns>
        public abstract T Evaluate(float deltaTime);
        #endregion
    }
}