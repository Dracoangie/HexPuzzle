using UnityEngine;
using UnityEngine.EventSystems;

namespace HexPuzzle
{
    // Dense phone screens need a longer drag before a tap stops counting as a tap.
    [RequireComponent(typeof(EventSystem))]
    public class TouchThreshold : MonoBehaviour
    {
        private void Awake()
        {
            if (Application.isMobilePlatform && Screen.dpi > 0)
                GetComponent<EventSystem>().pixelDragThreshold = Mathf.Clamp(Mathf.RoundToInt(Screen.dpi / 20), 6, 40);
        }
    }
}
