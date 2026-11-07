using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using TMPro;

// Construye toda la jerarquía de interfaz del juego (HUD, diálogo, pausa, fin de nivel).
public static class ConstructorUI
{
    // Paleta
    static readonly Color Cian = new Color(0.25f, 0.9f, 1f, 1f);
    static readonly Color CianSuave = new Color(0.5f, 0.93f, 1f, 1f);
    static readonly Color FondoPanel = new Color(0.035f, 0.065f, 0.11f, 0.9f);
    static readonly Color Texto = new Color(0.93f, 0.97f, 1f, 1f);
    static readonly Color TextoSuave = new Color(0.62f, 0.74f, 0.82f, 1f);

    static Sprite sPanel, sBorde, sResplandor, sBarra, sCorLleno, sCorVacio, sEstLlena, sEstVacia, sVineta, sLineas;

    // ------------------------------------------------------------ punto de entrada
    public static GameObject Construir(GameManager gm, Volume volumenDesenfoque)
    {
        CargarSprites();

        GameObject raiz = new GameObject("UI_Principal", typeof(RectTransform));
        Canvas canvas = raiz.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler escala = raiz.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;
        raiz.AddComponent<GraphicRaycaster>();

        // Audio de voz de Leydi
        GameObject audioGO = new GameObject("Voz_Leydi");
        audioGO.transform.SetParent(raiz.transform, false);
        AudioSource voz = audioGO.AddComponent<AudioSource>();
        voz.playOnAwake = false;
        voz.spatialBlend = 0f;

        HUDController hud = ConstruirHUD(raiz.transform);
        DialogoLeydi dialogo = ConstruirDialogo(raiz.transform, voz, volumenDesenfoque);
        AvisoFlotante aviso = ConstruirAviso(raiz.transform);
        EfectosPantalla efectos = ConstruirEfectos(raiz.transform);
        ConstruirPausa(raiz.transform);
        ConstruirFin(raiz.transform);

        // El fundido negro tiene que quedar encima de todo
        efectos.fundidoNegro.transform.SetAsLastSibling();
        return raiz;
    }

    public static DialogoLeydi ObtenerDialogo(GameObject raiz)
    {
        return raiz.GetComponentInChildren<DialogoLeydi>(true);
    }

    static void CargarSprites()
    {
        sPanel = GeneradorRecursos.CargarSprite("UI_Panel");
        sBorde = GeneradorRecursos.CargarSprite("UI_Borde");
        sResplandor = GeneradorRecursos.CargarSprite("UI_Resplandor");
        sBarra = GeneradorRecursos.CargarSprite("UI_Barra");
        sCorLleno = GeneradorRecursos.CargarSprite("UI_CorazonLleno");
        sCorVacio = GeneradorRecursos.CargarSprite("UI_CorazonVacio");
        sEstLlena = GeneradorRecursos.CargarSprite("UI_EstrellaLlena");
        sEstVacia = GeneradorRecursos.CargarSprite("UI_EstrellaVacia");
        sVineta = GeneradorRecursos.CargarSprite("UI_Vineta");
        sLineas = GeneradorRecursos.CargarSprite("UI_Lineas");
    }

    // ------------------------------------------------------------ helpers
    static RectTransform Nodo(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return go.GetComponent<RectTransform>();
    }

    static void Estirar(RectTransform rt, float izq = 0f, float der = 0f, float arr = 0f, float aba = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(izq, aba);
        rt.offsetMax = new Vector2(-der, -arr);
    }

    static void Ubicar(RectTransform rt, Vector2 ancla, Vector2 pivote, Vector2 pos, Vector2 tam)
    {
        rt.anchorMin = ancla;
        rt.anchorMax = ancla;
        rt.pivot = pivote;
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
    }

    static Image Imagen(string nombre, Transform padre, Sprite sprite, Color color, bool sliced = true, bool raycast = false)
    {
        RectTransform rt = Nodo(nombre, padre);
        rt.gameObject.AddComponent<CanvasRenderer>();
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = (sprite != null && sliced) ? Image.Type.Sliced : Image.Type.Simple;
        img.raycastTarget = raycast;
        return img;
    }

    static TextMeshProUGUI Etiqueta(string nombre, Transform padre, string texto, float tam, Color color,
                                    FontStyles estilo = FontStyles.Normal, TextAlignmentOptions alin = TextAlignmentOptions.TopLeft)
    {
        RectTransform rt = Nodo(nombre, padre);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
        t.text = texto;
        t.fontSize = tam;
        t.color = color;
        t.fontStyle = estilo;
        t.alignment = alin;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }

    // Panel con halo, fondo y borde de neón
    static RectTransform Panel(string nombre, Transform padre, Color acento, float brillo = 0.22f)
    {
        RectTransform rt = Nodo(nombre, padre);

        Image halo = Imagen("Resplandor", rt, sResplandor, new Color(acento.r, acento.g, acento.b, brillo));
        Estirar(halo.rectTransform, -34f, -34f, -34f, -34f);

        Image fondo = Imagen("Fondo", rt, sPanel, FondoPanel);
        Estirar(fondo.rectTransform);

        Image borde = Imagen("Borde", rt, sBorde, new Color(acento.r, acento.g, acento.b, 0.9f));
        Estirar(borde.rectTransform);
        return rt;
    }

    static Button Boton(string nombre, Transform padre, string texto, Color acento, Vector2 tam, float fuente = 28f)
    {
        RectTransform rt = Nodo(nombre, padre);
        rt.sizeDelta = tam;
        Image fondo = rt.gameObject.AddComponent<Image>();
        fondo.sprite = sPanel;
        fondo.type = Image.Type.Sliced;
        fondo.color = Color.white;

        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = fondo;
        ColorBlock cb = b.colors;
        cb.normalColor = new Color(0.05f, 0.1f, 0.17f, 0.92f);
        cb.highlightedColor = new Color(acento.r * 0.35f, acento.g * 0.35f, acento.b * 0.35f, 1f);
        cb.pressedColor = new Color(acento.r * 0.6f, acento.g * 0.6f, acento.b * 0.6f, 1f);
        cb.selectedColor = cb.normalColor;
        cb.disabledColor = new Color(0.1f, 0.1f, 0.1f, 0.5f);
        cb.fadeDuration = 0.08f;
        b.colors = cb;

        Image borde = Imagen("Borde", rt, sBorde, new Color(acento.r, acento.g, acento.b, 0.95f));
        Estirar(borde.rectTransform);

        TextMeshProUGUI t = Etiqueta("Texto", rt, texto, fuente, Texto, FontStyles.Bold, TextAlignmentOptions.Center);
        Estirar(t.rectTransform);

        rt.gameObject.AddComponent<EfectoBoton>();
        return b;
    }

    // ------------------------------------------------------------ HUD
    static HUDController ConstruirHUD(Transform padre)
    {
        RectTransform raiz = Nodo("HUD", padre);
        Estirar(raiz);
        HUDController hud = raiz.gameObject.AddComponent<HUDController>();

        // Panel de información (arriba a la izquierda)
        RectTransform info = Panel("PanelInfo", raiz, Cian);
        Ubicar(info, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -44f), new Vector2(500f, 262f));

        hud.textoNivel = Etiqueta("TextoNivel", info, "NIVEL 01", 40f, Texto, FontStyles.Bold);
        Ubicar(hud.textoNivel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -18f), new Vector2(260f, 52f));

        hud.textoSector = Etiqueta("TextoSector", info, "CALLEJÓN NORTE", 20f, Cian, FontStyles.Bold, TextAlignmentOptions.TopRight);
        Ubicar(hud.textoSector.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -28f), new Vector2(220f, 30f));

        hud.textoMovimientos = Etiqueta("TextoMovimientos", info, "MOVIMIENTOS: 00/35", 28f, Color.white, FontStyles.Bold);
        Ubicar(hud.textoMovimientos.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -76f), new Vector2(440f, 36f));

        Image barraFondo = Imagen("BarraFondo", info, sBarra, new Color(1f, 1f, 1f, 0.12f));
        Ubicar(barraFondo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -118f), new Vector2(440f, 12f));
        Image barra = Imagen("BarraMovimientos", barraFondo.transform, sBarra, Cian);
        Estirar(barra.rectTransform);
        barra.type = Image.Type.Filled;
        barra.fillMethod = Image.FillMethod.Horizontal;
        barra.fillOrigin = 0;
        barra.fillAmount = 1f;
        hud.barraMovimientos = barra;

        hud.textoResiduos = Etiqueta("TextoResiduos", info, "RESIDUOS: 0/1", 24f, TextoSuave, FontStyles.Bold);
        Ubicar(hud.textoResiduos.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -142f), new Vector2(440f, 32f));

        Etiqueta("EtiquetaVidas", info, "VIDAS:", 28f, Color.white, FontStyles.Bold);
        RectTransform etiquetaVidas = info.Find("EtiquetaVidas") as RectTransform;
        Ubicar(etiquetaVidas, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -192f), new Vector2(120f, 40f));

        RectTransform fila = Nodo("Corazones", info);
        Ubicar(fila, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, -188f), new Vector2(200f, 46f));
        HorizontalLayoutGroup hl = fila.gameObject.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 12f;
        hl.childControlWidth = false;
        hl.childControlHeight = false;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = false;
        hl.childAlignment = TextAnchor.MiddleLeft;

        hud.corazones = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            Image c = Imagen("Corazon" + (i + 1), fila, sCorLleno, Color.white, false);
            c.rectTransform.sizeDelta = new Vector2(44f, 44f);
            c.preserveAspect = true;
            hud.corazones[i] = c;
        }
        hud.corazonLleno = sCorLleno;
        hud.corazonVacio = sCorVacio;

        // Botones (arriba a la derecha)
        hud.botonPausa = Boton("BotonPausa", raiz, "PAUSA", CianSuave, new Vector2(170f, 58f), 24f);
        Ubicar((RectTransform)hud.botonPausa.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -44f), new Vector2(170f, 58f));
        hud.botonReintentar = Boton("BotonReintentar", raiz, "REINTENTAR", CianSuave, new Vector2(210f, 58f), 24f);
        Ubicar((RectTransform)hud.botonReintentar.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-236f, -44f), new Vector2(210f, 58f));

        // Barra de controles (abajo al centro)
        RectTransform ayuda = Panel("AyudaControles", raiz, new Color(0.5f, 0.7f, 0.9f), 0.08f);
        Ubicar(ayuda, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(980f, 54f));
        TextMeshProUGUI txtAyuda = Etiqueta("Texto", ayuda, "WASD mover   ·   EMPUJA un residuo a la vez   ·   H guía de Leydi   ·   R reintentar   ·   ESC pausa",
                                            19f, TextoSuave, FontStyles.Bold, TextAlignmentOptions.Center);
        Estirar(txtAyuda.rectTransform, 12f, 12f, 0f, 0f);
        return hud;
    }

    // ------------------------------------------------------------ Diálogo de Leydi
    static DialogoLeydi ConstruirDialogo(Transform padre, AudioSource voz, Volume desenfoque)
    {
        RectTransform raiz = Nodo("PanelDialogoLeydi", padre);
        Estirar(raiz);
        CanvasGroup grupo = raiz.gameObject.AddComponent<CanvasGroup>();

        DialogoLeydi dialogo = padre.gameObject.AddComponent<DialogoLeydi>();
        dialogo.panelDialogo = raiz.gameObject;
        dialogo.grupoPanel = grupo;
        dialogo.reproductorVoz = voz;
        dialogo.volumenDesenfoque = desenfoque;

        // Oscurecido suave detrás del texto
        Image sombra = Imagen("SombraInferior", raiz, sVineta, new Color(0f, 0.02f, 0.06f, 0.75f), false);
        Estirar(sombra.rectTransform);

        // Marco holográfico del retrato (grande, sobresale por arriba)
        RectTransform marco = Nodo("MarcoRetrato", raiz);
        Ubicar(marco, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(90f, 60f), new Vector2(340f, 420f));

        Image halo = Imagen("Resplandor", marco, sResplandor, new Color(Cian.r, Cian.g, Cian.b, 0.3f));
        Estirar(halo.rectTransform, -34f, -34f, -34f, -34f);
        Image fondoRetrato = Imagen("Fondo", marco, sPanel, new Color(0.02f, 0.06f, 0.1f, 0.96f));
        Estirar(fondoRetrato.rectTransform);

        RectTransform mascara = Nodo("Mascara", marco);
        Estirar(mascara, 10f, 10f, 10f, 10f);
        mascara.gameObject.AddComponent<RectMask2D>();

        Image retrato = Imagen("Retrato", mascara, null, Color.white, false);
        Estirar(retrato.rectTransform);
        retrato.preserveAspect = true;
        retrato.sprite = AssetDatabaseCargar("Assets/_Project/Sprites/Portraits_Leydi/Leydi_Normal.jpg");
        dialogo.retratoLeydi = retrato;

        Image lineas = Imagen("LineasEscaneo", mascara, sLineas, new Color(0.3f, 0.9f, 1f, 0.55f), false);
        Estirar(lineas.rectTransform);
        lineas.type = Image.Type.Tiled;

        Image bordeRetrato = Imagen("Borde", marco, sBorde, new Color(Cian.r, Cian.g, Cian.b, 0.95f));
        Estirar(bordeRetrato.rectTransform);

        // Caja de texto
        RectTransform caja = Panel("CajaTexto", raiz, Cian, 0.2f);
        Ubicar(caja, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(470f, 60f), new Vector2(1360f, 240f));

        // Etiqueta con el nombre
        RectTransform etiqueta = Nodo("EtiquetaNombre", caja);
        Ubicar(etiqueta, new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(34f, -6f), new Vector2(230f, 56f));
        Image etiquetaFondo = Imagen("Fondo", etiqueta, sPanel, Cian);
        Estirar(etiquetaFondo.rectTransform);
        TextMeshProUGUI nombre = Etiqueta("Nombre", etiqueta, "Leydi", 32f, new Color(0.02f, 0.08f, 0.12f), FontStyles.Bold, TextAlignmentOptions.Center);
        Estirar(nombre.rectTransform);
        dialogo.textoNombre = nombre;

        TextMeshProUGUI texto = Etiqueta("TextoLeydi", caja, "...", 36f, Texto, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        Estirar(texto.rectTransform, 48f, 60f, 52f, 54f);
        dialogo.textoLeydi = texto;

        TextMeshProUGUI cont = Etiqueta("IndicadorContinuar", caja, "[E] CONTINUAR", 22f, Cian, FontStyles.Bold, TextAlignmentOptions.BottomRight);
        Ubicar(cont.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-34f, 14f), new Vector2(240f, 34f));
        dialogo.indicadorContinuar = cont.rectTransform;
        return dialogo;
    }

    static Sprite AssetDatabaseCargar(string ruta)
    {
        return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }

    // ------------------------------------------------------------ Avisos y efectos
    static AvisoFlotante ConstruirAviso(Transform padre)
    {
        RectTransform raiz = Panel("AvisoFlotante", padre, new Color(0.4f, 1f, 0.6f), 0.2f);
        Ubicar(raiz, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(720f, 76f));
        CanvasGroup g = raiz.gameObject.AddComponent<CanvasGroup>();
        g.alpha = 0f;
        g.blocksRaycasts = false;

        TextMeshProUGUI t = Etiqueta("Texto", raiz, "", 28f, Texto, FontStyles.Bold, TextAlignmentOptions.Center);
        Estirar(t.rectTransform, 20f, 20f, 0f, 0f);

        AvisoFlotante aviso = raiz.gameObject.AddComponent<AvisoFlotante>();
        aviso.grupo = g;
        aviso.texto = t;
        return aviso;
    }

    static EfectosPantalla ConstruirEfectos(Transform padre)
    {
        RectTransform raiz = Nodo("EfectosPantalla", padre);
        Estirar(raiz);
        EfectosPantalla fx = raiz.gameObject.AddComponent<EfectosPantalla>();

        Image dano = Imagen("DestelloDano", raiz, sVineta, new Color(1f, 0.1f, 0.1f, 0f), false);
        Estirar(dano.rectTransform);
        fx.destelloDano = dano;

        Image negro = Imagen("FundidoNegro", raiz, null, Color.black, false, true);
        Estirar(negro.rectTransform);
        fx.fundidoNegro = negro;
        return fx;
    }

    // ------------------------------------------------------------ Pausa
    static void ConstruirPausa(Transform padre)
    {
        RectTransform raiz = Nodo("MenuPausa", padre);
        Estirar(raiz);
        CanvasGroup grupo = raiz.gameObject.AddComponent<CanvasGroup>();
        MenuPausa menu = raiz.gameObject.AddComponent<MenuPausa>();
        menu.panel = grupo;

        Image velo = Imagen("Velo", raiz, null, new Color(0f, 0.01f, 0.03f, 0.72f), false, true);
        Estirar(velo.rectTransform);

        RectTransform panel = Panel("PanelPausa", raiz, Cian, 0.28f);
        Ubicar(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 640f));

        TextMeshProUGUI titulo = Etiqueta("Titulo", panel, "PAUSA", 64f, Texto, FontStyles.Bold, TextAlignmentOptions.Center);
        Ubicar(titulo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(520f, 80f));

        TextMeshProUGUI sub = Etiqueta("Subtitulo", panel, "Respira, planifica tu ruta y sigue.", 22f, TextoSuave, FontStyles.Italic, TextAlignmentOptions.Center);
        Ubicar(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(520f, 34f));

        menu.botonContinuar = Boton("BotonContinuar", panel, "CONTINUAR", new Color(0.35f, 1f, 0.6f), new Vector2(440f, 76f), 32f);
        Ubicar((RectTransform)menu.botonContinuar.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -210f), new Vector2(440f, 76f));
        menu.botonReintentar = Boton("BotonReintentar", panel, "REINTENTAR NIVEL", CianSuave, new Vector2(440f, 76f), 32f);
        Ubicar((RectTransform)menu.botonReintentar.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -304f), new Vector2(440f, 76f));
        menu.botonSalir = Boton("BotonSalir", panel, "SALIR", new Color(1f, 0.4f, 0.4f), new Vector2(440f, 76f), 32f);
        Ubicar((RectTransform)menu.botonSalir.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -398f), new Vector2(440f, 76f));

        TextMeshProUGUI pie = Etiqueta("Pie", panel, "WASD / Flechas: mover      R: reintentar      ESC: continuar", 18f, TextoSuave,
                                       FontStyles.Normal, TextAlignmentOptions.Center);
        Ubicar(pie.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(560f, 30f));
    }

    // ------------------------------------------------------------ Fin de nivel
    static void ConstruirFin(Transform padre)
    {
        RectTransform raiz = Nodo("PantallaFinNivel", padre);
        Estirar(raiz);
        CanvasGroup grupo = raiz.gameObject.AddComponent<CanvasGroup>();
        PantallaFinNivel fin = raiz.gameObject.AddComponent<PantallaFinNivel>();
        fin.panel = grupo;

        Image velo = Imagen("Velo", raiz, null, new Color(0f, 0.01f, 0.03f, 0.78f), false, true);
        Estirar(velo.rectTransform);

        RectTransform panel = Panel("PanelResultado", raiz, Cian, 0.28f);
        Ubicar(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180f, 640f));

        fin.acentoSuperior = Imagen("AcentoSuperior", panel, sPanel, Cian);
        Ubicar(fin.acentoSuperior.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(420f, 8f));

        fin.titulo = Etiqueta("Titulo", panel, "¡SECTOR ASEGURADO!", 62f, Texto, FontStyles.Bold, TextAlignmentOptions.Center);
        Ubicar(fin.titulo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1000f, 80f));

        fin.motivo = Etiqueta("Motivo", panel, "", 26f, TextoSuave, FontStyles.Italic, TextAlignmentOptions.Center);
        Ubicar(fin.motivo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -136f), new Vector2(1000f, 36f));

        // Retrato
        RectTransform marco = Nodo("MarcoRetrato", panel);
        Ubicar(marco, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(60f, -30f), new Vector2(300f, 380f));
        Image fondoR = Imagen("Fondo", marco, sPanel, new Color(0.02f, 0.06f, 0.1f, 0.96f));
        Estirar(fondoR.rectTransform);
        RectTransform mascara = Nodo("Mascara", marco);
        Estirar(mascara, 8f, 8f, 8f, 8f);
        mascara.gameObject.AddComponent<RectMask2D>();
        fin.retratoLeydi = Imagen("Retrato", mascara, null, Color.white, false);
        Estirar(fin.retratoLeydi.rectTransform);
        fin.retratoLeydi.preserveAspect = true;
        Image bordeR = Imagen("Borde", marco, sBorde, new Color(Cian.r, Cian.g, Cian.b, 0.95f));
        Estirar(bordeR.rectTransform);
        fin.retratoVictoria = AssetDatabaseCargar("Assets/_Project/Sprites/Portraits_Leydi/Leydi_Victoria.jpg");
        fin.retratoDerrota = AssetDatabaseCargar("Assets/_Project/Sprites/Portraits_Leydi/Leydi_Derrota.jpg");
        fin.retratoLeydi.sprite = fin.retratoVictoria;

        // Estadísticas
        fin.estadisticas = Etiqueta("Estadisticas", panel, "", 30f, Texto, FontStyles.Bold, TextAlignmentOptions.TopLeft);
        Ubicar(fin.estadisticas.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(420f, 40f), new Vector2(700f, 150f));
        fin.estadisticas.lineSpacing = 20f;

        // Estrellas
        RectTransform filaEstrellas = Nodo("Estrellas", panel);
        Ubicar(filaEstrellas, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(420f, -30f), new Vector2(300f, 84f));
        HorizontalLayoutGroup hl = filaEstrellas.gameObject.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 16f;
        hl.childControlWidth = false;
        hl.childControlHeight = false;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = false;
        hl.childAlignment = TextAnchor.MiddleLeft;
        fin.estrellas = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            Image e = Imagen("Estrella" + (i + 1), filaEstrellas, sEstVacia, Color.white, false);
            e.rectTransform.sizeDelta = new Vector2(84f, 84f);
            e.preserveAspect = true;
            fin.estrellas[i] = e;
        }
        fin.estrellaLlena = sEstLlena;
        fin.estrellaVacia = sEstVacia;

        fin.frase = Etiqueta("FraseLeydi", panel, "", 24f, CianSuave, FontStyles.Italic, TextAlignmentOptions.TopLeft);
        Ubicar(fin.frase.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(420f, -112f), new Vector2(700f, 70f));

        fin.botonReintentar = Boton("BotonReintentar", panel, "REINTENTAR", new Color(0.35f, 1f, 0.6f), new Vector2(340f, 72f), 30f);
        Ubicar((RectTransform)fin.botonReintentar.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-190f, 36f), new Vector2(340f, 72f));
        fin.botonSalir = Boton("BotonSalir", panel, "SALIR", new Color(1f, 0.4f, 0.4f), new Vector2(340f, 72f), 30f);
        Ubicar((RectTransform)fin.botonSalir.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(190f, 36f), new Vector2(340f, 72f));
    }
}
