// CritterAR - turns an AR plane's boundary into a mesh + collider.
//
// Replaces AR Foundation's ARPlaneMeshVisualizer, which switches the plane's renderer on and off by
// itself whenever tracking changes. That fought with the Scan toggle and caused the flickering
// overlay. Here, visibility is controlled only by EnvironmentManager; this component only keeps the
// mesh and the physics collider in sync with the plane's shape.

using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace CritterAR.AR
{
    [RequireComponent(typeof(ARPlane), typeof(MeshFilter), typeof(MeshCollider))]
    public class PlaneMeshCollider : MonoBehaviour
    {
        private ARPlane _plane;
        private MeshFilter _filter;
        private MeshCollider _collider;
        private Mesh _mesh;

        private void Awake()
        {
            _plane = GetComponent<ARPlane>();
            _filter = GetComponent<MeshFilter>();
            _collider = GetComponent<MeshCollider>();
            _mesh = new Mesh { name = "AR Plane Mesh" };
            _filter.sharedMesh = _mesh;
        }

        private void OnEnable() => _plane.boundaryChanged += OnBoundaryChanged;
        private void OnDisable() => _plane.boundaryChanged -= OnBoundaryChanged;

        private void OnBoundaryChanged(ARPlaneBoundaryChangedEventArgs args)
        {
            // Mesh in the plane's local space, built from its boundary polygon.
            if (!ARPlaneMeshGenerator.TryGenerateMesh(_mesh, _plane.boundary))
                return;
            _collider.sharedMesh = null;   // force PhysX to rebuild the collider
            _collider.sharedMesh = _mesh;
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
