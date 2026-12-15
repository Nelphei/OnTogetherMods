using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PassNotes
{
    // Lets a part of the notes box move the box. It takes the drag events and nothing else: an
    // EventTrigger there would also take the clicks and the mouse wheel meant for what's on it.
    // A drag that starts on a child without a drag of its own (a tab, the hide button) comes here
    // too, and Unity then drops that child's click, so a press that doesn't move stays a click.
    internal sealed class BoxGrip : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal Action Begin;
        internal Action Move;
        internal Action End;

        public void OnBeginDrag(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left)
            {
                Begin?.Invoke();
            }
        }

        public void OnDrag(PointerEventData data)
        {
            Move?.Invoke();
        }

        public void OnEndDrag(PointerEventData data)
        {
            End?.Invoke();
        }
    }
}
