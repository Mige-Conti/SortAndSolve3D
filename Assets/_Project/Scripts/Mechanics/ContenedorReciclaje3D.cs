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
            StartCoroutine(AbsorberResiduo(other.transform));
        }
        else
        {
            // ERROR DE CLASIFICACIÓN: Rechazo cinético y penalización
            Debug.Log("¡Error normativo! Ese residuo no va en este contenedor.");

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

        // NOTA: Aquí conectaremos con el GameManager para restar 1 al contador de basuras restantes
    }
}