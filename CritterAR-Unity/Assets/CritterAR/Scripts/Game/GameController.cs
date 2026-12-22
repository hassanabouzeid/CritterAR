// CritterAR - game flow for v1 (endless free play).
//
// Scan -> place -> play. Hands the placed character set to ModeController (ground/flight),
// drives the HUD hint text and handles the utility buttons. Enemies, collectibles and scoring will
// hook in here later.

using CritterAR.AR;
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
        public ModeController modes;
        public ScreenshotCapture screenshot;
        public ToySpawner toys;

        [Header("HUD")]
        public Text hintText;
        public GameObject playControls;   // joystick + mode buttons, hidden until placed
        public Button replaceButton;
        public Button scanToggleButton;
        public Button photoButton;
        public Button refreshButton;
        public Button toysButton;

        private string _toast;
        private float _toastUntil;

        private void Start()
        {
            placement.CreaturePlaced += OnCreaturePlaced;
            if (replaceButton != null) replaceButton.onClick.AddListener(placement.BeginReplace);
            if (scanToggleButton != null) scanToggleButton.onClick.AddListener(environment.ToggleScanVisibility);
            if (refreshButton != null) refreshButton.onClick.AddListener(RefreshSurroundings);
            if (toysButton != null) toysButton.onClick.AddListener(SpawnToys);
            if (photoButton != null && screenshot != null) photoButton.onClick.AddListener(screenshot.Capture);
            if (screenshot != null) screenshot.Status += OnScreenshotStatus;
            modes.ToggleRefused += reason => ShowToast(reason, 2f);
            if (playControls != null) playControls.SetActive(false);
        }

        private void OnCreaturePlaced(GameObject root)
        {
            modes.Begin(root);
            if (playControls != null) playControls.SetActive(true);
        }

        /// <summary>Rebuilds the LiDAR scan after the room changed (door opened, chair moved).</summary>
        public void RefreshSurroundings()
        {
            if (modes.Robot != null && modes.Mode == PlayMode.Ground) modes.Robot.Freeze(1.5f);
            environment.RefreshScan();
            ShowToast("Rescanning: look around slowly", 2.5f);
        }

        private void SpawnToys()
        {
            if (toys == null || modes.Robot == null) return;
            Transform anchor = modes.Mode == PlayMode.Flight && modes.Craft != null ? modes.Craft.transform : modes.Robot.transform;
            toys.SpawnPyramid(anchor);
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
                        ? "Tap a surface to deploy Bulkbot"
                        : "Point at a flat surface";
            }
            else if (!environment.MeshingAvailable)
            {
                hintText.text = "No LiDAR mesh: flat surfaces only";
            }
            else
            {
                hintText.text = modes.Mode switch
                {
                    PlayMode.Boarding => "Boarding...",
                    PlayMode.Landing => "Landing...",
                    _ => ""
                };
            }
        }
    }
}
