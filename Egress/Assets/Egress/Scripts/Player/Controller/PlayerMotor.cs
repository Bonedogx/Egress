using Blackbox.Core.Extensions;
using Blackbox.Core.Timers;
using Blackbox.Runtime.Movement.ControllerUtils;
using Egress.Scripts.Combat.Targeting;
using UnityEngine;

namespace Egress.Scripts.Player.Controller {
    public class PlayerMotor {
        private readonly PlayerCtx _ctx;

        public PlayerMotor(PlayerCtx ctx) => _ctx = ctx;

        private PlayerControllerData _data => _ctx.Data;
        private Rigidbody _rb => _ctx.Rigidbody;

        private CombatTargetData _combatTargetData;

        private bool _combatApproachActive;
        private float _combatApproachElapsed;
        private float _combatApproachDuration;

        private float _combatStopDistance;
        private float _combatApproachSpeed;
        private float _combatApproachAcceleration;
        private float _combatTurnSpeed;

        public bool IsCombatApproaching => _combatApproachActive;

        #region Always On

        /// <summary> Body yaw follows the camera. </summary>
        public void FaceCamera() => _rb.MoveRotation(Quaternion.Euler(0f, _ctx.Orientation.eulerAngles.y, 0f));

        /// <summary>
        /// Snaps the capsule to the current target height at once. Call once at startup so height AND center are
        /// correct from frame one (pivot at feet), whatever the prefab was saved with.
        /// </summary>
        public void SnapCapsule() {
            float height = Mathf.Max(_ctx.TargetHeight, 1f * _ctx.CapCollider.radius);
            ApplyCollider(height);
            ApplyFollowers(height);
        }

        /// <summary>
        /// Eases the capsule toward ctx.TargetHeight (the states pick it) and moves the camera target / visual with it.
        /// Height and center are always written together, so the capsule bottom stays exactly on the pivot (feet).
        /// Runs every step, after the state machine ticks.
        /// </summary>
        public void ResizeCapsule(float dt) {
            CapsuleCollider col = _ctx.CapCollider;
            float target = Mathf.Max(_ctx.TargetHeight, 2f * col.radius); // can't be shorter than its two end caps

            // Never grow into a ceiling, whatever a state asked for.
            if (target > col.height && !_ctx.HasHeadClearance) target = col.height;

            float h = Mathf.MoveTowards(col.height, target, _data.capsuleResizeSpeed * dt);
            if (!Mathf.Approximately(h, col.height)) ApplyCollider(h); // only touch the collider when it changes
            ApplyFollowers(h);
        }

        private void ApplyCollider(float newHeight) {
            CapsuleCollider col = _ctx.CapCollider;

            float oldHeight = col.height;

            Vector3 newCenter = new Vector3(
                0f,
                newHeight * 0.5f,
                0f
            );

            if (newHeight > oldHeight) {
                // Growing: move the center up BEFORE increasing height.
                col.center = newCenter;
                col.height = newHeight;
            }
            else {
                // Shrinking: reduce height BEFORE moving the center down.
                col.height = newHeight;
                col.center = newCenter;
            }
        }

        private void ApplyFollowers(float h) {
            if (_ctx.CameraTarget != null) {
                Vector3 p = _ctx.CameraTarget.localPosition;
                p.y = Mathf.Max(h - _data.eyeOffsetFromTop, 0.1f);
                _ctx.CameraTarget.localPosition = p;
            }

            if (_ctx.CapsuleVisual != null) {
                // Default Unity capsule mesh: 2 m tall, pivot in the middle, so scale.y = height / 2.
                Vector3 s = _ctx.CapsuleVisual.localScale;
                Vector3 p = _ctx.CapsuleVisual.localPosition;
                _ctx.CapsuleVisual.localScale = new Vector3(s.x, h * 0.5f, s.z);
                _ctx.CapsuleVisual.localPosition = new Vector3(p.x, h * 0.5f, p.z);
            }
        }

        #endregion

        #region Ground

        public void Walk(float dt) => Ground(_data.walkSpeed, dt);
        public void Sprint(float dt) => Ground(_data.sprintSpeed, dt);
        public void Crouch(float dt) => Ground(_data.crouchSpeed, dt);

        /// <summary>
        /// Pull velocity toward (stick * gait speed), laid onto the slope so ramps keep your speed.
        /// Carrying more speed than the gait allows (after a slide, dive or landing) bleeds off slowly
        /// instead of snapping back, which is what makes it feel like momentum.
        /// </summary>
        private void Ground(float groundSpeed, float dt) {
            if (_combatApproachActive)
                return;
            Vector3 wish = Wish();
            Vector3 target = VectorMath.RotateVectorOntoPlane(wish * groundSpeed, _ctx.GroundNormal, Vector3.up);
            float rate = GroundRate(wish.sqrMagnitude > 0.0001f, groundSpeed);

            _rb.linearVelocity = VectorMath.IncrementVectorTowardTargetVector(_rb.linearVelocity, rate, dt, target);
        }

        private float GroundRate(bool hasInput, float gaitSpeed) {
            if (_ctx.HorizontalSpeed > gaitSpeed + _data.overspeedTolerance) return _data.momentumDecay;
            return hasInput ? _data.acceleration : _data.deceleration;
        }

        /// <summary> Slow to a stop, ignoring input (dead). </summary>
        public void Brake(float dt) => Brake(dt, _data.deceleration);

        /// <summary> Slow to a stop at a custom rate, ignoring input (dead, dive landing skid). </summary>
        public void Brake(float dt, float deceleration) =>
            _rb.SetHorizontalVelocity(Vector3.MoveTowards(_rb.GetHorizontalVelocity(), Vector3.zero,
                deceleration * dt));

        #endregion

        #region Slide

        /// <summary> One-shot when the slide starts: launch to at least slideSpeed, keep more if already faster. </summary>
        public void StartSlide() {
            Vector3 flat = _rb.GetHorizontalVelocity();
            Vector3 dir = flat.sqrMagnitude > 0.01f ? flat.normalized : _rb.transform.forward;

            float speed = Mathf.Min(Mathf.Max(flat.magnitude, _data.slideSpeed), _data.maxSlideSpeed);
            _rb.SetHorizontalVelocity(dir * speed);

            _ctx.SlideTimer.Start();
            _ctx.SlideHoldStarted = false; // timer only starts when on flat or uphill ground
        }

        /// <summary>
        /// One slide step: the slope adds momentum, the hold phase keeps your speed, the brake phase bleeds it
        /// (never downhill), and the stick steers you slightly left or right.
        /// </summary>
        public void Slide(float dt) {
            Vector3 normal = _ctx.GroundNormal;
            bool downhill = _ctx.IsSlidingDownhill;
            bool uphill = !downhill && _ctx.SlopeAngle >= _data.slideMinSlopeAngle;

            UpdateSlideHold(downhill);

            // 1) Slope: gravity along the surface speeds you up downhill and slows you uphill.
            Vector3 vel = Vector3.ProjectOnPlane(_rb.linearVelocity, normal);
            vel += Vector3.ProjectOnPlane(Physics.gravity, normal) * (_data.slideSlopeAcceleration * dt);
            float speed = vel.magnitude;

            // 2) Hold phase keeps you at slideSpeed; afterwards you brake, unless you are going downhill.
            if (_ctx.SlideTimer.isRunning) {
                if (!uphill && speed < _data.slideSpeed)
                    speed = Mathf.MoveTowards(speed, _data.slideSpeed, _data.slideAcceleration * dt);
            }
            else if (!downhill) {
                speed = Mathf.Max(0f, speed - _data.slideDeceleration * dt);
            }

            // 3) Steering: only the sideways part of the stick turns you. Speed is untouched.
            Vector3 dir = speed > 0.01f ? vel.normalized : Vector3.zero;
            if (dir != Vector3.zero) {
                float side = Vector3.Dot(Wish(), Vector3.Cross(normal, dir));
                dir = Quaternion.AngleAxis(side * _data.slideSteerSpeed * dt, normal) * dir;
            }

            _rb.linearVelocity = dir * Mathf.Min(speed, _data.maxSlideSpeed);
        }

        private void UpdateSlideHold(bool downhill) {
            CountdownTimer timer = _ctx.SlideTimer;

            if (downhill) {
                timer.Pause();
                return;
            }

            if (!_ctx.SlideHoldStarted) {
                _ctx.SlideHoldStarted = true;
                timer.Start();
            }
            else if (timer.CurrentTime > 0f) {
                timer.Rusume(); // only resume a paused timer, not one that already ran out
            }
        }

        #endregion

        #region Air

        /// <summary>
        /// Airborne movement for jumping and falling.
        /// Momentum is preserved while input provides normal air strafing.
        /// </summary>
        public void Air(float dt) {
            Vector3 vel = _rb.linearVelocity;

            // Unity applies normal gravity; falling gets additional gravity.
            if (vel.y < 0f)
                _rb.AddForce(
                    Physics.gravity * (_data.fallGravityMultiplier - 1f),
                    ForceMode.Acceleration
                );

            vel.y = Mathf.Max(vel.y, -_data.terminalVelocity);

            // Air strafe.
            Vector3 wish = Wish();

            if (wish.sqrMagnitude > 0.0001f) {
                Vector3 dir = wish.normalized;
                float alongWish = Vector3.Dot(vel, dir);

                float add = Mathf.Clamp(_data.airWishSpeed * wish.magnitude - alongWish,
                    0f, _data.airAcceleration * dt);

                vel += dir * add;
            }

            // Hard cap horizontal momentum.
            Vector3 flat = Vector3.ClampMagnitude(new Vector3(vel.x, 0f, vel.z), _data.maxMomentumSpeed);

            _rb.linearVelocity = new Vector3(flat.x, vel.y, flat.z);
        }

        /// <summary> Launches upward right now (sets vertical speed, keeps horizontal momentum). </summary>
        public void Jump() {
            Vector3 vel = _rb.linearVelocity;
            vel.y = Mathf.Sqrt(2f * -Physics.gravity.y * _data.jumpHeight);
            _rb.linearVelocity = vel;

            _ctx.IsGrounded = false;
            _ctx.GroundLockTimer.Start(); // keep the ground check from re-grounding us right away
        }

        /// <summary> Short hop: trims upward speed when the jump button is released early. </summary>
        public void CutJump() {
            Vector3 vel = _rb.linearVelocity;
            if (vel.y <= 0f) return;

            vel.y *= _data.jumpCutMultiplier;
            _rb.linearVelocity = vel;
        }

        // /// <summary>
        // /// One-shot when the dive starts. Always goes where the body faces (the camera yaw), keeping more speed if
        // /// already faster. From the ground it kicks you up into a short arc (dolphin dive); from the air it drives
        // /// you down and forward.
        // /// </summary>
        // public void StartDive() {
        //     bool fromGround = _ctx.IsGrounded;
        //
        //     float speed = Mathf.Min(Mathf.Max(_ctx.HorizontalSpeed, _data.diveSpeed), _data.maxMomentumSpeed);
        //     float vertical = fromGround ? _data.diveUpSpeed : -_data.diveDownSpeed;
        //     _rb.linearVelocity = _rb.transform.forward * speed + Vector3.up * vertical;
        //
        //     if (fromGround) {
        //         _ctx.IsGrounded = false;
        //         _ctx.GroundLockTimer.Start(); // same trick as Jump: don't re-ground on the launch step
        //     }
        // }

        #endregion

        #region Scripted Movement

        public void FaceMoveDirection(float dt) {
            if (!_ctx.HasMoveInput)
                return;
            
            if (_combatApproachActive)
                return;

            Vector3 wishDirection = Wish();

            if (wishDirection.sqrMagnitude < 0.0001f)
                return;

            Quaternion targetRotation =
                Quaternion.LookRotation(wishDirection, Vector3.up);

            Quaternion rotation = Quaternion.RotateTowards(
                _rb.rotation,
                targetRotation,
                _data.turnSpeed * dt
            );

            _rb.MoveRotation(rotation);
        }

        /// <summary>
        /// Drives the Rigidbody to a world position by the end of this step (mantle).
        /// Done through velocity, so collisions still count.
        /// </summary>
        public void MoveTo(Vector3 target, float dt) => _rb.linearVelocity = (target - _rb.position) / dt;

        #endregion

        #region Combat

        /// <summary>
        /// Begins a short Rigidbody-driven movement toward a combat target.
        /// </summary>
        public bool BeginCombatApproach(
            CombatTargetData targetData,
            float stopDistance,
            float approachSpeed,
            float acceleration,
            float turnSpeed,
            float duration
        ) {
            if (!_ctx.IsGrounded || targetData.TargetTransform == null)
                return false;

            Vector3 toTarget =
                targetData.TargetPosition - _rb.position;

            toTarget.y = 0f;

            // No need for an approach lunge when already close enough.
            if (toTarget.magnitude <= stopDistance + 0.5f)
                return false;

            _combatTargetData = targetData;

            _combatStopDistance = Mathf.Max(0f, stopDistance);
            _combatApproachSpeed = Mathf.Max(0f, approachSpeed);
            _combatApproachAcceleration = Mathf.Max(0.01f, acceleration);
            _combatTurnSpeed = Mathf.Max(0f, turnSpeed);
            _combatApproachDuration = Mathf.Max(0.05f, duration);

            _combatApproachElapsed = 0f;
            _combatApproachActive = true;

            return true;
        }

        /// <summary>
        /// Updates combat approach movement once per physics step.
        /// </summary>
        public void TickCombatApproach(float dt) {
            if (!_combatApproachActive)
                return;

            // Let normal airborne movement take over if the player jumps
            // or leaves the ground during the approach.
            if (!_ctx.IsGrounded) {
                _combatApproachActive = false;
                _combatTargetData = default;
                return;
            }

            _combatApproachElapsed += dt;

            Transform target = _combatTargetData.TargetTransform;
            bool hasTarget = target != null;

            Vector3 desiredVelocity = Vector3.zero;
            bool shouldStop = !hasTarget || _combatApproachElapsed >= _combatApproachDuration;

            if (hasTarget) {
                Vector3 toTarget = target.position - _rb.position;
                toTarget.y = 0f;

                float distance = toTarget.magnitude;

                Vector3 direction = distance > 0.001f ? toTarget / distance : Vector3.zero;

                // Face the target's aim point, not just its root.
                Vector3 facingDirection = _combatTargetData.AimPosition - _rb.position;

                facingDirection.y = 0f;

                if (facingDirection.sqrMagnitude > 0.0001f) {
                    Quaternion targetRotation = Quaternion.LookRotation(facingDirection, Vector3.up);

                    _rb.MoveRotation(Quaternion.RotateTowards
                        (_rb.rotation, targetRotation, _combatTurnSpeed * dt));
                }

                float remainingDistance = distance - _combatStopDistance;

                if (remainingDistance <= 0.05f) 
                    shouldStop = true;

                if (!shouldStop && direction.sqrMagnitude > 0.0001f) {
                    // Reduce desired speed as we approach the stopping distance.
                    // This gives the motor room to decelerate rather than overshoot.
                    float brakingSpeed = Mathf.Sqrt(2f * _combatApproachAcceleration * remainingDistance);

                    float desiredSpeed = Mathf.Min(_combatApproachSpeed, brakingSpeed);

                    Vector3 groundDirection 
                        = Vector3.ProjectOnPlane(direction, _ctx.GroundNormal).normalized;

                    desiredVelocity = groundDirection * desiredSpeed;
                }
            }

            Vector3 velocity = _rb.linearVelocity;

            Vector3 horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);

            horizontalVelocity 
                = Vector3.MoveTowards(horizontalVelocity, desiredVelocity, 
                    _combatApproachAcceleration * dt);

            _rb.linearVelocity = new Vector3(horizontalVelocity.x, velocity.y, horizontalVelocity.z);

            // Keep the approach active while we brake to a stop.
            if (shouldStop && horizontalVelocity.sqrMagnitude <= 0.01f) {
                _combatApproachActive = false;
                _combatTargetData = default;
            }
        }

        #endregion

        #region Helpers

        // Camera-relative flat direction, scaled by stick magnitude so analog input keeps partial speed.
        private Vector3 Wish() =>
            _ctx.Controller.transform.GetWishDirection(_ctx.Orientation, _ctx.MoveInput)
            * Mathf.Clamp01(_ctx.MoveInput.magnitude);

        #endregion
    }
}