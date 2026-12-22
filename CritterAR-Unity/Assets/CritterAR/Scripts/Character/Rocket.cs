// CritterAR - Bulkbot's big rocket.
//
// Almost as long as the robot. Launches slowly, accelerates, and explodes the moment it touches
// anything solid: a real surface (AR planes + LiDAR mesh) or a prop such as a foam crate.
// Movement is swept with a SphereCast every frame, so even a fast rocket can't tunnel through
// the thin LiDAR mesh. Characters (Ignore Raycast layer) are never hit.

using System;
using UnityEngine;

namespace CritterAR.Character
{
    public class Rocket : MonoBehaviour
    {
        public float launchSpeed = 5f;
        public float acceleration = 14f;
        public float maxSpeed = 15f;
        public float lifetime = 4f;
        [Tooltip("Collision radius of the rocket body (units).")]
        public float radius = 0.16f;
        public LayerMask hitMask = ~(1 << 2);
        public Explosion explosionPrefab;
        [Tooltip("Exhaust flame child, flickered while flying.")]
        public Transform flame;

        /// <summary>Raised for every explosion (sound, haptics).</summary>
        public static event Action<Vector3> Exploded;

        private Vector3 _velocity;
        private float _dieAt;
        private bool _done;

        public void Launch(Vector3 direction, Vector3 inheritVelocity)
        {
            direction.Normalize();
            _velocity = direction * launchSpeed + inheritVelocity;
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            _dieAt = Time.time + lifetime;
        }

        private void Update()
        {
            if (_done) return;
            float dt = Time.deltaTime;
            float speed = Mathf.Min(_velocity.magnitude + acceleration * dt, maxSpeed);
            Vector3 dir = _velocity.sqrMagnitude > 1e-6f ? _velocity.normalized : transform.forward;
            _velocity = dir * speed;
            float step = speed * dt;

            // Sweep from the nose; explode on contact.
            Vector3 nose = transform.position + dir * 0.4f;
            if (Physics.SphereCast(nose, radius, dir, out RaycastHit hit, step, hitMask, QueryTriggerInteraction.Ignore))
            {
                Explode(hit.point + hit.normal * 0.05f);
                return;
            }

            transform.position += dir * step;
            transform.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0f, 0f, Time.time * 400f); // slow spin

            if (flame != null)
                flame.localScale = new Vector3(1f, 1f, 0.8f + Mathf.PerlinNoise(Time.time * 30f, 0f) * 0.6f);

            if (Time.time >= _dieAt) Explode(transform.position);
        }

        private void Explode(Vector3 point)
        {
            _done = true;
            if (explosionPrefab != null) Instantiate(explosionPrefab, point, Quaternion.identity);
            Exploded?.Invoke(point);
            Destroy(gameObject);
        }
    }
}
