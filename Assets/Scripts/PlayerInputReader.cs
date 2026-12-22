
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputReader : MonoBehaviour
{
    [Header("Acciones del jugador")]
    public InputActionReference moveAction;
    public InputActionReference lookAction;
    public InputActionReference jumpAction;
    public InputActionReference sprintAction;

    public Vector2 Move =>
        moveAction.action.ReadValue<Vector2>();

    public Vector2 Look =>
        lookAction.action.ReadValue<Vector2>();

    public bool JumpPressed =>
        jumpAction.action.WasPressedThisFrame();

    public bool SprintHeld =>
        sprintAction.action.IsPressed();

    private void OnEnable()
    {
        moveAction.action.Enable();
        lookAction.action.Enable();
        jumpAction.action.Enable();
        sprintAction.action.Enable();
    }

    private void OnDisable()
    {
        moveAction.action.Disable();
        lookAction.action.Disable();
        jumpAction.action.Disable();
        sprintAction.action.Disable();
    }
}
