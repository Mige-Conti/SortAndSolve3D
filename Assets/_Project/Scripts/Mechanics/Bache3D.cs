using System.Collections;
using UnityEngine;

public class Bache3D : MonoBehaviour
{
    private bool estaRelleno = false;
    public bool EstaRelleno { get { return estaRelleno; } }

    private void OnTriggerEnter(Collider other)
    {
        if (estaRelleno) return;

        // 1. Si entra cualquier objeto empujable (Capa 7: Basura)
        if (other.gameObject.layer == LayerMask.NameToLayer("Basura"))
        {
            estaRelleno = true;
            AudioFX.ReproducirEn(Sonido.Hundir, transform.position, 0.9f);
            EfectosJuego.Rafaga(transform.position + Vector3.up * 0.2f, new Color(0.5f, 0.45f, 0.4f, 1f), 12, 2f, 0.12f, 0.6f, 2f);
            StartCoroutine(HundirBloque(other.transform));

            // 2. Lógica de Victoria/Derrota
            if (other.CompareTag("Piedra"))
            {
                Debug.Log("Piedra encajada. Camino seguro.");
                if (GameManager.Instance != null) GameManager.Instance.MostrarAviso("Bache rellenado: camino seguro");
            }
            else
            {
                Debug.Log("¡ERROR! Empujaste basura a un bache.");
                if (GameManager.Instance != null) GameManager.Instance.ResiduoPerdido("El residuo cayó al bache y ya no se puede recuperar.");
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