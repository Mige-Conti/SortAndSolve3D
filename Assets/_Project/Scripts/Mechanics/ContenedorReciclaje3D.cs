using System.Collections;
using UnityEngine;

public class ContenedorReciclaje3D : MonoBehaviour
{
    [Header("Normativa NTP 900.058:2019")]
    [Tooltip("Escribe el Tag exacto que acepta este tacho (ej. ResiduoPapel)")]
    public string tagResiduoAceptado = "ResiduoPapel";

    private void OnTriggerEnter(Collider other)
    {
        // Ignorar a Jack si pasa cerca; solo evaluar objetos de la capa Basura
        if (other.gameObject.layer != LayerMask.NameToLayer("Basura")) return;

        if (other.CompareTag(tagResiduoAceptado))
        {
            // CLASIFICACIÓN CORRECTA
            Debug.Log("¡Residuo segregado correctamente en el tacho " + gameObject.name + "!");
            AudioFX.ReproducirEn(Sonido.Absorber, transform.position, 0.9f);
            AudioFX.ReproducirEn(Sonido.Ding, transform.position, 1f, 0.02f);
            EfectosJuego.Confeti(transform.position + Vector3.up * 0.8f);
            if (ControladorCamara.Instancia != null) ControladorCamara.Instancia.Impacto(0.2f);
            if (GameManager.Instance != null) GameManager.Instance.ResiduoSegregado();
            StartCoroutine(AbsorberResiduo(other.transform));
        }
        else
        {
            // ERROR DE CLASIFICACIÓN: Rechazo cinético y penalización
            Debug.Log("¡Error normativo! Ese residuo no va en este contenedor.");
            AudioFX.ReproducirEn(Sonido.Error, transform.position, 0.9f);
            if (GameManager.Instance != null) GameManager.Instance.MostrarAviso("¡Error normativo! Ese residuo no va aquí");

            PlayerHealth salud = FindFirstObjectByType<PlayerHealth>();
            if (salud != null)
            {
                salud.RecibirDano(transform.position);
            }
        }
    }

    private IEnumerator AbsorberResiduo(Transform residuo)
    {
        // Desactivar colisiones del residuo mientras desaparece
        residuo.gameObject.layer = LayerMask.NameToLayer("Default");

        Vector3 escalaInicial = residuo.localScale;
        float t = 0f;

        // Efecto visual 3D: el bloque se encoge rápidamente dentro del contenedor
        while (t < 1f)
        {
            t += Time.deltaTime * 6f;
            residuo.localScale = Vector3.Lerp(escalaInicial, Vector3.zero, t);
            yield return null;
        }

        Destroy(residuo.gameObject);

    }
}