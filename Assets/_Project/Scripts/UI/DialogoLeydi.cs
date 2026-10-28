using System.Collections;
using UnityEngine;
using UnityEngine.UI;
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

    [Header("Configuración")]
    public float velocidadTexto = 0.04f;

    private LineaDialogo[] lineasActuales;
    private int indiceLinea = 0;
    private bool escribiendo = false;
    private System.Action alTerminar;

    void Start()
    {
        panelDialogo.SetActive(false);
    }

    public void IniciarConversacion(LineaDialogo[] nuevasLineas, System.Action callback)
    {
        if (nuevasLineas == null || nuevasLineas.Length == 0)
        {
            callback?.Invoke();
            return;
        }

        lineasActuales = nuevasLineas;
        indiceLinea = 0;
        alTerminar = callback;
        panelDialogo.SetActive(true);

        MostrarLineaActual();
    }

    private void MostrarLineaActual()
    {
        LineaDialogo linea = lineasActuales[indiceLinea];

        // 1. Cambiar la cara de Leydi si se asignó una en el Inspector
        if (linea.expresionLeydi != null)
            retratoLeydi.sprite = linea.expresionLeydi;

        // 2. Reproducir el clip de voz de esta frase
        if (reproductorVoz != null)
        {
            reproductorVoz.Stop();
            if (linea.clipDeVoz != null)
            {
                reproductorVoz.clip = linea.clipDeVoz;
                reproductorVoz.Play();
            }
        }

        // 3. Escribir el texto letra por letra
        StopAllCoroutines();
        StartCoroutine(EscribirTexto(linea.texto));
    }

    private IEnumerator EscribirTexto(string texto)
    {
        escribiendo = true;
        textoLeydi.text = "";
        foreach (char letra in texto.ToCharArray())
        {
            textoLeydi.text += letra;
            yield return new WaitForSeconds(velocidadTexto);
        }
        escribiendo = false;
    }

    void Update()
    {
        if (panelDialogo.activeSelf && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (escribiendo)
            {
                // Si aún se está escribiendo, muestra toda la frase de golpe
                StopAllCoroutines();
                textoLeydi.text = lineasActuales[indiceLinea].texto;
                escribiendo = false;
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
                    if (reproductorVoz != null) reproductorVoz.Stop();
                    panelDialogo.SetActive(false);
                    alTerminar?.Invoke();
                }
            }
        }
    }
}