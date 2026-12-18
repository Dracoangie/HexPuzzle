using UnityEngine;

namespace HexPuzzle
{
    // A single backdrop follows the orthographic camera at every tilt and aspect ratio.
    public class Lagoon : MonoBehaviour
    {
        private Material water;
        private Transform surface;

        public void Fit(Camera view)
        {
            if (surface == null)
            {
                water = new Material(Resources.Load<Shader>("Lagoon"));
                surface = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
                surface.name = "Lagoon";
                surface.GetComponent<Collider>().enabled = false;
                var renderer = surface.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.sharedMaterial = water;
                surface.SetParent(view.transform, false);
                surface.localPosition = Vector3.forward * (view.farClipPlane * .9f);
            }
            float height = view.orthographicSize * 2;
            surface.localScale = new Vector3(height * view.aspect, height, 1);
        }

        private void OnDestroy() => Destroy(water);
    }
}
