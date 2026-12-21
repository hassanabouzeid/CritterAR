// CritterAR - animation.
//
// Two modes, used together:
//  * Procedural squash/stretch, walk bob, lean and spin on the `visual` child. This makes the
//    placeholder creature (built from primitives, no skeleton) feel alive.
//  * If a Unity Animator is present (a rigged model added later), standard parameters are set:
//    Speed (float), Grounded (bool), Jump, Land, Climb, Action (triggers). Missing parameters are skipped.

using System.Collections.Generic;
using UnityEngine;

namespace CritterAR.Character
{
    [RequireComponent(typeof(CritterMotor))]
    public class CritterAnimator : MonoBehaviour
    {
        [Tooltip("Child that holds the creature's meshes. Procedural motion is applied to it.")]
        public Transform visual;
        public Animator animator;

        [Header("Procedural feel")]
        public float bobHeight = 0.06f;
        public float bobFrequency = 9f;
        public float leanDegrees = 12f;
        public float squashRecover = 10f;
        public float spinDuration = 0.5f;

        private CritterMotor _motor;
        private Vector3 _baseScale;
        private Vector3 _basePos;
        private float _squash;      // >0 squash, <0 stretch
        private float _bobPhase;
        private float _spinTime = -1f;
        private readonly HashSet<int> _params = new();

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int GroundedId = Animator.StringToHash("Grounded");
        private static readonly int JumpId = Animator.StringToHash("Jump");
        private static readonly int LandId = Animator.StringToHash("Land");
        private static readonly int ClimbId = Animator.StringToHash("Climb");
        private static readonly int ActionId = Animator.StringToHash("Action");

        private void Awake()
        {
            _motor = GetComponent<CritterMotor>();
            if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
            if (visual != null)
            {
                _baseScale = visual.localScale;
                _basePos = visual.localPosition;
            }
            if (animator != null)
                foreach (var p in animator.parameters) _params.Add(p.nameHash);

            _motor.Jumped += () => { _squash = -0.25f; Trigger(JumpId); };
            _motor.Landed += () => { _squash = 0.3f; Trigger(LandId); };
            _motor.Climbed += () => { _squash = -0.15f; Trigger(ClimbId); };
            _motor.ActionPerformed += () => { _spinTime = 0f; Trigger(ActionId); };
        }

        private void Update()
        {
            float speed = _motor.HorizontalSpeed;
            float speed01 = Mathf.Clamp01(speed / Mathf.Max(0.01f, _motor.runSpeed));

            if (animator != null)
            {
                if (_params.Contains(SpeedId)) animator.SetFloat(SpeedId, speed);
                if (_params.Contains(GroundedId)) animator.SetBool(GroundedId, _motor.IsGrounded);
            }

            if (visual == null) return;
            float dt = Time.deltaTime;

            // Walk bob: hop-like bounce, faster when running.
            float bob = 0f;
            if (_motor.IsGrounded && speed > 0.1f)
            {
                _bobPhase += dt * bobFrequency * (0.6f + speed01);
                bob = Mathf.Abs(Mathf.Sin(_bobPhase)) * bobHeight * (0.5f + speed01);
            }
            else
            {
                _bobPhase = 0f;
            }

            // Squash/stretch settles back to neutral.
            _squash = Mathf.Lerp(_squash, 0f, dt * squashRecover);
            float s = _squash;
            if (!_motor.IsGrounded && !_motor.IsClimbing)
                s = Mathf.Min(s, -Mathf.Clamp(_motor.Velocity.y * 0.01f, -0.15f, 0.15f));
            Vector3 scale = new Vector3(_baseScale.x * (1f + s * 0.6f), _baseScale.y * (1f - s), _baseScale.z * (1f + s * 0.6f));

            // Lean forward with speed; spin for the action move.
            Quaternion lean = Quaternion.Euler(leanDegrees * speed01, 0f, 0f);
            Quaternion spin = Quaternion.identity;
            if (_spinTime >= 0f)
            {
                _spinTime += dt;
                float k = Mathf.Clamp01(_spinTime / spinDuration);
                spin = Quaternion.Euler(0f, Mathf.SmoothStep(0f, 360f, k), 0f);
                bob += Mathf.Sin(k * Mathf.PI) * bobHeight * 3f;
                if (k >= 1f) _spinTime = -1f;
            }

            visual.localScale = scale;
            visual.localPosition = _basePos + Vector3.up * bob;
            visual.localRotation = spin * lean;
        }

        private void Trigger(int id)
        {
            if (animator != null && _params.Contains(id)) animator.SetTrigger(id);
        }
    }
}
