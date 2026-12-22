// CritterAR - sound + haptics in one place.
//
// SfxPlayer (a scene component) owns the audio clips and listens to gameplay events.
// Feedback is a static facade so UI widgets can trigger a click + haptic without references.
// Haptics use iOS's UIImpactFeedbackGenerator through Plugins/iOS/CritterHaptics.mm.

using System.Runtime.InteropServices;
using UnityEngine;

namespace CritterAR.Game
{
    public enum HapticStyle { Light = 0, Medium = 1, Heavy = 2, Success = 3 }

    public static class Feedback
    {
        public static SfxPlayer Sfx { get; set; }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void CritterAR_Haptic(int style);
#endif

        /// <summary>UI button press: soft click + light tap.</summary>
        public static void Tap()
        {
            if (Sfx != null) Sfx.Click();
            Haptic(HapticStyle.Light);
        }

        public static void Haptic(HapticStyle style)
        {
#if UNITY_IOS && !UNITY_EDITOR
            CritterAR_Haptic((int)style);
#endif
        }
    }
}
