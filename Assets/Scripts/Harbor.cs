using UnityEngine;

namespace HexPuzzle
{
    public class Harbor : MonoBehaviour
    {
        [SerializeField] private Transform gate;

        public void Place(Vector3 position, Quaternion rotation, float gateScale)
        {
            transform.SetLocalPositionAndRotation(position, rotation);
            // Only the gate follows the length of the wall section.
            gate.localScale = new Vector3(gateScale, gate.localScale.y, gate.localScale.z);
        }
    }
}
