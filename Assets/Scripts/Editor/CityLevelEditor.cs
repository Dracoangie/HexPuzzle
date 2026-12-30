using System;
using UnityEditor;
using UnityEngine;

namespace HexPuzzle.Editor
{
    [CustomEditor(typeof(CityLevel))]
    public class CityLevelEditor : UnityEditor.Editor
    {
        private string result;

        public override void OnInspectorGUI()
        {
            if (DrawDefaultInspector()) result = null;
            EditorGUILayout.HelpBox("H = House, P = Grove, S = Market, O = Windmill, F = Farm, C = Church, . = empty. Use each letter at most once per district.", MessageType.Info);
            if (GUILayout.Button("Check solutions"))
            {
                try
                {
                    int count = CountSolutions(new CityPuzzle((CityLevel)target));
                    result = count switch
                    {
                        0 => "This level has no solution.",
                        1 => "This level has exactly one solution.",
                        _ => "This level has multiple solutions."
                    };
                }
                catch (ArgumentException error)
                {
                    result = error.Message;
                }
                catch (TimeoutException)
                {
                    result = "Search limit reached. Uniqueness is unknown.";
                }
            }
            if (result != null) EditorGUILayout.HelpBox(result, MessageType.Info);
        }

        // Stop at the second solution and bound the work for large or sparse levels.
        public static int CountSolutions(CityPuzzle puzzle)
        {
            int remaining = 100000;
            int Search(int index)
            {
                if (--remaining < 0) throw new TimeoutException();
                if (puzzle.Complete) return 1;
                if (puzzle.IsFixed(index)) return Search(index + 1);

                int count = 0;
                foreach (char type in CityPuzzle.Buildings)
                {
                    if (!puzzle.TryPlace(index, type, out _)) continue;
                    count += Search(index + 1);
                    puzzle.TryPlace(index, CityPuzzle.Empty, out _);
                    if (count >= 2) break;
                }
                return count;
            }
            return Search(0);
        }
    }
}
