using UnityEngine;
using UnityEngine.EventSystems;

namespace WildBond.Core
{
    /// <summary>Touch joystick: drag the knob, writes into VirtualInput.Move. Pushing to the edge means run.</summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public float radius = 55f;

        private RectTransform baseRect;

        private void Awake()
        {
            baseRect = (RectTransform)transform;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    baseRect, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                Vector2 offset = Vector2.ClampMagnitude(local, radius);
                if (knob != null) knob.anchoredPosition = offset;
                VirtualInput.Move = offset / radius;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            VirtualInput.Move = Vector2.zero;
        }
    }

    /// <summary>Touch jump button: press queues a jump for the player controller.</summary>
    public class VirtualJumpButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public void OnPointerDown(PointerEventData eventData)
        {
            VirtualInput.JumpQueued = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            VirtualInput.JumpQueued = false;
        }
    }
}
