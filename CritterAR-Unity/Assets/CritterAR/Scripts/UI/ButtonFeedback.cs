// CritterAR - HUD widget: ButtonFeedback.

using CritterAR.Game;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CritterAR.UI
{
    public class ButtonFeedback : MonoBehaviour, IPointerDownHandler
    {
        public void OnPointerDown(PointerEventData e) => Feedback.Tap();
    }
}
