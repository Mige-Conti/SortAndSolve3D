using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Construye en tiempo de ejecución el nivel elegido (Progreso.nivelActual) dentro de la escena de juego.
// Reutiliza como PLANTILLAS los objetos que ya existen en la escena (muros, tacho, caja, piedra, bache,
// ácido, puerta, placa, rata) y los recolorea para los 7 tipos de residuo.
[DefaultExecutionOrder(-800)]
public class GeneradorNiveles : MonoBehaviour
{
    const int ColMin = -5;     // el mapa de 11 columnas ocupa x = -5 .. 5
    const int ZBase = -8;      // la fila inferior del mapa queda en z = -8

    Transform raiz;
    Transform plantillas;
    int capaObstaculo, capaBasura;
    readonly Dictionary<string, Material> cacheMat = new Dictionary<string, Material>();

    GameObject tMuro, tTacho, tCaja, tPiedra, tBache, tAcido, tPuerta, tPlaca, tRata;

    static readonly Dictionary<char, string> Tags = new Dictionary<char, string>
    {
        { 'a', "ResiduoPapel" }, { 'n', "ResiduoGeneral" }, { 'r', "ResiduoPeligroso" },
        { 'm', "ResiduoOrganico" }, { 'v', "ResiduoVidrio" }, { 'y', "ResiduoMetal" }, { 'b', "ResiduoPlastico" }
    };

    static readonly Dictionary<char, string> Nombres = new Dictionary<char, string>
    {
        { 'a', "PAPEL" }, { 'n', "GENERAL" }, { 'r', "PELIGROSO" },
        { 'm', "ORGÁNICO" }, { 'v', "VIDRIO" }, { 'y', "METAL" }, { 'b', "PLÁSTICO" }
    };

    public static Color ColorDe(char c)
    {
        switch (c)
        {
            case 'a': return new Color(0.18f, 0.45f, 1f);
            case 'n': return new Color(0.07f, 0.07f, 0.09f);
            case 'r': return new Color(0.92f, 0.12f, 0.1f);
            case 'm': return new Color(0.47f, 0.27f, 0.12f);
            case 'v': return new Color(0.12f, 0.72f, 0.28f);
            case 'y': return new Color(1f, 0.84f, 0.08f);
            default: return new Color(0.96f, 0.96f, 0.96f);
        }
    }

    // ------------------------------------------------------------------ arranque
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (FindFirstObjectByType<PlayerMovement3D>() == null) return;
        if (FindFirstObjectByType<GeneradorNiveles>() != null) return;
        new GameObject("GeneradorNiveles").AddComponent<GeneradorNiveles>();
        // Estos componentes normalmente se crean solos solo en la primera escena del juego.
        if (FindFirstObjectByType<ControladorCamara>() == null) new GameObject("ControladorCamara").AddComponent<ControladorCamara>();
        if (FindFirstObjectByType<OclusionJack>() == null) new GameObject("OclusionJack").AddComponent<OclusionJack>();
        if (FindFirstObjectByType<AyudaRuta>() == null) new GameObject("AyudaRuta").AddComponent<AyudaRuta>();
        new GameObject("ParchesUI").AddComponent<ParchesUI>();
    }

    void Awake()
    {
        capaObstaculo = LayerMask.NameToLayer("Obstaculo");
        capaBasura = LayerMask.NameToLayer("Basura");
        DatosNivel d = DatosNiveles.Obtener(Progreso.nivelActual);

        if (!BuscarPlantillas())
        {
            Debug.LogWarning("GeneradorNiveles: no se encontraron las plantillas de la escena; se deja el nivel original.");
            return;
        }

        raiz = new GameObject("_Nivel_Generado").transform;
        ConstruirNivel(d);
        StartCoroutine(Interfaz(d));
    }

    // ------------------------------------------------------------------ plantillas
    bool BuscarPlantillas()
    {
        plantillas = new GameObject("_Plantillas").transform;
        plantillas.gameObject.SetActive(false);

        ContenedorReciclaje3D tacho = FindFirstObjectByType<ContenedorReciclaje3D>();
        Bache3D bache = FindFirstObjectByType<Bache3D>();
        TrampaAcido3D acido = FindFirstObjectByType<TrampaAcido3D>();
        PuertaLogica3D puerta = FindFirstObjectByType<PuertaLogica3D>();
        PlacaPresion3D placa = FindFirstObjectByType<PlacaPresion3D>();
        PatrullaRata3D rata = FindFirstObjectByType<PatrullaRata3D>();
        if (tacho == null || bache == null || acido == null || puerta == null || placa == null || rata == null) return false;

        GameObject caja = null, piedra = null, muro = null;
        foreach (Rigidbody rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
        {
            if (rb.gameObject.layer != capaBasura) continue;
            if (rb.CompareTag("Piedra")) { if (piedra == null) piedra = rb.gameObject; }
            else if (caja == null) caja = rb.gameObject;
        }
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.gameObject.layer == capaObstaculo && t.name.StartsWith("Muro") && t.GetComponent<MeshRenderer>() != null) { muro = t.gameObject; break; }
        }
        if (caja == null || piedra == null || muro == null) return false;

        tMuro = Guardar(muro); tTacho = Guardar(tacho.gameObject); tCaja = Guardar(caja); tPiedra = Guardar(piedra);
        tBache = Guardar(bache.gameObject); tAcido = Guardar(acido.gameObject); tPuerta = Guardar(puerta.gameObject);
        tPlaca = Guardar(placa.gameObject); tRata = Guardar(rata.gameObject);

        // Quitar el nivel original (se desactiva ya para que no cuente en las búsquedas de esta escena).
        Quitar<ContenedorReciclaje3D>(); Quitar<Bache3D>(); Quitar<TrampaAcido3D>(); Quitar<PuertaLogica3D>();
        Quitar<PlacaPresion3D>(); Quitar<PatrullaRata3D>();
        foreach (Rigidbody rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
        {
            if (rb.gameObject.layer == capaBasura) Quitar(rb.gameObject);
        }
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t == null || t.root == plantillas) continue;
            if (t.gameObject.layer == capaObstaculo && t.name.StartsWith("Muro") && t.GetComponent<MeshRenderer>() != null) Quitar(t.gameObject);
        }
        return true;
    }

    GameObject Guardar(GameObject original)
    {
        GameObject c = Instantiate(original, plantillas);
        c.name = original.name;
        return c;
    }

    void Quitar<T>() where T : Component
    {
        foreach (T c in FindObjectsByType<T>(FindObjectsSortMode.None))
        {
            if (c != null && c.transform.root != plantillas) Quitar(c.gameObject);
        }
    }

    static void Quitar(GameObject g)
    {
        if (g == null) return;
        g.SetActive(false);
        Destroy(g);
    }

    // ------------------------------------------------------------------ construcción
    Vector3 Celda(int col, int fila, int alto, float y)
    {
        return new Vector3(ColMin + col, y, ZBase + (alto - 1 - fila));
    }

    GameObject Crear(GameObject plantilla, Vector3 pos, string nombre)
    {
        GameObject g = Instantiate(plantilla, raiz);
        g.transform.position = new Vector3(pos.x, plantilla.transform.position.y, pos.z);
        g.name = nombre;
        g.SetActive(true);
        return g;
    }

    void ConstruirNivel(DatosNivel d)
    {
        string[] m = d.mapa;
        int alto = m.Length;
        int ancho = 0;
        foreach (string f in m) ancho = Mathf.Max(ancho, f.Length);
        char[,] g = new char[ancho, alto];
        for (int y = 0; y < alto; y++)
            for (int x = 0; x < ancho; x++) g[x, y] = x < m[y].Length ? m[y][x] : ' ';

        Vector3 inicio = Vector3.zero, tableta = Vector3.zero;
        Vector2Int[] ratas = new Vector2Int[4];
        bool[] hayRata = new bool[4];
        PuertaLogica3D puerta = null;
        PlacaPresion3D placa = null;
        HashSet<char> colores = new HashSet<char>();

        // 1) elementos
        for (int y = 0; y < alto; y++)
        {
            for (int x = 0; x < ancho; x++)
            {
                char c = g[x, y];
                Vector3 p = Celda(x, y, alto, 0f);
                if (c == '#') { if (ConMuroVecino(g, x, y, ancho, alto)) Crear(tMuro, p, "Muro"); }
                else if (c == '@') inicio = p;
                else if (c == 'T') tableta = p;
                else if (c >= 'a' && c <= 'z' && Tags.ContainsKey(c)) { ConfigurarCaja(Crear(tCaja, p, "Caja_" + Nombres[c]), c); colores.Add(c); }
                else if (c >= 'A' && c <= 'Z' && Tags.ContainsKey(char.ToLower(c))) { ConfigurarTacho(Crear(tTacho, p, "Tacho_" + Nombres[char.ToLower(c)]), char.ToLower(c)); colores.Add(char.ToLower(c)); }
                else if (c == 'o') Crear(tPiedra, p, "Piedra");
                else if (c == '~') Crear(tBache, p, "Bache");
                else if (c == '*') Crear(tAcido, p, "Acido");
                else if (c == 'D') puerta = Crear(tPuerta, p, "Puerta").GetComponent<PuertaLogica3D>();
                else if (c == '_') placa = Crear(tPlaca, p, "Placa").GetComponent<PlacaPresion3D>();
                else if (c >= '1' && c <= '4') { ratas[c - '1'] = new Vector2Int(x, y); hayRata[c - '1'] = true; }
            }
        }
        if (placa != null && puerta != null) placa.puertaConectada = puerta;

        // 2) ratas
        for (int i = 0; i < 4; i += 2)
        {
            if (!hayRata[i] || !hayRata[i + 1]) continue;
            Vector3 a = Celda(ratas[i].x, ratas[i].y, alto, 0f);
            Vector3 b = Celda(ratas[i + 1].x, ratas[i + 1].y, alto, 0f);
            GameObject r = Crear(tRata, a, "Rata");
            Transform pa = new GameObject("PuntoA").transform; pa.SetParent(raiz); pa.position = new Vector3(a.x, r.transform.position.y, a.z);
            Transform pb = new GameObject("PuntoB").transform; pb.SetParent(raiz); pb.position = new Vector3(b.x, r.transform.position.y, b.z);
            PatrullaRata3D pr = r.GetComponent<PatrullaRata3D>();
            if (pr != null) pr.waypoints = new Transform[] { pa, pb };
        }

        // 3) Jack y la tableta
        PlayerMovement3D jugador = FindFirstObjectByType<PlayerMovement3D>();
        if (jugador != null)
        {
            Vector3 pj = jugador.transform.position;
            jugador.transform.position = new Vector3(inicio.x, pj.y, inicio.z);
            jugador.transform.rotation = Quaternion.identity;
        }
        TabletaInteractuable tab = FindFirstObjectByType<TabletaInteractuable>();
        if (tab != null)
        {
            Vector3 pt = tab.transform.position;
            tab.transform.position = new Vector3(tableta.x, pt.y, tableta.z);
            tab.conversacionDelNivel = ConstruirDialogo(d, tab);
        }

        // 4) datos del GameManager
        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm != null)
        {
            gm.numeroNivel = d.numero;
            gm.nombreSector = d.nombre;
            gm.movimientosMaximos = d.movimientos;
            gm.vidasMaximas = d.vidas;
        }

        OcultarMobiliario(ancho, alto);
        ColoresUsados = colores;
    }

    public static HashSet<char> ColoresUsados = new HashSet<char>();

    static bool ConMuroVecino(char[,] g, int x, int y, int ancho, int alto)
    {
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= ancho || ny >= alto) continue;
                char c = g[nx, ny];
                if (c != '#' && c != ' ') return true;
            }
        return false;
    }

    // ------------------------------------------------------------------ recoloreo
    Material Tinte(Material origen, Color col, float emision)
    {
        if (origen == null) return null;
        string clave = origen.GetInstanceID() + "_" + ColorUtility.ToHtmlStringRGB(col) + "_" + emision;
        Material mat;
        if (cacheMat.TryGetValue(clave, out mat)) return mat;
        mat = new Material(origen);
        mat.color = col;
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", col * emision);
        }
        cacheMat[clave] = mat;
        return mat;
    }

    static bool EsClaro(Color c) { return (c.r + c.g + c.b) / 3f > 0.55f; }

    void ConfigurarTacho(GameObject t, char c)
    {
        Color col = ColorDe(c);
        ContenedorReciclaje3D cont = t.GetComponent<ContenedorReciclaje3D>();
        if (cont != null) cont.tagResiduoAceptado = Tags[c];

        Renderer cuerpo = t.GetComponent<Renderer>();
        if (cuerpo != null) cuerpo.sharedMaterial = Tinte(cuerpo.sharedMaterial, col, 0.12f);

        foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
        {
            if (r.gameObject == t) continue;
            if (r.name.Contains("Zona")) r.sharedMaterial = Tinte(r.sharedMaterial, col, 0.6f);
            else if (r.name.Contains("Tapa")) r.sharedMaterial = Tinte(r.sharedMaterial, col * 0.8f, 0.08f);
        }
        foreach (TextMeshPro tm in t.GetComponentsInChildren<TextMeshPro>(true))
        {
            tm.text = Nombres[c];
            tm.color = EsClaro(col) ? new Color(0.08f, 0.08f, 0.1f) : Color.white;
        }
        foreach (Light l in t.GetComponentsInChildren<Light>(true)) l.color = EsClaro(col) ? col : Color.Lerp(col, Color.white, 0.25f);

        // Gema flotante del color del tacho: se ve desde lejos
        GameObject gema = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(gema.GetComponent<Collider>());
        gema.name = "dec_Gema";
        gema.transform.SetParent(t.transform, false);
        gema.transform.localScale = Vector3.one * 0.28f;
        gema.transform.position = t.transform.position + Vector3.up * 1.15f;
        gema.transform.rotation = Quaternion.Euler(45f, 45f, 0f);
        Renderer gr = gema.GetComponent<Renderer>();
        Material baseMat = cuerpo != null ? cuerpo.sharedMaterial : gr.sharedMaterial;
        Material gm = new Material(baseMat);
        gm.color = Color.Lerp(col, Color.white, 0.2f);
        if (gm.HasProperty("_EmissionColor")) { gm.EnableKeyword("_EMISSION"); gm.SetColor("_EmissionColor", col * 2.2f); }
        gr.sharedMaterial = gm;
        gema.AddComponent<FlotarSuave>();
    }

    void ConfigurarCaja(GameObject cajaObj, char c)
    {
        Color col = ColorDe(c);
        cajaObj.tag = Tags[c];
        foreach (Renderer r in cajaObj.GetComponentsInChildren<Renderer>(true))
        {
            if (r.gameObject == cajaObj) continue;
            if (r.name.Contains("Franja") || r.name.Contains("Etiqueta")) r.sharedMaterial = Tinte(r.sharedMaterial, col, 0.5f);
        }
        foreach (TextMeshPro tm in cajaObj.GetComponentsInChildren<TextMeshPro>(true))
        {
            tm.text = Nombres[c];
            tm.color = EsClaro(col) ? new Color(0.08f, 0.08f, 0.1f) : Color.white;
        }
        foreach (Light l in cajaObj.GetComponentsInChildren<Light>(true)) l.color = EsClaro(col) ? col : Color.Lerp(col, Color.white, 0.2f);
    }

    // ------------------------------------------------------------------ diálogo de Leydi
    LineaDialogo[] ConstruirDialogo(DatosNivel d, TabletaInteractuable tab)
    {
        Dictionary<string, Sprite> retratos = new Dictionary<string, Sprite>();
        LineaDialogo[] viejas = tab.conversacionDelNivel;
        if (viejas != null)
        {
            if (viejas.Length > 0 && viejas[0].expresionLeydi != null) retratos["saludando"] = viejas[0].expresionLeydi;
            if (viejas.Length > 1 && viejas[1].expresionLeydi != null) retratos["intelectual"] = viejas[1].expresionLeydi;
            foreach (LineaDialogo l in viejas) if (l.expresionLeydi != null && !retratos.ContainsKey("normal")) retratos["normal"] = l.expresionLeydi;
        }
        PantallaFinNivel fin = FindFirstObjectByType<PantallaFinNivel>(FindObjectsInactive.Include);
        if (fin != null)
        {
            if (fin.retratoVictoria != null) retratos["victoria"] = fin.retratoVictoria;
            if (fin.retratoDerrota != null) retratos["derrota"] = fin.retratoDerrota;
        }
#if UNITY_EDITOR
        string[] nombres = { "Normal", "Saludando", "Intelectual", "Seria", "Bromista", "Cansada", "Avergonzada", "Victoria", "Derrota" };
        foreach (string n in nombres)
        {
            if (retratos.ContainsKey(n.ToLower())) continue;
            Sprite s = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Sprites/Portraits_Leydi/Leydi_" + n + ".jpg");
            if (s != null) retratos[n.ToLower()] = s;
        }
#endif
        Sprite alternativo = null;
        foreach (KeyValuePair<string, Sprite> kv in retratos) { alternativo = kv.Value; break; }

        List<LineaDialogo> lista = new List<LineaDialogo>();
        foreach (string linea in d.dialogo)
        {
            int barra = linea.IndexOf('|');
            string clave = linea.Substring(0, barra);
            string texto = linea.Substring(barra + 1);
            Sprite s;
            if (!retratos.TryGetValue(clave, out s))
            {
                if (!retratos.TryGetValue("intelectual", out s)) s = alternativo;
            }
            LineaDialogo l = new LineaDialogo();
            l.texto = texto;
            l.expresionLeydi = s;
            lista.Add(l);
        }
        return lista.ToArray();
    }

    // ------------------------------------------------------------------ decoración que estorba
    void OcultarMobiliario(int ancho, int alto)
    {
        float xMin = ColMin - 0.7f, xMax = ColMin + ancho - 0.3f;
        float zMin = ZBase - 0.7f, zMax = ZBase + alto - 0.3f;
        string[] grupos = { "Mobiliario_Urbano", "Vegetacion" };
        foreach (string nom in grupos)
        {
            GameObject grupo = GameObject.Find(nom);
            if (grupo == null) continue;
            foreach (Transform h in grupo.transform)
            {
                Vector3 p = h.position;
                if (p.x > xMin && p.x < xMax && p.z > zMin && p.z < zMax) h.gameObject.SetActive(false);
            }
        }
    }

    // ------------------------------------------------------------------ interfaz del nivel
    IEnumerator Interfaz(DatosNivel d)
    {
        yield return null;
        GameObject cv = new GameObject("UI_NivelExtra");
        Canvas canvas = cv.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        CanvasScaler cs = cv.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;

        // Leyenda de colores (solo los usados en este nivel)
        GameObject ley = new GameObject("Leyenda", typeof(RectTransform));
        ley.transform.SetParent(cv.transform, false);
        RectTransform lr = ley.GetComponent<RectTransform>();
        lr.anchorMin = lr.anchorMax = new Vector2(0f, 0.5f);
        lr.pivot = new Vector2(0f, 0.5f);
        lr.anchoredPosition = new Vector2(24f, -40f);
        char[] orden = { 'a', 'n', 'r', 'y', 'v', 'm', 'b' };
        int n = 0;
        foreach (char c in orden) if (ColoresUsados.Contains(c)) n++;
        lr.sizeDelta = new Vector2(250f, 46f * n + 50f);
        Image fondo = ley.AddComponent<Image>();
        fondo.color = new Color(0.03f, 0.05f, 0.1f, 0.72f);
        TextMeshProUGUI cab = NuevoTexto(ley.transform, "COLORES · NTP 900.058", 17, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -8f), new Vector2(0f, 30f));
        cab.color = new Color(0.65f, 0.85f, 1f);
        cab.alignment = TextAlignmentOptions.Center;
        cab.fontStyle = FontStyles.Bold;
        int i = 0;
        foreach (char c in orden)
        {
            if (!ColoresUsados.Contains(c)) continue;
            GameObject fila = new GameObject("Fila_" + Nombres[c], typeof(RectTransform));
            fila.transform.SetParent(ley.transform, false);
            RectTransform fr = fila.GetComponent<RectTransform>();
            fr.anchorMin = new Vector2(0f, 1f); fr.anchorMax = new Vector2(1f, 1f);
            fr.pivot = new Vector2(0.5f, 1f);
            fr.anchoredPosition = new Vector2(0f, -44f - 46f * i);
            fr.sizeDelta = new Vector2(-20f, 40f);
            GameObject cuadro = new GameObject("Color", typeof(RectTransform));
            cuadro.transform.SetParent(fila.transform, false);
            RectTransform qr = cuadro.GetComponent<RectTransform>();
            qr.anchorMin = qr.anchorMax = new Vector2(0f, 0.5f); qr.pivot = new Vector2(0f, 0.5f);
            qr.anchoredPosition = new Vector2(6f, 0f); qr.sizeDelta = new Vector2(30f, 30f);
            Image qi = cuadro.AddComponent<Image>();
            qi.color = ColorDe(c);
            Outline ol = cuadro.AddComponent<Outline>(); ol.effectColor = new Color(1f, 1f, 1f, 0.8f); ol.effectDistance = new Vector2(1.5f, -1.5f);
            TextMeshProUGUI t = NuevoTexto(fila.transform, Nombres[c], 20, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(46f, 0f), new Vector2(-50f, 0f));
            t.alignment = TextAlignmentOptions.MidlineLeft;
            i++;
        }

        // Cartel de inicio de nivel
        GameObject cart = new GameObject("Cartel", typeof(RectTransform));
        cart.transform.SetParent(cv.transform, false);
        RectTransform cr = cart.GetComponent<RectTransform>();
        cr.anchorMin = new Vector2(0f, 0.5f); cr.anchorMax = new Vector2(1f, 0.5f);
        cr.sizeDelta = new Vector2(0f, 260f);
        cr.anchoredPosition = new Vector2(0f, 120f);
        CanvasGroup grupo = cart.AddComponent<CanvasGroup>();
        Image banda = cart.AddComponent<Image>();
        banda.color = new Color(0.02f, 0.04f, 0.09f, 0.82f);
        TextMeshProUGUI t1 = NuevoTexto(cart.transform, "NIVEL " + d.numero + " · " + d.dificultad, 34, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(0f, -10f), new Vector2(0f, -10f));
        t1.alignment = TextAlignmentOptions.Center; t1.color = new Color(1f, 0.55f, 0.3f); t1.fontStyle = FontStyles.Bold;
        TextMeshProUGUI t2 = NuevoTexto(cart.transform, d.nombre.ToUpper(), 84, new Vector2(0f, 0.25f), new Vector2(1f, 0.85f), Vector2.zero, Vector2.zero);
        t2.alignment = TextAlignmentOptions.Center; t2.fontStyle = FontStyles.Bold; t2.color = Color.white;
        TextMeshProUGUI t3 = NuevoTexto(cart.transform, d.subtitulo + "   ·   Máx. " + d.movimientos + " movimientos", 28, new Vector2(0f, 0f), new Vector2(1f, 0.32f), Vector2.zero, Vector2.zero);
        t3.alignment = TextAlignmentOptions.Center; t3.color = new Color(0.7f, 0.9f, 1f);

        grupo.alpha = 0f;
        float t0 = 0f;
        while (t0 < 0.6f) { t0 += Time.unscaledDeltaTime; grupo.alpha = t0 / 0.6f; cr.localScale = Vector3.one * (0.9f + 0.1f * (t0 / 0.6f)); yield return null; }
        grupo.alpha = 1f;
        yield return new WaitForSecondsRealtime(2.3f);
        t0 = 0f;
        while (t0 < 0.7f) { t0 += Time.unscaledDeltaTime; grupo.alpha = 1f - t0 / 0.7f; yield return null; }
        Destroy(cart);
    }

    static TextMeshProUGUI NuevoTexto(Transform padre, string texto, float tam, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 delta)
    {
        GameObject go = new GameObject("Texto", typeof(RectTransform));
        go.transform.SetParent(padre, false);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = aMin; r.anchorMax = aMax;
        r.offsetMin = pos; r.offsetMax = pos + delta;
        if (delta == Vector2.zero) { r.offsetMin = pos; r.offsetMax = pos; }
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = texto; t.fontSize = tam; t.color = Color.white; t.raycastTarget = false;
        return t;
    }
}

// Flota y gira suavemente (gemas de los tachos).
public class FlotarSuave : MonoBehaviour
{
    Vector3 baseLocal;
    float fase;
    void Start() { baseLocal = transform.localPosition; fase = Random.value * 6.28f; }
    void Update()
    {
        transform.localPosition = baseLocal + Vector3.up * (Mathf.Sin(Time.time * 2f + fase) * 0.08f);
        transform.Rotate(0f, 70f * Time.deltaTime, 0f, Space.World);
    }
}
