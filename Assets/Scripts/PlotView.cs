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

        public void Show(IslandKit kit, char type)
        {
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
                instances[index] = Instantiate(kit.Building(type), parent, false);
            }
            Occupant = instances[index];
            Occupant.SetActive(true);
        }
    }
}
