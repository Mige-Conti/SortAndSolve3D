using UnityEngine;

public class TrampaAcido3D : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || (other.gameObject.layer == LayerMask.NameToLayer("Basura") && !other.CompareTag("Piedra")))
        {
            AudioFX.ReproducirEn(Sonido.Acido, transform.position, 0.8f);
            EfectosJuego.Rafaga(transform.position + Vector3.up * 0.2f, new Color(0.5f, 2.2f, 0.4f, 1f), 14, 2.4f, 0.1f, 0.7f, 1.2f);
        }
        if (other.CompareTag("Player"))
        {
            PlayerHealth salud = other.GetComponent<PlayerHealth>();
            if (salud != null) salud.RecibirDano(transform.position);
        }
        else if (other.gameObject.layer == LayerMask.NameToLayer("Basura"))
        {
            // NUEVA REGLA: Si el objeto es una Piedra, el ácido lo ignora por completo
            if (other.CompareTag("Piedra")) return;

            Debug.Log("¡El ácido disolvió el bloque de basura!");
            if (other.GetComponent<Rigidbody>() != null && GameManager.Instance != null)
                GameManager.Instance.ResiduoPerdido("El ácido disolvió el residuo.");
            Destroy(other.gameObject);
        }
    }
}