using UnityEngine;

// Parpadeo sutil para farolas y luces de neón
public class ParpadeoLuz : MonoBehaviour
{
    public float intensidadBase = 6f;
    public float variacion = 0.6f;
    public float velocidad = 3f;
    public float probabilidadApagon = 0f;

    private Light luz;
    private float semilla;

    void Start()
    {
        luz = GetComponent<Light>();
        semilla = Random.value * 100f;
    }

    void Update()
    {
        if (luz == null) return;
        float ruido = Mathf.PerlinNoise(semilla, Time.time * velocidad) - 0.5f;
        float valor = intensidadBase + ruido * 2f * variacion;
        if (probabilidadApagon > 0f && Random.value < probabilidadApagon * Time.deltaTime) valor *= 0.2f;
        luz.intensity = valor;
    }
}
