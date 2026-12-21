// CritterAR - photo button.
//
// Hides the HUD for one frame, captures the screen (camera image + creature), shows a white flash,
// and saves the picture to the iPhone's Photos library through a small native plugin
// (Plugins/iOS/CritterPhotoLibrary.mm). The first save asks the user for "Add to Photos" permission.
// In the Editor the PNG is written to Application.persistentDataPath instead.

using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;

namespace CritterAR.Game
{
    public class ScreenshotCapture : MonoBehaviour
    {
        [Tooltip("Root of the HUD, hidden while the picture is taken.")]
        public Canvas hud;
        [Tooltip("Full-screen white Image used as the camera flash (kept on a separate canvas).")]
        public Image flash;

        /// <summary>Message for the HUD, e.g. "Saved to Photos".</summary>
        public event Action<string> Status;

        private bool _busy;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void CritterAR_SaveImageToPhotos(string path, string callbackObject);
#endif

        public void Capture()
        {
            if (!_busy) StartCoroutine(CaptureRoutine());
        }

        private IEnumerator CaptureRoutine()
        {
            _busy = true;
            if (hud != null) hud.enabled = false;
            yield return new WaitForEndOfFrame();

            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            if (hud != null) hud.enabled = true;
            StartCoroutine(Flash());

            byte[] png = shot.EncodeToPNG();
            Destroy(shot);
            string file = Path.Combine(Application.temporaryCachePath, $"CritterAR_{DateTime.Now:yyyyMMdd_HHmmss}.png");
            File.WriteAllBytes(file, png);

#if UNITY_IOS && !UNITY_EDITOR
            CritterAR_SaveImageToPhotos(file, gameObject.name); // result arrives in OnPhotoSaved
#else
            string dest = Path.Combine(Application.persistentDataPath, Path.GetFileName(file));
            File.Copy(file, dest, true);
            Status?.Invoke("Saved: " + dest);
#endif
            _busy = false;
        }

        /// <summary>Called from the native plugin via UnitySendMessage: "ok", "denied" or an error message.</summary>
        public void OnPhotoSaved(string result)
        {
            Status?.Invoke(result == "ok" ? "Saved to Photos"
                : result == "denied" ? "Allow Photos access in Settings > CritterAR to save pictures"
                : "Could not save: " + result);
        }

        private IEnumerator Flash()
        {
            if (flash == null) yield break;
            flash.gameObject.SetActive(true);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
            {
                flash.color = new Color(1f, 1f, 1f, 0.8f * (1f - t));
                yield return null;
            }
            flash.gameObject.SetActive(false);
        }
    }
}
