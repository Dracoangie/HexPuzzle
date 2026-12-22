using System.Collections.Generic;
using UnityEngine;

namespace HexPuzzle
{
    // Continue the grid behind the playable rows. The terrace has no plot inputs.
    public static class CastleIsland
    {
        public static Transform Create(CityModels models, Transform board, List<Vector3> coast, int radius, Meadow meadow)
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
                lawn.GetComponent<MeshFilter>().sharedMesh = models.Kit.plot.GetComponent<MeshFilter>().sharedMesh;
                models.PaintTile(lawn.GetComponent<MeshRenderer>(), new Color32(182, 199, 83, 255));
            }

            // Continue the alternating half-column offset of the playable rows.
            int width = 4 + radius % 2;
            for (int i = 0; i < width; i++) Lawn(i - (width - 1) * .5f, front);
            for (int i = 0; i < width - 1; i++) Lawn(i - (width - 2) * .5f, front + 1.5f);
            Enclose(models, terrace, coast, back, meadow);
            models.AddMeadow(terrace, meadow);
            var castle = Object.Instantiate(models.Kit.castle, terrace, false);
            castle.transform.localPosition = Vector3.forward * front;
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
                    var harbor = Object.Instantiate(models.Kit.harbor, grounds, false);
                    harbor.Place(point, rotation, scale.x);
                    continue;
                }
                walls.Add(Matrix4x4.TRS(point, rotation, scale));
            }
            models.Ramparts(grounds, walls);
        }
    }
}
