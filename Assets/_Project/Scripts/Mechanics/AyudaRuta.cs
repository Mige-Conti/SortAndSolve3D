using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// La "ruta más segura" de Leydi.
//  1) Al empezar: flechas que llevan a Jack hasta la tableta de Leydi.
//  2) Después de hablar con ella: planea SIEMPRE la siguiente tarea del nivel
//     (entregar una caja a su contenedor, o preparar el camino: llevar una piedra a la placa
//     de la puerta o rellenar un bache) leyendo el nivel real de la escena.
//     Dibuja flechas en el suelo + marcadores sobre el objeto y el destino, y escribe en pantalla
//     qué hacer, cuántos pasos y con qué tecla. Se recalcula sola tras cada paso. Tecla H: mostrar/ocultar.
public class AyudaRuta : MonoBehaviour
{
    public static AyudaRuta Instancia { get; private set; }

    [Header("Cuadrícula del nivel (centros de celda)")]
    public int xMin = -5;
    public int xMax = 5;
    public int zMin = -8;
    public int zMax = 15;

    [Header("Aspecto")]
    public Color colorRuta = new Color(0.35f, 0.95f, 1f, 1f);
    public Color colorEmpuje = new Color(1f, 0.62f, 0.15f, 1f);
    public float alturaFlechas = 0.045f;

    [Header("Panel de indicaciones")]
    public Vector2 posicionPanel = new Vector2(0f, -165f);
    public Vector2 tamanoPanel = new Vector2(1060f, 150f);

    private enum Modo { Nada, Tableta, Solucion }

    private struct Paso
    {
        public int celda;
        public int dir;
        public bool empuja;
        public int quien;
    }

    private class Obj
    {
        public int celda;
        public bool piedra;
        public string tag;
    }

    private class Resultado
    {
        public List<Paso> pasos = new List<Paso>();
        public int jugadorFinal;
        public int objetoFinal;
    }

    // ---------------------------------------------------------------- estado
    private Modo modo = Modo.Nada;
    private bool visible = true;
    private bool anunciar;
    private bool avisoFalloDado;
    private bool pendiente;
    private float tCambio;
    private int generacion;
    private Coroutine rutinaPlan;
    private readonly List<Paso> ruta = new List<Paso>();
    private int celdaObjeto = -1;
    private int celdaDestino = -1;
    private string textoObjetivo = "";
    private bool tareaEsEntrega;

    private PlayerMovement3D jugador;
    private TabletaInteractuable tableta;

    // ---------------------------------------------------------------- datos del nivel
    private int ancho, alto, nCeldas;
    private bool[] pared, acido, rata;
    private int nTachos;
    private int[] tachoCelda = new int[8];
    private string[] tachoTag = new string[8];
    private int nBaches;
    private int[] bacheCelda = new int[4];
    private bool[] bacheLleno = new bool[4];
    private int puertaCelda = -1, placaCelda = -1;
    private bool puertaAbiertaFija;
    private readonly List<Obj> objs = new List<Obj>();
    private int jugadorCelda;
    private int[] bufPrev, bufCola;
    private byte[] bufDir;
    private bool[] bufPush;

    private static readonly int[] DX = { 0, 0, -1, 1 };
    private static readonly int[] DZ = { 1, -1, 0, 0 };
    private static readonly string[] TECLA = { "W", "S", "A", "D" };
    private static readonly string[] PANTALLA = { "arriba-izquierda", "abajo-derecha", "abajo-izquierda", "arriba-derecha" };

    // ---------------------------------------------------------------- visual
    private Transform raiz;
    private Sprite sprFlecha, sprAnillo;
    private readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
    private readonly List<Color> coloresBase = new List<Color>();
    private readonly List<float> escalasBase = new List<float>();
    private int activos;
    private SpriteRenderer anilloDestino, anilloEmpuje, marcaObjeto, marcaDestino;
    private Camera cam;

    // ---------------------------------------------------------------- panel de texto
    private GameObject panelGuia;
    private TextMeshProUGUI textoGuia;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCrear()
    {
        if (FindFirstObjectByType<PlayerMovement3D>() == null) return;
        if (FindFirstObjectByType<AyudaRuta>() != null) return;
        new GameObject("AyudaRuta").AddComponent<AyudaRuta>();
    }

    void Awake()
    {
        Instancia = this;
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
        if (jugador != null) jugador.OnPasoTerminado -= AlTerminarPaso;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnDatosCambiaron -= AlCambiarDatos;
            GameManager.Instance.OnFinDeNivel -= AlFinalizar;
        }
        if (panelGuia != null) Destroy(panelGuia.transform.root.gameObject);
    }

    void Start()
    {
        jugador = FindFirstObjectByType<PlayerMovement3D>();
        tableta = FindFirstObjectByType<TabletaInteractuable>();
        if (jugador != null) jugador.OnPasoTerminado += AlTerminarPaso;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnDatosCambiaron += AlCambiarDatos;
            GameManager.Instance.OnFinDeNivel += AlFinalizar;
        }

        GameObject go = new GameObject("Ruta_Flechas");
        go.transform.SetParent(transform, false);
        raiz = go.transform;
        sprFlecha = CrearSpriteFlecha();
        sprAnillo = CrearSpriteAnillo();
        anilloDestino = NuevoSprite(sprAnillo, "Anillo_Destino");
        anilloEmpuje = NuevoSprite(sprAnillo, "Anillo_Empuje");
        marcaObjeto = NuevoSprite(sprFlecha, "Marca_Objeto");
        marcaDestino = NuevoSprite(sprFlecha, "Marca_Destino");
        CrearPanel();

        if (tableta != null && !tableta.InteraccionCompletada) MostrarHaciaTableta();
    }

    // ---------------------------------------------------------------- API
    public void MostrarHaciaTableta()
    {
        modo = Modo.Tableta;
        visible = true;
        Lanzar();
    }

    public void ActivarSolucion(bool darAviso = true)
    {
        modo = Modo.Solucion;
        visible = true;
        anunciar = darAviso;
        avisoFalloDado = false;
        Lanzar();
    }

    public void Alternar()
    {
        if (modo == Modo.Nada)
        {
            if (GameManager.Instance != null) GameManager.Instance.MostrarAviso("Habla primero con Leydi en la tableta  [E]");
            return;
        }
        visible = !visible;
        AplicarVisibilidad();
        AudioFX.Reproducir(Sonido.Clic);
        if (GameManager.Instance != null)
            GameManager.Instance.MostrarAviso(visible ? "Guía de Leydi visible  [H]" : "Guía de Leydi oculta  [H]");
    }

    // ---------------------------------------------------------------- eventos
    private void AlTerminarPaso() { pendiente = true; tCambio = Time.time; }
    private void AlCambiarDatos() { pendiente = true; tCambio = Time.time; }

    private void AlFinalizar(bool gano, string motivo)
    {
        modo = Modo.Nada;
        generacion++;
        if (rutinaPlan != null) StopCoroutine(rutinaPlan);
        LimpiarVisual();
        AplicarVisibilidad();
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.hKey.wasPressedThisFrame) Alternar();

        // Recalcula cuando todo se asienta (el bache hunde la piedra, el tacho absorbe la caja...)
        if (pendiente && modo != Modo.Nada && jugador != null && !jugador.EstaMoviendose && Time.time - tCambio > 0.45f)
        {
            pendiente = false;
            Lanzar();
        }

        // El panel se oculta durante los diálogos
        if (panelGuia != null)
        {
            bool dialogo = GameManager.Instance != null && GameManager.Instance.estado == EstadoJuego.Dialogo;
            bool mostrar = visible && modo != Modo.Nada && !dialogo && textoGuia != null && textoGuia.text.Length > 0;
            if (panelGuia.activeSelf != mostrar) panelGuia.SetActive(mostrar);
        }

        AnimarFlechas();
    }

    private void Lanzar()
    {
        generacion++;
        if (rutinaPlan != null) StopCoroutine(rutinaPlan);
        rutinaPlan = null;

        if (modo == Modo.Tableta) CalcularHaciaTableta();
        else if (modo == Modo.Solucion) rutinaPlan = StartCoroutine(Planificar(generacion));
    }

    // ---------------------------------------------------------------- lectura del nivel
    private int Celda(int x, int z)
    {
        if (x < xMin || x > xMax || z < zMin || z > zMax) return -1;
        return (z - zMin) * ancho + (x - xMin);
    }

    private int CX(int c) { return c % ancho + xMin; }
    private int CZ(int c) { return c / ancho + zMin; }
    private int CeldaDe(Vector3 p) { return Celda(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z)); }
    private Vector3 Centro(int c) { return new Vector3(CX(c), 0f, CZ(c)); }

    private bool LeerNivel()
    {
        if (jugador == null) return false;
        ancho = xMax - xMin + 1;
        alto = zMax - zMin + 1;
        nCeldas = ancho * alto;
        if (nCeldas > 700)
        {
            Debug.LogWarning("[AyudaRuta] La cuadrícula es demasiado grande.");
            return false;
        }

        pared = new bool[nCeldas];
        acido = new bool[nCeldas];
        rata = new bool[nCeldas];

        int capaObs = LayerMask.NameToLayer("Obstaculo");
        int mascara = capaObs >= 0 ? (1 << capaObs) : 0;
        if (mascara != 0)
        {
            Vector3 medio = new Vector3(0.3f, 0.3f, 0.3f);
            for (int c = 0; c < nCeldas; c++)
                pared[c] = Physics.CheckBox(Centro(c) + Vector3.up * 0.5f, medio, Quaternion.identity, mascara, QueryTriggerInteraction.Ignore);
        }

        // Puerta y placa
        puertaCelda = -1;
        placaCelda = -1;
        puertaAbiertaFija = false;
        PuertaLogica3D puerta = FindFirstObjectByType<PuertaLogica3D>();
        if (puerta != null)
        {
            puertaCelda = CeldaDe(puerta.transform.position);
            Collider cp = puerta.GetComponent<Collider>();
            puertaAbiertaFija = cp != null && !cp.enabled;
            if (puertaCelda >= 0) pared[puertaCelda] = false;
            PlacaPresion3D[] placas = FindObjectsByType<PlacaPresion3D>(FindObjectsSortMode.None);
            for (int i = 0; i < placas.Length; i++)
                if (placas[i].puertaConectada == puerta) { placaCelda = CeldaDe(placas[i].transform.position); break; }
        }

        // Ácido
        TrampaAcido3D[] acidos = FindObjectsByType<TrampaAcido3D>(FindObjectsSortMode.None);
        for (int i = 0; i < acidos.Length; i++)
        {
            int c = CeldaDe(acidos[i].transform.position);
            if (c >= 0) acido[c] = true;
        }

        // Baches (rellenos o no)
        nBaches = 0;
        Bache3D[] baches = FindObjectsByType<Bache3D>(FindObjectsSortMode.None);
        for (int i = 0; i < baches.Length && nBaches < bacheCelda.Length; i++)
        {
            int c = CeldaDe(baches[i].transform.position);
            if (c < 0) continue;
            bacheCelda[nBaches] = c;
            bacheLleno[nBaches] = baches[i].EstaRelleno;
            nBaches++;
        }

        // Contenedores
        nTachos = 0;
        ContenedorReciclaje3D[] tachos = FindObjectsByType<ContenedorReciclaje3D>(FindObjectsSortMode.None);
        for (int i = 0; i < tachos.Length && nTachos < tachoCelda.Length; i++)
        {
            int c = CeldaDe(tachos[i].transform.position);
            if (c < 0) continue;
            tachoCelda[nTachos] = c;
            tachoTag[nTachos] = tachos[i].tagResiduoAceptado;
            nTachos++;
        }

        // Ratas: casillas de su patrulla (hay que evitarlas)
        PatrullaRata3D[] ratas = FindObjectsByType<PatrullaRata3D>(FindObjectsSortMode.None);
        for (int i = 0; i < ratas.Length; i++)
        {
            int c0 = CeldaDe(ratas[i].transform.position);
            if (c0 >= 0) rata[c0] = true;
            Transform[] wp = ratas[i].waypoints;
            if (wp == null || wp.Length == 0) continue;
            for (int w = 0; w < wp.Length; w++)
            {
                Transform a = wp[w];
                Transform b = wp[(w + 1) % wp.Length];
                if (a == null || b == null) continue;
                int pasos = Mathf.CeilToInt(Vector3.Distance(a.position, b.position) * 2f) + 1;
                for (int s = 0; s <= pasos; s++)
                {
                    int c = CeldaDe(Vector3.Lerp(a.position, b.position, s / (float)pasos));
                    if (c >= 0) rata[c] = true;
                }
            }
        }

        // Cajas y piedras
        objs.Clear();
        int capaBasura = LayerMask.NameToLayer("Basura");
        Rigidbody[] cuerpos = FindObjectsByType<Rigidbody>(FindObjectsSortMode.None);
        for (int i = 0; i < cuerpos.Length && objs.Count < 12; i++)
        {
            GameObject g = cuerpos[i].gameObject;
            if (capaBasura < 0 || g.layer != capaBasura || !g.activeInHierarchy) continue;
            int c = CeldaDe(g.transform.position);
            if (c < 0) continue;
            Obj o = new Obj();
            o.celda = c;
            o.piedra = g.CompareTag("Piedra");
            o.tag = g.tag;
            objs.Add(o);
        }

        jugadorCelda = CeldaDe(jugador.transform.position);
        return jugadorCelda >= 0;
    }

    // ---------------------------------------------------------------- reglas (iguales a las del juego)
    private int IndiceTacho(int c)
    {
        for (int i = 0; i < nTachos; i++) if (tachoCelda[i] == c) return i;
        return -1;
    }

    private int IndiceBache(int c)
    {
        for (int i = 0; i < nBaches; i++) if (bacheCelda[i] == c) return i;
        return -1;
    }

    // Búsqueda de UNA tarea: Jack + un solo objeto móvil (los demás son obstáculos fijos).
    //   caja = true  -> llevar la caja a su contenedor
    //   caja = false -> llevar la piedra a la placa (objetivo = -2) o al bache con índice 'objetivo'
    private Resultado Buscar(int idx, bool caja, int objetivo, bool evitarRatas, bool puertaForzada)
    {
        int n = nCeldas;
        bool[] est = new bool[n];
        bool enPlacaFija = false;
        for (int i = 0; i < objs.Count; i++)
        {
            if (i == idx || objs[i].celda < 0) continue;
            est[objs[i].celda] = true;
            if (objs[i].celda == placaCelda) enPlacaFija = true;
        }

        Obj ob = objs[idx];
        int total = n * n;
        if (bufPrev == null || bufPrev.Length < total)
        {
            bufPrev = new int[total];
            bufCola = new int[total];
            bufDir = new byte[total];
            bufPush = new bool[total];
        }
        int[] prev = bufPrev;
        for (int i = 0; i < total; i++) prev[i] = -2;
        byte[] pdir = bufDir;
        bool[] ppush = bufPush;
        int[] cola = bufCola;
        int cab = 0, col = 0;

        int inicio = jugadorCelda * n + ob.celda;
        prev[inicio] = -1;
        cola[col++] = inicio;
        int meta = -1;

        while (cab < col && meta < 0)
        {
            int s = cola[cab++];
            int pj = s / n;
            int oc = s % n;
            int px = CX(pj), pz = CZ(pj);

            for (int d = 0; d < 4; d++)
            {
                int nn = Celda(px + DX[d], pz + DZ[d]);
                if (nn < 0 || pared[nn] || est[nn]) continue;
                if (nn == puertaCelda && !PuertaAbierta(oc, puertaForzada, enPlacaFija)) continue;

                // Jack no puede pisar ácido, baches abiertos ni la ruta de la rata
                if (acido[nn] || BacheAbierto(nn) || (evitarRatas && rata[nn])) continue;

                if (nn != oc)
                {
                    int ns = nn * n + oc;
                    if (prev[ns] != -2) continue;
                    prev[ns] = s; pdir[ns] = (byte)d; ppush[ns] = false;
                    cola[col++] = ns;
                    continue;
                }

                // Empujar el objeto
                int b = Celda(CX(oc) + DX[d], CZ(oc) + DZ[d]);
                if (b < 0 || pared[b] || est[b]) continue;
                if (b == puertaCelda && !PuertaAbierta(oc, puertaForzada, enPlacaFija)) continue;

                bool fin = false;
                int t = IndiceTacho(b);
                if (t >= 0)
                {
                    if (!caja) continue;                 // la piedra no entra a un tacho
                    if (tachoTag[t] != ob.tag) continue; // residuo en el tacho equivocado
                    fin = true;
                }
                int bi = IndiceBache(b);
                if (bi >= 0 && !bacheLleno[bi])
                {
                    if (caja) continue;                  // la basura NO puede caer al bache
                    if (bi != objetivo) continue;
                    fin = true;
                }
                if (acido[b] && caja) continue;          // el ácido disuelve la basura
                if (!caja && objetivo == -2 && b == placaCelda) fin = true;

                // La puerta se cerraría sobre Jack si el objeto sale de la placa
                if (nn == puertaCelda && !PuertaAbierta((fin && caja) ? -1 : b, puertaForzada, enPlacaFija)) continue;

                int ns2 = nn * n + b;
                if (prev[ns2] != -2) continue;
                prev[ns2] = s; pdir[ns2] = (byte)d; ppush[ns2] = true;
                cola[col++] = ns2;
                if (fin) { meta = ns2; break; }
            }
        }

        if (meta < 0) return null;

        Resultado r = new Resultado();
        r.jugadorFinal = meta / n;
        r.objetoFinal = meta % n;
        int cur = meta;
        while (prev[cur] >= 0)
        {
            Paso p = new Paso();
            p.celda = cur / n;
            p.dir = pdir[cur];
            p.empuja = ppush[cur];
            p.quien = idx;
            r.pasos.Add(p);
            cur = prev[cur];
        }
        r.pasos.Reverse();
        return r;
    }

    private bool PuertaAbierta(int celdaObj, bool forzada, bool enPlacaFija)
    {
        if (puertaCelda < 0) return true;
        if (forzada) return true;
        if (placaCelda < 0) return puertaAbiertaFija;
        return enPlacaFija || celdaObj == placaCelda;
    }

    private bool BacheAbierto(int c)
    {
        for (int i = 0; i < nBaches; i++)
            if (bacheCelda[i] == c && !bacheLleno[i]) return true;
        return false;
    }

    // ---------------------------------------------------------------- planificación de la siguiente tarea
    private IEnumerator Planificar(int gen)
    {
        if (!LeerNivel()) { LimpiarVisual(); yield break; }

        List<int> cajas = new List<int>();
        List<int> piedras = new List<int>();
        for (int i = 0; i < objs.Count; i++)
        {
            if (objs[i].celda < 0) continue;
            if (objs[i].piedra) piedras.Add(i); else cajas.Add(i);
        }

        Resultado plan = null;
        int planObjeto = -1;
        int planObjetivo = 0;
        bool esEntrega = false;

        for (int intento = 0; intento < 2 && plan == null; intento++)
        {
            bool evitar = intento == 0;

            // 1) ¿Alguna caja se puede entregar ya? Se elige la más corta
            for (int k = 0; k < cajas.Count; k++)
            {
                Resultado r = Buscar(cajas[k], true, 0, evitar, false);
                if (r != null && (plan == null || r.pasos.Count < plan.pasos.Count))
                {
                    plan = r; planObjeto = cajas[k]; esEntrega = true;
                }
                yield return null;
                if (gen != generacion) yield break;
            }
            if (plan != null) break;

            // 2) Hay que preparar el camino con una piedra: ¿qué falta?
            List<int> objetivos = new List<int>();
            bool puertaCerrada = puertaCelda >= 0 && placaCelda >= 0 && !HayObjetoEn(placaCelda);
            if (puertaCerrada)
            {
                for (int k = 0; k < cajas.Count; k++)
                {
                    if (Buscar(cajas[k], true, 0, evitar, true) != null) { objetivos.Add(-2); break; }
                    yield return null;
                    if (gen != generacion) yield break;
                }
            }
            if (objetivos.Count == 0)
            {
                for (int j = 0; j < nBaches; j++)
                {
                    if (bacheLleno[j]) continue;
                    bacheLleno[j] = true;
                    bool sirve = false;
                    for (int k = 0; k < cajas.Count && !sirve; k++)
                        if (Buscar(cajas[k], true, 0, evitar, false) != null) sirve = true;
                    bacheLleno[j] = false;
                    if (sirve) objetivos.Add(j);
                    yield return null;
                    if (gen != generacion) yield break;
                }
            }

            for (int k = 0; k < piedras.Count; k++)
            {
                for (int q = 0; q < objetivos.Count; q++)
                {
                    Resultado r2 = Buscar(piedras[k], false, objetivos[q], evitar, false);
                    if (r2 != null && (plan == null || r2.pasos.Count < plan.pasos.Count))
                    {
                        plan = r2; planObjeto = piedras[k]; planObjetivo = objetivos[q]; esEntrega = false;
                    }
                    yield return null;
                    if (gen != generacion) yield break;
                }
            }
        }

        if (gen != generacion) yield break;

        ruta.Clear();
        celdaObjeto = -1;
        celdaDestino = -1;

        if (plan == null)
        {
            LimpiarVisual();
            if (cajas.Count > 0)
            {
                textoObjetivo = "Leydi no encuentra una ruta desde aquí. Pulsa <b>R</b> para reiniciar el sector.";
                ActualizarPanel();
                if (!avisoFalloDado && GameManager.Instance != null)
                {
                    avisoFalloDado = true;
                    GameManager.Instance.MostrarAviso("Leydi no encuentra ruta desde aquí. Pulsa R para reiniciar.");
                }
            }
            yield break;
        }
        avisoFalloDado = false;

        ruta.AddRange(plan.pasos);
        tareaEsEntrega = esEntrega;

        // Marcadores: dónde está el objeto y a dónde hay que llevarlo
        for (int i = 0; i < ruta.Count; i++)
            if (ruta[i].empuja) { celdaObjeto = ruta[i].celda; break; }
        int ultimoEmpuje = -1;
        for (int i = ruta.Count - 1; i >= 0; i--)
            if (ruta[i].empuja) { ultimoEmpuje = i; break; }
        if (ultimoEmpuje >= 0)
            celdaDestino = Celda(CX(ruta[ultimoEmpuje].celda) + DX[ruta[ultimoEmpuje].dir], CZ(ruta[ultimoEmpuje].celda) + DZ[ruta[ultimoEmpuje].dir]);

        // Texto del objetivo
        Obj o = objs[planObjeto];
        if (esEntrega)
            textoObjetivo = "Lleva la <b>CAJA " + EtiquetaTag(o.tag) + "</b> al contenedor <color=" + ColorTag(o.tag) + "><b>" + ColorNombre(o.tag) + "</b></color>";
        else if (planObjetivo == -2)
            textoObjetivo = "Empuja la <b>PIEDRA</b> hasta la <color=#5CE8FF><b>placa brillante</b></color> para abrir la puerta";
        else
            textoObjetivo = "Rellena el <b>bache</b> empujando la <b>PIEDRA</b> (¡la basura nunca debe caer al bache!)";

        RefrescarVisual();
        ActualizarPanel();

        if (anunciar)
        {
            anunciar = false;
            AudioFX.Reproducir(Sonido.Ruta, 0.8f, 0f);
        }
    }

    private bool HayObjetoEn(int c)
    {
        for (int i = 0; i < objs.Count; i++) if (objs[i].celda == c) return true;
        return false;
    }

    // ---------------------------------------------------------------- ruta sencilla hacia la tableta
    private void CalcularHaciaTableta()
    {
        ruta.Clear();
        celdaObjeto = -1;
        celdaDestino = -1;

        if (tableta == null || !LeerNivel()) { LimpiarVisual(); return; }

        int destino = CeldaDe(tableta.transform.position);
        if (destino < 0 || destino == jugadorCelda) { LimpiarVisual(); return; }

        bool[] bloqueo = new bool[nCeldas];
        for (int c = 0; c < nCeldas; c++)
            bloqueo[c] = pared[c] || acido[c] || rata[c] || c == puertaCelda;
        for (int j = 0; j < nBaches; j++) if (!bacheLleno[j]) bloqueo[bacheCelda[j]] = true;
        for (int i = 0; i < objs.Count; i++) bloqueo[objs[i].celda] = true;
        bloqueo[destino] = false;

        int[] previo = new int[nCeldas];
        for (int i = 0; i < previo.Length; i++) previo[i] = -2;
        Queue<int> cola = new Queue<int>();
        previo[jugadorCelda] = -1;
        cola.Enqueue(jugadorCelda);

        while (cola.Count > 0 && previo[destino] == -2)
        {
            int c = cola.Dequeue();
            for (int d = 0; d < 4; d++)
            {
                int n = Celda(CX(c) + DX[d], CZ(c) + DZ[d]);
                if (n < 0 || bloqueo[n] || previo[n] != -2) continue;
                previo[n] = c;
                cola.Enqueue(n);
            }
        }

        if (previo[destino] == -2) { LimpiarVisual(); return; }

        List<int> camino = new List<int>();
        for (int c = destino; c != -1; c = previo[c]) camino.Add(c);
        camino.Reverse();

        for (int i = 1; i < camino.Count; i++)
        {
            int ddx = CX(camino[i]) - CX(camino[i - 1]);
            int ddz = CZ(camino[i]) - CZ(camino[i - 1]);
            int dir = 0;
            for (int d = 0; d < 4; d++)
                if (DX[d] == ddx && DZ[d] == ddz) { dir = d; break; }
            Paso p = new Paso();
            p.celda = camino[i];
            p.dir = dir;
            p.empuja = false;
            p.quien = -1;
            ruta.Add(p);
        }
        celdaDestino = destino;
        textoObjetivo = "Ve con <b>Leydi</b>: camina hasta la <color=#5CE8FF><b>tableta brillante</b></color> y pulsa <b>E</b>";
        tareaEsEntrega = false;
        RefrescarVisual();
        ActualizarPanel();
    }

    // ---------------------------------------------------------------- textos
    private static string EtiquetaTag(string tag)
    {
        switch (tag)
        {
            case "ResiduoGeneral": return "GENERAL";
            case "ResiduoPeligroso": return "PELIGROSO";
            case "ResiduoOrganico": return "ORGÁNICO";
            case "ResiduoVidrio": return "VIDRIO";
            case "ResiduoMetal": return "METAL";
            case "ResiduoPlastico": return "PLÁSTICO";
            default: return "PAPEL";
        }
    }

    private static string ColorNombre(string tag)
    {
        switch (tag)
        {
            case "ResiduoGeneral": return "NEGRO";
            case "ResiduoPeligroso": return "ROJO";
            case "ResiduoOrganico": return "MARRÓN";
            case "ResiduoVidrio": return "VERDE";
            case "ResiduoMetal": return "AMARILLO";
            case "ResiduoPlastico": return "BLANCO";
            default: return "AZUL";
        }
    }

    private static string ColorTag(string tag)
    {
        switch (tag)
        {
            case "ResiduoGeneral": return "#C5CCD8";
            case "ResiduoPeligroso": return "#FF6A5A";
            case "ResiduoOrganico": return "#C98A55";
            case "ResiduoVidrio": return "#4FE07A";
            case "ResiduoMetal": return "#FFD84A";
            case "ResiduoPlastico": return "#FFFFFF";
            default: return "#5AA8FF";
        }
    }

    private string NombreObjeto(int idx)
    {
        if (idx < 0 || idx >= objs.Count) return "caja";
        return objs[idx].piedra ? "piedra" : "caja";
    }

    private string DescribirTramo(int ini, out int siguiente)
    {
        Paso p = ruta[ini];
        int cuenta = 1;
        int i = ini + 1;
        while (i < ruta.Count && ruta[i].dir == p.dir && ruta[i].empuja == p.empuja && ruta[i].quien == p.quien) { cuenta++; i++; }
        siguiente = i;

        string pasos = cuenta == 1 ? "1 paso" : cuenta + " pasos";
        string tecla = "<color=#FFD54A><b>" + TECLA[p.dir] + "</b></color> (" + PANTALLA[p.dir] + ")";
        if (p.empuja)
            return "Empuja la " + NombreObjeto(p.quien) + " <color=#FFA640><b>" + pasos + "</b></color> con " + tecla;
        return "Camina <color=#7FE9FF><b>" + pasos + "</b></color> con " + tecla;
    }

    private void ActualizarPanel()
    {
        if (textoGuia == null) return;
        StringBuilder sb = new StringBuilder();

        GameManager gm = GameManager.Instance;
        string progreso = "";
        if (gm != null && modo == Modo.Solucion)
            progreso = "   <color=#9FB3C2>(" + gm.residuosSegregados + "/" + gm.residuosTotales + " residuos)</color>";

        sb.Append("<color=#7FE9FF><b>LEYDI:</b></color> ").Append(textoObjetivo).Append(progreso);

        if (ruta.Count > 0)
        {
            int sig;
            sb.Append("\n<b>Ahora:</b> ").Append(DescribirTramo(0, out sig));
            if (sig < ruta.Count)
            {
                int sig2;
                sb.Append("\n<color=#9FB3C2>Luego: ").Append(DescribirTramo(sig, out sig2));
                if (sig2 < ruta.Count) sb.Append("  ...");
                sb.Append("</color>");
            }
            else if (tareaEsEntrega) sb.Append("\n<color=#9FB3C2>Con eso la caja queda segregada.</color>");
        }
        sb.Append("\n<size=70%><color=#7C8B97>[H] ocultar guía   ·   [R] reiniciar   ·   rueda del ratón: zoom</color></size>");
        textoGuia.text = sb.ToString();
    }

    private void CrearPanel()
    {
        GameObject cv = new GameObject("UI_GuiaLeydi");
        Canvas canvas = cv.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        CanvasScaler cs = cv.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;

        panelGuia = new GameObject("Panel", typeof(RectTransform));
        panelGuia.transform.SetParent(cv.transform, false);
        RectTransform rt = panelGuia.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = posicionPanel;
        rt.sizeDelta = tamanoPanel;

        Image fondo = panelGuia.AddComponent<Image>();
        fondo.color = new Color(0.03f, 0.07f, 0.11f, 0.84f);
        fondo.raycastTarget = false;
        Outline borde = panelGuia.AddComponent<Outline>();
        borde.effectColor = new Color(0.25f, 0.9f, 1f, 0.9f);
        borde.effectDistance = new Vector2(2f, -2f);

        GameObject t = new GameObject("Texto", typeof(RectTransform));
        t.transform.SetParent(panelGuia.transform, false);
        RectTransform tr = t.GetComponent<RectTransform>();
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(24f, 10f);
        tr.offsetMax = new Vector2(-24f, -10f);
        textoGuia = t.AddComponent<TextMeshProUGUI>();
        textoGuia.fontSize = 30f;
        textoGuia.richText = true;
        textoGuia.color = Color.white;
        textoGuia.alignment = TextAlignmentOptions.Left;
        textoGuia.raycastTarget = false;
        textoGuia.text = "";

        panelGuia.SetActive(false);
    }

    // ---------------------------------------------------------------- dibujo de las flechas
    private SpriteRenderer NuevoSprite(Sprite sprite, string nombre)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(raiz, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sr.receiveShadows = false;
        go.SetActive(false);
        return sr;
    }

    private void RefrescarVisual()
    {
        if (raiz == null) return;

        activos = ruta.Count;
        coloresBase.Clear();
        escalasBase.Clear();

        while (pool.Count < activos) pool.Add(NuevoSprite(sprFlecha, "Flecha_" + pool.Count));

        for (int i = 0; i < pool.Count; i++)
        {
            SpriteRenderer sr = pool[i];
            if (i >= activos) { sr.gameObject.SetActive(false); continue; }

            Paso p = ruta[i];
            float yaw = Mathf.Atan2(DX[p.dir], DZ[p.dir]) * Mathf.Rad2Deg;
            Vector3 pos = Centro(p.celda);
            pos.y = alturaFlechas;
            sr.transform.position = pos;
            sr.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(90f, 0f, 0f);
            float esc = p.empuja ? 0.9f : 0.62f;
            sr.transform.localScale = new Vector3(esc, esc, 1f);
            Color col = p.empuja ? colorEmpuje : colorRuta;
            sr.color = col;
            coloresBase.Add(col);
            escalasBase.Add(esc);
            sr.gameObject.SetActive(true);
        }

        PonerAnillo(anilloDestino, celdaDestino, colorRuta, 1.2f);
        PonerAnillo(anilloEmpuje, celdaObjeto, colorEmpuje, 1.0f);
        if (marcaObjeto != null) marcaObjeto.gameObject.SetActive(celdaObjeto >= 0);
        if (marcaDestino != null) marcaDestino.gameObject.SetActive(celdaDestino >= 0);
        AplicarVisibilidad();
    }

    private void PonerAnillo(SpriteRenderer anillo, int celda, Color color, float escala)
    {
        if (anillo == null) return;
        if (celda < 0) { anillo.gameObject.SetActive(false); return; }
        Vector3 pos = Centro(celda);
        pos.y = alturaFlechas + 0.01f;
        anillo.transform.position = pos;
        anillo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        anillo.transform.localScale = new Vector3(escala, escala, 1f);
        anillo.color = color;
        anillo.gameObject.SetActive(true);
    }

    private void AplicarVisibilidad()
    {
        if (raiz != null) raiz.gameObject.SetActive(visible && modo != Modo.Nada);
    }

    private void LimpiarVisual()
    {
        ruta.Clear();
        activos = 0;
        celdaObjeto = -1;
        celdaDestino = -1;
        for (int i = 0; i < pool.Count; i++) pool[i].gameObject.SetActive(false);
        if (anilloDestino != null) anilloDestino.gameObject.SetActive(false);
        if (anilloEmpuje != null) anilloEmpuje.gameObject.SetActive(false);
        if (marcaObjeto != null) marcaObjeto.gameObject.SetActive(false);
        if (marcaDestino != null) marcaDestino.gameObject.SetActive(false);
        if (textoGuia != null && modo == Modo.Nada) textoGuia.text = "";
    }

    private void AnimarFlechas()
    {
        if (raiz == null || !raiz.gameObject.activeInHierarchy) return;
        if (cam == null && Camera.main != null) cam = Camera.main;

        float t = Time.unscaledTime;
        for (int i = 0; i < activos && i < pool.Count && i < coloresBase.Count; i++)
        {
            // Una ola de luz recorre la ruta desde Jack hasta la meta
            float onda = 0.5f + 0.5f * Mathf.Sin(t * 4.5f - i * 0.6f);
            float k = onda * onda;
            Color c = coloresBase[i];
            c.a = Mathf.Lerp(0.25f, 1f, k);
            pool[i].color = c;
            float e = escalasBase[i] * (0.92f + 0.14f * onda);
            pool[i].transform.localScale = new Vector3(e, e, 1f);
        }

        if (anilloDestino != null && anilloDestino.gameObject.activeSelf)
        {
            float e = 1.2f + Mathf.Sin(t * 3f) * 0.12f;
            anilloDestino.transform.localScale = new Vector3(e, e, 1f);
            Color c = colorRuta;
            c.a = 0.55f + 0.45f * Mathf.Sin(t * 3f) * Mathf.Sin(t * 3f);
            anilloDestino.color = c;
        }
        if (anilloEmpuje != null && anilloEmpuje.gameObject.activeSelf)
        {
            float e = 1.0f + Mathf.Sin(t * 3f + 1.5f) * 0.1f;
            anilloEmpuje.transform.localScale = new Vector3(e, e, 1f);
            Color c = colorEmpuje;
            c.a = 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(t * 3f + 1.5f));
            anilloEmpuje.color = c;
        }

        // Flechas grandes que rebotan sobre el objeto y sobre el destino
        MoverMarca(marcaObjeto, celdaObjeto, colorEmpuje, t, 0f);
        MoverMarca(marcaDestino, celdaDestino, colorRuta, t, 1.3f);
    }

    private void MoverMarca(SpriteRenderer marca, int celda, Color color, float t, float desfase)
    {
        if (marca == null || celda < 0 || !marca.gameObject.activeSelf) return;
        Vector3 pos = Centro(celda);
        pos.y = 1.55f + Mathf.Abs(Mathf.Sin(t * 3f + desfase)) * 0.25f;
        marca.transform.position = pos;
        if (cam != null) marca.transform.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, 180f);
        marca.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
        marca.color = color;
    }

    // ---------------------------------------------------------------- sprites generados por código
    private static Sprite CrearSpriteFlecha()
    {
        const int N = 64;
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color[] px = new Color[N * N];
        const int SS = 3;
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                int dentro = 0;
                for (int sy = 0; sy < SS; sy++)
                {
                    for (int sx = 0; sx < SS; sx++)
                    {
                        float u = (x + (sx + 0.5f) / SS) / N * 2f - 1f;
                        float v = (y + (sy + 0.5f) / SS) / N * 2f - 1f;
                        bool cabeza = v >= -0.05f && v <= 0.92f && Mathf.Abs(u) <= (0.92f - v) * 0.78f;
                        bool cuerpo = Mathf.Abs(u) <= 0.2f && v >= -0.8f && v <= 0.05f;
                        if (cabeza || cuerpo) dentro++;
                    }
                }
                px[y * N + x] = new Color(1f, 1f, 1f, (float)dentro / (SS * SS));
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
    }

    private static Sprite CrearSpriteAnillo()
    {
        const int N = 64;
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color[] px = new Color[N * N];
        const int SS = 3;
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                int dentro = 0;
                for (int sy = 0; sy < SS; sy++)
                {
                    for (int sx = 0; sx < SS; sx++)
                    {
                        float u = (x + (sx + 0.5f) / SS) / N * 2f - 1f;
                        float v = (y + (sy + 0.5f) / SS) / N * 2f - 1f;
                        float r = Mathf.Sqrt(u * u + v * v);
                        if (r >= 0.74f && r <= 0.92f) dentro++;
                    }
                }
                px[y * N + x] = new Color(1f, 1f, 1f, (float)dentro / (SS * SS));
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
    }
}
