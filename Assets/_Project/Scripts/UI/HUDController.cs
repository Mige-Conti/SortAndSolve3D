using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUDController : MonoBehaviour
{
    [Header("Textos")]
    public TextMeshProUGUI textoNivel;
    public TextMeshProUGUI textoSector;
    public TextMeshProUGUI textoMovimientos;
    public TextMeshProUGUI textoResiduos;

    [Header("Vidas")]
    public Image[] corazones;
    public Sprite corazonLleno;
    public Sprite corazonVacio;

    [Header("Barra de movimientos")]
    public Image barraMovimientos;
    public Color colorNormal = new Color(0.25f, 0.9f, 1f, 1f);
    public Color colorAlerta = new Color(1f, 0.75f, 0.2f, 1f);
    public Color colorCritico = new Color(1f, 0.3f, 0.3f, 1f);

    [Header("Botones")]
    public Button botonReintentar;
    public Button botonPausa;

    private GameManager gm;
    private int ultimosMovimientos = -1;

    void Start()
    {
        gm = GameManager.Instance;
        if (gm == null) return;

        gm.OnDatosCambiaron += Refrescar;
        gm.OnVidaPerdida += AnimarVidaPerdida;

        if (botonReintentar != null) botonReintentar.onClick.AddListener(gm.Reintentar);
        if (botonPausa != null) botonPausa.onClick.AddListener(gm.Pausar);

        Refrescar();
    }

    void OnDestroy()
    {
        if (gm == null) return;
        gm.OnDatosCambiaron -= Refrescar;
        gm.OnVidaPerdida -= AnimarVidaPerdida;
    }

    private void Refrescar()
    {
        if (gm == null) return;

        if (textoNivel != null) textoNivel.text = "NIVEL " + gm.numeroNivel.ToString("00");
        if (textoSector != null) textoSector.text = gm.nombreSector.ToUpper();

        if (textoMovimientos != null)
            textoMovimientos.text = "MOVIMIENTOS: " + gm.movimientosUsados.ToString("00") + "/" + gm.movimientosMaximos.ToString("00");

        if (textoResiduos != null)
            textoResiduos.text = "RESIDUOS: " + gm.residuosSegregados + "/" + gm.residuosTotales;

        // Barra y color según cuántos movimientos quedan
        float uso = (float)gm.movimientosUsados / Mathf.Max(1, gm.movimientosMaximos);
        if (barraMovimientos != null)
        {
            barraMovimientos.fillAmount = Mathf.Clamp01(1f - uso);
            barraMovimientos.color = uso > 0.85f ? colorCritico : (uso > 0.65f ? colorAlerta : colorNormal);
        }
        if (textoMovimientos != null)
            textoMovimientos.color = uso > 0.85f ? colorCritico : (uso > 0.65f ? colorAlerta : Color.white);

        if (gm.movimientosUsados != ultimosMovimientos && ultimosMovimientos >= 0 && textoMovimientos != null)
            StartCoroutine(UIFx.Pulso(textoMovimientos.transform, 1.08f, 0.12f));
        ultimosMovimientos = gm.movimientosUsados;

        // Corazones
        if (corazones != null)
        {
            for (int i = 0; i < corazones.Length; i++)
            {
                if (corazones[i] == null) continue;
                bool lleno = i < gm.vidasActuales;
                corazones[i].sprite = lleno ? corazonLleno : corazonVacio;
                corazones[i].color = lleno ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            }
        }
    }

    private void AnimarVidaPerdida(int vidasRestantes)
    {
        if (corazones == null || vidasRestantes < 0 || vidasRestantes >= corazones.Length) return;
        Image perdido = corazones[vidasRestantes];
        if (perdido == null) return;
        StartCoroutine(UIFx.Pulso(perdido.transform, 1.6f, 0.35f));
        StartCoroutine(UIFx.Sacudir(perdido.rectTransform, 8f, 0.35f));
    }
}
