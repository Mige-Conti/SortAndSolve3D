using UnityEngine;

// La voz de Leydi SALE DE LA TABLETA: sonido 3D con eco holográfico, y la tableta "habla":
// los anillos holográficos laten y la luz pulsa con el volumen de la voz.
// Mientras habla, la música de fondo baja de volumen.
public class VozHolografica : MonoBehaviour
{
    public AudioSource fuente;
    public float alturaEmision = 1.1f;

    private Transform anilloA, anilloB;
    private Vector3 escalaA, escalaB;
    private Light luz;
    private float luzBase;
    private readonly float[] muestras = new float[256];
    private float nivel;
    private bool hablando;

    // Volumen suavizado de la voz (0..1), lo usa también el retrato de Leydi
    public float Nivel { get { return nivel; } }
    public bool Hablando { get { return hablando && fuente != null && fuente.isPlaying; } }

    public static VozHolografica Buscar()
    {
        return FindFirstObjectByType<VozHolografica>();
    }

    void Awake()
    {
        if (fuente == null) fuente = CrearFuente();

        Transform[] hijos = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < hijos.Length; i++)
        {
            if (hijos[i].name == "dec_AnilloHolo") anilloA = hijos[i];
            else if (hijos[i].name == "dec_AnilloHolo_2") anilloB = hijos[i];
        }
        if (anilloA != null) escalaA = anilloA.localScale;
        if (anilloB != null) escalaB = anilloB.localScale;

        luz = GetComponentInChildren<Light>(true);
        if (luz != null) luzBase = luz.intensity;
    }

    private AudioSource CrearFuente()
    {
        GameObject go = new GameObject("Voz_Leydi_3D");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, alturaEmision, 0f);

        AudioSource a = go.AddComponent<AudioSource>();
        a.playOnAwake = false;
        a.loop = false;
        a.spatialBlend = 0.65f;           // suena desde la tableta, pero sin perderse
        a.rolloffMode = AudioRolloffMode.Linear;
        a.minDistance = 10f;
        a.maxDistance = 45f;
        a.dopplerLevel = 0f;
        a.spread = 40f;

        // Efecto "holograma": un toque metálico y eco corto
        AudioHighPassFilter pasaAltos = go.AddComponent<AudioHighPassFilter>();
        pasaAltos.cutoffFrequency = 180f;

        AudioChorusFilter coro = go.AddComponent<AudioChorusFilter>();
        coro.dryMix = 0.8f;
        coro.wetMix1 = 0.25f;
        coro.wetMix2 = 0.0f;
        coro.wetMix3 = 0.0f;
        coro.delay = 30f;
        coro.rate = 0.7f;
        coro.depth = 0.04f;

        AudioEchoFilter eco = go.AddComponent<AudioEchoFilter>();
        eco.delay = 110f;
        eco.decayRatio = 0.25f;
        eco.dryMix = 1f;
        eco.wetMix = 0.22f;

        return a;
    }

    public void Hablar(AudioClip clip)
    {
        if (fuente == null) return;
        fuente.Stop();
        hablando = true;
        AudioFX.BajarMusica(true);

        if (clip == null) { hablando = false; return; }
        fuente.clip = clip;
        fuente.volume = 1f;
        fuente.Play();
    }

    public void Anunciar()
    {
        // Pequeño "bip" de conexión al abrir la conversación
        AudioFX.ReproducirEn(Sonido.Holograma, transform.position + Vector3.up * alturaEmision, 0.9f, 0f);
    }

    public void Callar()
    {
        hablando = false;
        if (fuente != null) fuente.Stop();
        AudioFX.BajarMusica(false);
    }

    void Update()
    {
        float objetivo = 0f;
        if (fuente != null && fuente.isPlaying)
        {
            fuente.GetOutputData(muestras, 0);
            float suma = 0f;
            for (int i = 0; i < muestras.Length; i++) suma += muestras[i] * muestras[i];
            objetivo = Mathf.Clamp01(Mathf.Sqrt(suma / muestras.Length) * 5f);
        }
        nivel = Mathf.Lerp(nivel, objetivo, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 18f));

        // Los anillos holográficos laten con la voz
        if (anilloA != null) anilloA.localScale = escalaA * (1f + nivel * 0.55f);
        if (anilloB != null) anilloB.localScale = escalaB * (1f + nivel * 0.8f);
        if (luz != null) luz.intensity = luzBase + nivel * 5f;
    }
}
