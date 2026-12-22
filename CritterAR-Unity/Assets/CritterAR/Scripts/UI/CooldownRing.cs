// CritterAR - HUD widget: radial shade over FIRE that shrinks as the next rocket reloads.

using CritterAR.Game;
using UnityEngine;
using UnityEngine.UI;

namespace CritterAR.UI
{
    [RequireComponent(typeof(Image))]
    public class CooldownRing : MonoBehaviour
    {
        public ModeController modes;
        private Image _image;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _image.type = Image.Type.Filled;
            _image.fillMethod = Image.FillMethod.Radial360;
            _image.fillOrigin = (int)Image.Origin360.Top;
            _image.fillClockwise = false;
            _image.raycastTarget = false;
        }

        private void Update()
        {
            float ready = modes != null && modes.Abilities != null ? modes.Abilities.FireReady01 : 1f;
            _image.fillAmount = 1f - ready;
        }
    }
}
