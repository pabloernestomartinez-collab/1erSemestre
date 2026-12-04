using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

public class patrullaje : NetworkBehaviour
{
    [Header("Configuración de Patrullaje")]
    [SerializeField] private Transform[] Waypoints;
    [SerializeField] private float intervaloTeletransporte = 20f;

    [Header("Efecto Visual de Teletransporte")]
    [SerializeField] private GameObject prefabHumoTeletransporte; // Arrastra aquí 'EfectoHumoTeletransporte'
    [SerializeField] private float alturaOffsetHumo = 1.0f;       // Altura para que el humo salga al centro del cuerpo
    [SerializeField] private float duracionDestruccionHumo = 2.0f;

    private int puntoActual = 0;
    private NavMeshAgent agente;

    public override void OnNetworkSpawn()
    {
        agente = GetComponent<NavMeshAgent>();

        if (!IsServer) return;

        if (Waypoints != null && Waypoints.Length > 0)
        {
            StartCoroutine(BucleTeletransporte());
        }
        else
        {
            Debug.LogWarning($"[patrullaje] {gameObject.name} no tiene Waypoints asignados.");
        }
    }

    private IEnumerator BucleTeletransporte()
    {
        while (true)
        {
            yield return new WaitForSeconds(intervaloTeletransporte);

            // Seguridad: si el Boss ya murió o se desactivó el agente, detener teletransporte
            if (this == null || !gameObject.activeInHierarchy) yield break;

            Vector3 posicionOrigen = transform.position;
            Vector3 posicionDestino = Waypoints[puntoActual].position;

            // 1. Reproducir humo en origen y destino para todos los jugadores
            ReproducirHumoTeletransporteClientRpc(posicionOrigen, posicionDestino);

            // 2. Mover al Boss de forma limpia en el NavMesh
            if (agente != null && agente.enabled)
            {
                agente.Warp(posicionDestino); // Warp mueve instantáneamente sin romper el NavMesh
            }
            else
            {
                transform.position = posicionDestino;
            }

            puntoActual = (puntoActual + 1) % Waypoints.Length;
        }
    }

    [ClientRpc]
    private void ReproducirHumoTeletransporteClientRpc(Vector3 origen, Vector3 destino)
    {
        if (prefabHumoTeletransporte == null) return;

        Vector3 offset = Vector3.up * alturaOffsetHumo;

        // Humo donde desaparece
        GameObject humoOrigen = Instantiate(prefabHumoTeletransporte, origen + offset, Quaternion.identity);
        Destroy(humoOrigen, duracionDestruccionHumo);

        // Humo donde reaparece
        GameObject humoDestino = Instantiate(prefabHumoTeletransporte, destino + offset, Quaternion.identity);
        Destroy(humoDestino, duracionDestruccionHumo);
    }
}