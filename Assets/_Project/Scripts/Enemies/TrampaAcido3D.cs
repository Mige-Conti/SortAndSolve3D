using UnityEngine;

public class TrampaAcido3D : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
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
            Destroy(other.gameObject);
        }
    }
}