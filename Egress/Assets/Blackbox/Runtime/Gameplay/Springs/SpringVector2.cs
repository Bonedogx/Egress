using UnityEngine;

namespace Blackbox.Runtime.Gameplay.Springs {
    /// <summary>
    /// A damped spring for a vector2, Internally runs <see cref="FloatSpring"/> per axis (x and y) so each axis can
    /// settle independently and naturally.
    /// </summary>
    /// <example>
    /// <code>
    /// SpringVector2 spring = new SpringVector2 { Damping = 26f, Stiffness = 170f };
    /// spring.UpdateEndValue(new Vector2(5f, 2f);
    ///
    /// private void Update(){
    ///     transform.position = spring.Evaluate(Time.delta.Time);
    /// }
    /// </code>
    /// </example>
    public class SpringVector2 : BaseSpring<Vector2> {
        #region Private Fields
        private FloatSpring XSpring = new();
        private FloatSpring YSpring = new();
        #endregion
        
        #region Public API
        public override float Damping {
            get => base.Damping;
            set {
                XSpring.Damping = value;
                YSpring.Damping = value;
                base.Damping = value;
            }
        }

        public override float Stiffness {
            get { return base.Stiffness; }
            set {
                XSpring.Stiffness = value;
                YSpring.Stiffness = value;
                base.Stiffness = value;
            }
        }

        public override Vector2 InitialVelocity {
            get { return new Vector2(XSpring.InitialVelocity, YSpring.InitialVelocity); }
            set {
                XSpring.InitialVelocity = value.x;
                YSpring.InitialVelocity = value.y;
            }
        }

        public override Vector2 StartValue {
            get { return new Vector2(XSpring.StartValue, YSpring.StartValue); }
            set {
                XSpring.StartValue = value.x;
                YSpring.StartValue = value.y;
            }
        }

        public override Vector2 EndValue {
            get { return new Vector2(XSpring.EndValue, YSpring.EndValue); }
            set {
                XSpring.EndValue = value.x;
                YSpring.EndValue = value.y;
            }
        }

        public override Vector2 CurrentVelocity {
            get { return new Vector2(XSpring.CurrentVelocity, YSpring.CurrentVelocity); }
            set {
                XSpring.CurrentVelocity = value.x;
                YSpring.CurrentVelocity = value.y;
            }
        }

        public override Vector2 CurrentValue {
            get { return new Vector2(XSpring.CurrentValue, YSpring.CurrentValue); }
            set {
                XSpring.CurrentValue = value.x;
                YSpring.CurrentValue = value.y;
            }
        }

        public override Vector2 Evaluate(float DeltaTime) {
            CurrentValue = new Vector2(XSpring.Evaluate(DeltaTime), YSpring.Evaluate(DeltaTime));
            CurrentVelocity = new Vector2(XSpring.CurrentVelocity, YSpring.CurrentVelocity);
            return CurrentValue;
        }

        public override void Reset() {
            XSpring.Reset();
            YSpring.Reset();
        }

        public override void UpdateEndValue(Vector2 Value, Vector2 Velocity) {
            XSpring.UpdateEndValue(Value.x, Velocity.x);
            YSpring.UpdateEndValue(Value.y, Velocity.y);
        }
        #endregion
    }
}