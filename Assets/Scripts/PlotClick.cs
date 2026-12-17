using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HexPuzzle
{
    // Clicks on a building's child colliders bubble up to its plot.
    public class PlotClick : MonoBehaviour, IPointerClickHandler
    {
        public int Index { get; set; }
        public Action Select;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                Select?.Invoke();
        }
    }
}
