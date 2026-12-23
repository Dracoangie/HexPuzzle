using System.Collections;
using UnityEngine;

namespace HexPuzzle
{
    public class PlotView : MonoBehaviour
    {
        public MeshRenderer ground;
        public BuildingInput input;
        public GameObject fixedBase;
        public Transform anchor, fixedAnchor;

        // Only create a model the first time this plot needs it.
        private readonly GameObject[] instances = new GameObject[CityPuzzle.Buildings.Length];
        public GameObject Occupant { get; private set; }
        private Coroutine flash;
        private Coroutine growth;
        private Vector3 restingScale;
        private static readonly int ErrorFlash = Shader.PropertyToID("_ErrorFlash");
        private MaterialPropertyBlock effects;
        private bool highlighted;
        private BuildingLife life;
        public bool Working => life != null && life.Working;

        public void SetWorking(bool working, bool celebrate)
        {
            life?.SetWorking(working, celebrate);
        }

        private void Awake()
        {
            restingScale = anchor.localScale;
            effects = new MaterialPropertyBlock();
        }

        public void Show(CityModels models, char type, bool animate = false)
        {
            life?.StopEffects();
            life = null;
            effects.Clear();
            ClearFlash();
            if (growth != null) StopCoroutine(growth);
            anchor.localScale = restingScale;
            if (Occupant != null) Occupant.SetActive(false);
            if (type == CityPuzzle.Empty)
            {
                Occupant = null;
                return;
            }

            int index = CityPuzzle.Buildings.IndexOf(type);
            if (instances[index] == null)
            {
                var parent = fixedBase.activeSelf ? fixedAnchor : anchor;
                instances[index] = Instantiate(models.Kit.Building(type), parent, false);
                instances[index].AddComponent<BuildingLife>().Setup(type, models.Details, effects);
            }
            Occupant = instances[index];
            life = Occupant.GetComponent<BuildingLife>();
            Occupant.SetActive(true);
            life.SetWorking(false, false);
            if (animate) growth = StartCoroutine(Grow());
        }

        private IEnumerator Grow()
        {
            // The anchor sits at ground level. Ease past full size and settle back.
            const float duration = .38f;
            for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
            {
                float t = elapsed / duration - 1f;
                float scale = 1f + t * t * (2.8f * t + 1.8f);
                anchor.localScale = restingScale * Mathf.Max(.01f, scale);
                yield return null;
            }
            anchor.localScale = restingScale;
            growth = null;
        }

        public void FlashError()
        {
            ClearFlash();
            flash = StartCoroutine(Flash());
        }

        public void HighlightNeighbor(bool active)
        {
            if (Occupant == null || highlighted == active) return;
            highlighted = active;
            effects.SetFloat("_Neighbor", active ? 1f : 0f);
            foreach (var part in Occupant.GetComponentsInChildren<MeshRenderer>())
                part.SetPropertyBlock(effects);
        }

        private IEnumerator Flash()
        {
            var parts = Occupant.GetComponentsInChildren<MeshRenderer>();
            for (float t = 0; t < .7f; t += Time.unscaledDeltaTime)
            {
                float strength = 1f - Mathf.SmoothStep(0, 1, (t - .25f) / .45f);
                effects.SetFloat(ErrorFlash, strength);
                foreach (var part in parts) part.SetPropertyBlock(effects);
                yield return null;
            }
            effects.SetFloat(ErrorFlash, 0);
            foreach (var part in parts) part.SetPropertyBlock(effects);
            flash = null;
        }

        private void ClearFlash()
        {
            if (flash == null) return;
            StopCoroutine(flash);
            effects.SetFloat(ErrorFlash, 0);
            foreach (var part in Occupant.GetComponentsInChildren<MeshRenderer>())
                part.SetPropertyBlock(effects);
            flash = null;
        }
    }
}
