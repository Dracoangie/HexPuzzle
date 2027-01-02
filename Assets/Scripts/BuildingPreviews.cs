using UnityEngine;
using UnityEngine.UI;

namespace HexPuzzle
{
    public static class BuildingPreviews
    {
        public static GameObject CreateGhost(IslandKit kit, char type, Transform parent)
        {
            var ghost = Object.Instantiate(kit.Building(type), parent, false);
            ghost.name = "Placement preview";
            var mill = ghost.GetComponentInChildren<Windmill>();
            if (mill != null) mill.Speed = 0;
            foreach (var collider in ghost.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;

            var tint = new MaterialPropertyBlock();
            tint.SetFloat("_Preview", 1f);
            foreach (var part in ghost.GetComponentsInChildren<MeshRenderer>(true))
                part.SetPropertyBlock(tint);
            ghost.SetActive(false);
            return ghost;
        }

        public static RenderTexture CreateStrip(IslandKit kit)
        {
            const int iconSize = 32;
            var strip = new RenderTexture(iconSize * CityPuzzle.Buildings.Length, iconSize, 24, RenderTextureFormat.ARGB32)
            {
                name = "Building previews",
                filterMode = FilterMode.Point
            };
            Render(kit, strip);
            return strip;
        }

        public static void Show(RawImage icon, Texture strip, char type)
        {
            float width = 1f / CityPuzzle.Buildings.Length;
            icon.texture = strip;
            icon.uvRect = new Rect(CityPuzzle.Buildings.IndexOf(type) * width, 0, width, 1);
        }

        // Share one preview strip. Refill it if the mobile graphics context is lost.
        public static void Render(IslandKit kit, RenderTexture strip)
        {
            int count = CityPuzzle.Buildings.Length;
            var studio = new GameObject("Preview studio").transform;
            studio.position = Vector3.down * 100;
            var camera = new GameObject("Preview camera").AddComponent<Camera>();
            camera.enabled = false;
            camera.allowHDR = false;
            camera.transform.SetParent(studio, false);
            camera.orthographic = true;
            camera.orthographicSize = 1f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.targetTexture = strip;
            camera.aspect = count;
            camera.farClipPlane = 10;
            camera.transform.localRotation = Quaternion.Euler(27, 0, 0);
            camera.transform.localPosition = Vector3.up * .82f - camera.transform.forward * 5;

            for (int i = 0; i < count; i++)
            {
                var model = Object.Instantiate(kit.Building(CityPuzzle.Buildings[i]), studio, false).transform;
                float x = (2 * i + 1 - count) * camera.orthographicSize;
                model.localPosition = new Vector3(x, kit.plot.anchor.localPosition.y, 0);
                model.localRotation = Quaternion.Euler(0, -4, 0);
            }

            camera.Render();
            camera.targetTexture = null;
            studio.gameObject.SetActive(false);
            Object.Destroy(studio.gameObject);
        }
    }
}
