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
    private JackAnimador animador;

    void Start()
    {
        if (GameManager.Instance != null) vidasMaximas = GameManager.Instance.vidasMaximas;
        vidasActuales = vidasMaximas;
        playerMovement = GetComponent<PlayerMovement3D>();
        animador = GetComponent<JackAnimador>();
    }

    // Recibe las coordenadas 3D de lo que hizo daño (para el retroceso)
    public void RecibirDano(Vector3 posicionAmenaza)
    {
        if (vidasActuales <= 0 || esInvulnerable) return;

        vidasActuales--;
        Debug.Log("¡Jack recibió daño! Vidas restantes: " + vidasActuales);

        // Feedback: sonido, golpe de cámara y chispas rojas
        AudioFX.Reproducir(Sonido.Dano);
        EfectosJuego.Chispas(transform.position + Vector3.up * 0.3f, new Color(2f, 0.3f, 0.25f, 1f));
        if (ControladorCamara.Instancia != null) ControladorCamara.Instancia.Impacto(0.75f);

        if (GameManager.Instance != null) GameManager.Instance.RegistrarDano(vidasActuales);

        if (vidasActuales > 0)
        {
            if (playerMovement != null) playerMovement.AplicarEmpuje(posicionAmenaza);
            if (animador != null) animador.Parpadear(tiempoInvulnerabilidad);
            StartCoroutine(RutinaInvulnerabilidad());
        }
        else
        {
            Debug.Log("¡Jack se quedó sin vidas! Game Over.");
            if (playerMovement != null) playerMovement.enabled = false;
            // La pantalla de derrota la dispara el GameManager desde RegistrarDano
        }
    }

    private IEnumerator RutinaInvulnerabilidad()
    {
        esInvulnerable = true;
        yield return new WaitForSeconds(tiempoInvulnerabilidad);
        esInvulnerable = false;
    }
}
