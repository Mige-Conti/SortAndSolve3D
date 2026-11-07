using UnityEngine;
using UnityEngine.EventSystems;

// Pequeño crecimiento al pasar el mouse sobre un botón
public class EfectoBoton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public float escalaHover = 1.06f;
    public float velocidad = 14f;

    private float objetivo = 1f;

    void OnEnable()
    {
        objetivo = 1f;
        transform.localScale = Vector3.one;
    }

    public void OnPointerEnter(PointerEventData eventData) { objetivo = escalaHover; }
    public void OnPointerExit(PointerEventData eventData) { objetivo = 1f; }

    void Update()
    {
        float actual = transform.localScale.x;
        float nueva = Mathf.Lerp(actual, objetivo, Time.unscaledDeltaTime * velocidad);
        transform.localScale = new Vector3(nueva, nueva, 1f);
    }
}
