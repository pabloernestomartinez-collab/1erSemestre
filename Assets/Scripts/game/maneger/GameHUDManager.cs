using System.Collections;
using Unity.Netcode;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameHUDManager : MonoBehaviour
{
    public static GameHUDManager Instance { get; private set; }
    public static GameHUDManager Instancia => Instance;

    [Header("Textos del Canvas")]
    [SerializeField] private TextMeshProUGUI oroText;
    [SerializeField] private TextMeshProUGUI hierbaText;
    [SerializeField] private TextMeshProUGUI sabiduriaText;
    [SerializeField] private TextMeshProUGUI puntosText;
    [SerializeField] private TextMeshProUGUI nivelText;

    [Header("UI de Vida del Player")]
    [SerializeField] private TextMeshProUGUI vidaText;
    [SerializeField] private Slider vidaSlider;

    [Header("UI de Game Over (Derrota)")]
    [SerializeField] private GameObject panelGameOver;
    [SerializeField] private TextMeshProUGUI puntuacionGameOverText;
    [SerializeField] private Button botonVolverGameOver;

    [Header("UI de Victoria (Boss Derrotado)")]
    [SerializeField] private GameObject panelVictoria;
    [SerializeField] private TextMeshProUGUI puntuacionVictoriaText;
    [SerializeField] private Button botonVolverVictoria;

    private PlayerStats jugadorLocalStats;

    private void Awake()
    {
        // El HUD de la escena actual siempre toma el control como Singleton principal
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[GameHUDManager] Reemplazando instancia previa de GameHUDManager.");
        }
        Instance = this;

        if (panelGameOver != null) panelGameOver.SetActive(false);
        if (panelVictoria != null) panelVictoria.SetActive(false);

        if (botonVolverGameOver != null)
        {
            botonVolverGameOver.onClick.RemoveListener(VolverAlMenuPrincipal);
            botonVolverGameOver.onClick.AddListener(VolverAlMenuPrincipal);
        }

        if (botonVolverVictoria != null)
        {
            botonVolverVictoria.onClick.RemoveListener(VolverAlMenuPrincipal);
            botonVolverVictoria.onClick.AddListener(VolverAlMenuPrincipal);
        }
    }

    private void Start()
    {
        StartCoroutine(EsperarYVincularJugador());
    }

    private IEnumerator EsperarYVincularJugador()
    {
        while (SceneManager.GetActiveScene().name.ToLower() == "lobby")
        {
            yield return new WaitForSeconds(0.1f);
        }

        while (jugadorLocalStats == null)
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsClient)
            {
                var jugadorObj = NetworkManager.Singleton.LocalClient?.PlayerObject;
                if (jugadorObj != null && jugadorObj.TryGetComponent<PlayerStats>(out var stats))
                {
                    jugadorLocalStats = stats;
                }
            }
            yield return new WaitForSeconds(0.1f);
        }

        jugadorLocalStats.OnStatsChanged += ActualizarPantallaVisual;
        SuscribirANetworkVariables();
        ActualizarPantallaVisual();
    }

    private void SuscribirANetworkVariables()
    {
        if (jugadorLocalStats == null) return;

        jugadorLocalStats.oro.OnValueChanged += OnVariableChanged;
        jugadorLocalStats.hierba.OnValueChanged += OnVariableChanged;
        jugadorLocalStats.sabiduria.OnValueChanged += OnVariableChanged;
        jugadorLocalStats.puntuacion.OnValueChanged += OnVariableChanged;
        jugadorLocalStats.puntosVida.OnValueChanged += OnVariableChanged;
        jugadorLocalStats.puntosVidaMax.OnValueChanged += OnVariableChanged;
    }

    private void DesuscribirDeNetworkVariables()
    {
        if (jugadorLocalStats == null) return;

        jugadorLocalStats.oro.OnValueChanged -= OnVariableChanged;
        jugadorLocalStats.hierba.OnValueChanged -= OnVariableChanged;
        jugadorLocalStats.sabiduria.OnValueChanged -= OnVariableChanged;
        jugadorLocalStats.puntuacion.OnValueChanged -= OnVariableChanged;
        jugadorLocalStats.puntosVida.OnValueChanged -= OnVariableChanged;
        jugadorLocalStats.puntosVidaMax.OnValueChanged -= OnVariableChanged;
    }

    private void OnVariableChanged(int valorAnterior, int valorNuevo)
    {
        ActualizarPantallaVisual();
    }

    public void ActualizarPantallaVisual()
    {
        if (jugadorLocalStats == null) return;

        if (oroText != null) oroText.text = jugadorLocalStats.oro.Value.ToString();
        if (hierbaText != null) hierbaText.text = jugadorLocalStats.hierba.Value.ToString();
        if (sabiduriaText != null) sabiduriaText.text = jugadorLocalStats.sabiduria.Value.ToString();
        if (puntosText != null) puntosText.text = jugadorLocalStats.puntuacion.Value.ToString();

        if (nivelText != null)
        {
            nivelText.text = jugadorLocalStats.GetNombreNivel();
        }

        int vidaAct = jugadorLocalStats.GetVidaActual();
        int vidaMax = jugadorLocalStats.GetVidaMaxima();

        if (vidaText != null)
        {
            vidaText.text = $"{vidaAct} / {vidaMax}";
        }

        if (vidaSlider != null)
        {
            vidaSlider.maxValue = vidaMax;
            vidaSlider.value = vidaAct;
        }
    }

    // --- PANTALLAS DE FIN DE PARTIDA ---

    public void MostrarGameOver()
    {
        Debug.Log("[GameHUDManager] Ejecutando MostrarGameOver()");
        if (panelGameOver == null)
        {
            Debug.LogError("[GameHUDManager] ERROR: panelGameOver es NULL en el Inspector.");
            return;
        }

        if (vidaText != null && jugadorLocalStats != null)
            vidaText.text = $"0 / {jugadorLocalStats.GetVidaMaxima()}";

        if (vidaSlider != null)
            vidaSlider.value = 0;

        if (jugadorLocalStats != null && puntuacionGameOverText != null)
        {
            puntuacionGameOverText.text = $"Puntuación Final: {jugadorLocalStats.GetPuntuacion()} ({jugadorLocalStats.GetNombreNivel()})";
        }

        ActivarConPadres(panelGameOver);
        LiberarCursor();
    }

    public void MostrarPantallaVictoria()
    {
        Debug.Log("[GameHUDManager] Ejecutando MostrarPantallaVictoria()");
        if (panelVictoria == null)
        {
            Debug.LogError("[GameHUDManager] ERROR: panelVictoria es NULL en el Inspector.");
            return;
        }

        if (puntuacionVictoriaText != null)
        {
            if (jugadorLocalStats != null)
            {
                puntuacionVictoriaText.text = $"¡MISION CUMPLIDA!\nPuntuación Final: {jugadorLocalStats.GetPuntuacion()} ({jugadorLocalStats.GetNombreNivel()})";
            }
            else
            {
                puntuacionVictoriaText.text = "¡GANASTE!";
            }
        }

        ActivarConPadres(panelVictoria);
        LiberarCursor();
        Debug.Log($"[GameHUDManager] panelVictoria activo en jerarquía: {panelVictoria.activeInHierarchy}");
    }

    private void ActivarConPadres(GameObject objetivo)
    {
        Transform actual = objetivo.transform;
        while (actual != null)
        {
            if (!actual.gameObject.activeSelf)
            {
                actual.gameObject.SetActive(true);
            }
            actual = actual.parent;
        }
    }

    private void LiberarCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void VolverAlMenuPrincipal()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
        }

        SceneManager.LoadScene("lobby");
    }

    private void OnDestroy()
    {
        DesuscribirDeNetworkVariables();

        if (jugadorLocalStats != null)
        {
            jugadorLocalStats.OnStatsChanged -= ActualizarPantallaVisual;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }
}