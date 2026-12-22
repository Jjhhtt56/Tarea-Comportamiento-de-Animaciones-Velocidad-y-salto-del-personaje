
using UnityEngine;

public class CameraOrbit : MonoBehaviour
{
    [Header("Referencias")]
    public Transform jugador;
    public PlayerInputReader input;

    [Header("Configuracion")]
    public float sensibilidad = 0.15f;
    public float distancia = 5f;
    public float altura = 2f;

    private float rotacionX = 0f;
    private float rotacionY = 15f;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        if (jugador == null || input == null)
            return;

        Vector2 mouse = input.Look;

        rotacionX += mouse.x * sensibilidad;
        rotacionY -= mouse.y * sensibilidad;

        rotacionY = Mathf.Clamp(rotacionY, -30f, 70f);

        Quaternion rotacion = Quaternion.Euler(
            rotacionY, rotacionX, 0f
        );

        Vector3 objetivo = jugador.position +
                           Vector3.up * altura;

        transform.position = objetivo +
            rotacion * new Vector3(0, 0, -distancia);

        transform.LookAt(objetivo);
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
