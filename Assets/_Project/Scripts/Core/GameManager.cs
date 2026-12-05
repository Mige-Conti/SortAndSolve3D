using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum EstadoJuego { Dialogo, Jugando, Pausa, Victoria, Derrota }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Datos del Nivel")]
    public int numeroNivel = 1;
    public string nombreSector = "Callejón Norte";
    public int movimientosMaximos = 35;
    public int vidasMaximas = 3;

    [Header("Estado (solo lectura)")]
    public EstadoJuego estado = EstadoJuego.Jugando;
    public int movimientosUsados;
    public int vidasActuales;
    public int residuosTotales;
    public int residuosSegregados;

    // Eventos que escucha la interfaz
    public event Action OnDatosCambiaron;
    public event Action<int> OnVidaPerdida;
    public event Action<string> OnAviso;
    public event Action<bool, string> OnFinDeNivel; // (victoria, motivo)
    public event Action<bool> OnPausa;

    private bool finalizado;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
    }

    void Start()
    {
        vidasActuales = vidasMaximas;
        ContarResiduos();
        OnDatosCambiaron?.Invoke();
    }

    private void ContarResiduos()
    {
        residuosTotales = 0;
        int capaBasura = LayerMask.NameToLayer("Basura");
        Transform[] todos = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        foreach (Transform t in todos)
        {
            if (t.gameObject.layer == capaBasura && !t.CompareTag("Piedra") && t.GetComponent<Rigidbody>() != null)
                residuosTotales++;
        }
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.rKey.wasPressedThisFrame && estado != EstadoJuego.Dialogo) Reintentar();

        if ((kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame) && !finalizado)
        {
            if (estado == EstadoJuego.Pausa) Reanudar();
            else if (estado == EstadoJuego.Jugando) Pausar();
        }
    }

    // ---------- Flujo de estados ----------
    public void EstablecerEstado(EstadoJuego nuevo)
    {
        estado = nuevo;
    }

    public void Pausar()
    {
        if (finalizado) return;
        estado = EstadoJuego.Pausa;
        Time.timeScale = 0f;
        OnPausa?.Invoke(true);
    }

    public void Reanudar()
    {
        estado = EstadoJuego.Jugando;
        Time.timeScale = 1f;
        OnPausa?.Invoke(false);
    }

    public void Reintentar()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Vuelve al menú principal (si existe en el Build); si no, cierra el juego.
    public void SalirDelJuego()
    {
        Time.timeScale = 1f;
        if (Application.CanStreamedLevelBeLoaded(Progreso.EscenaMenu))
        {
            SceneManager.LoadScene(Progreso.EscenaMenu);
            return;
        }
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------- Reglas del juego ----------
    public void RegistrarPaso()
    {
        if (finalizado) return;
        movimientosUsados++;
        OnDatosCambiaron?.Invoke();

        if (movimientosUsados >= movimientosMaximos)
            StartCoroutine(RevisarSinMovimientos());
    }

    private IEnumerator RevisarSinMovimientos()
    {
        // Margen para que el último paso alcance a segregar el residuo
        yield return new WaitForSeconds(1.2f);
        if (!finalizado) Terminar(false, "Te quedaste sin movimientos.");
    }

    public void RegistrarDano(int vidasRestantes)
    {
        vidasActuales = vidasRestantes;
        OnDatosCambiaron?.Invoke();
        OnVidaPerdida?.Invoke(vidasRestantes);

        if (vidasRestantes <= 0)
            Terminar(false, "El traje de Jack se quedó sin energía.");
    }

    public void ResiduoSegregado()
    {
        if (finalizado) return;
        residuosSegregados++;
        OnDatosCambiaron?.Invoke();
        MostrarAviso("Residuo segregado correctamente");

        if (residuosSegregados >= residuosTotales)
            StartCoroutine(VictoriaConRetraso());
    }

    private IEnumerator VictoriaConRetraso()
    {
        yield return new WaitForSeconds(0.9f);
        if (!finalizado) Terminar(true, "Sector asegurado.");
    }

    public void ResiduoPerdido(string motivo)
    {
        if (finalizado) return;
        MostrarAviso(motivo);
        StartCoroutine(DerrotaConRetraso(motivo));
    }

    private IEnumerator DerrotaConRetraso(string motivo)
    {
        yield return new WaitForSeconds(1.4f);
        if (!finalizado) Terminar(false, motivo);
    }

    public void MostrarAviso(string mensaje)
    {
        OnAviso?.Invoke(mensaje);
    }

    private void Terminar(bool victoria, string motivo)
    {
        if (finalizado) return;
        finalizado = true;
        estado = victoria ? EstadoJuego.Victoria : EstadoJuego.Derrota;

        PlayerMovement3D jugador = FindFirstObjectByType<PlayerMovement3D>();
        if (jugador != null) jugador.enabled = false;

        if (victoria) Progreso.RegistrarVictoria(numeroNivel, CalcularEstrellas());
        AudioFX.Reproducir(victoria ? Sonido.Victoria : Sonido.Derrota);
        OnFinDeNivel?.Invoke(victoria, motivo);
    }

    // Estrellas según eficiencia de movimientos y vidas conservadas
    public int CalcularEstrellas()
    {
        float uso = (float)movimientosUsados / Mathf.Max(1, movimientosMaximos);
        int estrellas = 1;
        if (uso <= 0.95f) estrellas++;
        if (uso <= 0.85f && vidasActuales >= vidasMaximas) estrellas++;
        return estrellas;
    }
}
