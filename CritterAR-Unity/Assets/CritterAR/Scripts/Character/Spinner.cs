// CritterAR - spins a transform around its local Y axis (hover-tug fans).
// `speedMultiplier` lets the flight motor spin the fans faster when climbing or boosting.

using UnityEngine;

namespace CritterAR.Character
{
    public class Spinner : MonoBehaviour
    {
        public float degreesPerSecond = 720f;
        public float speedMultiplier = 1f;

        private void Update() => transform.Rotate(0f, degreesPerSecond * speedMultiplier * Time.deltaTime, 0f, Space.Self);
    }
}
