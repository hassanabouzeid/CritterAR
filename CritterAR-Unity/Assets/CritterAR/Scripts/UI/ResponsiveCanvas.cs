// CritterAR - keeps the HUD usable in portrait and landscape.
//
// * Swaps the CanvasScaler reference resolution with the orientation, so buttons keep the same
//   physical size whichever way the phone is held.
// * Fits `safeArea` (the parent of all HUD elements) inside Screen.safeArea, so nothing sits under
//   the Dynamic Island or the home indicator, which move to the sides in landscape.

using UnityEngine;
using UnityEngine.UI;

namespace CritterAR.UI
{
    [RequireComponent(typeof(CanvasScaler))]
    public class ResponsiveCanvas : MonoBehaviour
    {
        public RectTransform safeArea;
        public Vector2 portraitReference = new(1170, 2532);

        private CanvasScaler _scaler;
        private Rect _lastSafe;
        private Vector2Int _lastSize;

        private void Awake() => _scaler = GetComponent<CanvasScaler>();

        private void Update()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size == _lastSize && Screen.safeArea == _lastSafe) return;
            _lastSize = size;
            _lastSafe = Screen.safeArea;

            bool landscape = Screen.width > Screen.height;
            _scaler.referenceResolution = landscape
                ? new Vector2(portraitReference.y, portraitReference.x)
                : portraitReference;
            _scaler.matchWidthOrHeight = 0.5f;

            if (safeArea != null && Screen.width > 0 && Screen.height > 0)
            {
                Rect s = Screen.safeArea;
                safeArea.anchorMin = new Vector2(s.xMin / Screen.width, s.yMin / Screen.height);
                safeArea.anchorMax = new Vector2(s.xMax / Screen.width, s.yMax / Screen.height);
                safeArea.offsetMin = Vector2.zero;
                safeArea.offsetMax = Vector2.zero;
            }
        }
    }
}
