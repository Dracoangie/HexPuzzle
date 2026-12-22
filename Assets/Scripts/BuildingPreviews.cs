using UnityEngine;

namespace HexPuzzle
{
    public static class BuildingPreviews
    {
        public static GameObject CreateGhost(IslandKit kit, char type, Transform parent)
        {
            var ghost = Object.Instantiate(kit.Building(type), parent, false);
            ghost.name = "Placement preview";
            foreach (var collider in ghost.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;

            var tint = new MaterialPropertyBlock();
            tint.SetFloat("_Preview", 1f);
            foreach (var part in ghost.GetComponentsInChildren<MeshRenderer>(true))
                part.SetPropertyBlock(tint);
            ghost.SetActive(false);
            return ghost;
        }

        // Share one preview strip. Refill it if the mobile graphics context is lost.
        public static void Render(CityModels models, RenderTexture strip)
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
                var model = Object.Instantiate(models.Kit.Building(CityPuzzle.Buildings[i]), studio, false).transform;
                float x = (2 * i + 1 - count) * camera.orthographicSize;
                model.localPosition = new Vector3(x, models.Kit.plot.anchor.localPosition.y, 0);
                model.localRotation = Quaternion.Euler(0, -4, 0);
            }

            camera.Render();
            camera.targetTexture = null;
            studio.gameObject.SetActive(false);
            Object.Destroy(studio.gameObject);
        }
    }
}
