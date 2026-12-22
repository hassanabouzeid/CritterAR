// CritterAR - switches between the two play modes.
//
//  Ground: Bulkbot walks, runs, jumps, climbs and uses its abilities.
//  Flight: Bulkbot rides in the hover-tug; the craft flies around the room.
//
// Board: walk up to the parked hover-tug and tap BOARD - Bulkbot hops into the seat and it lifts off.
// Land:  tap LAND over a surface - the craft settles, Bulkbot hops out beside it, and it stays parked.
//
// Works with a character that has no craft (e.g. Sprout): it simply stays in ground mode.

using System;
using System.Collections;
using CritterAR.Character;
using CritterAR.Controls;
using UnityEngine;
using UnityEngine.UI;

namespace CritterAR.Game
{
    public enum PlayMode { Ground, Boarding, Flight, Landing }

    public class ModeController : MonoBehaviour
    {
        public CritterInputHub input;
        public GameObject groundControls;
        public GameObject flightControls;
        public Button boardButton;
        public Text boardLabel;
        public Image boardIcon;
        public Sprite boardSprite;
        public Sprite landSprite;
        public CanvasGroup boardGroup;
        [Tooltip("How close the robot must be to the parked craft to board it (units).")]
        public float boardRange = 3.4f;
        public float hopDuration = 0.5f;
        [Tooltip("How far beside the ship Bulkbot lands when getting out (clears the wings).")]
        public float exitDistance = 2.7f;
        [Tooltip("Where the ship parks beside Bulkbot when the set is placed (matches the prefab layout).")]
        public float craftOffset = 2.9f;

        public PlayMode Mode { get; private set; } = PlayMode.Ground;
        public CritterMotor Robot => _robot;
        public FlightMotor Craft => _craft;
        public RobotAbilities Abilities => _abilities;
        /// <summary>True when the BOARD/LAND button can be used right now.</summary>
        public bool CanToggle { get; private set; }
        /// <summary>Why BOARD/LAND is unavailable (for the hint banner), or null.</summary>
        public string BlockedReason { get; private set; }

        public event Action Boarded;
        public event Action LandedCraft;
        public event Action CharacterReady;

        private CritterMotor _robot;
        private CharacterController _robotCc;
        private RobotAbilities _abilities;
        private FlightMotor _craft;

        private void Start()
        {
            if (boardButton != null) boardButton.onClick.AddListener(ToggleBoard);
            RefreshControls();
        }

        /// <summary>
        /// Called when the player places (or re-places) the character set. `root` holds the robot and,
        /// optionally, the hover-tug as children; they are detached so each moves on its own.
        /// </summary>
        public void Begin(GameObject root)
        {
            if (_robot == null)
            {
                _robot = root.GetComponentInChildren<CritterMotor>();
                _craft = root.GetComponentInChildren<FlightMotor>();
                if (_robot == null) return;
                _robotCc = _robot.GetComponent<CharacterController>();
                _abilities = _robot.GetComponent<RobotAbilities>();

                _robot.transform.SetParent(null, true);
                if (_craft != null) _craft.transform.SetParent(null, true);
            }
            else
            {
                // Re-place: put both back at the new spot, on foot.
                StopAllCoroutines();
                ExitCraftImmediately();
                Vector3 p = root.transform.position;
                _robot.Respawn(p);
                _robot.transform.rotation = root.transform.rotation;
                if (_craft != null)
                {
                    var cc = _craft.GetComponent<CharacterController>();
                    cc.enabled = false;
                    _craft.transform.SetPositionAndRotation(p + root.transform.right * craftOffset, root.transform.rotation);
                    cc.enabled = true;
                    if (_craft.rig != null) _craft.rig.ResetState();
                }
            }
            Mode = PlayMode.Ground;
            RefreshControls();
            CharacterReady?.Invoke();
        }

        private void Update()
        {
            if (_robot == null) return;
            InputFrame f = input.Current;

            switch (Mode)
            {
                case PlayMode.Ground:
                    _robot.SetInput(f.Move, f.Run, f.Jump, false);
                    if (_abilities != null) _abilities.Tick(f);
                    break;
                case PlayMode.Flight:
                    _craft.SetInput(f.Move, f.Up, f.Down, f.Boost);
                    if (f.Fire && _abilities != null) _abilities.Fire(_craft); // rockets from the craft too
                    break;
            }

            UpdateBoardAvailability();
        }

        private void UpdateBoardAvailability()
        {
            BlockedReason = null;
            if (Mode == PlayMode.Ground)
            {
                CanToggle = CanBoard();
                if (!CanToggle && _craft != null) BlockedReason = "Walk Bulkbot to the hover-tug to board";
            }
            else if (Mode == PlayMode.Flight)
            {
                CanToggle = _craft.CanLand(out _);
                if (!CanToggle) BlockedReason = "Fly over a surface to land";
            }
            else CanToggle = false;

            // Always clickable, so a tap while unavailable can explain why (via BlockedReason).
            if (boardGroup != null) boardGroup.alpha = CanToggle ? 1f : 0.5f;
        }

        private bool CanBoard() =>
            _craft != null && _robot.IsGrounded && !_robot.IsClimbing &&
            Vector3.Distance(_robot.transform.position, _craft.transform.position) <= boardRange;

        /// <summary>Raised when BOARD/LAND is tapped but can't be used; the HUD shows the reason.</summary>
        public event Action<string> ToggleRefused;

        public void ToggleBoard()
        {
            if (Mode == PlayMode.Ground && CanBoard()) StartCoroutine(BoardRoutine());
            else if (Mode == PlayMode.Flight && _craft.CanLand(out _)) StartCoroutine(LandRoutine());
            else if (BlockedReason != null) ToggleRefused?.Invoke(BlockedReason);
        }

        private IEnumerator BoardRoutine()
        {
            Mode = PlayMode.Boarding;
            RefreshControls();
            if (_abilities != null) _abilities.ResetState();
            _robot.SetInput(Vector3.zero, false, false, false);
            _robotCc.enabled = false;
            _robot.enabled = false;

            // Canopy opens first, then Bulkbot hops in.
            var rig = _craft.rig;
            if (rig != null)
            {
                rig.SetCanopyOpen(true);
                while (rig.CanopyAmount < 0.85f) yield return null;
            }

            // Hop into the seat.
            Transform t = _robot.transform;
            Vector3 start = t.position;
            Quaternion startRot = t.rotation;
            for (float k = 0f; k < 1f; k += Time.deltaTime / hopDuration)
            {
                Vector3 end = _craft.seat.position;
                Vector3 pos = Vector3.Lerp(start, end, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.8f;
                t.SetPositionAndRotation(pos, Quaternion.Slerp(startRot, _craft.seat.rotation, k));
                yield return null;
            }
            t.SetParent(_craft.seat, false);
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            if (rig != null) rig.SetCanopyOpen(false);   // closes once he's in

            _craft.BeginFlight();
            Mode = PlayMode.Flight;
            RefreshControls();
            Boarded?.Invoke();
        }

        private IEnumerator LandRoutine()
        {
            Mode = PlayMode.Landing;
            RefreshControls();
            _craft.SetInput(Vector3.zero, false, false, false);
            yield return _craft.AutoLand();

            var rig = _craft.rig;
            if (rig != null)
            {
                rig.SetCanopyOpen(true);
                while (rig.CanopyAmount < 0.85f) yield return null;
            }

            // Hop out to the side, onto the ground next to the craft.
            Transform t = _robot.transform;
            t.SetParent(null, true);
            Vector3 start = t.position;
            Vector3 side = _craft.transform.right * exitDistance;
            Vector3 target = _craft.transform.position + side;
            if (Physics.Raycast(target + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 6f, _robot.environmentMask, QueryTriggerInteraction.Ignore))
                target = hit.point;
            Quaternion rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(side, Vector3.up).normalized, Vector3.up);
            for (float k = 0f; k < 1f; k += Time.deltaTime / hopDuration)
            {
                Vector3 pos = Vector3.Lerp(start, target, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.8f;
                t.SetPositionAndRotation(pos, Quaternion.Slerp(t.rotation, rot, k));
                yield return null;
            }

            _robot.enabled = true;
            _robot.Respawn(target); // re-enables the controller and clears velocity
            if (rig != null) rig.SetCanopyOpen(false);   // parked and idle: closed
            Mode = PlayMode.Ground;
            RefreshControls();
            LandedCraft?.Invoke();
        }

        private void ExitCraftImmediately()
        {
            if (_robot == null || _robot.enabled) return;
            _robot.transform.SetParent(null, true);
            _robot.enabled = true;
            _robotCc.enabled = true;
        }

        private void RefreshControls()
        {
            bool flying = Mode == PlayMode.Flight || Mode == PlayMode.Boarding;
            if (groundControls != null) groundControls.SetActive(Mode == PlayMode.Ground);
            if (flightControls != null) flightControls.SetActive(Mode == PlayMode.Flight);
            if (boardButton != null) boardButton.gameObject.SetActive(_craft != null || _robot == null);
            bool landing = flying || Mode == PlayMode.Landing;
            if (boardLabel != null) boardLabel.text = landing ? "LAND" : "BOARD";
            if (boardIcon != null && boardSprite != null && landSprite != null) boardIcon.sprite = landing ? landSprite : boardSprite;
        }
    }
}
