using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Input action router for Truck Rush. The only class that touches Input System actions.
/// Keyboard / gamepad come through the "Move", "Boost", "Horn", "Submit", "Pause" and "Restart" actions;
/// touch steering comes from the on-screen wheel (TouchSteer) which writes the same steer value.</summary>
public class GameInput : MonoBehaviour
{
    public static GameInput Instance { get; private set; }

    [Header("Wired by the builder")]
    public InputActionAsset actionsAsset;

    public event Action SubmitPressed;
    public event Action PausePressed;
    public event Action RestartPressed;
    public event Action HornPressed;

    InputAction moveAction, submitAction, pauseAction, restartAction, boostAction, hornAction;
    bool hooked;

    float axisSteer;
    float touchSteer;
    bool touchActive;
    bool actionBoost;
    bool uiBoost;

    /// <summary>Steering in -1..1 (negative = left). Touch steering wins while a finger is dragging the wheel.</summary>
    public float Steer => touchActive ? touchSteer : axisSteer;
    public bool BoostHeld => actionBoost || uiBoost;
    public bool AnyAxisHeld => Mathf.Abs(axisSteer) > 0.01f;

    void Awake()
    {
        Instance = this;
    }

    void OnEnable() { Hook(true); }
    void OnDisable() { Hook(false); }

    void Hook(bool on)
    {
        if (on == hooked) return;
        hooked = on;
        if (on)
        {
            if (actionsAsset == null) return;
            moveAction = actionsAsset.FindAction("Move", false);
            submitAction = actionsAsset.FindAction("Submit", false);
            pauseAction = actionsAsset.FindAction("Pause", false);
            restartAction = actionsAsset.FindAction("Restart", false);
            boostAction = actionsAsset.FindAction("Boost", false);
            hornAction = actionsAsset.FindAction("Horn", false);

            if (moveAction != null) { moveAction.performed += MovePerformed; moveAction.canceled += MoveCanceled; moveAction.Enable(); }
            if (submitAction != null) { submitAction.performed += SubmitPerformed; submitAction.Enable(); }
            if (pauseAction != null) { pauseAction.performed += PausePerformed; pauseAction.Enable(); }
            if (restartAction != null) { restartAction.performed += RestartPerformed; restartAction.Enable(); }
            if (boostAction != null) { boostAction.performed += BoostPerformed; boostAction.canceled += BoostCanceled; boostAction.Enable(); }
            if (hornAction != null) { hornAction.performed += HornPerformed; hornAction.Enable(); }
        }
        else
        {
            if (moveAction != null) { moveAction.performed -= MovePerformed; moveAction.canceled -= MoveCanceled; moveAction.Disable(); }
            if (submitAction != null) { submitAction.performed -= SubmitPerformed; submitAction.Disable(); }
            if (pauseAction != null) { pauseAction.performed -= PausePerformed; pauseAction.Disable(); }
            if (restartAction != null) { restartAction.performed -= RestartPerformed; restartAction.Disable(); }
            if (boostAction != null) { boostAction.performed -= BoostPerformed; boostAction.canceled -= BoostCanceled; boostAction.Disable(); }
            if (hornAction != null) { hornAction.performed -= HornPerformed; hornAction.Disable(); }
            axisSteer = 0f; actionBoost = false; touchActive = false; touchSteer = 0f; uiBoost = false;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void MovePerformed(InputAction.CallbackContext ctx) { axisSteer = Mathf.Clamp(ctx.ReadValue<Vector2>().x, -1f, 1f); }
    void MoveCanceled(InputAction.CallbackContext ctx) { axisSteer = 0f; }
    void SubmitPerformed(InputAction.CallbackContext ctx) { SubmitPressed?.Invoke(); }
    void PausePerformed(InputAction.CallbackContext ctx) { PausePressed?.Invoke(); }
    void RestartPerformed(InputAction.CallbackContext ctx) { RestartPressed?.Invoke(); }
    void BoostPerformed(InputAction.CallbackContext ctx) { actionBoost = true; }
    void BoostCanceled(InputAction.CallbackContext ctx) { actionBoost = false; }
    void HornPerformed(InputAction.CallbackContext ctx) { HornPressed?.Invoke(); }

    /// <summary>Touch steering wheel: horizontal drag mapped to -1..1 (0 releases the wheel).</summary>
    public void SetTouchSteer(float value)
    {
        value = Mathf.Clamp(value, -1f, 1f);
        touchSteer = value;
        touchActive = Mathf.Abs(value) > 0.01f;
        if (!touchActive) touchSteer = 0f;
    }

    /// <summary>On-screen BOOST button: hold to boost.</summary>
    public void SetBoostHeld(bool on) { uiBoost = on; }

    /// <summary>On-screen HORN button.</summary>
    public void TriggerHorn() { HornPressed?.Invoke(); }

    /// <summary>Clears held input when a run ends, pauses or restarts.</summary>
    public void ClearAll()
    {
        axisSteer = 0f; touchSteer = 0f; touchActive = false; actionBoost = false; uiBoost = false;
    }
}
