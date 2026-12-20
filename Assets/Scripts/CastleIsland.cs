using System.Collections.Generic;
using UnityEngine;

namespace HexPuzzle
{
    // Continue the grid behind the playable rows. The terrace has no plot inputs.
    public static class CastleIsland
    {
        public static Transform Create(CityModels models, Transform board, List<Vector3> coast, int radius, Meadow meadow, Mesh tile)
        {
            var terrace = new GameObject("Castle grounds").transform;
            terrace.SetParent(board, false);
            float back = 1.5f * radius;
            float step = Mathf.Sqrt(3);
            float front = back + 1.5f;

            void Lawn(float column, float z)
            {
                var point = new Vector3(column * step, 0, z);
                coast.Add(point);
                var lawn = new GameObject("Castle lawn", typeof(MeshFilter), typeof(MeshRenderer));
                lawn.transform.SetParent(terrace, false);
                lawn.transform.localPosition = point;
                lawn.GetComponent<MeshFilter>().sharedMesh = tile;
                models.PaintTile(lawn.GetComponent<MeshRenderer>(), new Color32(182, 199, 83, 255));
            }

            for (int i = 0; i < 4; i++) Lawn(i - 1.5f, front);
            for (int i = -1; i <= 1; i++) Lawn(i, front + 1.5f);
            Enclose(models, terrace, coast, back, meadow);
            models.AddMesh(terrace, meadow.Build(), useVertexColors: true);

            void Place(string name, float x, float z, float size, float yaw = 0)
            {
                models.Decor(terrace, name, new Vector3(x, .2f, front + z), size, yaw);
            }

            Place("building_castle_blue", 0, 1.14f, .94f, 190);
            Place("wall_straight_gate", 0, .02f, .78f, 180);
            for (int side = -1; side <= 1; side += 2)
            {
                Place("building_tower_A_blue", side * 1.5f * step, .05f, .78f, 180);
                Place("wall_straight", side * 1.56f, .02f, .78f, 180);
                Place("trees_A_medium", side * 1.85f, 1.5f, .72f, side * 35);
                Place("trees_A_medium", side * 1.38f, .84f, .46f);
                Place("trees_A_medium", side * 3f, -.32f, .36f, 60);
            }
            return terrace;
        }

        private static void Enclose(CityModels models, Transform grounds, List<Vector3> coast, float back, Meadow meadow)
        {
            var walls = new List<Matrix4x4>();
            var corners = new Vector3[6];
            for (int i = 0; i < 6; i++)
                corners[i] = Quaternion.Euler(0, i * 60, 0) * Vector3.forward;

            // Only exposed edges need walls. Offset shared corners together, even at inlets.
            Vector3 Outer(Vector3 corner)
            {
                var outward = Vector3.zero;
                foreach (var center in coast)
                    if ((corner - center).sqrMagnitude < 1.01f) outward += corner - center;
                return corner + outward.normalized * .21f;
            }

            foreach (var center in coast)
            for (int i = 0; i < 6; i++)
            {
                var a = corners[i];
                var b = corners[(i + 1) % 6];
                var neighbor = center + a + b;
                if (coast.Exists(p => (p - neighbor).sqrMagnitude < .01f)) continue;
                var start = Outer(center + a);
                var end = Outer(center + b);
                meadow.Shore(center + a, center + b, start, end);
                var point = (start + end) / 2 - Vector3.up * .17f;
                var rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, end - start));
                var scale = new Vector3((end - start).magnitude * .5f + .035f, .43f, .38f);
                // The front row starts on either a whole or a half column.
                if (i == 2 && Mathf.Abs(center.z + back) < .01f && center.x >= 0 && center.x < 1)
                {
                    var gate = models.Decor(grounds, "wall_straight_gate", point, 1, rotation.eulerAngles.y);
                    gate.localScale = new Vector3(scale.x, .58f, scale.z);
                    Harbor.Create(models, grounds, point, rotation);
                    continue;
                }
                walls.Add(Matrix4x4.TRS(point, rotation, scale));
            }
            models.Ramparts(grounds, walls);
        }
    }
}
