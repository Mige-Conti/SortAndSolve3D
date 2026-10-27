using UnityEngine;

public class PatrullaRata3D : MonoBehaviour
{
    [Tooltip("Arrastra aquí los objetos vacíos que servirán de ruta")]
    public Transform[] waypoints;
    public float velocidad = 3f;
    private int indiceActual = 0;

    void Update()
    {
        if (waypoints.Length == 0) return;

        Transform destino = waypoints[indiceActual];

        // Moverse hacia el punto actual
        transform.position = Vector3.MoveTowards(transform.position, destino.position, velocidad * Time.deltaTime);

        // Rotar para mirar hacia el destino
        Vector3 direccion = (destino.position - transform.position).normalized;
        if (direccion != Vector3.zero) transform.forward = direccion;

        // Cambiar de punto al llegar
        if (Vector3.Distance(transform.position, destino.position) < 0.01f)
        {
            indiceActual = (indiceActual + 1) % waypoints.Length;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerHealth salud = other.GetComponent<PlayerHealth>();
            if (salud != null) salud.RecibirDano(transform.position);
        }
    }
}