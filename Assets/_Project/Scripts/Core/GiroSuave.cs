using UnityEngine;

// Giro lento continuo (anillos holográficos, carteles, etc.)
public class GiroSuave : MonoBehaviour
{
    public Vector3 velocidadGrados = new Vector3(0f, 45f, 0f);

    void Update()
    {
        transform.Rotate(velocidadGrados * Time.deltaTime, Space.Self);
    }
}
