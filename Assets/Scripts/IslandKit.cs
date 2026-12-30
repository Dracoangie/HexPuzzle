using UnityEngine;

namespace HexPuzzle
{
    [CreateAssetMenu(menuName = "Hex Puzzle/Island Kit")]
    public class IslandKit : ScriptableObject
    {
        public PlotView plot;
        public GameObject house, grove, market, windmill, farm, church;
        public GameObject castle;
        public Harbor harbor;
        public Mesh wall;
        public Material scenery, outline;

        public GameObject Building(char type) => type switch
        {
            'H' => house,
            'P' => grove,
            'S' => market,
            'O' => windmill,
            'F' => farm,
            'C' => church,
            _ => throw new System.ArgumentOutOfRangeException(nameof(type))
        };
    }
}
