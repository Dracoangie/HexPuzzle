using UnityEngine;
using UnityEngine.EventSystems;

namespace HexPuzzle
{
    // One source per requirement, including duplicate buildings in a district.
    public class RequirementDrag : MonoBehaviour, IBeginDragHandler, IDragHandler,
        IEndDragHandler, IPointerClickHandler
    {
        public HexBoardView Board { private get; set; }
        public District Area { get; set; }
        public char Building { get; set; }
        public int PlotIndex { get; set; } = -1;

        public bool IsReturnTarget(GameObject hit)
        {
            return PlotIndex >= 0 && hit != null && hit.transform.IsChildOf(transform.parent);
        }

        public void OnBeginDrag(PointerEventData data)
        {
            data.eligibleForClick = false;
            if (data.button == PointerEventData.InputButton.Left)
                Board.BeginDrag(this, data);
        }

        public void OnDrag(PointerEventData data) => Board.PreviewDrag(this, data);

        public void OnEndDrag(PointerEventData data) => Board.EndDrag(this, data);

        public void OnPointerClick(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left && !data.dragging)
                Board.UseRequirement(this);
        }
    }
}
