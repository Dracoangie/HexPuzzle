using UnityEngine;

namespace HexPuzzle
{
    public static class BuildingPreviews
    {
        // Render all four models once, sharing the resulting strip across the HUD.
        public static RenderTexture Create(CityModels models)
        {
            int count = CityPuzzle.Buildings.Length;
            var strip = new RenderTexture(160 * count, 160, 24, RenderTextureFormat.ARGB32)
            {
                name = "Building previews",
                antiAliasing = 4
            };
            var studio = new GameObject("Preview studio").transform;
            studio.position = Vector3.down * 100;
            var camera = new GameObject("Preview camera").AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.SetParent(studio, false);
            camera.orthographic = true;
            camera.orthographicSize = .92f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.targetTexture = strip;
            camera.aspect = count;
            camera.farClipPlane = 10;
            camera.transform.localRotation = Quaternion.Euler(27, 0, 0);
            camera.transform.localPosition = Vector3.up * .82f - camera.transform.forward * 5;

            for (int i = 0; i < count; i++)
            {
                var model = models.Build(studio, CityPuzzle.Buildings[i], false).transform;
                float x = (2 * i + 1 - count) * camera.orthographicSize;
                model.localPosition += Vector3.right * x;
                model.localRotation = Quaternion.Euler(0, -26, 0);
            }

            camera.Render();
            camera.targetTexture = null;
            studio.gameObject.SetActive(false);
            Object.Destroy(studio.gameObject);
            return strip;
        }
    }
}
