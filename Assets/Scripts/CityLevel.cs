using System;
using UnityEngine;

namespace HexPuzzle
{
    [CreateAssetMenu(menuName = "Hex Puzzle/City Level")]
    public class CityLevel : ScriptableObject
    {
        public string title;
        [Tooltip("Add the stream and footbridge designed for the 19-plot island.")]
        public bool riverside;
        public bool roads;
        [Tooltip("One row per line, top to bottom. Use 1-9 then A-Z for districts in list order.")]
        public string[] map;
        [Tooltip("Use . for empty, H for House, P for Grove, S for Market and O for Windmill.")]
        public string[] clues;
        public District[] districts;
    }

    [Serializable]
    public class District
    {
        public string name;
        public Color color = Color.white;
        [Tooltip("One unique letter per plot. HPS requires a house, a grove and a market.")]
        public string needs;
    }
}
