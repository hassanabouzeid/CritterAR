// CritterAR - the real world as physics.
//
// Two sources of colliders, both children of the (scaled) XR Origin:
//  * AR planes (every iPhone): flat tables, floors, walls. Each plane prefab has a MeshCollider.
//  * LiDAR scene mesh (Pro iPhones): the actual shape of objects - books, cups, chair seats.
//    Each mesh chunk prefab has a MeshCollider. This is what lets the creature climb onto things.
//
// This component toggles their visibility for debugging and tracks the lowest floor,
// so the game can catch a creature that falls through a gap in the scan.

using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace CritterAR.AR
{
    public class EnvironmentManager : MonoBehaviour
    {
        public ARPlaneManager planeManager;
        public ARMeshManager meshManager;

        [Tooltip("Show detected planes and the LiDAR mesh (debug).")]
        public bool showScan = true;

        /// <summary>Height of the lowest horizontal-up plane seen so far, in world units.</summary>
        public float LowestFloorY { get; private set; } = float.PositiveInfinity;

        public int PlaneCount => planeManager != null ? planeManager.trackables.count : 0;
        public bool MeshingAvailable => meshManager != null && meshManager.subsystem != null;

        private float _nextScan;

        private void Start() => ApplyVisibility();

        private void Update()
        {
            if (Time.time < _nextScan || planeManager == null) return;
            _nextScan = Time.time + 0.5f;

            foreach (var plane in planeManager.trackables)
            {
                if (plane.alignment == PlaneAlignment.HorizontalUp && plane.transform.position.y < LowestFloorY)
                    LowestFloorY = plane.transform.position.y;
            }

            // Newly added planes/meshes must follow the current visibility setting.
            ApplyVisibility();
        }

        public void ToggleScanVisibility()
        {
            showScan = !showScan;
            ApplyVisibility();
        }

        private void ApplyVisibility()
        {
            if (planeManager != null)
            {
                foreach (var plane in planeManager.trackables)
                    SetRenderersVisible(plane.gameObject, showScan);
            }

            if (meshManager != null && meshManager.meshes != null)
            {
                foreach (var mf in meshManager.meshes)
                    if (mf != null) SetRenderersVisible(mf.gameObject, showScan);
            }
        }

        private static void SetRenderersVisible(GameObject go, bool visible)
        {
            // Only renderers: colliders must stay active for physics.
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.enabled = visible;
        }
    }
}
