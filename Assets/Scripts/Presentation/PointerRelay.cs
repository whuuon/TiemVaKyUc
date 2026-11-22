using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MemoryShop.Presentation
{
    public sealed class PointerRelay : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action<PointerEventData> click, begin, drag, end;
        public void OnPointerClick(PointerEventData e) { if (!e.dragging) click?.Invoke(e); }
        public void OnBeginDrag(PointerEventData e) => begin?.Invoke(e);
        public void OnDrag(PointerEventData e) => drag?.Invoke(e);
        public void OnEndDrag(PointerEventData e) => end?.Invoke(e);
    }
}
