// CritterAR - switches between the two play modes.
//
//  Ground: Bulkbot walks, runs, jumps, climbs and uses its abilities.
//  Flight: Bulkbot rides in the hover-tug; the craft flies around the room.
//
// Board: walk up to the parked hover-tug and tap BOARD - Bulkbot hops into the seat and it lifts off.
// Land:  tap LAND over a surface - the craft settles, Bulkbot hops out beside it, and it stays parked.
//
// Works with a character that has no craft (e.g. Sprout): it simply stays in ground mode.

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
        [Tooltip("How close the robot must be to the parked craft to board it (units).")]
        public float boardRange = 2.6f;
        public float hopDuration = 0.5f;

        public PlayMode Mode { get; private set; } = PlayMode.Ground;
        public CritterMotor Robot => _robot;
        public FlightMotor Craft => _craft;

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
                    _craft.transform.SetPositionAndRotation(p + root.transform.right * 1.6f, root.transform.rotation);
                    cc.enabled = true;
                }
            }
            Mode = PlayMode.Ground;
            RefreshControls();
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
                    if (f.Fire && _abilities != null) _abilities.Fire(); // cannon works from the seat too
                    break;
            }

            if (boardButton != null)
                boardButton.interactable = Mode == PlayMode.Ground ? CanBoard() : Mode == PlayMode.Flight && _craft.CanLand(out _);
        }

        private bool CanBoard() =>
            _craft != null && _robot.IsGrounded && !_robot.IsClimbing &&
            Vector3.Distance(_robot.transform.position, _craft.transform.position) <= boardRange;

        public void ToggleBoard()
        {
            if (Mode == PlayMode.Ground && CanBoard()) StartCoroutine(BoardRoutine());
            else if (Mode == PlayMode.Flight && _craft.CanLand(out _)) StartCoroutine(LandRoutine());
        }

        private IEnumerator BoardRoutine()
        {
            Mode = PlayMode.Boarding;
            RefreshControls();
            if (_abilities != null) _abilities.ResetState();
            _robot.SetInput(Vector3.zero, false, false, false);
            _robotCc.enabled = false;
            _robot.enabled = false;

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

            _craft.BeginFlight();
            Mode = PlayMode.Flight;
            RefreshControls();
        }

        private IEnumerator LandRoutine()
        {
            Mode = PlayMode.Landing;
            RefreshControls();
            _craft.SetInput(Vector3.zero, false, false, false);
            yield return _craft.AutoLand();

            // Hop out to the side, onto the ground next to the craft.
            Transform t = _robot.transform;
            t.SetParent(null, true);
            Vector3 start = t.position;
            Vector3 side = _craft.transform.right * 1.5f;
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
            Mode = PlayMode.Ground;
            RefreshControls();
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
            if (boardLabel != null) boardLabel.text = flying || Mode == PlayMode.Landing ? "LAND" : "BOARD";
        }
    }
}
