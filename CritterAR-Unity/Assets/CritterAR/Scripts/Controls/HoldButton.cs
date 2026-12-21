// CritterAR - on-screen button that reports both "held" and "pressed this frame".

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CritterAR.Controls
{
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Tooltip("Toggle mode: each press flips IsHeld (used for Run).")]
        public bool toggle;
        public Color normalColor = new(1f, 1f, 1f, 0.35f);
        public Color activeColor = new(1f, 1f, 1f, 0.75f);

        public bool IsHeld { get; private set; }
        public bool WasPressedThisFrame => _pressedFrame == Time.frameCount;

        private int _pressedFrame = -1;
        private Image _image;

        private void Awake()
        {
            _image = GetComponent<Image>();
            Refresh();
        }

        public void OnPointerDown(PointerEventData e)
        {
            // Pressed during the UI event phase; consumers read it in their Update this same frame
            // or the next one, so remember the frame and also accept the following frame.
            _pressedFrame = Time.frameCount;
            IsHeld = toggle ? !IsHeld : true;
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

        private void Refresh()
        {
            if (_image != null) _image.color = IsHeld ? activeColor : normalColor;
        }
    }
}
