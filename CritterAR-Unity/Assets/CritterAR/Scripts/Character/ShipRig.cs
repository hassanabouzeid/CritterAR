// CritterAR - moving parts of the hover ship: the hinged cockpit canopy and the retractable wings.
//
//  * Canopy: opens when Bulkbot boards or leaves, closed otherwise (also while parked / idling).
//  * Wings: slide into the hull while climbing or descending (UP / DOWN held), out the rest of the time.
//
// The pivots are plain transforms created by the setup script at the hinge / wing roots, so motion is
// always about the ship's own axes regardless of how the model was exported.

using System;
using UnityEngine;

namespace CritterAR.Character
{
    public class ShipRig : MonoBehaviour
    {
        [Header("Canopy")]
        public Transform canopyHinge;
        [Tooltip("Hinge rotation about its local X when fully open (sign chosen so the front lifts up).")]
        public float canopyOpenDegrees = -72f;
        [Tooltip("Seconds to open or close.")]
        public float canopyTime = 0.35f;

        [Header("Wings")]
        public Transform leftWing;
        public Transform rightWing;
        [Tooltip("How far each wing slides inward to disappear into the hull (units).")]
        public float retractDistance = 0.98f;
        [Tooltip("Seconds to retract or extend.")]
        public float wingTime = 0.25f;

        public bool CanopyOpen { get; private set; }
        public bool WingsRetracted { get; private set; }
        /// <summary>0 = closed, 1 = open.</summary>
        public float CanopyAmount => _canopy;

        public event Action<bool> CanopyMoved;   // true = opening
        public event Action<bool> WingsMoved;    // true = retracting

        private float _canopy, _wings;            // 0..1 animated amounts
        private Quaternion _hingeHome = Quaternion.identity;
        private Vector3 _leftHome, _rightHome;
        private Renderer[] _leftRenderers, _rightRenderers;

        private void Awake()
        {
            if (canopyHinge != null) _hingeHome = canopyHinge.localRotation;
            if (leftWing != null) { _leftHome = leftWing.localPosition; _leftRenderers = leftWing.GetComponentsInChildren<Renderer>(true); }
            if (rightWing != null) { _rightHome = rightWing.localPosition; _rightRenderers = rightWing.GetComponentsInChildren<Renderer>(true); }
        }

        public void SetCanopyOpen(bool open)
        {
            if (open == CanopyOpen) return;
            CanopyOpen = open;
            CanopyMoved?.Invoke(open);
        }

        public void SetWingsRetracted(bool retracted)
        {
            if (retracted == WingsRetracted) return;
            WingsRetracted = retracted;
            WingsMoved?.Invoke(retracted);
        }

        /// <summary>Snaps everything closed / extended (used when the ship is placed or respawned).</summary>
        public void ResetState()
        {
            CanopyOpen = false; WingsRetracted = false;
            _canopy = 0f; _wings = 0f;
            Apply();
        }

        private void Update()
        {
            _canopy = Mathf.MoveTowards(_canopy, CanopyOpen ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, canopyTime));
            _wings = Mathf.MoveTowards(_wings, WingsRetracted ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, wingTime));
            Apply();
        }

        private void Apply()
        {
            if (canopyHinge != null)
            {
                float e = Ease(_canopy);
                canopyHinge.localRotation = _hingeHome * Quaternion.Euler(canopyOpenDegrees * e, 0f, 0f);
            }
            float w = Ease(_wings);
            Slide(leftWing, _leftHome, _leftRenderers, w);
            Slide(rightWing, _rightHome, _rightRenderers, w);
        }

        private void Slide(Transform wing, Vector3 home, Renderer[] renderers, float amount)
        {
            if (wing == null) return;
            float inward = -Mathf.Sign(home.x) * retractDistance * amount;
            wing.localPosition = home + new Vector3(inward, 0f, 0f);
            bool visible = amount < 0.98f;   // fully inside the hull: stop drawing it
            if (renderers != null)
                foreach (var r in renderers) if (r != null) r.enabled = visible;
        }

        private static float Ease(float t) => t * t * (3f - 2f * t);
    }
}
