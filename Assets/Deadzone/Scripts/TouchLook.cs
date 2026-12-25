using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Collects drag deltas from the dedicated right-side look area.</summary>
public class TouchLook : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] private MobileInput mobileInput;
    private int activePointer = int.MinValue;
    public void Configure(MobileInput input) => mobileInput = input;
    public void OnPointerDown(PointerEventData eventData)
    {
        if (activePointer == int.MinValue) activePointer = eventData.pointerId;
    }
    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId == activePointer && mobileInput != null)
            mobileInput.AddLookDelta(eventData.delta);
    }
    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId == activePointer) activePointer = int.MinValue;
    }
    private void OnDisable() => activePointer = int.MinValue;
}