using UnityEngine;

namespace HexPuzzle
{
    public class Harbor : MonoBehaviour
    {
        [SerializeField] private Transform gate;
        [SerializeField] private Transform boat;
        [SerializeField] private Transform sails;
        private float departure;
        private Vector3 mooring;
        private Quaternion heading;

        private void Awake()
        {
            mooring = boat.localPosition;
            heading = boat.localRotation;
            SetDeparture(0);
        }

        private void Update()
        {
            RockBoat();
        }

        public void SetDeparture(float progress)
        {
            departure = progress;
            float spread = Mathf.SmoothStep(.72f, 1.12f, progress * 4);
            sails.localScale = new Vector3(spread, 1, spread);
            RockBoat();
        }

        private void RockBoat()
        {
            float phase = Time.time * 1.65f;
            float swell = Mathf.Sin(phase);
            float drift = Mathf.Sin(phase * .63f);
            var offset = new Vector3(.035f * drift, .055f * swell, .018f * Mathf.Cos(phase));
            var rocking = Quaternion.Euler(1.6f * Mathf.Cos(phase), .9f * drift, 2.4f * Mathf.Sin(phase + .6f));
            float travel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.16f, 1, departure));
            Vector3 route = transform.InverseTransformDirection(new Vector3(-3.3f * travel, 0, -.95f * Mathf.Sqrt(travel)));
            var turn = Quaternion.Euler(0, 109 * Mathf.SmoothStep(0, 1, departure * 1.65f), 0);
            boat.SetLocalPositionAndRotation(mooring + route + offset, heading * turn * rocking);
        }

        public void Place(Vector3 position, Quaternion rotation, float gateScale)
        {
            transform.SetLocalPositionAndRotation(position, rotation);
            // Only the gate follows the length of the wall section.
            gate.localScale = new Vector3(gateScale, gate.localScale.y, gate.localScale.z);
        }
    }
}
