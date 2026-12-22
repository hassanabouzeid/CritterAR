// CritterAR - rocket explosion: fireball flash, smoke puff, light burst and a physics shockwave
// that throws foam crates (and, later, enemies) around. Removes itself when done.

using UnityEngine;

namespace CritterAR.Character
{
    public class Explosion : MonoBehaviour
    {
        public Renderer fireball;
        public Renderer smoke;
        public Light flash;
        public float radius = 2.4f;
        public float force = 9f;
        public float duration = 0.9f;

        private Material _fireMat, _smokeMat;
        private Color _fireColor, _smokeColor;
        private float _t;
        private static readonly int TintId = Shader.PropertyToID("_TintColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Collider[] Hits = new Collider[64];

        private void Start()
        {
            if (fireball != null) { _fireMat = fireball.material; _fireColor = GetColor(_fireMat); }
            if (smoke != null) { _smokeMat = smoke.material; _smokeColor = GetColor(_smokeMat); }

            int n = Physics.OverlapSphereNonAlloc(transform.position, radius, Hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var rb = Hits[i].attachedRigidbody;
                if (rb != null && !rb.isKinematic)
                    rb.AddExplosionForce(force, transform.position, radius, 0.6f, ForceMode.VelocityChange);
            }
        }

        private void Update()
        {
            _t += Time.deltaTime / duration;
            float k = Mathf.Clamp01(_t);

            if (fireball != null)
            {
                float fk = Mathf.Clamp01(k * 2.2f);              // fireball: fast grow, fast fade
                fireball.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, radius * 0.9f, 1f - (1f - fk) * (1f - fk));
                SetColor(_fireMat, _fireColor, 1f - fk);
            }
            if (smoke != null)
            {
                smoke.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, radius * 1.3f, Mathf.Sqrt(k));
                smoke.transform.localPosition = Vector3.up * k * 0.6f;
                SetColor(_smokeMat, _smokeColor, Mathf.Sin(Mathf.Min(k * 1.4f, 1f) * Mathf.PI) * 0.8f);
            }
            if (flash != null) flash.intensity = Mathf.Lerp(6f, 0f, Mathf.Clamp01(k * 3f));

            if (_t >= 1f) Destroy(gameObject);
        }

        private static Color GetColor(Material m) =>
            m.HasProperty(TintId) ? m.GetColor(TintId) : m.HasProperty(ColorId) ? m.GetColor(ColorId) : Color.white;

        private static void SetColor(Material m, Color baseColor, float alpha)
        {
            var c = baseColor;
            c.a = baseColor.a * Mathf.Clamp01(alpha);
            if (m.HasProperty(TintId)) m.SetColor(TintId, c);
            else if (m.HasProperty(ColorId)) m.SetColor(ColorId, c);
        }

        private void OnDestroy()
        {
            if (_fireMat != null) Destroy(_fireMat);
            if (_smokeMat != null) Destroy(_smokeMat);
        }
    }
}
