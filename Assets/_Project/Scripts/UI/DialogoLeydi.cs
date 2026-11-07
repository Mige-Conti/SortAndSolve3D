using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using TMPro;
using UnityEngine.InputSystem;

// Esta estructura hace que cada frase sea editable desde el Inspector de Unity
[System.Serializable]
public struct LineaDialogo
{
    [TextArea(2, 4)]
    public string texto;
    public Sprite expresionLeydi;
    public AudioClip clipDeVoz;
}

public class DialogoLeydi : MonoBehaviour
{
    [Header("Referencias UI")]
    public GameObject panelDialogo;
    public Image retratoLeydi;
    public TextMeshProUGUI textoLeydi;
    public AudioSource reproductorVoz;

    [Header("Extras de presentación")]
    public CanvasGroup grupoPanel;
    public TextMeshProUGUI textoNombre;
    public RectTransform indicadorContinuar;
    public Volume volumenDesenfoque;

    [Header("Configuración")]
    public float velocidadTexto = 0.04f;
    public string nombrePersonaje = "Leydi";
    public float velocidadDesenfoque = 4f;

    private LineaDialogo[] lineasActuales;
    private int indiceLinea = 0;
    private bool escribiendo = false;
    private System.Action alTerminar;
    private int frameApertura = -1;
    private float pesoObjetivo = 0f;
    private Coroutine rutinaApertura;
    private Coroutine rutinaEscritura;
    private VozHolografica vozHolo;
    private bool lineaConVoz;

    void Start()
    {
        panelDialogo.SetActive(false);
        if (textoNombre != null) textoNombre.text = nombrePersonaje;
        if (volumenDesenfoque != null) volumenDesenfoque.weight = 0f;
    }

    public void IniciarConversacion(LineaDialogo[] nuevasLineas, System.Action callback)
    {
        if (nuevasLineas == null || nuevasLineas.Length == 0)
        {
            if (callback != null) callback();
            return;
        }

        if (vozHolo == null) vozHolo = VozHolografica.Buscar();
        if (vozHolo != null) vozHolo.Anunciar();

        lineasActuales = nuevasLineas;
        indiceLinea = 0;
        alTerminar = callback;
        frameApertura = Time.frameCount;
        pesoObjetivo = 1f;

        panelDialogo.SetActive(true);
        if (grupoPanel != null)
        {
            if (rutinaApertura != null) StopCoroutine(rutinaApertura);
            rutinaApertura = StartCoroutine(UIFx.Aparecer(grupoPanel, 0.3f));
        }

        if (GameManager.Instance != null) GameManager.Instance.EstablecerEstado(EstadoJuego.Dialogo);

        MostrarLineaActual();
    }

    private void MostrarLineaActual()
    {
        LineaDialogo linea = lineasActuales[indiceLinea];

        // 1. Cambiar la cara de Leydi si se asignó una en el Inspector
        if (linea.expresionLeydi != null && retratoLeydi != null)
            retratoLeydi.sprite = linea.expresionLeydi;

        // 2. La voz sale de la tableta (3D); si no existe, usa el reproductor de la interfaz
        lineaConVoz = linea.clipDeVoz != null;
        if (vozHolo != null)
        {
            vozHolo.Hablar(linea.clipDeVoz);
        }
        else if (reproductorVoz != null)
        {
            reproductorVoz.Stop();
            if (linea.clipDeVoz != null)
            {
                reproductorVoz.clip = linea.clipDeVoz;
                reproductorVoz.Play();
            }
        }

        // 3. Escribir el texto letra por letra
        if (rutinaEscritura != null) StopCoroutine(rutinaEscritura);
        rutinaEscritura = StartCoroutine(EscribirTexto(linea.texto));
    }

    private IEnumerator EscribirTexto(string texto)
    {
        escribiendo = true;
        if (indicadorContinuar != null) indicadorContinuar.gameObject.SetActive(false);

        textoLeydi.text = texto;
        textoLeydi.maxVisibleCharacters = 0;
        textoLeydi.ForceMeshUpdate();
        int total = textoLeydi.textInfo.characterCount;

        for (int i = 1; i <= total; i++)
        {
            textoLeydi.maxVisibleCharacters = i;
            // Sin voz grabada, cada par de letras suena como una teclita
            if (!lineaConVoz && i % 2 == 0) AudioFX.Reproducir(Sonido.Tecla, 0.5f, 0.2f);
            yield return new WaitForSeconds(velocidadTexto);
        }

        textoLeydi.maxVisibleCharacters = 99999;
        escribiendo = false;
        rutinaEscritura = null;
        if (indicadorContinuar != null) indicadorContinuar.gameObject.SetActive(true);
    }

    private bool PulsoAvanzar()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return false;
        return kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
    }

    void Update()
    {
        // Desenfoque del escenario 3D mientras Leydi habla
        if (volumenDesenfoque != null)
            volumenDesenfoque.weight = Mathf.MoveTowards(volumenDesenfoque.weight, pesoObjetivo, Time.unscaledDeltaTime * velocidadDesenfoque);

        // Flechita "continuar" con latido suave
        if (indicadorContinuar != null && indicadorContinuar.gameObject.activeSelf)
        {
            float s = 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.12f;
            indicadorContinuar.localScale = new Vector3(s, s, 1f);
        }

        if (!panelDialogo.activeSelf) return;

        // El retrato de Leydi "habla": late con el volumen de su voz
        if (retratoLeydi != null && vozHolo != null)
        {
            float k = vozHolo.Hablando ? vozHolo.Nivel : 0f;
            float escala = 1f + k * 0.045f;
            retratoLeydi.rectTransform.localScale = new Vector3(escala, escala, 1f);
        }

        if (Time.frameCount == frameApertura) return; // la misma "E" que abrió el diálogo no cuenta

        if (PulsoAvanzar())
        {
            AudioFX.Reproducir(Sonido.Clic, 0.6f, 0.04f);

            if (escribiendo)
            {
                // Si aún se está escribiendo, muestra toda la frase de golpe
                if (rutinaEscritura != null) StopCoroutine(rutinaEscritura);
                rutinaEscritura = null;
                textoLeydi.maxVisibleCharacters = 99999;
                escribiendo = false;
                if (indicadorContinuar != null) indicadorContinuar.gameObject.SetActive(true);
            }
            else
            {
                // Pasar a la siguiente frase de la lista
                indiceLinea++;
                if (indiceLinea < lineasActuales.Length)
                {
                    MostrarLineaActual();
                }
                else
                {
                    // Se acabaron las frases: detener voz, cerrar UI y liberar cámara/jugador
                    if (vozHolo != null) vozHolo.Callar();
                    if (reproductorVoz != null) reproductorVoz.Stop();
                    pesoObjetivo = 0f;
                    if (retratoLeydi != null) retratoLeydi.rectTransform.localScale = Vector3.one;
                    panelDialogo.SetActive(false);
                    if (GameManager.Instance != null) GameManager.Instance.EstablecerEstado(EstadoJuego.Jugando);
                    if (alTerminar != null) alTerminar();
                }
            }
        }
    }
}
