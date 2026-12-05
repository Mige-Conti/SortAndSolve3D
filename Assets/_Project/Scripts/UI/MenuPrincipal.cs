using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

// Menú de inicio construido por código: video difuminado de fondo, título animado, partículas de colores,
// selección de nivel (3 niveles) y ajustes (volumen, calidad, pantalla completa).
public class MenuPrincipal : MonoBehaviour
{
    const string ArchivoVideo = "FondoMenu.mp4";

    Canvas canvas;
    RectTransform raizUI;
    RectTransform panelPrincipal, panelNiveles, panelAjustes, panelCreditos;
    RawImage fondoVideo;
    RenderTexture rt;
    VideoPlayer video;
    Image velo;
    TextMeshProUGUI titulo1, titulo2, subtitulo;
    RectTransform barraTachos;
    Sprite sprRedondo, sprCirculo;
    readonly List<Particula> particulas = new List<Particula>();
    readonly List<RectTransform> tachos = new List<RectTransform>();
    readonly List<Image> fondosBoton = new List<Image>();
    float tiempo;
    bool cambiando;

    static readonly Color[] Paleta =
    {
        new Color(0.18f, 0.45f, 1f), new Color(0.92f, 0.12f, 0.1f), new Color(1f, 0.84f, 0.08f),
        new Color(0.12f, 0.8f, 0.3f), new Color(0.55f, 0.32f, 0.14f), new Color(0.96f, 0.96f, 0.96f), new Color(0.35f, 0.38f, 0.45f)
    };

    class Particula { public RectTransform rt; public Image img; public float vel, fase, amp, x0; }

    // ------------------------------------------------------------------ inicio
    void Awake()
    {
        Time.timeScale = 1f;
        Application.targetFrameRate = 60;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        sprRedondo = CrearRedondeado(64, 22);
        sprCirculo = CrearCirculo(64);
        CrearCamara();
        CrearEventSystem();
        CrearCanvas();
        CrearFondo();
        CrearParticulas();
        CrearTitulo();
        CrearPanelPrincipal();
        CrearPanelNiveles();
        CrearPanelAjustes();
        CrearPanelCreditos();
        MostrarPanel(panelPrincipal);
        Progreso.AplicarAjustes();
    }

    void Start()
    {
        StartCoroutine(Entrada());
    }

    void OnDestroy()
    {
        if (rt != null) { rt.Release(); Destroy(rt); }
    }

    IEnumerator Entrada()
    {
        CanvasGroup cg = raizUI.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        float t = 0f;
        while (t < 1f) { t += Time.unscaledDeltaTime * 1.1f; cg.alpha = t; yield return null; }
        cg.alpha = 1f;
    }

    void CrearCamara()
    {
        if (Camera.main != null) return;
        GameObject go = new GameObject("Camara_Menu");
        go.tag = "MainCamera";
        Camera c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.02f, 0.03f, 0.08f);
        c.cullingMask = 0;
        go.AddComponent<AudioListener>();
    }

    void CrearEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        GameObject go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        InputSystemUIInputModule m = go.AddComponent<InputSystemUIInputModule>();
        m.AssignDefaultActions();
    }

    void CrearCanvas()
    {
        GameObject go = new GameObject("Canvas_Menu");
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = go.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        GameObject r = new GameObject("Raiz", typeof(RectTransform));
        r.transform.SetParent(go.transform, false);
        raizUI = r.GetComponent<RectTransform>();
        Estirar(raizUI);
    }

    // ------------------------------------------------------------------ fondo
    void CrearFondo()
    {
        // degradado base por si no hay video
        GameObject basego = NuevoGO("FondoBase", raizUI);
        Estirar(basego.GetComponent<RectTransform>());
        Image bi = basego.AddComponent<Image>();
        bi.color = new Color(0.02f, 0.05f, 0.14f);
        bi.raycastTarget = false;

        // video -> textura pequeña (se estira y queda difuminado)
        rt = new RenderTexture(192, 108, 0, RenderTextureFormat.ARGB32);
        rt.filterMode = FilterMode.Bilinear;
        rt.wrapMode = TextureWrapMode.Clamp;
        rt.Create();

        GameObject vgo = NuevoGO("Video", raizUI);
        Estirar(vgo.GetComponent<RectTransform>());
        fondoVideo = vgo.AddComponent<RawImage>();
        fondoVideo.texture = rt;
        fondoVideo.color = new Color(1f, 1f, 1f, 0f);
        fondoVideo.raycastTarget = false;

        string ruta = Path.Combine(Application.streamingAssetsPath, ArchivoVideo);
        GameObject vp = new GameObject("VideoFondo");
        video = vp.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.isLooping = true;
        video.renderMode = VideoRenderMode.RenderTexture;
        video.targetTexture = rt;
        video.audioOutputMode = VideoAudioOutputMode.None;
        video.aspectRatio = VideoAspectRatio.Stretch;
        video.source = VideoSource.Url;
        video.url = ruta;
        video.prepareCompleted += (v) => { v.Play(); StartCoroutine(AparecerVideo()); };
        video.errorReceived += (v, msg) => Debug.LogWarning("Video del menú no disponible: " + msg);
        video.Prepare();

        // velo oscuro + viñeta
        GameObject vel = NuevoGO("Velo", raizUI);
        Estirar(vel.GetComponent<RectTransform>());
        velo = vel.AddComponent<Image>();
        velo.color = new Color(0.01f, 0.03f, 0.09f, 0.62f);
        velo.raycastTarget = false;

        GameObject vig = NuevoGO("Vineta", raizUI);
        Estirar(vig.GetComponent<RectTransform>());
        RawImage vi = vig.AddComponent<RawImage>();
        vi.texture = CrearVineta();
        vi.raycastTarget = false;
    }

    IEnumerator AparecerVideo()
    {
        float t = 0f;
        while (t < 1f) { t += Time.unscaledDeltaTime * 0.7f; fondoVideo.color = new Color(1f, 1f, 1f, t); yield return null; }
    }

    Texture2D CrearVineta()
    {
        int w = 128, h = 72;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x / (float)(w - 1) - 0.5f) * 2f, dy = (y / (float)(h - 1) - 0.5f) * 2f;
                float d = Mathf.Clamp01((Mathf.Sqrt(dx * dx * 0.8f + dy * dy) - 0.45f) / 0.9f);
                tex.SetPixel(x, y, new Color(0f, 0.01f, 0.05f, d * 0.85f));
            }
        tex.Apply();
        return tex;
    }

    // ------------------------------------------------------------------ partículas
    void CrearParticulas()
    {
        for (int i = 0; i < 46; i++)
        {
            GameObject go = NuevoGO("Chispa", raizUI);
            RectTransform r = go.GetComponent<RectTransform>();
            Image im = go.AddComponent<Image>();
            im.sprite = sprCirculo;
            im.raycastTarget = false;
            Color c = Paleta[i % Paleta.Length];
            c.a = Random.Range(0.25f, 0.7f);
            im.color = c;
            float s = Random.Range(8f, 30f);
            r.sizeDelta = new Vector2(s, s);
            Particula p = new Particula { rt = r, img = im, vel = Random.Range(18f, 70f), fase = Random.value * 6.28f, amp = Random.Range(10f, 50f), x0 = Random.Range(-980f, 980f) };
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(p.x0, Random.Range(-560f, 560f));
            particulas.Add(p);
        }
    }

    // ------------------------------------------------------------------ título
    void CrearTitulo()
    {
        GameObject cont = NuevoGO("Titulo", raizUI);
        RectTransform r = cont.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.anchoredPosition = new Vector2(0f, -50f);
        r.sizeDelta = new Vector2(1500f, 330f);

        titulo1 = Texto(r, "SORT", 190, Color.white, TextAlignmentOptions.Center);
        RectTransform t1 = titulo1.rectTransform;
        t1.anchorMin = new Vector2(0f, 0.38f); t1.anchorMax = new Vector2(0.5f, 1f); t1.offsetMin = t1.offsetMax = Vector2.zero;
        titulo1.alignment = TextAlignmentOptions.MidlineRight;
        titulo1.fontStyle = FontStyles.Bold;

        titulo2 = Texto(r, "& SOLVE", 190, new Color(0.3f, 0.9f, 0.6f), TextAlignmentOptions.MidlineLeft);
        RectTransform t2 = titulo2.rectTransform;
        t2.anchorMin = new Vector2(0.5f, 0.38f); t2.anchorMax = new Vector2(1f, 1f); t2.offsetMin = t2.offsetMax = Vector2.zero;
        titulo2.fontStyle = FontStyles.Bold;

        subtitulo = Texto(r, "S E G R E G A   ·   R E C I C L A   ·   R E S U E L V E", 36, new Color(0.7f, 0.92f, 1f), TextAlignmentOptions.Center);
        RectTransform ts = subtitulo.rectTransform;
        ts.anchorMin = new Vector2(0f, 0.16f); ts.anchorMax = new Vector2(1f, 0.38f); ts.offsetMin = ts.offsetMax = Vector2.zero;

        // los 7 tachos de colores, rebotando
        GameObject fila = NuevoGO("Tachos", r);
        barraTachos = fila.GetComponent<RectTransform>();
        barraTachos.anchorMin = new Vector2(0f, 0f); barraTachos.anchorMax = new Vector2(1f, 0.16f);
        barraTachos.offsetMin = barraTachos.offsetMax = Vector2.zero;
        Color[] siete = { Paleta[0], Paleta[6], Paleta[1], Paleta[4], Paleta[3], Paleta[2], Paleta[5] };
        for (int i = 0; i < 7; i++)
        {
            GameObject tg = NuevoGO("Tacho" + i, barraTachos);
            RectTransform tr = tg.GetComponent<RectTransform>();
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f);
            tr.anchoredPosition = new Vector2((i - 3) * 78f, 0f);
            tr.sizeDelta = new Vector2(52f, 64f);
            Image im = tg.AddComponent<Image>();
            im.sprite = sprRedondo; im.type = Image.Type.Sliced; im.color = siete[i];
            im.raycastTarget = false;
            Outline ol = tg.AddComponent<Outline>(); ol.effectColor = new Color(1f, 1f, 1f, 0.55f); ol.effectDistance = new Vector2(2f, -2f);
            GameObject tapa = NuevoGO("Tapa", tr);
            RectTransform tp = tapa.GetComponent<RectTransform>();
            tp.anchorMin = new Vector2(0f, 1f); tp.anchorMax = new Vector2(1f, 1f); tp.pivot = new Vector2(0.5f, 0f);
            tp.sizeDelta = new Vector2(10f, 12f); tp.anchoredPosition = new Vector2(0f, -4f);
            Image ti = tapa.AddComponent<Image>(); ti.sprite = sprRedondo; ti.type = Image.Type.Sliced; ti.color = Color.Lerp(siete[i], Color.white, 0.35f); ti.raycastTarget = false;
            tachos.Add(tr);
        }
    }

    // ------------------------------------------------------------------ paneles
    void CrearPanelPrincipal()
    {
        panelPrincipal = NuevoPanel("Panel_Principal", new Vector2(620f, 520f), new Vector2(0f, -180f));
        float y = 190f;
        CrearBoton(panelPrincipal, "▶  JUGAR", new Vector2(0f, y), new Color(0.12f, 0.72f, 0.42f), () => MostrarPanel(panelNiveles), 96f);
        CrearBoton(panelPrincipal, "⚙  AJUSTES", new Vector2(0f, y - 120f), new Color(0.2f, 0.45f, 0.95f), () => MostrarPanel(panelAjustes), 84f);
        CrearBoton(panelPrincipal, "★  CRÉDITOS", new Vector2(0f, y - 230f), new Color(0.6f, 0.35f, 0.9f), () => MostrarPanel(panelCreditos), 72f);
        CrearBoton(panelPrincipal, "✖  SALIR", new Vector2(0f, y - 330f), new Color(0.85f, 0.22f, 0.25f), Salir, 72f);
    }

    void CrearPanelNiveles()
    {
        panelNiveles = NuevoPanel("Panel_Niveles", new Vector2(1500f, 600f), new Vector2(0f, -150f));
        TextMeshProUGUI t = Texto(panelNiveles, "ELIGE TU NIVEL", 52, Color.white, TextAlignmentOptions.Center);
        t.fontStyle = FontStyles.Bold;
        RectTransform tr = t.rectTransform;
        tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 1f); tr.pivot = new Vector2(0.5f, 1f);
        tr.sizeDelta = new Vector2(900f, 70f); tr.anchoredPosition = new Vector2(0f, 10f);

        for (int i = 1; i <= Progreso.TotalNiveles; i++)
        {
            DatosNivel d = DatosNiveles.Obtener(i);
            int num = i;
            RectTransform tarjeta = NuevoGO("Nivel" + i, panelNiveles).GetComponent<RectTransform>();
            tarjeta.anchorMin = tarjeta.anchorMax = new Vector2(0.5f, 0.5f);
            tarjeta.sizeDelta = new Vector2(440f, 400f);
            tarjeta.anchoredPosition = new Vector2((i - 2) * 480f, -10f);
            Image fondo = tarjeta.gameObject.AddComponent<Image>();
            fondo.sprite = sprRedondo; fondo.type = Image.Type.Sliced;
            bool abierto = i <= Progreso.Desbloqueado;
            Color baseCol = i == 1 ? new Color(0.14f, 0.55f, 0.95f) : (i == 2 ? new Color(0.9f, 0.55f, 0.1f) : new Color(0.85f, 0.18f, 0.3f));
            fondo.color = abierto ? baseCol * 0.55f + new Color(0.05f, 0.05f, 0.1f, 1f) * 0.45f : new Color(0.18f, 0.2f, 0.26f);
            Outline ol = tarjeta.gameObject.AddComponent<Outline>();
            ol.effectColor = abierto ? baseCol : new Color(0.4f, 0.4f, 0.45f); ol.effectDistance = new Vector2(3f, -3f);
            Button b = tarjeta.gameObject.AddComponent<Button>();
            b.targetGraphic = fondo;
            ConfigurarHover(b, tarjeta, fondo);
            b.interactable = abierto;
            b.onClick.AddListener(() => Jugar(num));

            TextMeshProUGUI n = Texto(tarjeta, "NIVEL " + i, 34, new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.Center);
            PosicionarTexto(n, 0.84f, 0.98f);
            TextMeshProUGUI nom = Texto(tarjeta, d.nombre.ToUpper(), 38, Color.white, TextAlignmentOptions.Center);
            nom.fontStyle = FontStyles.Bold;
            PosicionarTexto(nom, 0.6f, 0.84f);
            TextMeshProUGUI dif = Texto(tarjeta, d.dificultad, 30, baseCol * 1.3f, TextAlignmentOptions.Center);
            dif.fontStyle = FontStyles.Bold;
            PosicionarTexto(dif, 0.48f, 0.6f);
            TextMeshProUGUI sub = Texto(tarjeta, d.subtitulo, 24, new Color(0.85f, 0.92f, 1f), TextAlignmentOptions.Center);
            PosicionarTexto(sub, 0.22f, 0.48f);
            sub.rectTransform.offsetMin = new Vector2(20f, sub.rectTransform.offsetMin.y);
            sub.rectTransform.offsetMax = new Vector2(-20f, sub.rectTransform.offsetMax.y);
            sub.enableAutoSizing = false;
            int est = Progreso.Estrellas(i);
            string estr = abierto ? new string('★', est) + new string('☆', 3 - est) : "🔒 BLOQUEADO";
            if (!abierto) estr = "BLOQUEADO";
            TextMeshProUGUI es = Texto(tarjeta, estr, 44, abierto ? new Color(1f, 0.85f, 0.2f) : new Color(0.6f, 0.62f, 0.7f), TextAlignmentOptions.Center);
            PosicionarTexto(es, 0.02f, 0.22f);
            fondosBoton.Add(fondo);
        }

        CrearBoton(panelNiveles, "◀  VOLVER", new Vector2(0f, -300f), new Color(0.35f, 0.4f, 0.55f), () => MostrarPanel(panelPrincipal), 64f, 360f);
    }

    void CrearPanelAjustes()
    {
        panelAjustes = NuevoPanel("Panel_Ajustes", new Vector2(980f, 700f), new Vector2(0f, -150f));
        Image fondo = panelAjustes.gameObject.AddComponent<Image>();
        fondo.sprite = sprRedondo; fondo.type = Image.Type.Sliced; fondo.color = new Color(0.03f, 0.06f, 0.14f, 0.88f);
        fondo.raycastTarget = false;
        TextMeshProUGUI t = Texto(panelAjustes, "AJUSTES", 54, Color.white, TextAlignmentOptions.Center);
        t.fontStyle = FontStyles.Bold;
        PosicionarTexto(t, 0.86f, 0.99f);

        FilaSlider(panelAjustes, "Volumen general", 230f, Progreso.VolMaestro, v => { Progreso.VolMaestro = v; Progreso.AplicarAjustes(); });
        FilaSlider(panelAjustes, "Música", 130f, Progreso.VolMusica, v => { Progreso.VolMusica = v; Progreso.AplicarAjustes(); });
        FilaSlider(panelAjustes, "Efectos", 30f, Progreso.VolEfectos, v => { Progreso.VolEfectos = v; Progreso.AplicarAjustes(); });

        // calidad
        Button cal = CrearBoton(panelAjustes, "", new Vector2(0f, -70f), new Color(0.2f, 0.45f, 0.95f), null, 66f, 640f);
        TextMeshProUGUI calT = cal.GetComponentInChildren<TextMeshProUGUI>();
        System.Action refrescarCal = () => { calT.text = "Calidad gráfica:  " + QualitySettings.names[Progreso.Calidad]; };
        refrescarCal();
        cal.onClick.AddListener(() => { Progreso.Calidad = (Progreso.Calidad + 1) % QualitySettings.names.Length; Progreso.AplicarAjustes(); refrescarCal(); });

        // pantalla completa
        Button pan = CrearBoton(panelAjustes, "", new Vector2(0f, -150f), new Color(0.2f, 0.45f, 0.95f), null, 66f, 640f);
        TextMeshProUGUI panT = pan.GetComponentInChildren<TextMeshProUGUI>();
        System.Action refrescarPan = () => { panT.text = "Pantalla completa:  " + (Progreso.PantallaCompleta ? "SÍ" : "NO"); };
        refrescarPan();
        pan.onClick.AddListener(() => { Progreso.PantallaCompleta = !Progreso.PantallaCompleta; Progreso.AplicarAjustes(); refrescarPan(); });

        // borrar progreso
        Button borrar = CrearBoton(panelAjustes, "BORRAR PROGRESO", new Vector2(-170f, -235f), new Color(0.8f, 0.25f, 0.25f), null, 62f, 300f);
        borrar.onClick.AddListener(() =>
        {
            Progreso.BorrarProgreso();
            Destroy(panelNiveles.gameObject);
            CrearPanelNiveles();
            panelNiveles.gameObject.SetActive(false);
        });
        CrearBoton(panelAjustes, "◀  VOLVER", new Vector2(170f, -235f), new Color(0.35f, 0.4f, 0.55f), () => MostrarPanel(panelPrincipal), 62f, 300f);
    }

    void CrearPanelCreditos()
    {
        panelCreditos = NuevoPanel("Panel_Creditos", new Vector2(1000f, 560f), new Vector2(0f, -150f));
        Image fondo = panelCreditos.gameObject.AddComponent<Image>();
        fondo.sprite = sprRedondo; fondo.type = Image.Type.Sliced; fondo.color = new Color(0.03f, 0.06f, 0.14f, 0.88f);
        fondo.raycastTarget = false;
        TextMeshProUGUI t = Texto(panelCreditos,
            "SORT & SOLVE 3D\n\n" +
            "Clasifica los residuos según la norma peruana NTP 900.058:\n" +
            "azul = papel y cartón · negro = no aprovechable · rojo = peligroso\n" +
            "amarillo = metales · verde = vidrio · marrón = orgánico · blanco = plástico\n\n" +
            "Empuja las cajas al tacho de su color, evita el ácido y los baches,\n" +
            "y termina antes de quedarte sin movimientos.",
            30, Color.white, TextAlignmentOptions.Center);
        PosicionarTexto(t, 0.2f, 0.98f);
        CrearBoton(panelCreditos, "◀  VOLVER", new Vector2(0f, -225f), new Color(0.35f, 0.4f, 0.55f), () => MostrarPanel(panelPrincipal), 62f, 320f);
    }

    void FilaSlider(RectTransform padre, string nombre, float y, float valor, UnityEngine.Events.UnityAction<float> alCambiar)
    {
        TextMeshProUGUI t = Texto(padre, nombre, 32, Color.white, TextAlignmentOptions.MidlineLeft);
        RectTransform tr = t.rectTransform;
        tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f);
        tr.sizeDelta = new Vector2(280f, 50f);
        tr.anchoredPosition = new Vector2(-330f, y);

        GameObject sgo = NuevoGO("Slider", padre);
        RectTransform sr = sgo.GetComponent<RectTransform>();
        sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
        sr.sizeDelta = new Vector2(420f, 36f);
        sr.anchoredPosition = new Vector2(70f, y);

        GameObject bg = NuevoGO("Fondo", sr);
        RectTransform br = bg.GetComponent<RectTransform>();
        br.anchorMin = new Vector2(0f, 0.3f); br.anchorMax = new Vector2(1f, 0.7f); br.offsetMin = br.offsetMax = Vector2.zero;
        Image bi = bg.AddComponent<Image>(); bi.sprite = sprRedondo; bi.type = Image.Type.Sliced; bi.color = new Color(0.15f, 0.2f, 0.32f);

        GameObject area = NuevoGO("AreaRelleno", sr);
        RectTransform ar = area.GetComponent<RectTransform>();
        ar.anchorMin = new Vector2(0f, 0.3f); ar.anchorMax = new Vector2(1f, 0.7f); ar.offsetMin = new Vector2(8f, 0f); ar.offsetMax = new Vector2(-8f, 0f);
        GameObject fill = NuevoGO("Relleno", ar);
        RectTransform fr = fill.GetComponent<RectTransform>();
        fr.anchorMin = Vector2.zero; fr.anchorMax = new Vector2(0f, 1f); fr.offsetMin = fr.offsetMax = Vector2.zero; fr.sizeDelta = new Vector2(10f, 0f);
        Image fi = fill.AddComponent<Image>(); fi.sprite = sprRedondo; fi.type = Image.Type.Sliced; fi.color = new Color(0.3f, 0.9f, 0.6f);

        GameObject hArea = NuevoGO("AreaManija", sr);
        RectTransform har = hArea.GetComponent<RectTransform>();
        Estirar(har); har.offsetMin = new Vector2(14f, 0f); har.offsetMax = new Vector2(-14f, 0f);
        GameObject h = NuevoGO("Manija", har);
        RectTransform hr = h.GetComponent<RectTransform>();
        hr.sizeDelta = new Vector2(30f, 30f);
        Image hi = h.AddComponent<Image>(); hi.sprite = sprCirculo; hi.color = Color.white;

        Slider s = sgo.AddComponent<Slider>();
        s.fillRect = fr; s.handleRect = hr; s.targetGraphic = hi;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0f; s.maxValue = 1f;
        s.SetValueWithoutNotify(valor);
        s.onValueChanged.AddListener(alCambiar);
    }

    // ------------------------------------------------------------------ acciones
    void MostrarPanel(RectTransform destino)
    {
        panelPrincipal.gameObject.SetActive(destino == panelPrincipal);
        panelNiveles.gameObject.SetActive(destino == panelNiveles);
        panelAjustes.gameObject.SetActive(destino == panelAjustes);
        panelCreditos.gameObject.SetActive(destino == panelCreditos);
        AudioFX.Reproducir(Sonido.Clic);
    }

    void Jugar(int nivel)
    {
        if (cambiando) return;
        cambiando = true;
        Progreso.nivelActual = nivel;
        StartCoroutine(CargarJuego());
    }

    IEnumerator CargarJuego()
    {
        AudioFX.Reproducir(Sonido.Victoria, 0.6f);
        GameObject f = NuevoGO("Fundido", raizUI);
        Estirar(f.GetComponent<RectTransform>());
        Image im = f.AddComponent<Image>();
        im.color = new Color(0f, 0f, 0f, 0f);
        float t = 0f;
        while (t < 1f) { t += Time.unscaledDeltaTime * 2.2f; im.color = new Color(0f, 0f, 0f, t); yield return null; }
        SceneManager.LoadScene(Progreso.EscenaJuego);
    }

    void Salir()
    {
        AudioFX.Reproducir(Sonido.Clic);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ------------------------------------------------------------------ animación
    void Update()
    {
        tiempo += Time.unscaledDeltaTime;

        // título: color que viaja y pulso
        float pulso = 1f + 0.025f * Mathf.Sin(tiempo * 2.2f);
        if (titulo1 != null)
        {
            titulo1.rectTransform.localScale = Vector3.one * pulso;
            titulo2.rectTransform.localScale = Vector3.one * pulso;
            titulo2.color = Color.HSVToRGB(Mathf.Repeat(0.38f + 0.08f * Mathf.Sin(tiempo * 0.8f), 1f), 0.65f, 1f);
            titulo1.color = Color.Lerp(Color.white, new Color(0.7f, 0.9f, 1f), 0.5f + 0.5f * Mathf.Sin(tiempo * 1.5f));
            subtitulo.color = new Color(0.7f, 0.92f, 1f, 0.65f + 0.35f * Mathf.Sin(tiempo * 2f));
        }
        for (int i = 0; i < tachos.Count; i++)
        {
            Vector2 p = tachos[i].anchoredPosition;
            p.y = Mathf.Abs(Mathf.Sin(tiempo * 2.4f + i * 0.55f)) * 18f - 6f;
            tachos[i].anchoredPosition = p;
        }
        foreach (Particula p in particulas)
        {
            Vector2 pos = p.rt.anchoredPosition;
            pos.y += p.vel * Time.unscaledDeltaTime;
            pos.x = p.x0 + Mathf.Sin(tiempo * 0.6f + p.fase) * p.amp;
            if (pos.y > 620f) pos.y = -620f;
            p.rt.anchoredPosition = pos;
        }
    }

    // ------------------------------------------------------------------ utilidades de UI
    static GameObject NuevoGO(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return go;
    }

    static void Estirar(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }

    RectTransform NuevoPanel(string nombre, Vector2 tam, Vector2 pos)
    {
        GameObject go = NuevoGO(nombre, raizUI);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = tam; r.anchoredPosition = pos;
        return r;
    }

    TextMeshProUGUI Texto(Transform padre, string texto, float tam, Color col, TextAlignmentOptions alin)
    {
        GameObject go = NuevoGO("Texto", padre);
        RectTransform r = go.GetComponent<RectTransform>();
        Estirar(r);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = texto; t.fontSize = tam; t.color = col; t.alignment = alin; t.raycastTarget = false;
        return t;
    }

    static void PosicionarTexto(TextMeshProUGUI t, float yMin, float yMax)
    {
        RectTransform r = t.rectTransform;
        r.anchorMin = new Vector2(0f, yMin); r.anchorMax = new Vector2(1f, yMax);
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }

    Button CrearBoton(RectTransform padre, string texto, Vector2 pos, Color col, UnityEngine.Events.UnityAction alClic, float alto = 80f, float ancho = 560f)
    {
        GameObject go = NuevoGO("Boton", padre);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(ancho, alto); r.anchoredPosition = pos;
        Image im = go.AddComponent<Image>();
        im.sprite = sprRedondo; im.type = Image.Type.Sliced; im.color = col;
        Outline ol = go.AddComponent<Outline>();
        ol.effectColor = new Color(1f, 1f, 1f, 0.6f); ol.effectDistance = new Vector2(2.5f, -2.5f);
        Button b = go.AddComponent<Button>();
        b.targetGraphic = im;
        TextMeshProUGUI t = Texto(r, texto, alto * 0.45f, Color.white, TextAlignmentOptions.Center);
        t.fontStyle = FontStyles.Bold;
        ConfigurarHover(b, r, im);
        if (alClic != null) b.onClick.AddListener(alClic);
        return b;
    }

    void ConfigurarHover(Button b, RectTransform r, Image im)
    {
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
        cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 1f);
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        HoverBoton h = r.gameObject.AddComponent<HoverBoton>();
        h.alto = r;
    }

    // ------------------------------------------------------------------ sprites generados
    static Sprite CrearRedondeado(int tam, int radio)
    {
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radio, tam - radio);
                float cy = Mathf.Clamp(y + 0.5f, radio, tam - radio);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(radio - d + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radio, radio, radio, radio));
    }

    static Sprite CrearCirculo(int tam)
    {
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float c = (tam - 1) * 0.5f;
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = Mathf.Clamp01((1f - d) * 3f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f);
    }
}

// Crece un poco al pasar el mouse por encima y suena un clic.
public class HoverBoton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public RectTransform alto;
    float objetivo = 1f;

    public void OnPointerEnter(PointerEventData e) { objetivo = 1.07f; AudioFX.Reproducir(Sonido.Tecla, 0.35f); }
    public void OnPointerExit(PointerEventData e) { objetivo = 1f; }
    public void OnPointerClick(PointerEventData e) { AudioFX.Reproducir(Sonido.Clic); }

    void Update()
    {
        if (alto == null) return;
        float s = Mathf.Lerp(alto.localScale.x, objetivo, Time.unscaledDeltaTime * 14f);
        alto.localScale = new Vector3(s, s, 1f);
    }
}
