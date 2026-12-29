using UnityEngine;
using static UnityEngine.Mathf;

namespace HexPuzzle
{
    internal sealed class VictoryShow : DetailMesh
    {
        public const float Duration = 4.8f;
        private readonly Harbor harbor;
        private readonly CityModels models;
        private readonly PlotView[] plots;
        private readonly float gate;
        private static readonly Color Coral = new(1, .14f, .16f);
        private static readonly Color Mint = new(.16f, 1, .75f);

        public VictoryShow(Transform grounds, CityModels models, PlotView[] plots)
            : base(grounds, models.Details)
        {
            this.models = models;
            this.plots = plots;
            harbor = grounds.GetComponentInChildren<Harbor>();
            gate = plots[0].transform.localPosition.z + 1.5f;
        }

        public void Draw(float time, CityPuzzle puzzle, Camera camera)
        {
            Begin();
            harbor.SetDeparture(InverseLerp(.45f, 4.1f, time));
            if (time < 2.4f) Wave(time, puzzle);
            Flag(-2.6f, time);
            Flag(2.6f, time);
            Firework(-3.55f, 3.4f, time - .85f, Coral, camera.transform.up);
            Firework(3.55f, 3.65f, time - 1.38f, Mint, camera.transform.up);
            Firework(-2.35f, 4.15f, time - 2.35f, Gold, camera.transform.up);
            Firework(2.5f, 3.35f, time - 2.8f, Coral, camera.transform.up);
            Flock(time, camera.transform.up);
            End();
        }

        private void Wave(float time, CityPuzzle puzzle)
        {
            float front = Lerp(-gate - 1, gate + 1, time / 2.35f);
            for (int i = 0; i < plots.Length; i++)
            {
                var p = plots[i].transform.localPosition;
                float glow = SmoothStep(1, 0, Abs(front - p.z) / 1.65f);
                var color = Color.Lerp(puzzle.DistrictAt(i).color, Light, glow * .85f);
                models.PaintTile(plots[i].ground, color);
                if (glow > 0) Spark(p + new Vector3(.45f, .48f + glow * .3f, -.34f), .095f * glow);
            }
        }

        private void Flag(float x, float time)
        {
            float raised = SmoothStep(0, 1, InverseLerp(.36f, 1.2f, time));
            raised *= SmoothStep(0, 1, (Duration - time) / .42f);
            if (raised == 0) return;
            Vector3 basePoint = new(x, 1.88f, gate + .05f);
            var pole = Up * (.88f * raised);
            Patch(basePoint + pole * .5f, Right * .027f, pole * .5f, new Color(.26f,.11f,.05f));
            var top = basePoint + pole;
            Spark(top, .06f * raised);
            var previous = top;
            for (int i = 1; i <= 8; i++)
            {
                float t = i / 8f;
                float phase = time * 6 - t * 5 + x;
                var edge = top + raised * t * new Vector3(.84f, .09f * Sin(phase), .14f * Cos(phase));
                var hem = Up * (.39f * raised);
                Quad(previous, edge, edge - hem, previous - hem, i == 7 ? Light : Coral);
                previous = edge;
            }
        }

        private void Firework(float x, float height, float age, Color color, Vector3 up)
        {
            if (age < 0 || age >= 1.35f) return;
            Vector3 center = new(x, height, gate);
            if (age < .32f)
            {
                Spark(center - up * (1 - age / .32f) * 1.7f, .09f);
                return;
            }
            float t = (age - .32f) / 1.03f;
            float radius = 1 - (1 - t) * (1 - t);
            Spark(center, .16f * Max(0, 1 - 4 * t));
            for (int i = 0; i < 16; i++)
            {
                float angle = i * PI / 8 + x;
                Vector3 ray = Right * Cos(angle) + up * Sin(angle);
                float reach = i % 2 == 0 ? 1.04f : .68f;
                Vector3 p = center + ray * (reach * radius) - up * (.52f * t * t);
                float size = .076f * (1 - t * t);
                Patch(p, Right * size, up * size, i % 3 == 0 ? Light : color);
                Vector3 across = up * Cos(angle) - Right * Sin(angle);
                Patch(p - ray * .13f, ray * size * 1.5f, across * size * .35f, Gold);
            }
        }

        private void Flock(float time, Vector3 up)
        {
            for (int i = -3; i <= 3; i++)
            {
                float t = InverseLerp(1.05f, 4.36f, time - .1f * Abs(i));
                if (t <= 0 || t >= 1) continue;
                var p = new Vector3(Lerp(-5, 5, t), 4, gate);
                p += up * (.27f * i + .86f * Sin(PI * t));
                float size = .21f * Clamp01(Min(t, 1 - t) * 8);
                var wing = up * (.4f + .7f * Sin(time * 13 + i)) * size;
                for (int side = -1; side <= 1; side += 2)
                    Quad(p, p + wing + Right * (side * size), p + Right * (side * size * .35f),
                        p - up * size * .36f, Color.white);
            }
        }

        public void Finish(CityPuzzle puzzle)
        {
            Clear();
            for (int i = 0; i < plots.Length; i++)
                models.PaintTile(plots[i].ground, puzzle.DistrictAt(i).color);
            harbor.SetDeparture(1);
        }

        public void Reset() => harbor.SetDeparture(0);
    }
}
