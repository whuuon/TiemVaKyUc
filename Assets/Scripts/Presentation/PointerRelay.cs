using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MemoryShop.Presentation
{
    public sealed class PointerRelay : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler,
        IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action<PointerEventData> click, begin, drag, end, down, up, enter, exit;
        public void OnPointerClick(PointerEventData e) { if (!e.dragging) click?.Invoke(e); }
        public void OnPointerDown(PointerEventData e) => down?.Invoke(e);
        public void OnPointerUp(PointerEventData e) => up?.Invoke(e);
        public void OnPointerEnter(PointerEventData e) => enter?.Invoke(e);
        public void OnPointerExit(PointerEventData e) => exit?.Invoke(e);
        public void OnBeginDrag(PointerEventData e) => begin?.Invoke(e);
        public void OnDrag(PointerEventData e) => drag?.Invoke(e);
        public void OnEndDrag(PointerEventData e) => end?.Invoke(e);
    }
}
