// CritterAR - drops a little pyramid of foam crates in front of the robot.
// Something to belly-bump, ground-pound, shoot and climb while there are no enemies yet.

using System.Collections.Generic;
using UnityEngine;

namespace CritterAR.Game
{
    public class ToySpawner : MonoBehaviour
    {
        public GameObject cratePrefab;
        public float crateSize = 0.45f;
        public float distanceAhead = 2.2f;
        public int maxCrates = 24;

        private readonly Queue<GameObject> _crates = new();

        public void SpawnPyramid(Transform near)
        {
            if (cratePrefab == null || near == null) return;
            Vector3 fwd = Vector3.ProjectOnPlane(near.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 basePos = near.position + fwd * distanceAhead + Vector3.up * 0.05f;
            Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);

            // 3 + 2 + 1 crates, dropped from just above so they settle onto the real surface.
            int[] rows = { 3, 2, 1 };
            for (int row = 0; row < rows.Length; row++)
            {
                for (int i = 0; i < rows[row]; i++)
                {
                    float x = (i - (rows[row] - 1) * 0.5f) * crateSize * 1.05f;
                    Vector3 p = basePos + right * x + Vector3.up * (crateSize * (row + 0.55f));
                    var crate = Instantiate(cratePrefab, p, rot);
                    _crates.Enqueue(crate);
                }
            }
            while (_crates.Count > maxCrates)
            {
                var old = _crates.Dequeue();
                if (old != null) Destroy(old);
            }
        }
    }
}
