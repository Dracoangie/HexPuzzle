using UnityEngine;

namespace HexPuzzle
{
    // All parts share the board material. Coordinates are relative to the plot surface.
    public class CityModels
    {
        private readonly Material material;
        private readonly MaterialPropertyBlock properties = new();
        private static readonly Color Cream = new Color32(255, 242, 207, 255);
        private static readonly Color Ink = new Color32(34, 53, 78, 255);
        private static readonly Color Red = new Color32(221, 65, 47, 255);
        private static readonly Color Glass = new Color32(93, 204, 229, 255);

        public CityModels(Material material) => this.material = material;

        public void Paint(Renderer renderer, Color color)
        {
            renderer.sharedMaterial = material;
            properties.SetColor("_BaseColor", color);
            properties.SetFloat("_Smoothness", 0.18f);
            renderer.SetPropertyBlock(properties);
        }

        public Transform Part(Transform parent, Color color, Vector3 position, Vector3 size,
            PrimitiveType shape = PrimitiveType.Cube)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            Paint(part.GetComponent<Renderer>(), color);
            return part.transform;
        }

        public GameObject Build(Transform tile, char type, bool fixedPlot)
        {
            if (type == CityPuzzle.Empty) return null;
            var model = new GameObject("Building");
            var root = model.transform;
            root.SetParent(tile, false);
            root.localPosition = Vector3.up * 0.23f;
            if (fixedPlot)
            {
                Part(root, Ink, Vector3.zero, new Vector3(1.34f, .035f, 1.34f), PrimitiveType.Cylinder);
                Part(root, Cream, Vector3.up * .04f, new Vector3(1.22f, .015f, 1.22f), PrimitiveType.Cylinder);
                root.localPosition += Vector3.up * .01f;
            }

            switch (type)
            {
                case 'H':
                    Part(root, Cream, new(0, .3f, 0), new(.82f, .54f, .72f));
                    Part(root, Ink, new(-.14f, .24f, -.37f), new(.2f, .39f, .04f));
                    Part(root, Glass, new(.17f, .35f, -.37f), new(.23f, .21f, .04f));
                    Part(root, Cream, new(0, .55f, 0), new(.57f, .57f, .71f)).localRotation =
                        Quaternion.Euler(0, 0, 45);
                    for (int side = -1; side <= 1; side += 2)
                        Part(root, Red, new(.23f * side, .77f, 0), new(.7f, .1f, .88f)).localRotation =
                            Quaternion.Euler(0, 0, -45 * side);
                    Part(root, Cream, new(.26f, .82f, .18f), new(.14f, .39f, .14f));
                    break;
                case 'P':
                    Tree(root, new(-.18f, 0, .12f), 1f);
                    Tree(root, new(.29f, 0, -.16f), .7f);
                    break;
                case 'S':
                    Part(root, Cream, new(0, .3f, 0), new(.96f, .53f, .72f));
                    Part(root, Ink, new(0, .28f, -.37f), new(.78f, .4f, .04f));
                    Part(root, new Color32(255, 171, 49, 255), new(0, .61f, 0), new(1.04f, .1f, .82f));
                    for (int i = -3; i <= 3; i++)
                        Part(root, i % 2 == 0 ? Cream : Red, new(i * .15f, .53f, -.46f),
                            new(.15f, .13f, .35f)).localRotation = Quaternion.Euler(-20, 0, 0);
                    break;
                case 'O':
                    Part(root, Ink, new(0, .62f, 0), new(.68f, 1.2f, .66f));
                    for (int i = 0; i < 4; i++)
                        Part(root, Glass, new(0, .29f + i * .24f, 0), new(.7f, .14f, .68f));
                    Part(root, Cream, new(0, 1.24f, 0), new(.77f, .08f, .75f));
                    break;
            }
            return model;
        }

        private void Tree(Transform root, Vector3 offset, float scale)
        {
            Part(root, new Color32(129, 72, 43, 255), offset + Vector3.up * .28f * scale,
                new Vector3(.16f, .49f, .16f) * scale);
            Part(root, new Color32(25, 148, 79, 255), offset + Vector3.up * .73f * scale,
                new Vector3(.7f, .84f, .7f) * scale, PrimitiveType.Sphere);
        }
    }
}
