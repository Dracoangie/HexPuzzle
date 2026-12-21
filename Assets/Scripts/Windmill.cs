using UnityEngine;

namespace HexPuzzle
{
    public class Windmill : MonoBehaviour
    {
        [SerializeField] private Transform fan;
        [SerializeField] private float degreesPerSecond = -20f;

        private void Update()
        {
            if (fan != null) fan.Rotate(0, 0, degreesPerSecond * Time.deltaTime);
        }
    }
}
