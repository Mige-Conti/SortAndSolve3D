using System.Collections;
using UnityEngine;

// Utilidades de animación para la interfaz. Todo usa tiempo sin escala
// para que los menús funcionen también con el juego en pausa.
public static class UIFx
{
    public static IEnumerator Fade(CanvasGroup cg, float destino, float duracion)
    {
        float inicio = cg.alpha;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, duracion);
            cg.alpha = Mathf.Lerp(inicio, destino, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        cg.alpha = destino;
    }

    // Aparece con un pequeño rebote de escala
    public static IEnumerator Aparecer(CanvasGroup cg, float duracion)
    {
        cg.gameObject.SetActive(true);
        cg.alpha = 0f;
        cg.interactable = true;
        cg.blocksRaycasts = true;
        Transform tr = cg.transform;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, duracion);
            float k = Mathf.Clamp01(t);
            cg.alpha = k;
            float rebote = 1f + Mathf.Sin(k * Mathf.PI) * 0.04f;
            tr.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, EaseOutBack(k)) * rebote;
            yield return null;
        }
        cg.alpha = 1f;
        tr.localScale = Vector3.one;
    }

    public static IEnumerator Desaparecer(CanvasGroup cg, float duracion)
    {
        cg.interactable = false;
        cg.blocksRaycasts = false;
        yield return Fade(cg, 0f, duracion);
        cg.gameObject.SetActive(false);
    }

    // Golpe de escala (feedback al recibir daño o ganar un punto)
    public static IEnumerator Pulso(Transform tr, float escalaPico, float duracion)
    {
        Vector3 baseScale = Vector3.one;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, duracion);
            float k = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            tr.localScale = baseScale * (1f + (escalaPico - 1f) * k);
            yield return null;
        }
        tr.localScale = baseScale;
    }

    public static IEnumerator Sacudir(RectTransform rt, float fuerza, float duracion)
    {
        Vector2 origen = rt.anchoredPosition;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, duracion);
            float amortiguar = 1f - Mathf.Clamp01(t);
            rt.anchoredPosition = origen + new Vector2(
                Random.Range(-1f, 1f) * fuerza * amortiguar,
                Random.Range(-1f, 1f) * fuerza * amortiguar);
            yield return null;
        }
        rt.anchoredPosition = origen;
    }

    public static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
