using Unity.Netcode;
using UnityEngine;

public class ProyectilEnemigo : NetworkBehaviour
{
    private float velocidadProyectil = 15f;
    private float tiempoDeVida = 4f;

    private int danioProyectil;
    private bool yaImpacto = false; // Candado para evitar doble daño en el mismo frame

    // Recibe el daño y el collider del enemigo que lo lanza
    public void ConfigurarProyectil(int danio, Collider colliderAtacante)
    {
        danioProyectil = danio;

        // Ignorar colisión con todos los colliders del enemigo que disparó
        if (colliderAtacante != null && TryGetComponent<Collider>(out Collider miCollider))
        {
            foreach (Collider colEnemigo in colliderAtacante.GetComponentsInChildren<Collider>())
            {
                Physics.IgnoreCollision(miCollider, colEnemigo);
            }
        }
    }

    void Update()
    {
        transform.Translate(Vector3.forward * velocidadProyectil * Time.deltaTime);

        if (!IsServer || yaImpacto) return;

        tiempoDeVida -= Time.deltaTime;

        if (tiempoDeVida <= 0f)
        {
            DestruirProyectilEnRed();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!IsServer || yaImpacto) return;

        GameObject objetoChocado = collision.gameObject;

        // Si choca con el Jugador (o una parte hija del Jugador), hace daño una sola vez
        if (objetoChocado.CompareTag("Player"))
        {
            yaImpacto = true;

            PlayerStats stats = objetoChocado.GetComponentInParent<PlayerStats>();
            if (stats != null)
            {
                stats.RecibirDanio(danioProyectil);
            }

            DestruirProyectilEnRed();
            return;
        }

        if (objetoChocado.CompareTag("solido"))
        {
            yaImpacto = true;
            DestruirProyectilEnRed();
            return;
        }
    }

    private void DestruirProyectilEnRed()
    {
        if (NetworkObject != null && NetworkObject.IsSpawned)
        {
            NetworkObject.Despawn();
        }
    }
}