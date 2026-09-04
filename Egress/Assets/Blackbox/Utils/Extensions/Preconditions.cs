using System;

namespace Blackbox.Utils.Extensions {
    /// <summary>
    /// A utility class for validating metho arguments and object states. 
    /// </summary>
    public class Preconditions {
        //Private constructor prevents this utility class being instantiated. 
        Preconditions() { }
        
        /// <summary>
        /// Ensures that a reference object is not null. 
        /// </summary>
        /// <param name="reference">The type of the reference</param>
        /// <typeparam name="T">The Object instance to check</typeparam>
        /// <returns>The original  reference if it is valid.</returns>
        /// <exception cref="ArumentNullException">Thrown if the reference is null</exception>
        public static T CheckNotNull<T>(T reference) {
            return CheckNotNull(reference, null);
        }
        
        /// <summary>
        /// Ensures that a reference object is not null, providing a custom error message if it is.
        /// </summary>
        /// <param name="reference">The type of the reference.</param>
        /// <param name="message">The object instance to check</param>
        /// <typeparam name="T">The exception message to display upon failure.</typeparam>
        /// <returns>The original refence if it is vaild.</returns>
        /// <exception cref="ArgumentNullException">Thrown if the refernece is null</exception>
        public static T CheckNotNull<T>(T reference, string message) {
            //Check 1: Handle Unity-specific "Fake Null" situations
            //Unity overrides the '==' operator for its objects. If destroyed, C# thinks it's in memory, but Unity treats the object as null
            // OrNull method ensures to check the destroyed unity object.
            if (reference is UnityEngine.Object obj && obj.OrNull() == null) {
                throw new ArgumentNullException(message);
            }
            //Handle Standard C# null reference
            if (reference is null) {
                throw new ArgumentNullException(message);
            }
            return reference;
        }
        
        /// <summary>
        /// Validates that a specific state condition is met.
        /// </summary>
        /// <param name="expression">Boolean expression that must be true</param>
        /// <exception cref="InvalidOperationException">Thrown if the expression evaluates to false</exception>
        public static void CheckState(bool expression) {
            CheckState(expression, null);
        }
        
        /// <summary>
        /// Validates a state condition and formats a custom error message if it fails.
        /// </summary>
        /// <param name="expression">A boolean expression that must be true.</param>
        /// <param name="messageTemplate">A composite format string (like string.Format).</param>
        /// <param name="messageArgs">An object array containing zero or more objects to format.</param>
        public static void CheckState(bool expression, string messageTemplate, params object[] messageArgs) {
            CheckState(expression, string.Format(messageTemplate, messageArgs));
        }
        
        /// <summary>
        /// Validates a state condition and throws an exception with a custom message if it fails.
        /// </summary>
        /// <param name="expression">A boolean expression that must be true.</param>
        /// <param name="message">The exception message to display upon failure.</param>
        /// <exception cref="InvalidOperationException">Thrown if the expression evaluates to false.</exception>
        public static void CheckState(bool expression, string message) {
            if (expression) {
                return;
            }

            throw message == null ? new InvalidOperationException() : new InvalidOperationException(message);
        }
    }
}