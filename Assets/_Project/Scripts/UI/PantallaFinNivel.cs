using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PantallaFinNivel : MonoBehaviour
{
    [Header("Panel")]
    public CanvasGroup panel;
    public TextMeshProUGUI titulo;
    public TextMeshProUGUI motivo;
    public TextMeshProUGUI estadisticas;
    public TextMeshProUGUI frase;
    public Image retratoLeydi;
    public Image acentoSuperior;

    [Header("Retratos y estrellas")]
    public Sprite retratoVictoria;
    public Sprite retratoDerrota;
    public Image[] estrellas;
    public Sprite estrellaLlena;
    public Sprite estrellaVacia;

    [Header("Botones")]
    public Button botonReintentar;
    public Button botonSalir;

    [Header("Colores")]
    public Color colorVictoria = new Color(0.3f, 1f, 0.55f, 1f);
    public Color colorDerrota = new Color(1f, 0.35f, 0.35f, 1f);

    private GameManager gm;

    void Start()
    {
        gm = GameManager.Instance;
        panel.gameObject.SetActive(false);
        if (gm == null) return;

        gm.OnFinDeNivel += Mostrar;
        if (botonReintentar != null) botonReintentar.onClick.AddListener(gm.Reintentar);
        if (botonSalir != null) botonSalir.onClick.AddListener(gm.SalirDelJuego);
    }

    void OnDestroy()
    {
        if (gm != null) gm.OnFinDeNivel -= Mostrar;
    }

    private void Mostrar(bool victoria, string razon)
    {
        // Este script vive en el mismo objeto que el panel (desactivado al inicio):
        // hay que reactivarlo (con el panel aún transparente) antes de iniciar la corrutina.
        panel.alpha = 0f;
        if (!gameObject.activeInHierarchy) gameObject.SetActive(true);
        StartCoroutine(Secuencia(victoria, razon));
    }

    private IEnumerator Secuencia(bool victoria, string razon)
    {
        Color color = victoria ? colorVictoria : colorDerrota;

        titulo.text = victoria ? "¡SECTOR ASEGURADO!" : "MISIÓN FALLIDA";
        titulo.color = color;
        motivo.text = razon;
        if (acentoSuperior != null) acentoSuperior.color = color;

        if (retratoLeydi != null)
        {
            Sprite s = victoria ? retratoVictoria : retratoDerrota;
            if (s != null) retratoLeydi.sprite = s;
        }

        frase.text = victoria
            ? "¡Excelente trabajo, Jack! Tu nota universitaria está a salvo... por ahora."
            : "Respira, Jack. Analiza la ruta con calma e inténtalo otra vez.";

        estadisticas.text =
            "Movimientos  <color=#7FE9FF>" + gm.movimientosUsados + "/" + gm.movimientosMaximos + "</color>\n" +
            "Residuos segregados  <color=#7FE9FF>" + gm.residuosSegregados + "/" + gm.residuosTotales + "</color>\n" +
            "Vidas restantes  <color=#7FE9FF>" + gm.vidasActuales + "/" + gm.vidasMaximas + "</color>";

        int ganadas = victoria ? gm.CalcularEstrellas() : 0;
        for (int i = 0; i < estrellas.Length; i++)
        {
            estrellas[i].sprite = estrellaVacia;
            estrellas[i].color = new Color(1f, 1f, 1f, 0.35f);
            estrellas[i].gameObject.SetActive(victoria);
        }

        yield return new WaitForSecondsRealtime(0.25f);
        yield return UIFx.Aparecer(panel, 0.35f);

        for (int i = 0; i < ganadas && i < estrellas.Length; i++)
        {
            yield return new WaitForSecondsRealtime(0.25f);
            estrellas[i].sprite = estrellaLlena;
            estrellas[i].color = Color.white;
            yield return UIFx.Pulso(estrellas[i].transform, 1.5f, 0.3f);
        }
    }
}
