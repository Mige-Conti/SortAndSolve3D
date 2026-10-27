using System.Collections;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public int vidasMaximas = 3;
    private int vidasActuales;

    [Header("Configuración de Daño")]
    public float tiempoInvulnerabilidad = 1f;
    private bool esInvulnerable = false;

    private PlayerMovement3D playerMovement;

    void Start()
    {
        vidasActuales = vidasMaximas;
        playerMovement = GetComponent<PlayerMovement3D>(); // Conectamos con el movimiento 3D
    }

    // AHORA RECIBE UN VECTOR3 (Coordenadas 3D)
    public void RecibirDano(Vector3 posicionAmenaza)
    {
        if (vidasActuales <= 0 || esInvulnerable) return;

        vidasActuales--;
        Debug.Log("¡Jack recibió daño! Vidas restantes: " + vidasActuales);

        // TODO: Aquí llamaremos a la actualización de la Interfaz UI más adelante

        if (vidasActuales > 0)
        {
            // Aplicar el retroceso 3D
            if (playerMovement != null)
            {
                playerMovement.AplicarEmpuje(posicionAmenaza);
            }
            StartCoroutine(RutinaInvulnerabilidad());
        }
        else
        {
            Debug.Log("¡Jack se quedó sin vidas! Game Over.");
            // Apagamos el movimiento
            if (playerMovement != null) playerMovement.enabled = false;

            // TODO: Aquí llamaremos al GameManager para la pantalla de derrota
        }
    }

    private IEnumerator RutinaInvulnerabilidad()
    {
        esInvulnerable = true;
        // Tip visual para el Greyboxing: Podrías apagar y prender el MeshRenderer aquí para que parpadee
        yield return new WaitForSeconds(tiempoInvulnerabilidad);
        esInvulnerable = false;
    }
}