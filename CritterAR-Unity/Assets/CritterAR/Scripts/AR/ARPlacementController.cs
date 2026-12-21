// CritterAR - places the creature on a detected surface.
//
// While no creature exists (or after "Re-place" is pressed), a reticle follows the surface
// under the screen centre. Tapping a horizontal surface spawns the creature there, facing the camera.
// After placement, taps are ignored so they don't fight with the joystick.

using System;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace CritterAR.AR
{
    public class ARPlacementController : MonoBehaviour
    {
        public ARRaycastManager raycastManager;
        public ARPlaneManager planeManager;
        public XROrigin origin;
        public GameObject creaturePrefab;
        public Transform reticle;

        public GameObject Creature { get; private set; }
        public bool IsPlacing { get; private set; } = true;
        public bool HasSurfaceUnderReticle { get; private set; }

        /// <summary>Raised when the creature is spawned or moved by a placement tap.</summary>
        public event Action<GameObject> CreaturePlaced;

        private static readonly List<ARRaycastHit> Hits = new();
        private static readonly List<RaycastResult> UiHits = new();

        private void Update()
        {
            if (!IsPlacing)
            {
                SetReticle(false, default);
                return;
            }

            var centre = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            HasSurfaceUnderReticle = TryHorizontalHit(centre, out Pose centrePose);
            SetReticle(HasSurfaceUnderReticle, centrePose);

            if (TryGetTap(out Vector2 tapPos) && !IsOverUI(tapPos) && TryHorizontalHit(tapPos, out Pose tapPose))
                Place(tapPose);
        }

        /// <summary>Lets the next tap move the creature to a new surface.</summary>
        public void BeginReplace() => IsPlacing = true;

        private void Place(Pose pose)
        {
            // Face the camera, rotating only around the vertical axis.
            Vector3 toCam = origin.Camera.transform.position - pose.position;
            toCam.y = 0f;
            Quaternion facing = toCam.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(toCam.normalized, Vector3.up) : pose.rotation;

            if (Creature == null)
            {
                Creature = Instantiate(creaturePrefab, pose.position, facing);
            }
            else
            {
                // CharacterController ignores direct position writes while enabled.
                var cc = Creature.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                Creature.transform.SetPositionAndRotation(pose.position, facing);
                if (cc != null) cc.enabled = true;
            }

            IsPlacing = false;
            CreaturePlaced?.Invoke(Creature);
        }

        private bool TryHorizontalHit(Vector2 screenPos, out Pose pose)
        {
            pose = default;
            if (!raycastManager.Raycast(screenPos, Hits, TrackableType.PlaneWithinPolygon)) return false;
            foreach (var hit in Hits)
            {
                var plane = planeManager.GetPlane(hit.trackableId);
                if (plane != null && plane.alignment == PlaneAlignment.HorizontalUp)
                {
                    pose = hit.pose;
                    return true;
                }
            }
            return false;
        }

        private void SetReticle(bool visible, Pose pose)
        {
            if (reticle == null) return;
            if (reticle.gameObject.activeSelf != visible) reticle.gameObject.SetActive(visible);
            if (visible) reticle.SetPositionAndRotation(pose.position, pose.rotation);
        }

        private static bool TryGetTap(out Vector2 position)
        {
            position = default;
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            {
                position = touch.primaryTouch.position.ReadValue();
                return true;
            }
            var mouse = Mouse.current; // Editor / simulation
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                position = mouse.position.ReadValue();
                return true;
            }
            return false;
        }

        private static bool IsOverUI(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;
            var data = new PointerEventData(EventSystem.current) { position = screenPos };
            UiHits.Clear();
            EventSystem.current.RaycastAll(data, UiHits);
            return UiHits.Count > 0;
        }
    }
}
