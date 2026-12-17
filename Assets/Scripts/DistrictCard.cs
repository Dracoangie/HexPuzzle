using UnityEngine;
using UnityEngine.UI;
using static HexPuzzle.HudWidgets;

namespace HexPuzzle
{
    public class DistrictCard
    {
        private readonly District area;
        private readonly Image panel;
        private readonly Text count;
        private readonly GameObject[] checks;
        private readonly RequirementDrag[] slots;
        public RectTransform Root => panel.rectTransform;

        public DistrictCard(Transform parent, District district, RenderTexture previews, HexBoardView board)
        {
            area = district;
            panel = Panel(parent, Slate, 0, 0, 1, 1);
            panel.name = area.name;
            Panel(Root, area.color, 0, 0, .026f, 1);
            Label(Root, area.name, Paper, .07f, .65f, .69f, .29f, 19, TextAnchor.MiddleLeft);
            count = Label(Root, "", Mint, .77f, .65f, .19f, .29f, 16);

            checks = new GameObject[area.needs.Length];
            slots = new RequirementDrag[checks.Length];
            float width = .91f / Mathf.Max(4, checks.Length);
            for (int i = 0; i < checks.Length; i++)
            {
                var slot = Panel(Root, Paper, .06f + i * width, .08f, width * .91f, .52f);
                slots[i] = slot.gameObject.AddComponent<RequirementDrag>();
                slots[i].Board = board;
                slots[i].Area = area;
                slots[i].Building = area.needs[i];
                var model = Model(slot.transform, previews, area.needs[i]);
                var badge = Panel(model.transform, Mint, .68f, 0, .36f, .36f);
                Panel(badge.transform, Ink, .15f, .36f, .34f, .13f).transform.localRotation = Quaternion.Euler(0, 0, -45);
                Panel(badge.transform, Ink, .32f, .46f, .57f, .13f).transform.localRotation = Quaternion.Euler(0, 0, 45);
                checks[i] = badge.gameObject;
            }
        }

        public void Refresh(CityPuzzle puzzle, District selected)
        {
            panel.color = area == selected ? Color.Lerp(Slate, area.color, .38f) : Slate;
            int built = 0;
            for (int i = 0; i < checks.Length; i++)
            {
                // Keep duplicate icons tied to the exact plot they built.
                var slot = slots[i];
                if (slot.PlotIndex >= 0 && puzzle.At(slot.PlotIndex) != slot.Building)
                    slot.PlotIndex = -1;
                bool done = slot.PlotIndex >= 0;
                slots[i].enabled = !done;
                slots[i].GetComponent<Image>().color = done ? Color.Lerp(Slate, Mint, .3f) : Paper;
                checks[i].SetActive(done);
                if (done) built++;
            }
            count.text = $"{built} / {checks.Length}";
        }

        public void BindClues(CityPuzzle puzzle)
        {
            for (int i = 0; i < puzzle.Cells.Length; i++)
            {
                if (!puzzle.IsFixed(i) || puzzle.DistrictAt(i) != area) continue;
                var slot = System.Array.Find(slots, s => s.PlotIndex < 0 && s.Building == puzzle.At(i));
                slot.PlotIndex = i;
            }
        }
    }
}
