// CritterAR - on-screen action button: reports "held" and "pressed", with tactile feedback.
// Pressing shrinks the button slightly, brightens it, plays a click and a light haptic tap.

using CritterAR.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CritterAR.Controls
{
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Tooltip("Toggle mode: each press flips IsHeld (used for Run).")]
        public bool toggle;
        [Tooltip("Background image tinted on press / while toggled on.")]
        public Image background;
        public Color normalColor = Color.white;
        public Color activeColor = new(1f, 0.85f, 0.6f, 1f);
        [Range(0.7f, 1f)] public float pressedScale = 0.9f;

        public bool IsHeld { get; private set; }
        public bool WasPressedThisFrame => _pressedFrame == Time.frameCount;

        private int _pressedFrame = -1;
        private float _scale = 1f;

        private void Awake() => Refresh();

        public void OnPointerDown(PointerEventData e)
        {
            _pressedFrame = Time.frameCount;
            IsHeld = toggle ? !IsHeld : true;
            Feedback.Tap();
            Refresh();
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!toggle) IsHeld = false;
            Refresh();
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (!toggle) IsHeld = false;
            Refresh();
        }

        /// <summary>True on the press frame and the one after (UI events may run after gameplay Update).</summary>
        public bool ConsumePress()
        {
            if (_pressedFrame < 0 || Time.frameCount - _pressedFrame > 1) return false;
            _pressedFrame = -1;
            return true;
        }

        private void Update()
        {
            float target = IsHeld && !toggle ? pressedScale : 1f;
            _scale = Mathf.Lerp(_scale, target, Time.unscaledDeltaTime * 20f);
            transform.localScale = Vector3.one * _scale;
        }

        private void OnDisable()
        {
            if (!toggle) IsHeld = false;
            _scale = 1f;
            transform.localScale = Vector3.one;
        }

        private void Refresh()
        {
            if (background != null) background.color = IsHeld ? activeColor : normalColor;
        }
    }
}
