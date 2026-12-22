// CritterAR - a bouncy foam pellet from Bulkbot's cannon. Ricochets off real surfaces
// (AR planes + LiDAR mesh) and props, then fades out.

using UnityEngine;

namespace CritterAR.Character
{
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class FoamPellet : MonoBehaviour
    {
        public float lifetime = 4f;
        [Range(0f, 1f)] public float bounciness = 0.65f;

        private static PhysicsMaterial _foam;

        private void Awake()
        {
            if (_foam == null)
                _foam = new PhysicsMaterial("Foam") { bounciness = bounciness, dynamicFriction = 0.4f, staticFriction = 0.4f };
            GetComponent<SphereCollider>().sharedMaterial = _foam;

            var rb = GetComponent<Rigidbody>();
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; // fast + thin LiDAR mesh
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            Destroy(gameObject, lifetime);
        }
    }
}
