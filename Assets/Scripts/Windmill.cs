using UnityEngine;

namespace HexPuzzle
{
    public class Windmill : MonoBehaviour
    {
        [SerializeField] private Transform fan;
        [SerializeField] private float degreesPerSecond = -20f;
        public float Speed { get; set; } = 1f;

        private void Update()
        {
            if (fan != null && Speed > 0) fan.Rotate(0, 0, degreesPerSecond * Speed * Time.deltaTime);
        }
    }
}
