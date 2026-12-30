using UnityEngine;

namespace HexPuzzle
{
    // Only placed buildings get this component. The tray and drag ghosts stay independent.
    public class BuildingLife : MonoBehaviour
    {
        public bool Working { get; private set; }
        private char type;
        private float phase, age, strength, nextDetailFrame;
        private Windmill mill;
        private MeshRenderer model;
        private MaterialPropertyBlock properties;
        private BuildingDetails details;
        private Vector4 lastMotion;
        private const float PulseDuration = .52f;

        public void Setup(char building, Material material, MaterialPropertyBlock effects)
        {
            type = building;
            properties = effects;
            model = GetComponentInChildren<MeshRenderer>();
            mill = GetComponentInChildren<Windmill>();
            phase = Mathf.Repeat(transform.position.x * 2.71f + transform.position.z * 1.23f, 19);
            details = new BuildingDetails(transform, material, phase);
        }

        public void StopEffects()
        {
            Working = false;
            lastMotion = Vector4.zero;
            strength = 0;
            age = 0;
            enabled = false;
            transform.localScale = Vector3.one;
            details.Clear();
        }

        public void SetWorking(bool working, bool celebrate)
        {
            if (celebrate && working == Working) return;
            Working = working;
            age = working && celebrate ? 0 : 3;
            if (!celebrate) strength = working ? 1 : 0;
            enabled = working || strength > 0;
            nextDetailFrame = 0;
            Draw();
        }

        private void Update()
        {
            age += Time.deltaTime;
            float duration = type == 'O' ? 1.15f : type == 'F' ? .85f : .45f;
            strength = Mathf.MoveTowards(strength, Working ? 1 : 0, Time.deltaTime / duration);
            Draw();
            if (!Working && strength == 0) enabled = false;
        }

        private void Draw()
        {
            float amount = Mathf.SmoothStep(0, 1, strength);
            float t = Mathf.Clamp01(age / PulseDuration);
            float hop = t < 1 ? Mathf.Sin(t * Mathf.PI) : 0;
            if (age <= PulseDuration + Time.deltaTime || !Working)
                transform.localScale = Vector3.one * (1 + .055f * hop);
            if (mill != null) mill.Speed = amount;

            int motion = type switch { 'P' => 1, 'S' => 2, 'F' => 3, _ => 0 };
            var state = new Vector4(motion, amount, phase, hop);
            if (motion != 0 && state != lastMotion)
            {
                lastMotion = state;
                properties.SetVector("_Life", state);
                model.SetPropertyBlock(properties);
            }
            // After the pulse, small decorative particles can run at a lower frame rate.
            if (t < 1 || !Working || Time.time >= nextDetailFrame)
            {
                details.Draw(type, amount, age, t);
                nextDetailFrame = t < 1 ? 0 : Time.time + 1f / 30;
            }
            if (type == 'F' && strength == 1 && t == 1) enabled = false; // Wind continues in the shader.
        }

        private void OnDestroy() => details?.Dispose();
    }
}
