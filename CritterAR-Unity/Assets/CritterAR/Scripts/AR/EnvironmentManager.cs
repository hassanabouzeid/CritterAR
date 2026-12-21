// CritterAR - the real world as physics.
//
// Two sources of colliders, both children of the (scaled) XR Origin:
//  * AR planes (every iPhone): flat tables, floors, walls. Each plane prefab has a MeshCollider.
//  * LiDAR scene mesh (Pro iPhones): the actual shape of objects - books, cups, carpets, chair seats.
//    Each mesh chunk prefab has a MeshCollider. This is what lets the creature climb onto things
//    and feel small bumps.
//
// The scan overlay is hidden by default (renderers are disabled in the prefabs, so new chunks never
// flash on screen). The Scan button shows it for debugging. Colliders are always active.

using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace CritterAR.AR
{
    public class EnvironmentManager : MonoBehaviour
    {
        public ARPlaneManager planeManager;
        public ARMeshManager meshManager;

        [Tooltip("Show detected planes and the LiDAR mesh (debug). Off by default.")]
        public bool showScan;

        /// <summary>Height of the lowest horizontal-up plane seen so far, in world units.</summary>
        public float LowestFloorY { get; private set; } = float.PositiveInfinity;

        public int PlaneCount => planeManager != null ? planeManager.trackables.count : 0;
        public bool MeshingAvailable => meshManager != null && meshManager.subsystem != null;

        private float _nextScan;

        private void Update()
        {
            if (Time.time < _nextScan || planeManager == null) return;
            _nextScan = Time.time + 0.25f;

            foreach (var plane in planeManager.trackables)
            {
                if (plane.alignment == PlaneAlignment.HorizontalUp && plane.transform.position.y < LowestFloorY)
                    LowestFloorY = plane.transform.position.y;
            }

            // Only needed while the overlay is on: new planes/chunks spawn hidden.
            if (showScan) ApplyVisibility();
        }

        /// <summary>
        /// Throws away the LiDAR mesh and lets ARKit rebuild it from what the camera sees now.
        /// Use after the room changes (a door opened, a chair moved): ARKit's reconstruction is tuned for
        /// static scenes and removes old geometry slowly. Horizontal planes are kept so the creature
        /// still has floor and table under it while the mesh rebuilds.
        /// </summary>
        public void RefreshScan()
        {
            if (meshManager == null) return;
            StopCoroutine(nameof(RefreshRoutine));
            StartCoroutine(nameof(RefreshRoutine));
        }

        private System.Collections.IEnumerator RefreshRoutine()
        {
            meshManager.DestroyAllMeshes();
            meshManager.enabled = false;   // stops scene reconstruction
            yield return null;
            yield return null;
            meshManager.enabled = true;    // restarts it; chunks reappear as the camera looks around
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
                if (r.enabled != visible) r.enabled = visible;
        }
    }
}
