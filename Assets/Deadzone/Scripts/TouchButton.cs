using UnityEngine;
using UnityEngine.EventSystems;

public enum TouchAction { Sprint, Jump }

/// <summary>A pointer-owned UI button that never forwards its drag to the camera.</summary>
public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private MobileInput mobileInput;
    [SerializeField] private TouchAction action;
    private int activePointer = int.MinValue;
    public void Configure(MobileInput input, TouchAction buttonAction) { mobileInput = input; action = buttonAction; }
    public void OnPointerDown(PointerEventData eventData)
    {
        if (activePointer != int.MinValue) return;
        activePointer = eventData.pointerId;
        if (mobileInput == null) return;
        if (action == TouchAction.Sprint) mobileInput.SetSprint(true);
        else mobileInput.PressJump();
    }
    public void OnPointerUp(PointerEventData eventData) => Release(eventData.pointerId);
    public void OnPointerExit(PointerEventData eventData) => Release(eventData.pointerId);
    private void Release(int pointerId)
    {
        if (pointerId != activePointer) return;
        activePointer = int.MinValue;
        if (mobileInput != null && action == TouchAction.Sprint) mobileInput.SetSprint(false);
    }
    private void OnDisable() { activePointer = int.MinValue; if (mobileInput != null && action == TouchAction.Sprint) mobileInput.SetSprint(false); }
}