using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Fundido de entrada y destello rojo al recibir daño
public class EfectosPantalla : MonoBehaviour
{
    public Image fundidoNegro;
    public Image destelloDano;
    public float duracionFundido = 1.1f;

    private GameManager gm;
    private Coroutine rutinaDestello;

    void Start()
    {
        gm = GameManager.Instance;
        if (gm != null) gm.OnVidaPerdida += Destello;

        if (destelloDano != null) destelloDano.color = new Color(1f, 0.1f, 0.1f, 0f);
        if (fundidoNegro != null) StartCoroutine(FundidoEntrada());
    }

    void OnDestroy()
    {
        if (gm != null) gm.OnVidaPerdida -= Destello;
    }

    private IEnumerator FundidoEntrada()
    {
        fundidoNegro.gameObject.SetActive(true);
        Color c = Color.black;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / duracionFundido;
            c.a = 1f - Mathf.SmoothStep(0f, 1f, t);
            fundidoNegro.color = c;
            yield return null;
        }
        fundidoNegro.gameObject.SetActive(false);
    }

    private void Destello(int vidas)
    {
        if (destelloDano == null) return;
        if (rutinaDestello != null) StopCoroutine(rutinaDestello);
        rutinaDestello = StartCoroutine(RutinaDestello());
    }

    private IEnumerator RutinaDestello()
    {
        Color c = new Color(1f, 0.1f, 0.1f, 0.65f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.55f;
            c.a = Mathf.Lerp(0.65f, 0f, t);
            destelloDano.color = c;
            yield return null;
        }
        c.a = 0f;
        destelloDano.color = c;
    }
}
