using UnityEngine;

// Progreso del jugador y ajustes. Todo se guarda con PlayerPrefs.
public static class Progreso
{
    public const string EscenaMenu = "MenuPrincipal";
    public const string EscenaJuego = "SampleScene";
    public const int TotalNiveles = 3;

    public static int nivelActual = 1;

    public static int Desbloqueado
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("ss_desbloqueado", 1), 1, TotalNiveles); }
    }

    public static int Estrellas(int nivel)
    {
        return PlayerPrefs.GetInt("ss_estrellas_" + nivel, 0);
    }

    public static void RegistrarVictoria(int nivel, int estrellas)
    {
        if (estrellas > Estrellas(nivel)) PlayerPrefs.SetInt("ss_estrellas_" + nivel, estrellas);
        if (nivel + 1 > Desbloqueado && nivel + 1 <= TotalNiveles) PlayerPrefs.SetInt("ss_desbloqueado", nivel + 1);
        PlayerPrefs.Save();
    }

    public static void BorrarProgreso()
    {
        PlayerPrefs.DeleteKey("ss_desbloqueado");
        for (int i = 1; i <= TotalNiveles; i++) PlayerPrefs.DeleteKey("ss_estrellas_" + i);
        PlayerPrefs.Save();
    }

    // ---------------- ajustes
    public static float VolMaestro
    {
        get { return PlayerPrefs.GetFloat("ss_vol_maestro", 1f); }
        set { PlayerPrefs.SetFloat("ss_vol_maestro", Mathf.Clamp01(value)); }
    }

    public static float VolMusica
    {
        get { return PlayerPrefs.GetFloat("ss_vol_musica", 0.65f); }
        set { PlayerPrefs.SetFloat("ss_vol_musica", Mathf.Clamp01(value)); }
    }

    public static float VolEfectos
    {
        get { return PlayerPrefs.GetFloat("ss_vol_efectos", 0.9f); }
        set { PlayerPrefs.SetFloat("ss_vol_efectos", Mathf.Clamp01(value)); }
    }

    public static int Calidad
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("ss_calidad", QualitySettings.GetQualityLevel()), 0, QualitySettings.names.Length - 1); }
        set { PlayerPrefs.SetInt("ss_calidad", value); }
    }

    public static bool PantallaCompleta
    {
        get { return PlayerPrefs.GetInt("ss_pantalla", Screen.fullScreen ? 1 : 0) == 1; }
        set { PlayerPrefs.SetInt("ss_pantalla", value ? 1 : 0); }
    }

    public static void AplicarAjustes()
    {
        AudioListener.volume = VolMaestro;
        AudioFX a = AudioFX.Instancia;
        if (a != null)
        {
            a.volumenMusica = VolMusica * 0.5f;
            a.volumenEfectos = VolEfectos;
        }
        QualitySettings.SetQualityLevel(Calidad, true);
        Screen.fullScreen = PantallaCompleta;
        PlayerPrefs.Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AlIniciar()
    {
        AplicarAjustes();
    }
}
