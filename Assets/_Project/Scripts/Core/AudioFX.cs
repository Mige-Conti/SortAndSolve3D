using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum Sonido
{
    Paso, Empujar, Ding, Error, Dano, Puerta, Placa, Hundir,
    Tecla, Holograma, Ruta, Victoria, Derrota, Clic, Absorber, Acido
}

// Todos los sonidos y la música se sintetizan por código al iniciar el juego:
// no hace falta importar ningún archivo de audio. Se crea solo en cualquier escena.
public class AudioFX : MonoBehaviour
{
    const int FS = 22050;

    static AudioFX instancia;
    static bool cerrando;

    public static AudioFX Instancia
    {
        get
        {
            if (instancia == null && !cerrando) Crear();
            return instancia;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        instancia = null;
        cerrando = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        if (instancia != null || cerrando) return;
        GameObject go = new GameObject("AudioFX");
        DontDestroyOnLoad(go);
        instancia = go.AddComponent<AudioFX>();
    }

    // ---------------- API estática (segura aunque no exista la instancia)
    public static void Reproducir(Sonido s, float volumen = 1f, float variacionTono = 0.06f)
    {
        AudioFX a = Instancia;
        if (a != null) a.Tocar(s, false, Vector3.zero, volumen, variacionTono);
    }

    public static void ReproducirEn(Sonido s, Vector3 posicion, float volumen = 1f, float variacionTono = 0.06f)
    {
        AudioFX a = Instancia;
        if (a != null) a.Tocar(s, true, posicion, volumen, variacionTono);
    }

    // Baja la música mientras habla Leydi
    public static void BajarMusica(bool bajar)
    {
        AudioFX a = Instancia;
        if (a != null) a.ducking = bajar;
    }

    // ---------------- estado
    [Range(0f, 1f)] public float volumenEfectos = 0.9f;
    [Range(0f, 1f)] public float volumenMusica = 0.32f;

    readonly Dictionary<Sonido, AudioClip> clips = new Dictionary<Sonido, AudioClip>();
    AudioSource[] pool;
    int siguiente;
    AudioSource musica;
    bool ducking;
    System.Random rng = new System.Random(4242);

    delegate float Gen(float t);

    void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        instancia = this;
        GenerarSonidos();

        pool = new AudioSource[12];
        for (int i = 0; i < pool.Length; i++)
        {
            GameObject go = new GameObject("Sfx_" + i);
            go.transform.SetParent(transform, false);
            AudioSource a = go.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 0f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 8f;
            a.maxDistance = 60f;
            pool[i] = a;
        }

        GameObject m = new GameObject("Musica");
        m.transform.SetParent(transform, false);
        musica = m.AddComponent<AudioSource>();
        musica.clip = CrearMusica();
        musica.loop = true;
        musica.playOnAwake = false;
        musica.spatialBlend = 0f;
        musica.volume = 0f;
        musica.Play();
    }

    void OnApplicationQuit() { cerrando = true; }

    void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }

    void Update()
    {
        if (musica == null) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.mKey.wasPressedThisFrame)
        {
            musica.mute = !musica.mute;
            if (GameManager.Instance != null)
                GameManager.Instance.MostrarAviso(musica.mute ? "Música desactivada  [M]" : "Música activada  [M]");
        }

        float objetivo = ducking ? volumenMusica * 0.3f : volumenMusica;
        musica.volume = Mathf.MoveTowards(musica.volume, objetivo, Time.unscaledDeltaTime * 0.5f);
    }

    void Tocar(Sonido s, bool espacial, Vector3 pos, float vol, float variacion)
    {
        AudioClip c;
        if (pool == null || !clips.TryGetValue(s, out c)) return;
        AudioSource a = pool[siguiente];
        siguiente = (siguiente + 1) % pool.Length;
        a.Stop();
        a.clip = c;
        a.volume = Mathf.Clamp01(vol * volumenEfectos);
        a.pitch = 1f + (float)(rng.NextDouble() * 2.0 - 1.0) * variacion;
        if (espacial)
        {
            a.transform.position = pos;
            a.spatialBlend = 0.5f;
        }
        else a.spatialBlend = 0f;
        a.Play();
    }

    // ---------------- síntesis de efectos
    float R() { return (float)(rng.NextDouble() * 2.0 - 1.0); }

    AudioClip Clip(string nombre, float dur, Gen g)
    {
        int n = Mathf.CeilToInt(dur * FS);
        float[] d = new float[n];
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(g(i / (float)FS), -1f, 1f);
        AudioClip c = AudioClip.Create(nombre, n, 1, FS, false);
        c.SetData(d, 0);
        return c;
    }

    static float Env(float t, float dur, float ataque)
    {
        return Mathf.Clamp01(t / Mathf.Max(0.0005f, ataque)) * Mathf.Clamp01((dur - t) / Mathf.Max(0.01f, dur * 0.35f));
    }

    static float Seno(float f, float t) { return Mathf.Sin(2f * Mathf.PI * f * t); }

    void GenerarSonidos()
    {
        float TAU = 2f * Mathf.PI;

        // Pisada suave: golpe grave + ruido filtrado
        float lp1 = 0f;
        clips[Sonido.Paso] = Clip("Paso", 0.14f, t =>
        {
            lp1 += (R() - lp1) * 0.08f;
            return (lp1 * 2.2f + Seno(85f, t) * 0.7f) * Mathf.Exp(-t * 38f) * 0.9f;
        });

        // Arrastre de caja
        float lp2 = 0f;
        clips[Sonido.Empujar] = Clip("Empujar", 0.32f, t =>
        {
            lp2 += (R() - lp2) * 0.25f;
            float trem = 0.6f + 0.4f * Seno(28f, t);
            return (lp2 * 1.6f * trem + Seno(55f, t) * 0.35f) * Env(t, 0.32f, 0.02f) * 0.8f;
        });

        // Residuo segregado: arpegio brillante
        float[] notasDing = { 880f, 1108.7f, 1318.5f };
        clips[Sonido.Ding] = Clip("Ding", 0.75f, t =>
        {
            float v = 0f;
            for (int k = 0; k < notasDing.Length; k++)
            {
                float dt = t - k * 0.07f;
                if (dt < 0f) continue;
                v += (Seno(notasDing[k], dt) + 0.3f * Seno(notasDing[k] * 2f, dt)) * Mathf.Exp(-dt * 6f);
            }
            return v * 0.3f;
        });

        // Error: zumbido descendente
        float faseErr = 0f;
        clips[Sonido.Error] = Clip("Error", 0.4f, t =>
        {
            faseErr += TAU * (170f - 60f * t) / FS;
            float cuadrada = Mathf.Sign(Mathf.Sin(faseErr));
            return (cuadrada * 0.45f + Mathf.Sin(faseErr) * 0.55f) * Env(t, 0.4f, 0.01f) * 0.32f;
        });

        // Daño: golpe + caída de tono
        float lp3 = 0f;
        float faseDano = 0f;
        clips[Sonido.Dano] = Clip("Dano", 0.45f, t =>
        {
            lp3 += (R() - lp3) * 0.3f;
            faseDano += TAU * (260f * Mathf.Exp(-t * 3f) + 60f) / FS;
            return (lp3 * Mathf.Exp(-t * 10f) * 1.4f + Mathf.Sin(faseDano) * Mathf.Exp(-t * 5f)) * 0.55f;
        });

        // Puerta hidráulica
        float lp4 = 0f;
        float fasePuerta = 0f;
        clips[Sonido.Puerta] = Clip("Puerta", 0.7f, t =>
        {
            lp4 += (R() - lp4) * 0.1f;
            fasePuerta += TAU * (110f - 60f * (t / 0.7f)) / FS;
            float sus = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.55f));
            float golpe = t > 0.55f ? Seno(70f, t - 0.55f) * Mathf.Exp(-(t - 0.55f) * 30f) : 0f;
            return (lp4 * 1.2f * sus + Mathf.Sin(fasePuerta) * 0.4f * sus + golpe * 0.8f) * 0.5f;
        });

        // Placa de presión: doble clic
        clips[Sonido.Placa] = Clip("Placa", 0.18f, t =>
        {
            float a = Seno(1400f, t) * Mathf.Exp(-t * 60f);
            float b = t > 0.06f ? Seno(900f, t - 0.06f) * Mathf.Exp(-(t - 0.06f) * 50f) : 0f;
            return (a + b) * 0.4f;
        });

        // Algo cae al bache
        float faseHund = 0f;
        clips[Sonido.Hundir] = Clip("Hundir", 0.4f, t =>
        {
            faseHund += TAU * (520f * Mathf.Exp(-t * 5f) + 80f) / FS;
            return Mathf.Sin(faseHund) * Mathf.Exp(-t * 5f) * 0.45f;
        });

        // Letra del diálogo
        clips[Sonido.Tecla] = Clip("Tecla", 0.045f, t => Seno(880f, t) * (1f - t / 0.045f) * 0.22f);

        // Activación holográfica
        float faseHolo = 0f;
        float faseHolo2 = 0f;
        clips[Sonido.Holograma] = Clip("Holograma", 1f, t =>
        {
            float f = 300f + 900f * t * t + Seno(9f, t) * 14f;
            faseHolo += TAU * f / FS;
            faseHolo2 += TAU * f * 1.5f / FS;
            return (Mathf.Sin(faseHolo) * 0.6f + Mathf.Sin(faseHolo2) * 0.25f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)) * 0.32f;
        });

        // Ruta de Leydi: campanitas ascendentes
        float[] notasRuta = { 659.3f, 784f, 880f, 1046.5f, 1318.5f };
        clips[Sonido.Ruta] = Clip("Ruta", 0.85f, t =>
        {
            float v = 0f;
            for (int k = 0; k < notasRuta.Length; k++)
            {
                float dt = t - k * 0.1f;
                if (dt < 0f) continue;
                v += (Seno(notasRuta[k], dt) + 0.2f * Seno(notasRuta[k] * 3f, dt)) * Mathf.Exp(-dt * 7f);
            }
            return v * 0.28f;
        });

        // Victoria
        float[] notasVic = { 523.25f, 659.25f, 783.99f, 1046.5f };
        clips[Sonido.Victoria] = Clip("Victoria", 1.7f, t =>
        {
            float v = 0f;
            for (int k = 0; k < notasVic.Length; k++)
            {
                float dt = t - k * 0.12f;
                if (dt < 0f) continue;
                v += (Seno(notasVic[k], dt) + 0.25f * Seno(notasVic[k] * 2f, dt)) * Mathf.Exp(-dt * 4f);
            }
            if (t > 0.55f)
            {
                float dt = t - 0.55f;
                for (int k = 0; k < notasVic.Length; k++)
                    v += (Seno(notasVic[k], dt) + 0.2f * Seno(notasVic[k] * 2f, dt)) * Mathf.Exp(-dt * 2.2f) * 0.8f;
            }
            return v * 0.16f;
        });

        // Derrota
        float[] notasDer = { 392f, 349.2f, 311.1f, 261.6f };
        clips[Sonido.Derrota] = Clip("Derrota", 1.3f, t =>
        {
            float v = 0f;
            for (int k = 0; k < notasDer.Length; k++)
            {
                float dt = t - k * 0.2f;
                if (dt < 0f) continue;
                float dec = k == notasDer.Length - 1 ? 2.2f : 7f;
                v += (Seno(notasDer[k], dt) + 0.4f * Seno(notasDer[k] * 2f, dt) + 0.2f * Seno(notasDer[k] * 3f, dt)) * Mathf.Exp(-dt * dec);
            }
            return v * 0.22f;
        });

        clips[Sonido.Clic] = Clip("Clic", 0.06f, t => Seno(1000f, t) * Mathf.Exp(-t * 80f) * 0.3f);

        // Residuo absorbido por el tacho
        float faseAbs = 0f;
        clips[Sonido.Absorber] = Clip("Absorber", 0.35f, t =>
        {
            faseAbs += TAU * (300f + 1400f * t) / FS;
            return Mathf.Sin(faseAbs) * Env(t, 0.35f, 0.01f) * 0.35f;
        });

        // Ácido burbujeando
        clips[Sonido.Acido] = Clip("Acido", 0.5f, t =>
        {
            float n = R();
            if (Mathf.Abs(n) < 0.6f) n = 0f;
            return n * 0.35f * Env(t, 0.5f, 0.005f);
        });
    }

    // ---------------- música ambiental (sintetizada)
    // Cuatro acordes (La menor, Fa, Do, Sol) con pad suave, bajo, arpegio con eco y viento.
    AudioClip CrearMusica()
    {
        float bpm = 78f;
        float beat = 60f / bpm;
        int compases = 4;
        float compas = 4f * beat;
        int n = Mathf.CeilToInt(compas * compases * FS);

        float[] pad = new float[n];
        float[] arp = new float[n];

        float[][] acordes =
        {
            new[] { 220f, 261.63f, 329.63f, 440f },
            new[] { 174.61f, 220f, 261.63f, 349.23f },
            new[] { 261.63f, 329.63f, 392f, 523.25f },
            new[] { 196f, 246.94f, 293.66f, 392f }
        };
        float[] bajos = { 110f, 87.31f, 130.81f, 98f };
        float[][] notasArp =
        {
            new[] { 440f, 523.25f, 659.25f, 880f, 659.25f, 523.25f },
            new[] { 349.23f, 440f, 523.25f, 698.46f, 523.25f, 440f },
            new[] { 523.25f, 659.25f, 784f, 1046.5f, 784f, 659.25f },
            new[] { 392f, 493.88f, 587.33f, 784f, 587.33f, 493.88f }
        };

        float TAU = 2f * Mathf.PI;
        float viento = 0f;
        System.Random r = new System.Random(99);

        for (int c = 0; c < compases; c++)
        {
            int ini = Mathf.RoundToInt(c * compas * FS);
            int fin = Mathf.Min(n, Mathf.RoundToInt((c + 1) * compas * FS));
            for (int i = ini; i < fin; i++)
            {
                float t = (i - ini) / (float)FS;
                float atk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 1.2f));
                float rel = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((compas - t) / 1.2f));
                float env = atk * rel;

                float v = 0f;
                float[] ac = acordes[c];
                for (int k = 0; k < ac.Length; k++)
                {
                    float f = ac[k];
                    v += Mathf.Sin(TAU * f * 1.003f * t) + Mathf.Sin(TAU * f * 0.997f * t) + 0.2f * Mathf.Sin(TAU * f * 2f * t);
                }
                v *= 0.028f * env;

                // Bajo en los tiempos 1 y 3
                float tb = t % (2f * beat);
                float bajo = Mathf.Sin(TAU * bajos[c] * tb) * Mathf.Exp(-tb * 1.6f) * Mathf.Clamp01((2f * beat - tb) / 0.05f);
                v += bajo * 0.2f;

                // Viento
                viento += ((float)(r.NextDouble() * 2.0 - 1.0) - viento) * 0.015f;
                v += viento * 0.35f * env;

                pad[i] += v;

                // Arpegio de corcheas con silencios
                float corchea = beat * 0.5f;
                int idx = Mathf.FloorToInt(t / corchea);
                float ta = t - idx * corchea;
                float azar = Mathf.Abs(Mathf.Sin((idx + 1) * 12.9898f + c * 78.233f));
                if (azar > 0.3f)
                {
                    float f = notasArp[c][idx % notasArp[c].Length];
                    float pluck = (Mathf.Sin(TAU * f * ta) + 0.3f * Mathf.Sin(TAU * f * 2f * ta)) * Mathf.Exp(-ta * 9f);
                    arp[i] += pluck * 0.055f;
                }
            }
        }

        // Eco del arpegio (circular, para que el bucle no se note)
        int retardo = Mathf.RoundToInt(beat * 0.75f * FS);
        float[] eco = new float[n];
        for (int i = 0; i < n; i++)
        {
            int j = (i - retardo + n) % n;
            int j2 = (i - retardo * 2 + n * 2) % n;
            eco[i] = arp[i] + arp[j] * 0.38f + arp[j2] * 0.16f;
        }

        float pico = 0.0001f;
        float[] mezcla = new float[n];
        for (int i = 0; i < n; i++)
        {
            mezcla[i] = pad[i] + eco[i];
            pico = Mathf.Max(pico, Mathf.Abs(mezcla[i]));
        }
        float k2 = 0.6f / pico;
        for (int i = 0; i < n; i++) mezcla[i] *= k2;

        AudioClip clip = AudioClip.Create("MusicaAmbiente", n, 1, FS, false);
        clip.SetData(mezcla, 0);
        return clip;
    }
}
