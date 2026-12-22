// CritterAR - character movement and physics.
//
// Kinematic CharacterController with its own gravity, which is the standard approach for
// platformer characters (responsive, no sliding or tipping over). The real world is made of
// colliders (AR planes + LiDAR mesh), so the creature walks off a table and falls to the floor,
// walks up small steps, jumps, and climbs ledges up to `maxClimbHeight`.
//
// All distances are in game units at authored scale: the creature is about 1 unit tall.
// The pivot is at the creature's feet.
//
// Input comes from CritterInputHub via SetInput(); this class knows nothing about touch or UI.

using System;
using System.Collections;
using UnityEngine;

namespace CritterAR.Character
{
    [RequireComponent(typeof(CharacterController))]
    public class CritterMotor : MonoBehaviour
    {
        [Header("Ground movement")]
        public float walkSpeed = 1.8f;
        public float runSpeed = 3.8f;
        public float acceleration = 14f;
        [Range(0f, 1f)] public float airControl = 0.55f;
        public float turnSpeedDegrees = 720f;

        [Header("Weight")]
        [Tooltip("Multiplies gravity for this character: >1 feels heavier (Bulkbot), 1 = normal (Sprout).")]
        public float gravityScale = 1f;

        [Header("Jumping")]
        public float jumpHeight = 1.3f;
        [Tooltip("Grace period after leaving a ledge during which a jump still works.")]
        public float coyoteTime = 0.12f;
        [Tooltip("A jump pressed this long before landing still triggers.")]
        public float jumpBuffer = 0.15f;

        [Header("Ledge climbing")]
        [Tooltip("Ledges lower than this are handled by stepOffset / walking.")]
        public float minClimbHeight = 0.35f;
        [Tooltip("Highest ledge the creature can pull itself onto (from feet).")]
        public float maxClimbHeight = 1.2f;
        public float climbDuration = 0.4f;
        [Tooltip("Layers that count as climbable world. The creature itself is on Ignore Raycast.")]
        public LayerMask environmentMask = ~(1 << 2);

        [Header("Ground feel")]
        [Tooltip("Height change while walking (units) that counts as a bump: carpet edges, cables, rugs.")]
        public float bumpThreshold = 0.012f;

        [Header("Safety")]
        [Tooltip("If the creature falls this far below the last safe spot, it is returned there.")]
        public float fallResetDistance = 25f;

        // State read by the animator and HUD.
        public Vector3 Velocity => _velocity;
        public float HorizontalSpeed => new Vector2(_velocity.x, _velocity.z).magnitude;
        public bool IsGrounded { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsClimbing { get; private set; }
        /// <summary>Normal of the surface under the creature (Vector3.up when airborne).</summary>
        public Vector3 GroundNormal { get; private set; } = Vector3.up;
        /// <summary>Scales walk/run speed, e.g. 0.5 while shielding.</summary>
        public float SpeedMultiplier { get; set; } = 1f;
        public bool IsDashing => Time.time < _dashUntil;

        /// <summary>Raised when walking over a small step: positive = up (onto a rug), negative = down.</summary>
        public event Action<float> Bumped;
        public event Action Jumped;
        public event Action Landed;
        public event Action Climbed;
        public event Action ActionPerformed;
        public event Action Respawned;

        private CharacterController _cc;
        private Vector3 _velocity;
        private Vector3 _moveInput;           // world space, y = 0, magnitude 0..1
        private float _lastGroundedTime = -10f;
        private float _jumpPressedTime = -10f;
        private Vector3 _lastSafePosition;
        private bool _wasGrounded;
        private float _frozenUntil = -1f;
        private float _dashUntil = -1f;
        private Vector3 _dashVelocity;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _lastSafePosition = transform.position;
        }

        /// <summary>Feed input for this frame. moveWorld: camera-relative direction on the ground plane.</summary>
        public void SetInput(Vector3 moveWorld, bool run, bool jumpPressed, bool actionPressed)
        {
            moveWorld.y = 0f;
            _moveInput = Vector3.ClampMagnitude(moveWorld, 1f);
            IsRunning = run && _moveInput.sqrMagnitude > 0.01f;
            if (jumpPressed) _jumpPressedTime = Time.time;
            if (actionPressed && IsGrounded && !IsClimbing) ActionPerformed?.Invoke();
        }

        private void Update()
        {
            if (IsClimbing || !_cc.enabled || Time.time < _frozenUntil) return;

            float dt = Time.deltaTime;
            float gravity = Physics.gravity.y * gravityScale; // negative; base value set by WorldScale

            IsGrounded = _cc.isGrounded;
            if (IsGrounded)
            {
                _lastGroundedTime = Time.time;
                if (_velocity.y < 0f) _velocity.y = -2f; // keep pressed onto the ground
                if (!_wasGrounded) Landed?.Invoke();
                _lastSafePosition = transform.position;
            }
            _wasGrounded = IsGrounded;

            // Horizontal velocity: accelerate toward target, reduced control in the air.
            float speed = (IsRunning ? runSpeed : walkSpeed) * SpeedMultiplier;
            Vector3 target = _moveInput * speed;
            Vector3 horizontal = new Vector3(_velocity.x, 0f, _velocity.z);
            float accel = acceleration * (IsGrounded ? 1f : airControl);
            horizontal = IsDashing ? _dashVelocity : Vector3.MoveTowards(horizontal, target, accel * dt);
            _velocity.x = horizontal.x;
            _velocity.z = horizontal.z;

            // Face the direction of movement.
            if (_moveInput.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(_moveInput.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeedDegrees * dt);
            }

            // Jump with coyote time and input buffering.
            bool jumpQueued = Time.time - _jumpPressedTime <= jumpBuffer;
            bool canJump = Time.time - _lastGroundedTime <= coyoteTime;
            if (jumpQueued && canJump)
            {
                _velocity.y = Mathf.Sqrt(2f * -gravity * jumpHeight);
                _jumpPressedTime = -10f;
                _lastGroundedTime = -10f;
                IsGrounded = false;
                Jumped?.Invoke();
            }

            // Ledge climb: pushing into a wall with a reachable top (works mid-jump too).
            if (_moveInput.sqrMagnitude > 0.25f && TryFindLedge(_moveInput.normalized, out Vector3 ledgeTop))
            {
                StartCoroutine(ClimbTo(ledgeTop));
                return;
            }

            _velocity.y += gravity * dt;
            float yBefore = transform.position.y;
            bool groundedBefore = IsGrounded;
            _cc.Move(_velocity * dt);
            SenseGround(groundedBefore, yBefore);

            // Fell through a gap in the scan: put it back where it last stood.
            if (transform.position.y < _lastSafePosition.y - fallResetDistance)
                Respawn(_lastSafePosition);
        }

        /// <summary>
        /// Reads the surface under the feet: its slope (for tilting the body) and small height changes
        /// while walking (for the bump reaction). The detail comes from the LiDAR mesh.
        /// </summary>
        private void SenseGround(bool groundedBefore, float yBefore)
        {
            bool groundedNow = _cc.isGrounded;
            Vector3 origin = transform.position + Vector3.up * 0.4f;
            if (groundedNow && Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 0.7f, environmentMask, QueryTriggerInteraction.Ignore))
                GroundNormal = hit.normal;
            else if (!groundedNow)
                GroundNormal = Vector3.up;

            // Step detection only while walking along the ground (not jumps or falls).
            if (groundedBefore && groundedNow && HorizontalSpeed > 0.05f)
            {
                float dy = transform.position.y - yBefore;
                if (Mathf.Abs(dy) > bumpThreshold) Bumped?.Invoke(dy);
            }
        }

        /// <summary>Holds the creature still (no gravity, no movement) for a moment, e.g. while the scan rebuilds.</summary>
        public void Freeze(float seconds)
        {
            _frozenUntil = Time.time + seconds;
            _velocity = Vector3.zero;
        }

        /// <summary>Short burst of horizontal speed along `direction` (a roll or dash).</summary>
        public void Dash(Vector3 direction, float speed, float duration)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-4f) direction = transform.forward;
            _dashVelocity = direction.normalized * speed;
            _dashUntil = Time.time + duration;
        }

        /// <summary>Drives the character straight down (ground-pound). Only works in the air.</summary>
        public bool SlamDown(float speed)
        {
            if (IsGrounded || IsClimbing) return false;
            _velocity = new Vector3(_velocity.x * 0.2f, -Mathf.Abs(speed), _velocity.z * 0.2f);
            return true;
        }

        public void Respawn(Vector3 position)
        {
            _cc.enabled = false;
            transform.position = position;
            _velocity = Vector3.zero;
            _cc.enabled = true;
            Respawned?.Invoke();
        }

        private bool TryFindLedge(Vector3 dir, out Vector3 top)
        {
            top = default;
            Vector3 feet = transform.position;
            float r = _cc.radius;

            // 1. Is there a wall in front, at knee height?
            Vector3 kneeOrigin = feet + Vector3.up * minClimbHeight;
            if (!Physics.Raycast(kneeOrigin, dir, out RaycastHit wall, r + 0.25f, environmentMask, QueryTriggerInteraction.Ignore))
                return false;
            if (Vector3.Dot(wall.normal, -dir) < 0.5f) return false; // glancing contact, not a wall

            // 2. Look down from above the wall for a walkable top within reach.
            Vector3 probe = wall.point + dir * (r + 0.05f);
            probe.y = feet.y + maxClimbHeight + 0.05f;
            float probeLength = maxClimbHeight + 0.05f - minClimbHeight * 0.5f;
            if (!Physics.Raycast(probe, Vector3.down, out RaycastHit hitTop, probeLength, environmentMask, QueryTriggerInteraction.Ignore))
                return false;
            if (hitTop.normal.y < 0.7f) return false; // too steep to stand on

            float height = hitTop.point.y - feet.y;
            if (height < minClimbHeight || height > maxClimbHeight) return false;

            // 3. Enough headroom to stand up there?
            Vector3 bottom = hitTop.point + Vector3.up * (r + 0.05f);
            Vector3 head = hitTop.point + Vector3.up * Mathf.Max(r + 0.06f, _cc.height - r);
            if (Physics.CheckCapsule(bottom, head, r * 0.9f, environmentMask, QueryTriggerInteraction.Ignore))
                return false;

            top = hitTop.point;
            return true;
        }

        private IEnumerator ClimbTo(Vector3 top)
        {
            IsClimbing = true;
            _cc.enabled = false;
            _velocity = Vector3.zero;
            Climbed?.Invoke();

            Vector3 start = transform.position;
            Vector3 up = new Vector3(start.x, top.y, start.z);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / climbDuration;
                float k = Mathf.SmoothStep(0f, 1f, t);
                // First 60%: pull up. Remaining 40%: step forward onto the top.
                transform.position = k < 0.6f
                    ? Vector3.Lerp(start, up, k / 0.6f)
                    : Vector3.Lerp(up, top, (k - 0.6f) / 0.4f);
                yield return null;
            }

            transform.position = top;
            _cc.enabled = true;
            IsClimbing = false;
            _lastSafePosition = top;
        }
    }
}
