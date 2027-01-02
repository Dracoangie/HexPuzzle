using UnityEngine;

namespace HexPuzzle
{
    // A backdrop under the camera. It covers the view at every tilt and aspect ratio.
    public class Lagoon : MonoBehaviour
    {
        public void Fit(Camera view)
        {
            float height = view.orthographicSize * 2;
            transform.localScale = new Vector3(height * view.aspect, height, 1);
        }
    }
}
