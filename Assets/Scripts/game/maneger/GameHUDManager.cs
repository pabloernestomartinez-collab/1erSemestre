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

    [Header("UI de Debug / Modo Dios")]
    [SerializeField] private GameObject cartelModoDios; // Arrastra aquí el objeto 'CartelModoDios'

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
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[GameHUDManager] Reemplazando instancia previa de GameHUDManager.");
        }
        Instance = this;

        if (panelGameOver != null) panelGameOver.SetActive(false);
        if (panelVictoria != null) panelVictoria.SetActive(false);
        if (cartelModoDios != null) cartelModoDios.SetActive(false);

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
        jugadorLocalStats.modoDios.OnValueChanged += OnModoDiosChanged;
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
        jugadorLocalStats.modoDios.OnValueChanged -= OnModoDiosChanged;
    }

    private void OnVariableChanged(int valorAnterior, int valorNuevo)
    {
        ActualizarPantallaVisual();
    }

    private void OnModoDiosChanged(bool valorAnterior, bool valorNuevo)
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

        // Mostrar u ocultar el cartel de Modo Dios según su estado en red
        bool esInmortal = jugadorLocalStats.modoDios.Value;
        if (cartelModoDios != null)
        {
            cartelModoDios.SetActive(esInmortal);
        }

        int vidaAct = jugadorLocalStats.GetVidaActual();
        int vidaMax = jugadorLocalStats.GetVidaMaxima();

        if (vidaText != null)
        {
            vidaText.text = esInmortal ? $"{vidaAct} / {vidaMax} [INMORTAL]" : $"{vidaAct} / {vidaMax}";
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
        if (panelGameOver == null) return;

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
        if (panelVictoria == null) return;

        if (puntuacionVictoriaText != null)
        {
            if (jugadorLocalStats != null)
            {
                puntuacionVictoriaText.text = $"¡GANASTE!\nPuntuación Final: {jugadorLocalStats.GetPuntuacion()} ({jugadorLocalStats.GetNombreNivel()})";
            }
            else
            {
                puntuacionVictoriaText.text = "¡GANASTE!";
            }
        }

        ActivarConPadres(panelVictoria);
        LiberarCursor();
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