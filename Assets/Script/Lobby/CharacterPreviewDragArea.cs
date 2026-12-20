using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace OUTBREAK.Lobby
{
    public class CharacterPreviewDragArea : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private Action<float> _onRotateDelta;
        private Action<bool> _onDragStateChanged;

        public void BindCallbacks(Action<float> onRotateDelta, Action<bool> onDragStateChanged)
        {
            _onRotateDelta = onRotateDelta;
            _onDragStateChanged = onDragStateChanged;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _onDragStateChanged?.Invoke(true);
        }

        public void OnDrag(PointerEventData eventData)
        {
            _onRotateDelta?.Invoke(eventData.delta.x);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _onDragStateChanged?.Invoke(false);
        }
    }
}
