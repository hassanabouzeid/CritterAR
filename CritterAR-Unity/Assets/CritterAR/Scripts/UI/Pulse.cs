// CritterAR - HUD widget: gentle breathing scale (BOARD/LAND when it can be used).

using CritterAR.Game;
using UnityEngine;

namespace CritterAR.UI
{
    public class Pulse : MonoBehaviour
    {
        public ModeController modes;
        public float amount = 0.06f;
        public float speed = 4f;
        private Vector3 _base;

        private void Awake() => _base = transform.localScale;

        private void Update()
        {
            bool on = modes != null && modes.CanToggle;
            float s = on ? 1f + Mathf.Sin(Time.unscaledTime * speed) * amount : 1f;
            transform.localScale = _base * s;
        }
    }
}
