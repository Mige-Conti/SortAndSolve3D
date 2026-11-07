using UnityEngine;

public class PlacaPresion3D : MonoBehaviour
{
    [Tooltip("Arrastra aquí el objeto Puerta de la jerarquía")]
    public PuertaLogica3D puertaConectada;

    // Llevamos un conteo por si entran dos objetos a la vez
    private int objetosSobrePlaca = 0;
    private Vector3 posicionOriginal;

    void Start()
    {
        posicionOriginal = transform.position;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Solo reacciona a Piedras o Basura
        if (other.gameObject.layer == LayerMask.NameToLayer("Basura"))
        {
            objetosSobrePlaca++;
            if (objetosSobrePlaca == 1 && puertaConectada != null)
            {
                puertaConectada.CambiarEstado(true); // Abrir puerta
                AudioFX.ReproducirEn(Sonido.Placa, transform.position, 0.9f);
                transform.position = posicionOriginal - new Vector3(0, 0.05f, 0); // Efecto de botón presionado
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("Basura"))
        {
            objetosSobrePlaca--;
            if (objetosSobrePlaca <= 0 && puertaConectada != null)
            {
                objetosSobrePlaca = 0;
                puertaConectada.CambiarEstado(false); // Cerrar puerta
                AudioFX.ReproducirEn(Sonido.Placa, transform.position, 0.6f);
                transform.position = posicionOriginal; // Botón sube
            }
        }
    }
}