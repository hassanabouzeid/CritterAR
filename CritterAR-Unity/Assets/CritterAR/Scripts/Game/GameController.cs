// CritterAR - game flow for v1 (endless free play).
//
// Scan -> place -> play. Wires the placed creature to the input hub, drives the HUD hint text and
// handles the Re-place / Scan / Photo buttons. Enemies, collectibles and scoring will hook in here later.

using CritterAR.AR;
using CritterAR.Character;
using CritterAR.Controls;
using UnityEngine;
using UnityEngine.UI;

namespace CritterAR.Game
{
    public class GameController : MonoBehaviour
    {
        public ARPlacementController placement;
        public EnvironmentManager environment;
        public CritterInputHub input;
        public ScreenshotCapture screenshot;

        [Header("HUD")]
        public Text hintText;
        public GameObject playControls;   // joystick + action buttons, hidden until placed
        public Button replaceButton;
        public Button scanToggleButton;
        public Button photoButton;
        public Button refreshButton;

        private CritterMotor _critter;
        private string _toast;
        private float _toastUntil;

        private void Start()
        {
            placement.CreaturePlaced += OnCreaturePlaced;
            if (replaceButton != null) replaceButton.onClick.AddListener(placement.BeginReplace);
            if (scanToggleButton != null) scanToggleButton.onClick.AddListener(environment.ToggleScanVisibility);
            if (refreshButton != null) refreshButton.onClick.AddListener(RefreshSurroundings);
            if (photoButton != null && screenshot != null) photoButton.onClick.AddListener(screenshot.Capture);
            if (screenshot != null) screenshot.Status += OnScreenshotStatus;
            if (playControls != null) playControls.SetActive(false);
        }

        private void OnCreaturePlaced(GameObject creature)
        {
            _critter = creature.GetComponent<CritterMotor>();
            input.Target = _critter;
            if (playControls != null) playControls.SetActive(true);
        }

        /// <summary>Rebuilds the LiDAR scan after the room changed (door opened, chair moved).</summary>
        public void RefreshSurroundings()
        {
            if (_critter != null) _critter.Freeze(1.5f);
            environment.RefreshScan();
            ShowToast("Rescanning: look around slowly", 2.5f);
        }

        public void ShowToast(string message, float seconds = 2.5f)
        {
            _toast = message;
            _toastUntil = Time.time + seconds;
        }

        private void OnScreenshotStatus(string message) => ShowToast(message, 2.5f);

        private void Update()
        {
            if (hintText == null) return;

            if (Time.time < _toastUntil)
            {
                hintText.text = _toast;
            }
            else if (placement.IsPlacing)
            {
                hintText.text = environment.PlaneCount == 0
                    ? "Move your phone slowly to scan a table or the floor"
                    : placement.HasSurfaceUnderReticle
                        ? "Tap a surface to bring Sprout to life"
                        : "Point at a flat surface";
            }
            else
            {
                hintText.text = environment.MeshingAvailable
                    ? ""
                    : "No LiDAR mesh: Sprout can walk on flat surfaces only";
            }
        }
    }
}
