// CritterAR - floating joystick (uGUI).
//
// Put this on a large transparent touch area (the lower-left of the screen). The stick appears
// wherever the thumb lands, follows it, and returns to its resting spot (shown faded) on release.
// No need to aim for a small target.

using UnityEngine;
using UnityEngine.EventSystems;

namespace CritterAR.Controls
{
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform background;
        public RectTransform handle;
        public CanvasGroup group;
        [Tooltip("Handle travel as a fraction of the background radius.")]
        [Range(0.2f, 1f)] public float range = 0.7f;
        [Range(0f, 0.5f)] public float deadZone = 0.1f;
        [Range(0f, 1f)] public float idleAlpha = 0.45f;

        /// <summary>Stick value, x = right, y = up, magnitude 0..1.</summary>
        public Vector2 Value { get; private set; }

        private RectTransform _area;
        private Vector2 _home;

        private void Awake()
        {
            _area = (RectTransform)transform;
            if (background != null) _home = background.anchoredPosition;
            if (group != null) group.alpha = idleAlpha;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (background != null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, e.position, e.pressEventCamera, out Vector2 local))
            {
                // The touch area's pivot and the background's anchor are both at the area's bottom-left
                // corner (set up by the editor script), so the local touch point is the new position.
                background.anchoredPosition = local;
            }
            if (group != null) group.alpha = 1f;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (background == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, e.position, e.pressEventCamera, out Vector2 local))
                return;
            float radius = background.rect.width * 0.5f;
            Vector2 v = Vector2.ClampMagnitude(local / (radius * range), 1f);
            Value = v.magnitude < deadZone ? Vector2.zero : v;
            if (handle != null) handle.anchoredPosition = v * radius * range;
        }

        public void OnPointerUp(PointerEventData e)
        {
            Value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            if (background != null) background.anchoredPosition = _home;
            if (group != null) group.alpha = idleAlpha;
        }

    }
}
