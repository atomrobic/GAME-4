using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Touch steering wheel: dragging horizontally anywhere in the bottom-left touch zone turns the
/// wheel and writes -1..1 into GameInput.SetTouchSteer (the same steer value keyboard/gamepad feed).
/// Releasing the finger re-centres the wheel.</summary>
public class TouchSteer : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public RectTransform wheel;                 // visual steering wheel that rotates
    public float maxDragScreenFraction = 0.12f; // fraction of screen width for full lock
    public float maxWheelAngle = 135f;
    public float deadZone = 0.06f;

    public float Value { get; private set; }
    public bool Active { get; private set; }

    float originX;

    public void OnPointerDown(PointerEventData eventData)
    {
        Active = true;
        originX = eventData.position.x;
        Apply(eventData.position.x);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (Active) Apply(eventData.position.x);
    }

    public void OnPointerUp(PointerEventData eventData) { Release(); }

    void OnDisable() { Release(); }

    void Release()
    {
        Active = false;
        Value = 0f;
        if (GameInput.Instance != null) GameInput.Instance.SetTouchSteer(0f);
        if (wheel != null) wheel.localRotation = Quaternion.identity;
    }

    void Apply(float screenX)
    {
        float maxPx = Mathf.Max(60f, Screen.width * maxDragScreenFraction);
        float v = Mathf.Clamp((screenX - originX) / maxPx, -1f, 1f);
        if (Mathf.Abs(v) < deadZone) v = 0f;
        Value = v;
        if (GameInput.Instance != null) GameInput.Instance.SetTouchSteer(v);
        if (wheel != null) wheel.localRotation = Quaternion.Euler(0f, 0f, -v * maxWheelAngle);
    }
}
