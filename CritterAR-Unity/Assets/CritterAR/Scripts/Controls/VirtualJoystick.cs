// CritterAR - on-screen joystick (uGUI).
// Put on a round background Image; `handle` is a child Image that follows the thumb.

using UnityEngine;
using UnityEngine.EventSystems;

namespace CritterAR.Controls
{
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform handle;
        [Tooltip("Handle travel as a fraction of the background radius.")]
        [Range(0.2f, 1f)] public float range = 0.75f;
        [Range(0f, 0.5f)] public float deadZone = 0.12f;

        /// <summary>Stick value, x = right, y = up, magnitude 0..1.</summary>
        public Vector2 Value { get; private set; }

        private RectTransform _rect;

        private void Awake() => _rect = (RectTransform)transform;

        public void OnPointerDown(PointerEventData e) => OnDrag(e);

        public void OnDrag(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, e.position, e.pressEventCamera, out Vector2 local))
                return;
            float radius = _rect.rect.width * 0.5f;
            Vector2 v = Vector2.ClampMagnitude(local / (radius * range), 1f);
            Value = v.magnitude < deadZone ? Vector2.zero : v;
            if (handle != null) handle.anchoredPosition = v * radius * range;
        }

        public void OnPointerUp(PointerEventData e)
        {
            Value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
        }
    }
}
