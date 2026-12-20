using UnityEngine;

namespace HexPuzzle
{
    public class Windmill : MonoBehaviour
    {
        private Transform fan;

        private void Awake()
        {
            foreach (var part in GetComponentsInChildren<Transform>())
            {
                if (!part.name.Contains("fan")) continue;
                fan = part;
                fan.Rotate(0, 0, 35);
                break;
            }
        }

        private void Update()
        {
            if (fan != null) fan.Rotate(0, 0, -20f * Time.deltaTime);
        }
    }
}
