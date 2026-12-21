using System.Collections.Generic;
using UnityEngine;

namespace HexPuzzle
{
    // One distance field for the 19-plot island. The midpoint marks the dirt edge.
    public sealed class TrailMap
    {
        private const int Size = 512;
        public const float WorldSize = 10f;
        private const float Scale = Size / WorldSize;
        private const float Margin = .2f;
        private readonly byte[] field = new byte[Size * Size];

        private static Vector2 Pixel(Vector3 point) =>
            new Vector2(point.x, point.z) * Scale + Vector2.one * (Size * .5f - .5f);

        public void Add(List<Vector3> samples, float radius)
        {
            // Stamp short segments and merge junctions using the nearest trail.
            float reach = (radius * 1.25f + Margin) * Scale;
            for (int i = 1; i < samples.Count; i++)
            {
                Vector2 a = Pixel(samples[i-1]), b = Pixel(samples[i]);
                var delta = b - a;
                float inverse = 1f / Mathf.Max(.0001f, delta.sqrMagnitude);
                float startWidth = radius * (1f + .16f * Mathf.Sin((i - 1) * .36f));
                float endWidth = radius * (1f + .16f * Mathf.Sin(i * .36f));
                var min = Vector2.Min(a, b) - Vector2.one * reach;
                var max = Vector2.Max(a, b) + Vector2.one * reach;
                for (int y = Mathf.Max(0, (int)min.y); y <= Mathf.Min(Size-1, max.y); y++)
                for (int x = Mathf.Max(0, (int)min.x); x <= Mathf.Min(Size-1, max.x); x++)
                {
                    var offset = new Vector2(x, y) - a;
                    float t = Mathf.Clamp01(Vector2.Dot(offset, delta) * inverse);
                    float distance = (offset - delta * t).magnitude / Scale;
                    float width = Mathf.Lerp(startWidth, endWidth, t);
                    int value = Mathf.RoundToInt(128 + (width - distance) * 127 / Margin);
                    int index = y * Size + x;
                    if (value > field[index]) field[index] = (byte)Mathf.Min(value, 255);
                }
            }
        }

        public bool Contains(Vector3 point, float clearance)
        {
            var p = Vector2Int.RoundToInt(Pixel(point));
            if (p.x < 0 || p.y < 0 || p.x >= Size || p.y >= Size) return false;
            return field[p.y * Size + p.x] >= 128 - clearance * 127 / Margin;
        }

        public Texture2D Bake()
        {
            // Small irregularities soften the verge without per-frame noise calculations.
            var texture = new Texture2D(Size, Size, TextureFormat.R8, true, true)
            {
                name = "Dirt trails", wrapMode = TextureWrapMode.Clamp
            };
            var pixels = texture.GetPixelData<byte>(0);
            for (int i = 0; i < field.Length; i++)
            {
                pixels[i] = field[i];
                if (field[i] == 0) continue;
                int x = i % Size, y = i / Size;
                float wear = 54 * (Mathf.PerlinNoise(x * .19f, y * .19f) - .5f)
                           + 36 * (Mathf.PerlinNoise(x * .65f, y * .65f) - .5f);
                pixels[i] = (byte)Mathf.Clamp(Mathf.RoundToInt(field[i] + wear), 0, 255);
            }
            texture.Apply(true, true);
            return texture;
        }
    }
}
