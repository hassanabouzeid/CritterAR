// CritterAR - Bulkbot's ground abilities.
//
//  Belly-bump  (ATTACK on the ground): shoves physics props in front of the robot.
//  Ground-pound (ATTACK in the air):   slams down; on landing, a shockwave pushes props away.
//  Rocket      (FIRE):                 a big rocket, nearly robot-sized, that explodes on whatever it hits.
//  Shield      (SHIELD, hold):         bubble shield; the robot moves at half speed.
//  Roll        (ROLL):                 a quick dash in the facing/moving direction.
//
// Real furniture can't be moved, of course: the shoves and shockwaves act on virtual props
// (foam crates from the Toys button, pellets) and, later, on enemies.

using System;
using System.Collections.Generic;
using CritterAR.Controls;
using UnityEngine;

namespace CritterAR.Character
{
    [RequireComponent(typeof(CritterMotor))]
    public class RobotAbilities : MonoBehaviour
    {
        [Header("Rocket")]
        public Transform muzzle;
        public Rocket rocketPrefab;
        public float fireCooldown = 1.1f;
        [Tooltip("Recoil push backwards when firing on foot.")]
        public float recoil = 1.6f;

        [Header("Belly-bump")]
        public float bumpRadius = 1.0f;
        public float bumpForce = 6f;
        public float bumpCooldown = 0.6f;

        [Header("Ground-pound")]
        public float poundSpeed = 16f;
        public float poundRadius = 3f;
        public float poundForce = 9f;

        [Header("Roll")]
        public float rollSpeed = 6f;
        public float rollDuration = 0.3f;
        public float rollCooldown = 0.8f;

        [Header("Shield")]
        public GameObject shieldVisual;
        [Range(0.1f, 1f)] public float shieldSpeedFactor = 0.5f;

        [Header("Pushing props while walking")]
        public float walkPushStrength = 1.5f;

        public bool IsShielding { get; private set; }
        public bool IsPounding { get; private set; }
        /// <summary>0 right after firing, 1 when the next rocket is ready (drives the cooldown ring).</summary>
        public float FireReady01 => fireCooldown <= 0f ? 1f : Mathf.Clamp01(1f - (_nextFire - Time.time) / fireCooldown);

        public event Action BellyBumped;
        public event Action Pounded;
        public event Action Fired;
        public event Action Rolled;
        public event Action ShieldRaised;
        public event Action ShieldLowered;

        private CritterMotor _motor;
        private float _nextFire, _nextBump, _nextRoll;
        private static readonly Collider[] Overlaps = new Collider[64];

        private void Awake()
        {
            _motor = GetComponent<CritterMotor>();
            _motor.Landed += OnLanded;
            if (shieldVisual != null) shieldVisual.SetActive(false);
        }

        /// <summary>Called by ModeController every frame while the robot is on foot.</summary>
        public void Tick(InputFrame f)
        {
            bool wasShielding = IsShielding;
            IsShielding = f.Shield && !_motor.IsClimbing;
            if (IsShielding && !wasShielding) ShieldRaised?.Invoke();
            if (!IsShielding && wasShielding) ShieldLowered?.Invoke();
            if (shieldVisual != null && shieldVisual.activeSelf != IsShielding) shieldVisual.SetActive(IsShielding);
            _motor.SpeedMultiplier = IsShielding ? shieldSpeedFactor : 1f;

            if (f.Attack)
            {
                if (!_motor.IsGrounded && !_motor.IsClimbing) StartPound();
                else if (Time.time >= _nextBump) BellyBump();
            }
            if (f.Fire) Fire(null);
            if (f.Roll && _motor.IsGrounded && Time.time >= _nextRoll && !IsShielding) Roll(f.Move);
        }

        /// <summary>Stops abilities when the robot boards the hover-tug.</summary>
        public void ResetState()
        {
            IsShielding = false;
            IsPounding = false;
            _motor.SpeedMultiplier = 1f;
            if (shieldVisual != null) shieldVisual.SetActive(false);
        }

        /// <summary>
        /// Fires a rocket. On foot it leaves from in front of Bulkbot's chest; from the hover-tug,
        /// pass the craft so it leaves from in front of the craft and inherits its speed.
        /// </summary>
        public void Fire(FlightMotor fromCraft)
        {
            if (Time.time < _nextFire || rocketPrefab == null) return;
            _nextFire = Time.time + fireCooldown;

            Transform from = fromCraft != null ? fromCraft.transform : transform;
            Vector3 forward = Vector3.ProjectOnPlane(from.forward, Vector3.up).normalized;
            // Start clear of our own collider: the rocket ignores characters, but keep it visible.
            Vector3 start = fromCraft != null
                ? from.position + Vector3.up * 0.55f + forward * 1.5f
                : (muzzle != null ? muzzle.position : from.position + Vector3.up * 0.6f) + forward * 0.7f;
            Vector3 dir = Quaternion.AngleAxis(-3f, Vector3.Cross(Vector3.up, forward)) * forward; // nose up 3 degrees
            Vector3 inherit = fromCraft != null ? fromCraft.Velocity : Vector3.zero;

            var rocket = Instantiate(rocketPrefab, start, Quaternion.LookRotation(dir, Vector3.up));
            rocket.Launch(dir, inherit);

            if (fromCraft == null && _motor.enabled && _motor.IsGrounded)
                _motor.Dash(-forward, recoil, 0.12f);
            Fired?.Invoke();
        }

        private void BellyBump()
        {
            _nextBump = Time.time + bumpCooldown;
            Vector3 centre = transform.position + Vector3.up * 0.6f + transform.forward * 0.7f;
            Push(centre - transform.forward * 0.6f, bumpRadius + 0.6f, bumpForce, 0.3f);
            _motor.Dash(transform.forward, 2.5f, 0.12f); // little lunge
            BellyBumped?.Invoke();
        }

        private void StartPound()
        {
            if (IsPounding) return;
            IsPounding = _motor.SlamDown(poundSpeed);
        }

        private void OnLanded()
        {
            if (!IsPounding) return;
            IsPounding = false;
            Push(transform.position, poundRadius, poundForce, 0.8f);
            Pounded?.Invoke();
        }

        private void Roll(Vector3 move)
        {
            _nextRoll = Time.time + rollCooldown;
            _motor.Dash(move.sqrMagnitude > 0.04f ? move : transform.forward, rollSpeed, rollDuration);
            Rolled?.Invoke();
        }

        private void Push(Vector3 centre, float radius, float force, float upwards)
        {
            int n = Physics.OverlapSphereNonAlloc(centre, radius, Overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var rb = Overlaps[i].attachedRigidbody;
                if (rb == null || rb.isKinematic) continue;
                rb.AddExplosionForce(force, centre, radius, upwards, ForceMode.VelocityChange);
            }
        }

        // The CharacterController doesn't push rigidbodies by itself: nudge props the robot walks into.
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var rb = hit.rigidbody;
            if (rb == null || rb.isKinematic || hit.moveDirection.y < -0.3f) return;
            Vector3 dir = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
            rb.AddForceAtPosition(dir * walkPushStrength, hit.point, ForceMode.VelocityChange);
        }
    }
}
