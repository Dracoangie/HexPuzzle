using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HexPuzzle
{
    // Keep gestures on the plot so they continue while the model is hidden.
    public class PlotClick : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public int Index { get; set; }
        public RequirementDrag Occupant { get; set; }
        public Action Select;

        public void OnBeginDrag(PointerEventData data) => Occupant?.OnBeginDrag(data);
        public void OnDrag(PointerEventData data) => Occupant?.OnDrag(data);
        public void OnEndDrag(PointerEventData data) => Occupant?.OnEndDrag(data);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && !eventData.dragging)
                Select?.Invoke();
        }
    }
}
