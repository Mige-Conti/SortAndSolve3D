using UnityEngine;
using UnityEngine.UI;

public class MenuPausa : MonoBehaviour
{
    public CanvasGroup panel;
    public Button botonContinuar;
    public Button botonReintentar;
    public Button botonSalir;

    private GameManager gm;
    private Coroutine rutina;

    void Start()
    {
        gm = GameManager.Instance;
        panel.gameObject.SetActive(false);
        if (gm == null) return;

        gm.OnPausa += AlCambiarPausa;
        if (botonContinuar != null) botonContinuar.onClick.AddListener(gm.Reanudar);
        if (botonReintentar != null) botonReintentar.onClick.AddListener(gm.Reintentar);
        if (botonSalir != null) botonSalir.onClick.AddListener(gm.SalirDelJuego);
    }

    void OnDestroy()
    {
        if (gm != null) gm.OnPausa -= AlCambiarPausa;
    }

    private void AlCambiarPausa(bool pausado)
    {
        // Este script vive en el mismo objeto que el panel (apagado al inicio): hay que
        // encenderlo (con el panel transparente) antes de iniciar la animación.
        if (!gameObject.activeInHierarchy)
        {
            if (!pausado) return;
            panel.alpha = 0f;
            gameObject.SetActive(true);
        }
        if (rutina != null) StopCoroutine(rutina);
        rutina = StartCoroutine(pausado ? UIFx.Aparecer(panel, 0.22f) : UIFx.Desaparecer(panel, 0.15f));
    }
}
