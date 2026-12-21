// CritterAR - world scale.
//
// The creature and its physics are authored at "game scale" (the creature is ~1 unit tall),
// where PhysX is stable and tuning is intuitive. Scaling the XR Origin up by `scale` makes
// all game content - and the real-world planes and LiDAR mesh it collides with - appear
// `scale` times smaller through the camera. With scale = 8, a 1-unit creature looks ~12 cm tall.
//
// Gravity must be scaled too, otherwise falls look like slow motion. `gravityFeel` < 1 gives a
// slightly floaty, toy-like feel.

using UnityEngine;

namespace CritterAR.AR
{
    [DefaultExecutionOrder(-1000)]
    public class WorldScale : MonoBehaviour
    {
        [Tooltip("Content appears this many times smaller than authored. 8 => a 1-unit creature looks about 12 cm tall.")]
        [Range(1f, 30f)] public float scale = 8f;

        [Tooltip("Real-world gravity in m/s².")]
        public float realGravity = 9.81f;

        [Tooltip("1 = physically real falls at the creature's apparent size. Lower is floatier.")]
        [Range(0.2f, 1.5f)] public float gravityFeel = 0.6f;

        public static WorldScale Instance { get; private set; }

        /// <summary>Converts a real-world distance in metres to game units.</summary>
        public float MetresToUnits(float metres) => metres * scale;

        private void Awake()
        {
            Instance = this;
            Apply();
        }

        private void OnValidate()
        {
            if (Application.isPlaying) Apply();
        }

        public void Apply()
        {
            transform.localScale = Vector3.one * scale;
            Physics.gravity = Vector3.down * (realGravity * scale * gravityFeel);
        }
    }
}
