using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack : NetworkBehaviour
{
    [Header("Configuración del Ataque")]
    [SerializeField] private float rangoAtaque = 2.5f;
    [SerializeField] private float cooldownAtaque = 0.6f;
    [SerializeField] private Transform puntoAtaque;

    [Header("Giro de 360° al Atacar")]
    [SerializeField] private Transform modeloVisual;
    [SerializeField] private float duracionGiro360 = 0.5f;
    [SerializeField] private bool girarHaciaLaDerecha = false;

    [Header("Estela de la Espada")]
    [SerializeField] private TrailRenderer trailEspada; // Arrastra aquí el objeto 'PuntoEstela'

    [Header("Parámetro del Animator")]
    [SerializeField] private string nombreBoolAtaque = "IsAttack";

    [Header("Señal Visual de Ataque")]
    [SerializeField] private GameObject senalVisualGolpe;
    [SerializeField] private float duracionSenalVisual = 0.15f;

    private float tiempoSiguienteAtaque = 0f;
    private PlayerStats misStats;
    private Animator animator;
    private Coroutine corrutinaGiro;

    public bool EstaGirando => corrutinaGiro != null;

    public override void OnNetworkSpawn()
    {
        misStats = GetComponent<PlayerStats>();
        animator = GetComponentInChildren<Animator>();

        if (modeloVisual == null && animator != null)
        {
            modeloVisual = animator.transform;
        }

        if (senalVisualGolpe != null)
        {
            senalVisualGolpe.SetActive(false);
        }

        // Aseguramos que la estela empiece apagada
        if (trailEspada != null)
        {
            trailEspada.emitting = false;
        }
    }

    void Update()
    {
        if (!IsOwner) return;

        bool presionoEspacio = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        bool presionoClicDerecho = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;

        if ((presionoEspacio || presionoClicDerecho) && Time.time >= tiempoSiguienteAtaque)
        {
            EjecutarAtaque();
        }
    }

    private void EjecutarAtaque()
    {
        tiempoSiguienteAtaque = Time.time + cooldownAtaque;

        int danioAInfligir = misStats != null ? misStats.GetDanioMelee() : 10;

        ActivarAnimacionAtaque(true);
        IniciarGiro360();

        SolicitarAtaqueServerRpc(puntoAtaque != null ? puntoAtaque.position : transform.position, danioAInfligir);
    }

    private void IniciarGiro360()
    {
        if (modeloVisual == null) return;

        if (corrutinaGiro != null)
        {
            StopCoroutine(corrutinaGiro);
            modeloVisual.localRotation = Quaternion.identity;
        }
        corrutinaGiro = StartCoroutine(Girar360DuranteAtaque());
    }

    private IEnumerator Girar360DuranteAtaque()
    {
        // Encender la estela de la espada al iniciar el giro
        if (trailEspada != null)
        {
            trailEspada.Clear(); // Limpia rastros residuales anteriores
            trailEspada.emitting = true;
        }

        float tiempoTranscurrido = 0f;
        float gradosTotales = girarHaciaLaDerecha ? 360f : -360f;
        float velocidadAngular = gradosTotales / duracionGiro360;

        while (tiempoTranscurrido < duracionGiro360)
        {
            float delta = Time.deltaTime;
            if (tiempoTranscurrido + delta > duracionGiro360)
            {
                delta = duracionGiro360 - tiempoTranscurrido;
            }

            modeloVisual.Rotate(Vector3.up, velocidadAngular * delta, Space.Self);

            tiempoTranscurrido += Time.deltaTime;
            yield return null;
        }

        modeloVisual.localRotation = Quaternion.identity;

        // Apagar la emisión de la estela al terminar el ataque
        if (trailEspada != null)
        {
            trailEspada.emitting = false;
        }

        corrutinaGiro = null;
    }

    private void ActivarAnimacionAtaque(bool estado)
    {
        if (animator != null)
        {
            animator.SetBool(nombreBoolAtaque, estado);
        }
    }

    [ServerRpc]
    private void SolicitarAtaqueServerRpc(Vector3 posicionDelGolpe, int danio)
    {
        ReproducirAnimacionAtaqueClientRpc(true);
        ControlarVisualAtaqueClientRpc(true);

        Collider[] enemigosGolpeados = Physics.OverlapSphere(posicionDelGolpe, rangoAtaque);
        HashSet<enemy> enemigosProcesados = new HashSet<enemy>();

        foreach (Collider col in enemigosGolpeados)
        {
            if (col.CompareTag("Enemy"))
            {
                enemy scriptEnemigo = col.GetComponentInParent<enemy>();

                if (scriptEnemigo != null && !enemigosProcesados.Contains(scriptEnemigo))
                {
                    enemigosProcesados.Add(scriptEnemigo);
                    scriptEnemigo.RecibirDanio(danio, gameObject);
                }
            }
        }

        StartCoroutine(ApagarEfectosYAtaque());
    }

    [ClientRpc]
    private void ReproducirAnimacionAtaqueClientRpc(bool activar)
    {
        if (IsOwner) return;

        ActivarAnimacionAtaque(activar);
        if (activar)
        {
            IniciarGiro360(); // Los otros jugadores también verán la estela en red
        }
    }

    private IEnumerator ApagarEfectosYAtaque()
    {
        yield return new WaitForSeconds(duracionSenalVisual);
        ControlarVisualAtaqueClientRpc(false);

        float tiempoRestante = cooldownAtaque - duracionSenalVisual;
        if (tiempoRestante > 0)
        {
            yield return new WaitForSeconds(tiempoRestante);
        }

        ResetearBoolAtaqueClientRpc();
    }

    [ClientRpc]
    private void ResetearBoolAtaqueClientRpc()
    {
        ActivarAnimacionAtaque(false);
    }

    [ClientRpc]
    private void ControlarVisualAtaqueClientRpc(bool activar)
    {
        if (senalVisualGolpe != null)
        {
            senalVisualGolpe.SetActive(activar);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (puntoAtaque == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(puntoAtaque.position, rangoAtaque);
    }
}