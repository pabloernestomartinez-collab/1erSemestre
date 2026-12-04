using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Animator))]
public class MovimientoPlayer : NetworkBehaviour
{
    [Header("Configuración de Movimiento")]
    [SerializeField] private float speed = 10f;
    [SerializeField] private float rotationSpeed = 150f;
    [SerializeField] private float gravedad = -9.81f;

    private CharacterController controller;
    private Animator animator;
    private PlayerStats misStats;

    private Vector2 inputMovimiento;
    private float inputRotacion;
    private float velocidadY = 0f;

    public override void OnNetworkSpawn()
    {
        // Inicialización segura para Netcode
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        misStats = GetComponent<PlayerStats>();

        // Si por error hay un Rigidbody residual, lo hacemos cinemático
        if (TryGetComponent<Rigidbody>(out Rigidbody rb))
        {
            rb.isKinematic = true;
        }
    }

    void Update()
    {
        if (!IsOwner) return;

        CapturarEntradas();
        RotarJugador();
        MoverJugador();
        ActualizarAnimaciones();
    }

    private void CapturarEntradas()
    {
        float moveX = 0f;
        float moveZ = 0f;
        inputRotacion = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed) moveZ = 1f;
            if (Keyboard.current.sKey.isPressed) moveZ = -1f;

            if (Keyboard.current.aKey.isPressed) inputRotacion -= 1f;
            if (Keyboard.current.dKey.isPressed) inputRotacion += 1f;
        }

        // Soporte secundario para Gamepad
        if (Gamepad.current != null && moveX == 0f && moveZ == 0f)
        {
            Vector2 leftStick = Gamepad.current.leftStick.ReadValue();
            moveX = leftStick.x;
            moveZ = leftStick.y;
        }

        inputMovimiento = new Vector2(moveX, moveZ).normalized;
    }

    private void MoverJugador()
    {
        if (controller.isGrounded && velocidadY < 0)
        {
            velocidadY = -2f; // Mantener pegado al suelo
        }

        velocidadY += gravedad * Time.deltaTime;

        // Obtener el multiplicador según el rango actual (Novato x1, Caballero x1.15, Guerrero x1.30)
        float multiplicadorRango = (misStats != null) ? misStats.GetMultiplicadorVelocidad() : 1f;
        float velocidadActual = speed * multiplicadorRango;

        // Dirección local según la rotación actual
        Vector3 moveDirection = (transform.forward * inputMovimiento.y + transform.right * inputMovimiento.x);
        Vector3 desplazamiento = (moveDirection * velocidadActual) + (Vector3.up * velocidadY);

        controller.Move(desplazamiento * Time.deltaTime);
    }

    private void RotarJugador()
    {
        if (Mathf.Abs(inputRotacion) > 0.01f)
        {
            transform.Rotate(Vector3.up, inputRotacion * rotationSpeed * Time.deltaTime);
        }
    }

    private void ActualizarAnimaciones()
    {
        if (animator == null) return;

        // Se considera en movimiento si hay input direccional o rotación activa
        bool enMovimiento = inputMovimiento.sqrMagnitude > 0.01f || Mathf.Abs(inputRotacion) > 0.01f;

        animator.SetBool("IsMoving", enMovimiento);
    }
}