// CritterAR - game flow for v1 (endless free play).
//
// Scan -> place -> play. Wires the placed creature to the input hub, drives the HUD hint text and
// handles the Re-place / Show-scan buttons. Enemies, collectibles and scoring will hook in here later.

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

        [Header("HUD")]
        public Text hintText;
        public GameObject playControls;   // joystick + action buttons, hidden until placed
        public Button replaceButton;
        public Button scanToggleButton;

        private CritterMotor _critter;

        private void Start()
        {
            placement.CreaturePlaced += OnCreaturePlaced;
            if (replaceButton != null) replaceButton.onClick.AddListener(placement.BeginReplace);
            if (scanToggleButton != null) scanToggleButton.onClick.AddListener(environment.ToggleScanVisibility);
            if (playControls != null) playControls.SetActive(false);
        }

        private void OnCreaturePlaced(GameObject creature)
        {
            _critter = creature.GetComponent<CritterMotor>();
            input.Target = _critter;
            if (playControls != null) playControls.SetActive(true);
        }

        private void Update()
        {
            if (hintText == null) return;

            if (placement.IsPlacing)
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
