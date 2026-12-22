using UnityEngine;

namespace HexPuzzle
{
    public class Harbor : MonoBehaviour
    {
        [SerializeField] private Transform gate;
        [SerializeField] private Transform boat;
        private Vector3 mooring;
        private Quaternion heading;

        private void Awake()
        {
            mooring = boat.localPosition;
            heading = boat.localRotation;
        }

        private void Update()
        {
            float phase = Time.time * 1.65f;
            float swell = Mathf.Sin(phase);
            float drift = Mathf.Sin(phase * .63f);
            var offset = new Vector3(.035f * drift, .055f * swell, .018f * Mathf.Cos(phase));
            var rocking = Quaternion.Euler(1.6f * Mathf.Cos(phase), .9f * drift, 2.4f * Mathf.Sin(phase + .6f));
            boat.SetLocalPositionAndRotation(mooring + offset, heading * rocking);
        }

        public void Place(Vector3 position, Quaternion rotation, float gateScale)
        {
            transform.SetLocalPositionAndRotation(position, rotation);
            // Only the gate follows the length of the wall section.
            gate.localScale = new Vector3(gateScale, gate.localScale.y, gate.localScale.z);
        }
    }
}
