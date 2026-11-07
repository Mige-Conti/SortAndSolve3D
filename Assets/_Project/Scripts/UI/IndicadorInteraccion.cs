using UnityEngine;

// Hace que el aviso "[E]" flotante mire a la cámara y suba y baje suavemente
public class IndicadorInteraccion : MonoBehaviour
{
    public float amplitud = 0.08f;
    public float velocidad = 2.5f;

    private Vector3 posBase;
    private Camera cam;

    void Start()
    {
        posBase = transform.localPosition;
        cam = Camera.main;
    }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (cam != null)
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);

        transform.localPosition = posBase + Vector3.up * Mathf.Sin(Time.time * velocidad) * amplitud;
    }
}
