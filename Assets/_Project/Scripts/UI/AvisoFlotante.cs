using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

// Mensajes cortos de feedback ("Residuo segregado", "¡Error normativo!", etc.)
public class AvisoFlotante : MonoBehaviour
{
    public CanvasGroup grupo;
    public TextMeshProUGUI texto;
    public float duracion = 1.8f;

    private readonly Queue<string> cola = new Queue<string>();
    private bool mostrando;
    private GameManager gm;

    void Start()
    {
        gm = GameManager.Instance;
        grupo.alpha = 0f;
        if (gm != null) gm.OnAviso += Encolar;
    }

    void OnDestroy()
    {
        if (gm != null) gm.OnAviso -= Encolar;
    }

    private void Encolar(string mensaje)
    {
        cola.Enqueue(mensaje);
        if (!mostrando) StartCoroutine(Procesar());
    }

    private IEnumerator Procesar()
    {
        mostrando = true;
        while (cola.Count > 0)
        {
            texto.text = cola.Dequeue();
            yield return UIFx.Aparecer(grupo, 0.2f);
            grupo.blocksRaycasts = false;
            yield return new WaitForSecondsRealtime(duracion);
            yield return UIFx.Fade(grupo, 0f, 0.25f);
        }
        mostrando = false;
    }
}
