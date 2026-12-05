using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Ajusta la interfaz que ya existe en la escena de juego:
//  - "Salir" pasa a llevar al menú principal
//  - la pantalla final recibe un botón "SIGUIENTE NIVEL"
public class ParchesUI : MonoBehaviour
{
    Button siguiente;

    IEnumerator Start()
    {
        yield return null; // esperar a que los demás scripts conecten sus botones
        GameManager gm = GameManager.Instance;
        if (gm == null) yield break;

        MenuPausa pausa = FindFirstObjectByType<MenuPausa>(FindObjectsInactive.Include);
        if (pausa != null && pausa.botonSalir != null) Rotular(pausa.botonSalir, "MENÚ PRINCIPAL");

        PantallaFinNivel fin = FindFirstObjectByType<PantallaFinNivel>(FindObjectsInactive.Include);
        if (fin != null && fin.botonSalir != null)
        {
            Rotular(fin.botonSalir, "MENÚ");
            if (fin.botonReintentar != null && Progreso.nivelActual < Progreso.TotalNiveles)
            {
                GameObject copia = Instantiate(fin.botonSalir.gameObject, fin.botonSalir.transform.parent);
                copia.name = "Boton_SiguienteNivel";
                siguiente = copia.GetComponent<Button>();
                siguiente.onClick.RemoveAllListeners();
                siguiente.onClick.AddListener(IrAlSiguiente);
                Rotular(siguiente, "SIGUIENTE NIVEL ▶");
                RectTransform rs = fin.botonSalir.GetComponent<RectTransform>();
                RectTransform rr = fin.botonReintentar.GetComponent<RectTransform>();
                RectTransform rn = copia.GetComponent<RectTransform>();
                float ancho = rs.sizeDelta.x;
                float paso = ancho + 40f;
                float x0 = rr.anchoredPosition.x;
                rr.anchoredPosition = new Vector2(x0 - paso * 0.5f, rr.anchoredPosition.y);
                rn.anchoredPosition = new Vector2(x0 + paso * 0.5f, rr.anchoredPosition.y);
                rs.anchoredPosition = new Vector2(x0 + paso * 1.5f, rr.anchoredPosition.y);
                copia.SetActive(false);
                gm.OnFinDeNivel += AlTerminar;
            }
        }
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnFinDeNivel -= AlTerminar;
    }

    void AlTerminar(bool victoria, string motivo)
    {
        if (siguiente != null) StartCoroutine(MostrarSiguiente(victoria));
    }

    IEnumerator MostrarSiguiente(bool victoria)
    {
        yield return new WaitForSecondsRealtime(1.2f);
        if (siguiente != null) siguiente.gameObject.SetActive(victoria);
    }

    void IrAlSiguiente()
    {
        Time.timeScale = 1f;
        Progreso.nivelActual = Mathf.Min(Progreso.TotalNiveles, Progreso.nivelActual + 1);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    static void Rotular(Button b, string texto)
    {
        TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>(true);
        if (t != null) t.text = texto;
    }
}
