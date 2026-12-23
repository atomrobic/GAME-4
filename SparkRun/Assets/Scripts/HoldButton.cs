using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Press-and-hold button (used by the on-screen BOOST pedal): reports hold start and end through
/// a plain callback wired at runtime, so no inspector events are needed.</summary>
public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public System.Action<bool> onHold;
    bool held;

    public bool Held => held;

    public void OnPointerDown(PointerEventData eventData)
    {
        held = true;
        onHold?.Invoke(true);
    }

    public void OnPointerUp(PointerEventData eventData) { Release(); }
    public void OnPointerExit(PointerEventData eventData) { Release(); }

    void OnDisable() { Release(); }

    void Release()
    {
        if (!held) return;
        held = false;
        onHold?.Invoke(false);
    }
}
