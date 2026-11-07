using System.Collections;
using UnityEngine;

public class PuertaLogica3D : MonoBehaviour
{
    [Tooltip("Distancia que se hundirá la puerta en el suelo")]
    public float distanciaApertura = 1.2f;
    public float velocidad = 4f;

    private Vector3 posicionCerrada;
    private Vector3 posicionAbierta;
    private Coroutine rutinaMovimiento;
    private Collider miCollider;

    void Start()
    {
        posicionCerrada = transform.position;
        posicionAbierta = posicionCerrada - new Vector3(0, distanciaApertura, 0);
        miCollider = GetComponent<Collider>();
    }

    public void CambiarEstado(bool abrir)
    {
        if (rutinaMovimiento != null) StopCoroutine(rutinaMovimiento);
        AudioFX.ReproducirEn(Sonido.Puerta, transform.position, 0.8f, 0.03f);

        // Si la abrimos, apagamos el collider de inmediato para que Jack pueda pasar
        if (abrir) miCollider.enabled = false;

        rutinaMovimiento = StartCoroutine(MoverPuerta(abrir ? posicionAbierta : posicionCerrada, abrir));
    }

    private IEnumerator MoverPuerta(Vector3 destino, bool abriendo)
    {
        while (Vector3.Distance(transform.position, destino) > 0.01f)
        {
            transform.position = Vector3.Lerp(transform.position, destino, Time.deltaTime * velocidad);
            yield return null;
        }
        transform.position = destino;

        // Solo prendemos el collider cuando termine de cerrarse por completo
        if (!abriendo) miCollider.enabled = true;
    }
}