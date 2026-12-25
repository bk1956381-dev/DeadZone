using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Small pointer-driven joystick. Only its own pointer can control it.</summary>
public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] private RectTransform knob;
    [SerializeField, Range(0.1f, 1f)] private float deadZone = 0.12f;
    private int activePointer = int.MinValue;
    private RectTransform rectTransform;
    public Vector2 Value { get; private set; }

    private void Awake() => rectTransform = (RectTransform)transform;
    public void Configure(RectTransform visualKnob) { knob = visualKnob; rectTransform = (RectTransform)transform; }
    public void OnPointerDown(PointerEventData eventData)
    {
        if (activePointer != int.MinValue) return;
        activePointer = eventData.pointerId;
        OnDrag(eventData);
    }
    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointer || rectTransform == null) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position, eventData.pressEventCamera, out var local))
        {
            var radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * 0.5f;
            Value = Vector2.ClampMagnitude(local / Mathf.Max(1f, radius), 1f);
            if (Value.magnitude < deadZone) Value = Vector2.zero;
            if (knob != null) knob.anchoredPosition = Value * radius * 0.65f;
        }
    }
    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId == activePointer) ResetJoystick();
    }
    public void ResetJoystick()
    {
        activePointer = int.MinValue;
        Value = Vector2.zero;
        if (knob != null) knob.anchoredPosition = Vector2.zero;
    }
    private void OnDisable() => ResetJoystick();
}