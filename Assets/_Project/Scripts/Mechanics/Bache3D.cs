using System.Collections;
using UnityEngine;

public class Bache3D : MonoBehaviour
{
    private bool estaRelleno = false;

    private void OnTriggerEnter(Collider other)
    {
        if (estaRelleno) return;

        // 1. Si entra cualquier objeto empujable (Capa 7: Basura)
        if (other.gameObject.layer == LayerMask.NameToLayer("Basura"))
        {
            estaRelleno = true;
            StartCoroutine(HundirBloque(other.transform));

            // 2. Lógica de Victoria/Derrota
            if (other.CompareTag("Piedra"))
            {
                Debug.Log("Piedra encajada. Camino seguro.");
            }
            else
            {
                Debug.Log("¡ERROR! Empujaste basura a un bache. TODO: Conectar con UI para Game Over.");
                // Aquí llamaremos al GameManager cuando hagamos la UI
            }
        }
        else if (other.CompareTag("Player"))
        {
            PlayerHealth salud = FindFirstObjectByType<PlayerHealth>();
            if (salud != null) salud.RecibirDano(transform.position);
        }
    }

    private IEnumerator HundirBloque(Transform bloque)
    {
        yield return new WaitForSeconds(0.18f);
        bloque.gameObject.layer = LayerMask.NameToLayer("Default");

        Vector3 posInicial = bloque.position;
        Vector3 posFinal = new Vector3(transform.position.x, -0.4f, transform.position.z);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * 5f;
            bloque.position = Vector3.Lerp(posInicial, posFinal, t);
            yield return null;
        }

        bloque.position = posFinal;
        GetComponent<Collider>().enabled = false;
    }
}