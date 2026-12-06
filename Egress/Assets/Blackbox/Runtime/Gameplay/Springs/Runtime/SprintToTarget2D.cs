using System.Collections;
using UnityEngine;

namespace Blackbox.Runtime.Gameplay.Springs.Runtime {
    /// <summary>
    /// Springs this GameObject's 2D position (x/y of transform.position) towards a target point
    /// instead of snapping or linearly interpolating. Also supports being "nudged" with a
    /// velocity impulse.
    /// </summary>
    /// <example>
    /// <code>
    /// SprintToTarget2D spring = GetComponent&lt;SprintToTarget2D&gt;();
    /// spring.SpringTo(new Vector2(3f, 1f)); // move towards this point
    /// spring.Nudge(new Vector2(0f, 5f));    // give it a little push upward
    /// </code>
    /// </example>
    [AddComponentMenu("Blackbox/Springs/Spring To Target 2D")]
    public class SprintToTarget2D : BaseSpringBehaviour, ISpringTo<Vector2>, INudgeable<Vector2> {
        #region Fields

        private SpringVector2 _spring;

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            _spring = new SpringVector2() {
                StartValue = transform.position,
                EndValue = transform.position,
                Damping = Damping,
                Stiffness = Stiffness
            };
        }

        #endregion

        #region Interface Implementations

        public void Nudge(Vector2 Amount) {
            CheckInspectorChanges();
            if (Mathf.Approximately(_spring.CurrentVelocity.sqrMagnitude, 0)) {
                StartCoroutine(HandleNudge(Amount));
            }
            else {
                _spring.UpdateEndValue(_spring.EndValue, _spring.CurrentVelocity + Amount);
            }
        }

        public void SpringTo(Vector2 targetPosition) {
            StopAllCoroutines();

            CheckInspectorChanges();

            StartCoroutine(DoSpringToTarget(targetPosition));
        }

        #endregion

        #region Private API

        private IEnumerator DoSpringToTarget(Vector2 targetPosition) {
            if (Mathf.Approximately(_spring.CurrentVelocity.sqrMagnitude, 0)) {
                _spring.Reset();
                _spring.StartValue = transform.position;
                _spring.EndValue = targetPosition;
            }
            else {
                _spring.UpdateEndValue(targetPosition, _spring.CurrentVelocity);
            }

            while (!Mathf.Approximately(Vector2.SqrMagnitude(
                       new Vector2(transform.position.x,
                           transform.position.y
                       ) - targetPosition), 0)) {
                transform.position = _spring.Evaluate(Time.deltaTime);

                yield return null;
            }

            _spring.Reset();
        }

        private IEnumerator HandleNudge(Vector2 amount) {
            _spring.Reset();
            _spring.StartValue = transform.position;
            _spring.EndValue = transform.position;
            _spring.InitialVelocity = amount;
            Vector3 targetPosition = transform.position;
            transform.position = _spring.Evaluate(Time.deltaTime);

            while (!Mathf.Approximately(
                       0,
                       Vector2.SqrMagnitude(targetPosition - transform.position)
                   )) {
                transform.position = _spring.Evaluate(Time.deltaTime);

                yield return null;
            }

            _spring.Reset();
        }

        private void CheckInspectorChanges() {
            _spring.Damping = Damping;
            _spring.Stiffness = Stiffness;
        }

        #endregion
    }
}