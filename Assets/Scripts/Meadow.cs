using System.Collections.Generic;
using UnityEngine;

namespace HexPuzzle
{
    // The bridge is separate so the outline does not cover the grass or stream.
    public class Meadow
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<int> indices = new();
        private readonly List<Color32> colors = new();
        private readonly System.Random random = new(104);
        public TrailMap Trails { get; private set; }
        public bool HasBridge => stream.Count > 0;
        private readonly List<Vector3> stream = new();
        private Meadow() { }

        public Meadow(List<Vector3> centers, CityPuzzle puzzle, bool riverside, bool roads = false)
        {
            if (riverside && centers.Count == 19) Riverside();
            if (roads && centers.Count == 19) AddRoads();
            for (int i = 0; i < centers.Count; i++)
            {
                Scatter(centers[i]);
                for (int j = 0; j < i; j++)
                    if (puzzle.Cells[i].IsNeighbor(puzzle.Cells[j]) && puzzle.DistrictAt(i) != puzzle.DistrictAt(j))
                        Fence(centers[i], centers[j]);
            }
        }

        public Mesh Build()
        {
            var mesh = new Mesh { name = "Meadow" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.SetColors(colors);
            mesh.RecalculateNormals();
            return mesh;
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        private readonly bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;

        private Color32 Paint(byte r, byte g, byte b)
        {
            Color paint = new Color32(r, g, b, 255);
            return linear ? paint.linear : paint;
        }

        private void Face(Color32 color, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int n = 0; n < 4; n++) colors.Add(color);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }

        // Full-size grass faces meet flush, without the bevel or rim of playable plots.
        public void CastleLawn(Vector3 center)
        {
            var grass = Paint(182, 199, 83);
            var top = center + Vector3.up * .2f;
            var halfWidth = Vector3.right * (Mathf.Sqrt(3) * .5f);
            var tip = Vector3.forward;
            var upper = top + tip * .5f;
            var lower = top - tip * .5f;
            Face(grass, top + tip, upper + halfWidth, lower + halfWidth, top - tip);
            Face(grass, top - tip, lower - halfWidth, upper - halfWidth, top + tip);
        }

        // Grow the shore along the same corner normals as the outer wall.
        // Adjacent segments share their endpoints, even at concave corners.
        public void Shore(Vector3 a, Vector3 b, Vector3 start, Vector3 end)
        {
            var normalA = (start - a).normalized;
            var normalB = (end - b).normalized;
            var sand = Paint(225, 194, 136);
            var shallows = Paint(112, 203, 202);
            // Vertex alpha controls how firmly the shoreline is anchored to the sand.
            var outerWater = shallows;
            outerWater.a = 0;
            var foam = Paint(190, 233, 213);
            Vector3 lastBase = default, lastSand = default, lastFoam = default, lastSea = default;
            for (int i = 0; i <= 4; i++)
            {
                float t = i * .25f;
                var p = Vector3.Lerp(a, b, t);
                var outward = Vector3.Lerp(normalA, normalB, t).normalized;
                float noise = Mathf.PerlinNoise(p.x + 10, p.z + 10);
                var land = p - Vector3.up * .14f;
                var beach = land + outward * (.34f + noise * .26f) - Vector3.up * .12f;
                var wave = beach + outward * (.04f + .07f * noise) - Vector3.up * .035f;
                var water = wave + outward * (.13f + noise * .23f) - Vector3.up * .035f;
                if (i > 0)
                {
                    Face(sand, lastBase, lastSand, beach, land);
                    Face(foam, lastSand, lastFoam, wave, beach);
                    Face(shallows, lastFoam, lastSea, water, wave);
                    colors[colors.Count - 3] = outerWater;
                    colors[colors.Count - 2] = outerWater;
                }
                if (i == 2 && noise > .52f && (p.z > 0 || Mathf.Abs(p.x) > 1.6f))
                {
                    Boulder(beach, Range(.15f, .29f));
                    Boulder(wave + (b-a) * .23f, .11f);
                }
                lastBase = land;
                lastSand = beach;
                lastFoam = wave;
                lastSea = water;
            }
        }

        private void Boulder(Vector3 center, float size, bool shrub = false)
        {
            var side = shrub ? Paint(79, 136, 50) : Paint(132, 142, 128);
            var cap = shrub ? Paint(142, 184, 61) : Paint(178, 181, 151);
            var top = center + Vector3.up * size * (shrub ? 1.15f : .72f);
            var a = Vector3.right * size;
            var rotation = Quaternion.Euler(0, 60, 0);
            for (int i = 0; i < 6; i++)
            {
                var b = rotation * a;
                Face(side, center + b, top + b * .53f, top + a * .53f, center + a);
                if (i == 0 || i == 3)
                    Face(cap, top + a * .53f, top + b * .53f, top + rotation * b * .53f, top - a * .53f);
                a = b;
            }
        }

        private void AddRoads()
        {
            Trails = new TrailMap();
            var road = new List<Vector3>();
            Curve(road, new(0, 4.66f), new(-.36f, 3.92f), new(-.82f, 3.04f),
                new(-.42f, 2.19f), new(-.86f, 1.14f), new(-.86f, -.06f),
                new(-.12f, -1.06f), new(.02f, -1.98f), new(.76f, -2.94f), new(.48f, -3.94f));
            Trails.Add(road, .19f);
            var lane = new List<Vector3>();
            Curve(lane, new(-2.62f, -1.65f), new(-1.77f, -2.33f),
                new(-.8f, -2.1f), new(.13f, -2.02f), new(.87f, -1.56f));
            Trails.Add(lane, .15f);
            Gravel(road);
            Gravel(lane);
        }

        private void Riverside()
        {
            Curve(stream, new(-3.55f, .93f), new(-2.7f, .49f), new(-1.82f, .87f),
                new(-.86f, .62f), new(.13f, .85f), new(1.04f, .54f),
                new(1.9f, .94f), new(2.82f, .78f), new(3.55f, .99f));
            Strip(stream, .41f, .214f, Paint(213, 192, 132));
            Strip(stream, .32f, .22f, Paint(83, 177, 201));
            for (int i = 3; i < stream.Count; i += 5)
            {
                var point = stream[i] + Vector3.forward * Range(-.065f, .065f);
                Block(point, Vector3.right * .052f, .012f, .225f, .229f, Paint(184, 232, 224));
            }
        }

        public static Mesh BuildBridge()
        {
            var builder = new Meadow();
            builder.Bridge();
            var mesh = builder.Build();
            mesh.name = "Footbridge";
            CityModels.SetOutlineNormals(mesh);
            return mesh;
        }

        private void Bridge()
        {
            var bridge = new Vector3(-.86f, 0, .62f);
            for (int i = -3; i <= 3; i++)
                Block(bridge + Vector3.forward * (.105f * i), Vector3.right * .25f,
                    .049f, .225f, .275f, i % 2 == 0 ? Paint(175, 111, 63) : Paint(218, 156, 93));
            for (int side = -1; side <= 1; side += 2)
            {
                var rail = bridge + Vector3.right * (.22f * side);
                Block(rail, Vector3.forward * .36f, .027f, .34f, .39f, Paint(117, 72, 43));
                for (int i = -1; i <= 1; i++)
                    Block(rail + Vector3.forward * (.31f * i), Vector3.right * .04f, .04f, .22f, .44f, Paint(133, 82, 47));
            }
        }

        private void Gravel(List<Vector3> samples)
        {
            // Sparse pairs of pebbles embedded in the worn shoulders.
            for (int i = 3; i < samples.Count - 1; i += 4)
            {
                var tangent = (samples[i + 1] - samples[i - 1]).normalized;
                var side = Vector3.Cross(tangent, Vector3.up);
                var p = samples[i] + side * (i % 8 == 3 ? -.12f : .11f);
                if (Near(stream, p, .4f)) continue;
                Block(p, tangent * .038f, .021f, .185f, .213f, Paint(175, 125, 73));
                Block(p + tangent * .07f + side * .04f, tangent * .021f, .015f,
                    .185f, .218f, Paint(236, 199, 144));
            }
        }

        // Catmull-Rom interpolation keeps each path on its chosen waypoints.
        private static void Curve(List<Vector3> samples, params Vector2[] points)
        {
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 a = points[Mathf.Max(0, i - 1)], b = points[i], c = points[i + 1];
                var d = points[Mathf.Min(points.Length - 1, i + 2)];
                for (int k = 0; k < 10; k++)
                {
                    float t = k / 10f;
                    Vector2 p = b + .5f * t * (c - a + t * (2*a - 5*b + 4*c - d + t * (3*(b-c) + d-a)));
                    samples.Add(new Vector3(p.x, 0, p.y));
                }
            }
            var last = points[points.Length - 1];
            samples.Add(new Vector3(last.x, 0, last.y));
        }

        private void Strip(List<Vector3> line, float width, float height, Color32 color)
        {
            Vector3 left = default, right = default;
            for (int i = 0; i < line.Count; i++)
            {
                var tangent = line[Mathf.Min(i+1, line.Count-1)] - line[Mathf.Max(i-1, 0)];
                var across = Vector3.Cross(Vector3.up, tangent.normalized) * (width * .5f);
                var center = line[i] + Vector3.up * height;
                if (i > 0) Face(color, left, center - across, center + across, right);
                left = center - across;
                right = center + across;
            }
        }

        private static bool Near(List<Vector3> line, Vector3 p, float radius)
        {
            foreach (var sample in line)
                if ((sample - p).sqrMagnitude < radius * radius) return true;
            return false;
        }

        private readonly HashSet<Vector3Int> posts = new();

        private void Fence(Vector3 a, Vector3 b)
        {
            var along = Vector3.Cross(Vector3.up, (b - a).normalized);
            var middle = (a + b) * .5f;
            void Post(Vector3 p)
            {
                if (!posts.Add(Vector3Int.RoundToInt(p * 100))) return;
                float height = Range(.43f, .47f);
                Block(p, along * .043f, .043f, .15f, height, Paint(120, 71, 41));
                Block(p, along * .044f, .044f, height, height + .014f, Paint(224, 161, 91));
            }

            // Trim each span to leave openings at the stream and paths.
            int first = -1;
            for (int i = 0; i <= 21; i++)
            {
                var p = middle + along * (i * .05f - .5f);
                if (i <= 20 && !Near(stream, p, .27f) && !(Trails?.Contains(p, .055f) ?? false))
                {
                    if (first < 0) first = i;
                    continue;
                }
                if (first < 0) continue;
                float length = (i - 1 - first) * .05f;
                var start = middle + along * (first * .05f - .5f);
                first = -1;
                if (length < .25f) continue;
                Post(start);
                Post(start + along * length);
                if (length > .65f) Post(start + along * (length * .5f));
                var rail = along * (length * .5f);
                Block(start + rail, rail, .024f, .256f, .30f, Paint(150, 88, 46));
                Block(start + rail, rail, .028f, .354f, .405f, Paint(192, 119, 62));
            }
        }

        private void Scatter(Vector3 center)
        {
            for (int i = 0; i < 10; i++)
            {
                var direction = Quaternion.Euler(0, Range(0, 360), 0) * Vector3.forward;
                var p = center + direction * Range(.58f, .74f);
                if (Near(stream, p, .26f) || (Trails?.Contains(p, .045f) ?? false)) continue;
                if (i < 2)
                {
                    bool shrub = i == 0 && !(Trails?.Contains(p, .16f) ?? false);
                    var root = p + Vector3.up * .2f;
                    Boulder(root, shrub ? .13f : .074f, shrub);
                    Boulder(root + Vector3.Cross(direction, Vector3.up) * .13f, shrub ? .085f : .04f, shrub);
                }
                else
                {
                    for (int j = -1; j <= 1; j++)
                    {
                        var basePoint = p + Vector3.up * .201f + Vector3.right * (.025f * j);
                        var tip = basePoint + new Vector3(.045f*j, Range(.055f, .135f), .02f);
                        Face(Paint(100, 146, 51), basePoint - Vector3.right * .021f, tip,
                            tip + Vector3.right * .006f, basePoint + Vector3.right * .021f);
                    }
                    if (i == 3 || i == 6)
                        Block(p, direction * .039f, .036f, .27f, .316f, i == 3 ? Paint(255, 249, 218) : Paint(255, 173, 47));
                }
            }
        }

        private void Block(Vector3 p, Vector3 x, float depth, float low, float high, Color32 color)
        {
            var z = Vector3.Cross(x.normalized, Vector3.up) * depth;
            var a = p + Vector3.up * low;
            var b = p + Vector3.up * high;
            Face(color, b-x-z, b-x+z, b+x+z, b+x-z);
            Face(color, a-x-z, b-x-z, b+x-z, a+x-z);
            Face(color, a+x+z, b+x+z, b-x+z, a-x+z);
            Face(color, a-x+z, b-x+z, b-x-z, a-x-z);
            Face(color, a+x-z, b+x-z, b+x+z, a+x+z);
        }
    }
}
