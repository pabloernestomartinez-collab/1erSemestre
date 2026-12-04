using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerStats : NetworkBehaviour
{
    // Delegado para notificar cambios a la UI (GameHUDManager y ArmasHUDManager)
    public Action OnStatsChanged;

    [Header("Estadísticas del Jugador (Sincronizadas)")]
    public NetworkVariable<int> puntosVida = new NetworkVariable<int>(100, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> puntosVidaMax = new NetworkVariable<int>(100, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> oro = new NetworkVariable<int>(50, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> hierba = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> sabiduria = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> puntuacion = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> danioMeleeJugador = new NetworkVariable<int>(10, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    
    [Header("Debug / Pruebas")]
    public NetworkVariable<bool> modoDios = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    
    [Header("Bonificaciones de Vida al Subir de Rango")]
    [SerializeField] private int bonoVidaCaballero = 50; // Pasa de 100 a 150 HP
    [SerializeField] private int bonoVidaGuerrero = 100; // Pasa de 150 a 250 HP

    [Header("Posesión de Armas (Booleanos)")]
    public NetworkVariable<bool> tieneEspada = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<bool> tieneDaga = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<bool> tieneHueso = new NetworkVariable<bool>(true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    [Header("Cantidad de Armas Compradas / Poseídas")]
    public NetworkVariable<int> cantidadEspadas = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> cantidadDagas = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> cantidadHuesos = new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    // Temporizador de puntos por segundo y control de nivel en el Servidor
    private float temporizadorPuntos = 0f;
    private bool estaMuerto = false;
    private int rangoAlcanzadoServidor = 1; // 1 = Novato, 2 = Caballero, 3 = Guerrero

    // --- Propiedades de Compatibilidad Directa con GameHUDManager ---
    public NetworkVariable<int> vidaActual => puntosVida;
    public NetworkVariable<int> puntos => puntuacion;

    private void NotificarCambioStatsInt(int oldVal, int newVal) => OnStatsChanged?.Invoke();
    private void NotificarCambioStatsBool(bool oldVal, bool newVal) => OnStatsChanged?.Invoke();
    [Header("Bonificaciones de Velocidad al Subir de Rango")]
    [SerializeField] private float multVelocidadCaballero = 1.15f; // +15% más rápido en Caballero
    [SerializeField] private float multVelocidadGuerrero = 1.30f;  // +30% más rápido en Guerrero

    // Devuelve el multiplicador de velocidad según el rango actual
    public float GetMultiplicadorVelocidad()
    {
        int pts = puntuacion.Value;
        if (pts >= 200) return multVelocidadGuerrero;
        if (pts >= 100) return multVelocidadCaballero;
        return 1f; // Novato (velocidad base normal)
    }
    public override void OnNetworkSpawn()
    {
        puntosVida.OnValueChanged += NotificarCambioStatsInt;
        puntosVidaMax.OnValueChanged += NotificarCambioStatsInt;
        oro.OnValueChanged += NotificarCambioStatsInt;
        hierba.OnValueChanged += NotificarCambioStatsInt;
        sabiduria.OnValueChanged += NotificarCambioStatsInt;
        puntuacion.OnValueChanged += OnPuntuacionCambiada; // Escuchamos cambios de puntuación
        danioMeleeJugador.OnValueChanged += NotificarCambioStatsInt;

        tieneEspada.OnValueChanged += NotificarCambioStatsBool;
        tieneDaga.OnValueChanged += NotificarCambioStatsBool;
        tieneHueso.OnValueChanged += NotificarCambioStatsBool;
        cantidadEspadas.OnValueChanged += NotificarCambioStatsInt;
        cantidadDagas.OnValueChanged += NotificarCambioStatsInt;
        cantidadHuesos.OnValueChanged += NotificarCambioStatsInt;

        if (IsServer)
        {
            rangoAlcanzadoServidor = 1;
            tieneHueso.Value = true;
            cantidadHuesos.Value = 1;
        }

        if (IsOwner && TryGetComponent<InventarioPlayer>(out var inventario))
        {
            itemsMenu huesoInicial = ScriptableObject.CreateInstance<itemsMenu>();
            huesoInicial.nombreArma = "Hueso";
            huesoInicial.danioExtra = 0;
            inventario.AgregarItemLocal(huesoInicial);
        }
    }

    public override void OnNetworkDespawn()
    {
        puntosVida.OnValueChanged -= NotificarCambioStatsInt;
        puntosVidaMax.OnValueChanged -= NotificarCambioStatsInt;
        oro.OnValueChanged -= NotificarCambioStatsInt;
        hierba.OnValueChanged -= NotificarCambioStatsInt;
        sabiduria.OnValueChanged -= NotificarCambioStatsInt;
        puntuacion.OnValueChanged -= OnPuntuacionCambiada;
        danioMeleeJugador.OnValueChanged -= NotificarCambioStatsInt;

        tieneEspada.OnValueChanged -= NotificarCambioStatsBool;
        tieneDaga.OnValueChanged -= NotificarCambioStatsBool;
        tieneHueso.OnValueChanged -= NotificarCambioStatsBool;
        cantidadEspadas.OnValueChanged -= NotificarCambioStatsInt;
        cantidadDagas.OnValueChanged -= NotificarCambioStatsInt;
        cantidadHuesos.OnValueChanged -= NotificarCambioStatsInt;
    }

    private void OnPuntuacionCambiada(int oldVal, int newVal)
    {
        // En el servidor, verificamos si el jugador subió de rango para aplicar mejoras
        if (IsServer && !estaMuerto)
        {
            VerificarAscensoDeRango(newVal);
        }

        // Notificar a la UI local
        OnStatsChanged?.Invoke();
    }

    private void VerificarAscensoDeRango(int ptsActuales)
    {
        // Ascenso a Caballero (100+ pts)
        if (ptsActuales >= 100 && rangoAlcanzadoServidor < 2)
        {
            rangoAlcanzadoServidor = 2;
            puntosVidaMax.Value += bonoVidaCaballero;
            puntosVida.Value = puntosVidaMax.Value; // Curación completa al nuevo máximo
        }

        // Ascenso a Guerrero (200+ pts)
        if (ptsActuales >= 200 && rangoAlcanzadoServidor < 3)
        {
            rangoAlcanzadoServidor = 3;
            puntosVidaMax.Value += bonoVidaGuerrero;
            puntosVida.Value = puntosVidaMax.Value; // Curación completa al nuevo máximo
        }
    }

    private void Update()
    {
        // Combinación secreta para pruebas (solo el dueño de este jugador)
        if (IsOwner && Keyboard.current != null)
        {
            bool ctrlPresionado = Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed;
            bool shiftPresionado = Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed;

            // Combinación: Ctrl + Shift + G
            if (ctrlPresionado && shiftPresionado && Keyboard.current.gKey.wasPressedThisFrame)
            {
                AlternarModoDiosServerRpc();
            }
        }

        if (!IsServer || estaMuerto) return;

        if (puntosVida.Value > 0)
        {
            temporizadorPuntos += Time.deltaTime;
            if (temporizadorPuntos >= 1f)
            {
                puntuacion.Value += 1;
                temporizadorPuntos = 0f;
            }
        }
    }

    [ServerRpc]
    private void AlternarModoDiosServerRpc()
    {
        modoDios.Value = !modoDios.Value;

        // Si se activa, también restaura toda la vida actual al máximo
        if (modoDios.Value)
        {
            puntosVida.Value = puntosVidaMax.Value;
        }

        Debug.Log($"[DEBUG] Modo Dios {(modoDios.Value ? "ACTIVADO" : "DESACTIVADO")} para {gameObject.name}");
    }

    // --- Métodos Getters y Progresión de Nivel ---
    public int GetVidaActual() => puntosVida.Value;
    public int GetVidaMaxima() => puntosVidaMax.Value;
    public int GetOro() => oro.Value;
    public int GetHierba() => hierba.Value;
    public int GetSabiduria() => sabiduria.Value;
    public int GetPuntuacion() => puntuacion.Value;

    public string GetNombreNivel()
    {
        int pts = puntuacion.Value;
        if (pts >= 200) return "Guerrero";
        if (pts >= 100) return "Caballero";
        return "Novato";
    }

    public int GetMultiplicadorNivel()
    {
        int pts = puntuacion.Value;
        if (pts >= 200) return 4;
        if (pts >= 100) return 2;
        return 1;
    }

    public int GetDanioMelee()
    {
        return danioMeleeJugador.Value * GetMultiplicadorNivel();
    }

    // --- Métodos de Daño y Puntos ---
    public void RecibirDanio(int danio)
    {
        // Si no es el servidor, ya murió, o tiene el Modo Dios activo, ignora el daño
        if (!IsServer || estaMuerto || modoDios.Value) return;

        puntosVida.Value = Mathf.Max(0, puntosVida.Value - danio);

        if (puntosVida.Value <= 0)
        {
            estaMuerto = true;
            ProcesarMuerteClientRpc();
        }
    }

    [ClientRpc]
    private void ProcesarMuerteClientRpc()
    {
        if (TryGetComponent<MovimientoPlayer>(out var movimiento)) movimiento.enabled = false;
        if (TryGetComponent<PlayerAttack>(out var ataque)) ataque.enabled = false;

        if (IsOwner)
        {
            if (GameHUDManager.Instancia != null)
            {
                GameHUDManager.Instancia.MostrarGameOver();
            }
        }
    }

    public void SumarPuntos(int cantidad)
    {
        if (!IsServer) return;
        puntuacion.Value += cantidad;
    }

    public void SumarOro(int cantidad)
    {
        if (!IsServer) return;
        oro.Value += cantidad;
    }

    public void SumarHierba(int cantidad)
    {
        if (!IsServer) return;
        hierba.Value += cantidad;
    }

    public void SumarSabiduria(int cantidad)
    {
        if (!IsServer) return;
        sabiduria.Value += cantidad;
    }

    // --- RPCs ---
    [ServerRpc]
    public void CraftearPocionServerRpc(int costoHierba, int costoSabiduria, int curacionHP)
    {
        if (hierba.Value >= costoHierba && sabiduria.Value >= costoSabiduria)
        {
            hierba.Value -= costoHierba;
            sabiduria.Value -= costoSabiduria;
            puntosVida.Value = Mathf.Min(puntosVidaMax.Value, puntosVida.Value + curacionHP);
        }
    }

    [ServerRpc]
    public void ComprarArmaServerRpc(int precioOro, int danioExtra)
    {
        if (oro.Value >= precioOro)
        {
            oro.Value -= precioOro;
            danioMeleeJugador.Value += danioExtra;
        }
    }

    [ServerRpc]
    public void ComprarArmaEspecificaServerRpc(string tipoArma, int precioOro, int danioExtra)
    {
        if (oro.Value < precioOro) return;

        if (tipoArma == "Daga")
        {
            if (tieneHueso.Value && !tieneDaga.Value)
            {
                oro.Value -= precioOro;
                tieneHueso.Value = false;
                cantidadHuesos.Value = 0;
                tieneDaga.Value = true;
                cantidadDagas.Value = 1;
                danioMeleeJugador.Value += danioExtra;
            }
        }
        else if (tipoArma == "Espada")
        {
            if (tieneDaga.Value && !tieneEspada.Value)
            {
                oro.Value -= precioOro;
                tieneDaga.Value = false;
                cantidadDagas.Value = 0;
                tieneEspada.Value = true;
                cantidadEspadas.Value = 1;
                danioMeleeJugador.Value += danioExtra;
            }
        }
    }

}