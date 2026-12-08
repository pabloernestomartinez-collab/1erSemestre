using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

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
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        misStats = GetComponent<PlayerStats>();

        if (TryGetComponent<Rigidbody>(out Rigidbody rb))
        {
            rb.isKinematic = true;
        }

        if (IsOwner)
        {
            SceneManager.sceneLoaded += AlCargarEscena;

            // Si ya spawneó directamente en la escena game, ubicarlo en el SpawnPoint
            if (SceneManager.GetActiveScene().name == "game")
            {
                ReposicionarEnPuntoSpawn();
            }
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner)
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
        }
        base.OnNetworkDespawn();
    }

    private void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (escena.name == "game")
        {
            velocidadY = 0f;
            ReposicionarEnPuntoSpawn();
        }
    }

    void Update()
    {
        if (!IsOwner) return;

        // No aplicar gravedad ni movimiento mientras se espera en el lobby
        if (SceneManager.GetActiveScene().name != "game")
        {
            velocidadY = 0f;
            if (animator != null) animator.SetBool("IsMoving", false);
            return;
        }

        // Rescate automático si por latencia de carga cayó por debajo del terreno
        if (transform.position.y < -15f)
        {
            velocidadY = 0f;
            ReposicionarEnPuntoSpawn();
            return;
        }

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
            velocidadY = -2f;
        }

        velocidadY += gravedad * Time.deltaTime;

        float multiplicadorRango = (misStats != null) ? misStats.GetMultiplicadorVelocidad() : 1f;
        float velocidadActual = speed * multiplicadorRango;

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

        bool enMovimiento = inputMovimiento.sqrMagnitude > 0.01f || Mathf.Abs(inputRotacion) > 0.01f;
        animator.SetBool("IsMoving", enMovimiento);
    }

    private void ReposicionarEnPuntoSpawn()
    {
        if (controller != null) controller.enabled = false;

        GameObject puntoSpawn = GameObject.Find("SpawnPoint");
        if (puntoSpawn != null)
        {
            transform.position = puntoSpawn.transform.position;
        }
        else
        {
            transform.position = new Vector3(transform.position.x, 5f, transform.position.z);
        }

        if (controller != null) controller.enabled = true;
    }
}