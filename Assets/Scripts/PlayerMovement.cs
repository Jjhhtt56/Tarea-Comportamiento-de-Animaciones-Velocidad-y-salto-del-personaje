
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Referencias")]
    public PlayerInputReader input;
    public Transform cameraTransform;
    public Animator animator;

    [Header("Velocidades")]
    public float velocidadNormal = 4f;
    public float velocidadCarrera = 7f;

    [Header("Salto y gravedad")]
    public float alturaSalto = 2f;
    public float gravedad = -9.81f;

    [Header("Comprobacion del suelo")]
    public Transform groundCheck;
    public float radioSuelo = 0.25f;
    public LayerMask sueloMask;

    private CharacterController controller;
    private float velocidadVertical;
    private bool enSuelo;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        if (input == null) return;

        ComprobarSuelo();
        Mover();
        Saltar();
        ActualizarAnimaciones();
    }

    void ComprobarSuelo()
    {
        bool deteccionExtra = false;

        if (groundCheck != null)
        {
            deteccionExtra = Physics.CheckSphere(
                groundCheck.position,
                radioSuelo,
                sueloMask,
                QueryTriggerInteraction.Ignore
            );
        }

        enSuelo = controller.isGrounded || deteccionExtra;
    }

    void Mover()
    {
        Vector2 entrada = input.Move;

        Vector3 direccion = new Vector3(
            entrada.x, 0, entrada.y
        );

        if (cameraTransform != null)
        {
            Vector3 adelante = cameraTransform.forward;
            Vector3 derecha = cameraTransform.right;

            adelante.y = 0;
            derecha.y = 0;

            adelante.Normalize();
            derecha.Normalize();

            direccion =
                adelante * entrada.y +
                derecha * entrada.x;
        }

        direccion = Vector3.ClampMagnitude(direccion, 1f);

        bool corriendo = input.SprintHeld &&
                         direccion.magnitude > 0.1f;

        float velocidad = corriendo
            ? velocidadCarrera
            : velocidadNormal;

        controller.Move(
            direccion * velocidad * Time.deltaTime
        );

        if (direccion.magnitude > 0.1f)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(direccion),
                10f * Time.deltaTime
            );
        }
    }

    void Saltar()
    {
        if (enSuelo && velocidadVertical < 0)
        {
            velocidadVertical = -2f;
        }

        if (input.JumpPressed && enSuelo)
        {
            velocidadVertical = Mathf.Sqrt(
                alturaSalto * -2f * gravedad
            );

            enSuelo = false;

            if (animator != null)
                animator.SetTrigger("Jump");
        }

        velocidadVertical += gravedad * Time.deltaTime;

        controller.Move(
            Vector3.up * velocidadVertical * Time.deltaTime
        );
    }

    void ActualizarAnimaciones()
    {
        if (animator == null) return;

        bool moviendo = input.Move.magnitude > 0.1f;
        bool corriendo = input.SprintHeld && moviendo;

        animator.SetBool("isWalking",
            moviendo && !corriendo && enSuelo);

        animator.SetBool("isRunning",
            corriendo && enSuelo);

        animator.SetBool("isGrounded", enSuelo);

        animator.SetBool("isFalling",
            !enSuelo && velocidadVertical < 0);

        animator.SetFloat("verticalSpeed", velocidadVertical);
    }
}
