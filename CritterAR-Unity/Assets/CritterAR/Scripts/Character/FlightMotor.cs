// CritterAR - the hover ship: Bulkbot's flying craft.
//
// A sleek anti-gravity ship (no fans: glowing hover pads) with a hinged canopy and retractable wings,
// driven by ShipRig. Fans are still supported for the old placeholder craft. Kinematic CharacterController with no gravity while flying,
// so it collides with the real room (AR planes + LiDAR mesh) and can't fly through furniture.
// Bulkbot is heavy: climbing is slower than descending, and boost costs a little lift.
// When parked (not Active) it rests on the surface it was placed on.

using System.Collections;
using UnityEngine;

namespace CritterAR.Character
{
    [RequireComponent(typeof(CharacterController))]
    public class FlightMotor : MonoBehaviour
    {
        [Tooltip("Child holding the craft's meshes: banked and bobbed for feel.")]
        public Transform visual;
        [Tooltip("Where Bulkbot sits while flying.")]
        public Transform seat;
        public Spinner[] fans;
        [Tooltip("Canopy + wings. Wings slide into the hull while UP or DOWN is held.")]
        public ShipRig rig;

        [Header("Flight")]
        public float cruiseSpeed = 2.6f;
        public float boostSpeed = 5f;
        public float acceleration = 5f;
        public float climbSpeed = 1.3f;
        public float descendSpeed = 2.2f;
        [Tooltip("While boosting the heavy load sinks a little unless climbing.")]
        public float boostSink = 0.3f;
        public float turnSpeedDegrees = 160f;
        [Tooltip("Highest the craft may climb above where it took off (units). 24 = 3 m real at scale 8.")]
        public float maxAltitude = 24f;

        [Header("Feel")]
        public float bankDegrees = 22f;
        public float pitchDegrees = 10f;
        public float hoverBob = 0.05f;

        [Header("Landing")]
        [Tooltip("The craft can land when ground is anywhere within this distance below it (60 = 7.5 m real).")]
        public float landReach = 60f;
        [Tooltip("Descent speed while auto-landing; it slows down close to the ground.")]
        public float landSpeed = 6f;
        public LayerMask environmentMask = ~(1 << 2);

        public bool Active { get; private set; }
        public Vector3 Velocity => _velocity;

        private CharacterController _cc;
        private Vector3 _velocity;
        private Vector3 _move;
        private bool _up, _down, _boost;
        private float _takeoffY;
        private float _bobPhase;
        private Quaternion _visualBase = Quaternion.identity;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (visual != null) _visualBase = visual.localRotation;
        }

        public void SetInput(Vector3 moveWorld, bool up, bool down, bool boost)
        {
            moveWorld.y = 0f;
            _move = Vector3.ClampMagnitude(moveWorld, 1f);
            _up = up;
            _down = down;
            _boost = boost;
            if (rig != null) rig.SetWingsRetracted(Active && (up || down));
        }

        public void BeginFlight()
        {
            Active = true;
            _takeoffY = transform.position.y;
            _velocity = Vector3.up * climbSpeed; // little lift-off
        }

        /// <summary>True when there is walkable ground within reach below the craft.</summary>
        public bool CanLand(out Vector3 groundPoint)
        {
            groundPoint = default;
            Vector3 origin = transform.position + Vector3.up * 0.2f;
            if (!Physics.SphereCast(origin, _cc.radius * 0.6f, Vector3.down, out RaycastHit hit, landReach + 0.2f, environmentMask, QueryTriggerInteraction.Ignore))
                return false;
            if (hit.normal.y < 0.75f) return false;
            groundPoint = hit.point;
            return true;
        }

        /// <summary>Descends onto the ground below and stops flying. Yields until touched down.</summary>
        public IEnumerator AutoLand()
        {
            Active = false;
            if (rig != null) rig.SetWingsRetracted(false);
            _velocity = Vector3.zero;
            float height = CanLand(out Vector3 ground) ? Mathf.Max(0f, transform.position.y - ground.y) : 10f;
            float timeout = Time.time + 1.5f + height / (landSpeed * 0.5f);
            while (Time.time < timeout)
            {
                // Fast while high, gentle for the last metre-equivalent.
                float remaining = CanLand(out ground) ? transform.position.y - ground.y : 10f;
                float speed = Mathf.Lerp(landSpeed * 0.25f, landSpeed, Mathf.Clamp01(remaining / 4f));
                CollisionFlags flags = _cc.Move(Vector3.down * speed * Time.deltaTime);
                SetFans(0.6f);
                if ((flags & CollisionFlags.Below) != 0) break;
                yield return null;
            }
            SetFans(0.15f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!Active)
            {
                // Parked: idle fans, gentle settle.
                AnimateVisual(Vector3.zero, dt, parked: true);
                return;
            }

            float speed = _boost ? boostSpeed : cruiseSpeed;
            Vector3 target = _move * speed;
            float vy = 0f;
            if (_up) vy = climbSpeed;
            else if (_down) vy = -descendSpeed;
            else if (_boost && _move.sqrMagnitude > 0.1f) vy = -boostSink;
            if (transform.position.y > _takeoffY + maxAltitude) vy = Mathf.Min(vy, 0f);
            target.y = vy;

            Vector3 before = _velocity;
            _velocity = Vector3.MoveTowards(_velocity, target, acceleration * dt);
            _cc.Move(_velocity * dt);

            if (_move.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(_move.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeedDegrees * dt);
            }

            SetFans(_up ? 2.2f : _boost ? 1.8f : 1.2f);
            AnimateVisual((_velocity - before) / Mathf.Max(dt, 1e-4f), dt, parked: false);
        }

        private void AnimateVisual(Vector3 accelWorld, float dt, bool parked)
        {
            if (visual == null) return;
            if (parked)
            {
                visual.localRotation = Quaternion.Slerp(visual.localRotation, _visualBase, dt * 4f);
                visual.localPosition = Vector3.Lerp(visual.localPosition, Vector3.zero, dt * 4f);
                return;
            }

            // Bank into turns and pitch with acceleration, like a heavy drone.
            Vector3 local = transform.InverseTransformDirection(_velocity);
            Vector3 localAccel = transform.InverseTransformDirection(accelWorld);
            float bank = Mathf.Clamp(-local.x * 8f - localAccel.x * 2f, -bankDegrees, bankDegrees);
            float pitch = Mathf.Clamp(local.z * 3f + localAccel.z * 1.5f, -pitchDegrees, pitchDegrees);
            Quaternion target = _visualBase * Quaternion.Euler(pitch, 0f, bank);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, target, dt * 6f);

            _bobPhase += dt * 3f;
            visual.localPosition = Vector3.up * (Mathf.Sin(_bobPhase) * hoverBob);
        }

        private void SetFans(float multiplier)
        {
            if (fans == null) return;
            if (fans == null) return;
            foreach (var f in fans) if (f != null) f.speedMultiplier = multiplier;
        }
    }
}
