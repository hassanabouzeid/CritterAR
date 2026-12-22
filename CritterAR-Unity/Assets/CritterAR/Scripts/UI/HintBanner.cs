// CritterAR - HUD widget: fades the hint pill in only when there is something to say.

using UnityEngine;
using UnityEngine.UI;

namespace CritterAR.UI
{
    public class HintBanner : MonoBehaviour
    {
        public Text text;
        public CanvasGroup group;

        private void LateUpdate()
        {
            bool show = text != null && !string.IsNullOrEmpty(text.text);
            if (group != null) group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 5f);
        }
    }
}
