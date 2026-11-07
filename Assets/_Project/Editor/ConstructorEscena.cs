using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using TMPro;

// Arma el escenario completo: diorama flotante, mobiliario urbano, luces, post-proceso,
// efectos de partículas e interfaz. Se ejecuta solo la primera vez que se abre el proyecto
// y también desde el menú  Sort & Solve.
public static class ConstructorEscena
{
    public const string RutaEscena = "Assets/_Project/Scenes/SampleScene.unity";
    const string CarpetaPerfiles = "Assets/_Project/Settings";

    // Límites de la isla (centros de celda)
    const int X_MIN = -5, X_MAX = 5, Z_MIN = -8, Z_MAX = 15;

    // Materiales usados en varias funciones
    static Material mBaldosaA, mBaldosaB, mBordePiso, mLadrillo, mLadrilloOscuro, mConcreto, mRoca, mRaiz, mMetal, mMetalClaro;
    static Material mAzul, mNegro, mRojo, mVerdeTacho, mMadera, mCarton, mAmarillo, mNaranja, mBlanco, mArbusto, mBolsa;
    static Material mAcido, mNeonCian, mAmbar, mBache, mPlaca, mJack, mChaleco, mRata, mOjos, mPiedra, mTablet;
    static Material pAcido, pPolvo, pVapor;
    static Material mTeal, mNaranjaVox, mFuego, mFuegoClaro, mBrasa;
    static Material jPiel, jChaqueta, jChaquetaOsc, jJean, jPelo, jCamisa, jOjo, jZapato, jCinto, jReflect, jMochila, jEmblema, jCasco;
    static Material rCuerpo, rRosa, rVeta;
    public const string MarcaVersion = "Version_v7_cara";

    [MenuItem("Sort & Solve/Construir escena (si falta)")]
    public static void MenuConstruir()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Construir(false);
    }

    [MenuItem("Sort & Solve/Reconstruir todo lo generado")]
    public static void MenuReconstruir()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Construir(true);
    }

    // ------------------------------------------------------------------ flujo principal
    public static void Construir(bool reconstruir)
    {
        GeneradorRecursos.GenerarTexturas();
        GeneradorRecursos.GenerarSprites();
        CrearMateriales();

        Scene escena = EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Single);
        if (reconstruir) LimpiarGenerado();
        else if (GameObject.Find("UI_Principal") != null) return;

        // Interfaz anterior (reemplazada por UI_Principal)
        GameObject canvasViejo = GameObject.Find("CanvasPrincipal");
        while (canvasViejo != null)
        {
            Object.DestroyImmediate(canvasViejo);
            canvasViejo = GameObject.Find("CanvasPrincipal");
        }

        Random.InitState(2024);

        // Grupos de la jerarquía
        Transform sistema = Grupo("_Sistema", null);
        Transform entorno = Grupo("_Entorno_Diorama", null);
        Transform luces = Grupo("_Iluminacion", null);
        Transform efectos = Grupo("_Efectos_VFX", null);

        Grupo(MarcaVersion, sistema);
        GameManager gm = CrearGameManager(sistema);
        Volume desenfoque = ConfigurarLookVisual(luces);

        ConstruirDiorama(entorno);
        ConstruirIluminacionLocal(luces);
        MejorarObjetosDeNivel(entorno);
        ConstruirParticulas(efectos);

        GameObject ui = ConstructorUI.Construir(gm, desenfoque);
        ConectarTableta(ui);
        ConectarSistemas(sistema);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        Debug.Log("[Sort & Solve] Escena construida: interfaz, diorama, luces y efectos.");
    }

    static void LimpiarGenerado()
    {
        string[] raices = { "_Nivel_Extra", "_Sistema", "_Entorno_Diorama", "_Iluminacion", "_Efectos_VFX", "UI_Principal", "CanvasPrincipal" };
        foreach (string n in raices)
        {
            GameObject go = GameObject.Find(n);
            while (go != null)
            {
                Object.DestroyImmediate(go);
                go = GameObject.Find(n);
            }
        }

        // Decoración añadida como hijo de objetos del nivel
        List<GameObject> borrar = new List<GameObject>();
        Transform[] todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform t in todos)
            if (t != null && t.name.StartsWith("dec_")) borrar.Add(t.gameObject);
        foreach (GameObject g in borrar) if (g != null) Object.DestroyImmediate(g);
    }

    static GameManager CrearGameManager(Transform sistema)
    {
        GameObject go = new GameObject("GameManager");
        go.transform.SetParent(sistema, false);
        GameManager gm = go.AddComponent<GameManager>();
        gm.numeroNivel = 1;
        gm.nombreSector = "Callejón Norte";
        gm.movimientosMaximos = 130;
        gm.vidasMaximas = 3;
        return gm;
    }

    // ------------------------------------------------------------------ utilidades de escena
    static Transform Grupo(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre);
        if (padre != null) go.transform.SetParent(padre, false);
        return go.transform;
    }

    static GameObject Prim(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 esc, Material mat,
                           Vector3? rot = null, bool colision = false)
    {
        GameObject go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = esc;
        if (rot.HasValue) go.transform.localEulerAngles = rot.Value;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!colision)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }
        return go;
    }

    static TextMeshPro Texto3D(string nombre, Transform padre, Vector3 pos, Vector3 rot, string texto, float tam, Color color, float ancho = 4f)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = rot;
        TextMeshPro t = go.AddComponent<TextMeshPro>();
        if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
        t.text = texto;
        t.fontSize = tam;
        t.fontStyle = FontStyles.Bold;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta = new Vector2(ancho, 1f);
        return t;
    }

    static Light LuzPuntual(string nombre, Transform padre, Vector3 pos, Color color, float intensidad, float rango)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensidad;
        l.range = rango;
        l.shadows = LightShadows.None;
        return l;
    }

    static GameObject Buscar(string nombre)
    {
        return GameObject.Find(nombre);
    }

    static Vector3 Mundo(int x, float y, int z) { return new Vector3(x, y, z); }

    // ------------------------------------------------------------------ materiales
    static void CrearMateriales()
    {
        Texture2D tBaldosa = GeneradorRecursos.CargarTextura("Baldosa");
        Texture2D tLadrillo = GeneradorRecursos.CargarTextura("Ladrillo");
        Texture2D tRoca = GeneradorRecursos.CargarTextura("Roca");

        mBaldosaA = GeneradorRecursos.CrearMaterial("Baldosa_A", new Color(0.95f, 1f, 1.08f), 0.3f, 0f, tBaldosa, Vector2.one);
        mBaldosaB = GeneradorRecursos.CrearMaterial("Baldosa_B", new Color(0.78f, 0.84f, 0.95f), 0.3f, 0f, tBaldosa, Vector2.one);
        mBordePiso = GeneradorRecursos.CrearMaterial("Piso_Borde", new Color(1.25f, 1.28f, 1.35f), 0.2f, 0f, tBaldosa, Vector2.one);
        mLadrillo = GeneradorRecursos.CrearMaterial("Ladrillo", new Color(1f, 0.92f, 0.9f), 0.12f, 0f, tLadrillo, Vector2.one);
        mLadrilloOscuro = GeneradorRecursos.CrearMaterial("Ladrillo_Oscuro", new Color(0.7f, 0.62f, 0.62f), 0.1f, 0f, tLadrillo, Vector2.one);
        mConcreto = GeneradorRecursos.CrearMaterial("Concreto", new Color(0.36f, 0.38f, 0.42f), 0.15f);
        mRoca = GeneradorRecursos.CrearMaterial("Roca", new Color(0.8f, 0.78f, 0.8f), 0.05f, 0f, tRoca, new Vector2(2f, 2f));
        mRaiz = GeneradorRecursos.CrearMaterial("Raiz", new Color(0.22f, 0.13f, 0.08f), 0.1f);
        mMetal = GeneradorRecursos.CrearMaterial("Metal_Oscuro", new Color(0.13f, 0.15f, 0.18f), 0.55f, 0.7f);
        mMetalClaro = GeneradorRecursos.CrearMaterial("Metal_Claro", new Color(0.45f, 0.5f, 0.55f), 0.5f, 0.6f);
        mAzul = GeneradorRecursos.CrearMaterial("Tacho_Azul", new Color(0.08f, 0.3f, 0.85f), 0.4f, 0.1f);
        mNegro = GeneradorRecursos.CrearMaterial("Tacho_Negro", new Color(0.07f, 0.07f, 0.08f), 0.4f, 0.1f);
        mRojo = GeneradorRecursos.CrearMaterial("Tacho_Rojo", new Color(0.8f, 0.08f, 0.08f), 0.4f, 0.1f);
        mVerdeTacho = GeneradorRecursos.CrearMaterial("Tacho_Verde", new Color(0.1f, 0.5f, 0.2f), 0.4f, 0.1f);
        mMadera = GeneradorRecursos.CrearMaterial("Madera", new Color(0.42f, 0.28f, 0.14f), 0.1f);
        mCarton = GeneradorRecursos.CrearMaterial("Carton", new Color(0.66f, 0.49f, 0.3f), 0.05f);
        mAmarillo = GeneradorRecursos.CrearMaterial("Amarillo_Seguridad", new Color(0.95f, 0.75f, 0.08f), 0.3f);
        mNaranja = GeneradorRecursos.CrearMaterial("Naranja_Barrera", new Color(1f, 0.42f, 0.08f), 0.3f);
        mBlanco = GeneradorRecursos.CrearMaterial("Blanco", new Color(0.9f, 0.92f, 0.95f), 0.3f);
        mArbusto = GeneradorRecursos.CrearMaterial("Arbusto", new Color(0.1f, 0.38f, 0.14f), 0.08f);
        mBolsa = GeneradorRecursos.CrearMaterial("Bolsa_Basura", new Color(0.04f, 0.04f, 0.05f), 0.7f);
        mAcido = GeneradorRecursos.CrearMaterial("Acido_Neon", new Color(0.2f, 0.9f, 0.15f), 0.9f, 0f, null, null, new Color(0.45f, 2.2f, 0.35f));
        mNeonCian = GeneradorRecursos.CrearMaterial("Neon_Cian", new Color(0.2f, 0.9f, 1f), 0.5f, 0f, null, null, new Color(0.25f, 1.6f, 2.0f));
        mAmbar = GeneradorRecursos.CrearMaterial("Luz_Ambar", new Color(1f, 0.8f, 0.4f), 0.5f, 0f, null, null, new Color(2.6f, 1.7f, 0.6f));
        mBache = GeneradorRecursos.CrearMaterial("Bache_Oscuro", new Color(0.015f, 0.015f, 0.02f), 0.05f);
        mPlaca = GeneradorRecursos.CrearMaterial("Placa_Presion", new Color(0.15f, 0.6f, 0.7f), 0.6f, 0.3f, null, null, new Color(0.1f, 0.7f, 0.9f));
        mJack = GeneradorRecursos.CrearMaterial("Jack_Cuerpo", new Color(0.2f, 0.3f, 0.5f), 0.3f);
        mChaleco = GeneradorRecursos.CrearMaterial("Jack_Chaleco", new Color(1f, 0.45f, 0.05f), 0.4f, 0f, null, null, new Color(0.6f, 0.2f, 0.02f));
        mRata = GeneradorRecursos.CrearMaterial("Rata_Mutante", new Color(0.35f, 0.3f, 0.38f), 0.2f);
        mOjos = GeneradorRecursos.CrearMaterial("Ojos_Rojos", new Color(1f, 0.1f, 0.1f), 0.5f, 0f, null, null, new Color(2.5f, 0.2f, 0.2f));
        mPiedra = GeneradorRecursos.CrearMaterial("Piedra_Empujable", new Color(0.7f, 0.7f, 0.74f), 0.05f, 0f, tRoca, Vector2.one);
        mTablet = GeneradorRecursos.CrearMaterial("Tableta_Base", new Color(0.1f, 0.14f, 0.2f), 0.6f, 0.5f);


        // ---------- Estilo voxel / pixel-art (inspirado en Draknek & Friends)
        Texture2D vPisoA = GeneradorRecursos.CargarTextura("VoxPisoA");
        Texture2D vPisoB = GeneradorRecursos.CargarTextura("VoxPisoB");
        Texture2D vPisoBorde = GeneradorRecursos.CargarTextura("VoxPisoBorde");
        Texture2D vPanel = GeneradorRecursos.CargarTextura("VoxPanel");
        Texture2D vCaja = GeneradorRecursos.CargarTextura("VoxCaja");
        Texture2D vLadrillo = GeneradorRecursos.CargarTextura("VoxLadrillo");
        Texture2D vRoca = GeneradorRecursos.CargarTextura("VoxRoca");

        mBaldosaA = GeneradorRecursos.CrearMaterial("Baldosa_A", new Color(1f, 1f, 1.05f), 0.2f, 0f, vPisoA, Vector2.one);
        mBaldosaB = GeneradorRecursos.CrearMaterial("Baldosa_B", new Color(0.88f, 0.94f, 1.05f), 0.2f, 0f, vPisoB, Vector2.one);
        mBordePiso = GeneradorRecursos.CrearMaterial("Piso_Borde", new Color(1.25f, 1.15f, 1.05f), 0.2f, 0f, vPisoBorde, Vector2.one);
        mLadrillo = GeneradorRecursos.CrearMaterial("Ladrillo", new Color(1f, 0.95f, 0.92f), 0.08f, 0f, vLadrillo, Vector2.one);
        mLadrilloOscuro = GeneradorRecursos.CrearMaterial("Ladrillo_Oscuro", new Color(0.62f, 0.6f, 0.62f), 0.08f, 0f, vLadrillo, Vector2.one);
        mRoca = GeneradorRecursos.CrearMaterial("Roca", Color.white, 0.05f, 0f, vRoca, Vector2.one);
        mPiedra = GeneradorRecursos.CrearMaterial("Piedra_Empujable", new Color(0.95f, 1f, 1.08f), 0.3f, 0.2f, vPanel, Vector2.one);
        mCarton = GeneradorRecursos.CrearMaterial("Carton", Color.white, 0.08f, 0f, vCaja, Vector2.one);
        mMadera = GeneradorRecursos.CrearMaterial("Madera", new Color(0.85f, 0.75f, 0.68f), 0.08f, 0f, vCaja, Vector2.one);
        mConcreto = GeneradorRecursos.CrearMaterial("Concreto", new Color(0.6f, 0.66f, 0.72f), 0.12f, 0f, vPanel, Vector2.one);
        mMetalClaro = GeneradorRecursos.CrearMaterial("Metal_Claro", new Color(0.85f, 0.9f, 0.95f), 0.35f, 0.3f, vPanel, Vector2.one);
        mAzul = GeneradorRecursos.CrearMaterial("Tacho_Azul", new Color(0.2f, 0.5f, 1.2f), 0.25f, 0.1f, vPanel, Vector2.one);
        mNegro = GeneradorRecursos.CrearMaterial("Tacho_Negro", new Color(0.25f, 0.27f, 0.3f), 0.25f, 0.1f, vPanel, Vector2.one);
        mRojo = GeneradorRecursos.CrearMaterial("Tacho_Rojo", new Color(1.3f, 0.25f, 0.2f), 0.25f, 0.1f, vPanel, Vector2.one);
        mVerdeTacho = GeneradorRecursos.CrearMaterial("Tacho_Verde", new Color(0.25f, 1f, 0.4f), 0.25f, 0.1f, vPanel, Vector2.one);

        mTeal = GeneradorRecursos.CrearMaterial("Vox_Teal", new Color(0.1f, 0.42f, 0.46f), 0.15f);
        mNaranjaVox = GeneradorRecursos.CrearMaterial("Vox_Naranja", new Color(0.85f, 0.42f, 0.15f), 0.15f);
        mFuego = GeneradorRecursos.CrearMaterial("Vox_Fuego", new Color(1f, 0.45f, 0.1f), 0.1f, 0f, null, null, new Color(3.2f, 1.2f, 0.2f));
        mFuegoClaro = GeneradorRecursos.CrearMaterial("Vox_FuegoClaro", new Color(1f, 0.8f, 0.3f), 0.1f, 0f, null, null, new Color(3.5f, 2.4f, 0.6f));
        mBrasa = GeneradorRecursos.CrearMaterial("Vox_Brasa", new Color(0.4f, 0.08f, 0.04f), 0.1f, 0f, null, null, new Color(1.4f, 0.25f, 0.06f));

        // Jack
        jPiel = GeneradorRecursos.CrearMaterial("Jack_Piel", new Color(1f, 0.66f, 0.42f), 0.1f, 0f, null, null, new Color(0.22f, 0.1f, 0.05f));
        jChaqueta = GeneradorRecursos.CrearMaterial("Jack_Chaqueta", new Color(0.72f, 0.1f, 0.1f), 0.12f);
        jChaquetaOsc = GeneradorRecursos.CrearMaterial("Jack_ChaquetaOsc", new Color(0.42f, 0.06f, 0.07f), 0.1f);
        jJean = GeneradorRecursos.CrearMaterial("Jack_Jean", new Color(0.13f, 0.24f, 0.5f), 0.1f);
        jPelo = GeneradorRecursos.CrearMaterial("Jack_Pelo", new Color(0.26f, 0.12f, 0.07f), 0.1f);
        jCamisa = GeneradorRecursos.CrearMaterial("Jack_Camisa", new Color(0.9f, 0.88f, 0.82f), 0.1f);
        jOjo = GeneradorRecursos.CrearMaterial("Jack_Ojo", new Color(0.03f, 0.03f, 0.04f), 0.4f);
        jZapato = GeneradorRecursos.CrearMaterial("Jack_Zapato", new Color(0.12f, 0.12f, 0.15f), 0.1f);
        jCinto = GeneradorRecursos.CrearMaterial("Jack_Cinto", new Color(0.22f, 0.11f, 0.05f), 0.1f);
        jReflect = GeneradorRecursos.CrearMaterial("Jack_Reflectante", new Color(1f, 0.55f, 0.1f), 0.3f, 0f, null, null, new Color(1.6f, 0.7f, 0.1f));
        jMochila = GeneradorRecursos.CrearMaterial("Jack_Mochila", new Color(0.18f, 0.32f, 0.36f), 0.15f);
        jCasco = GeneradorRecursos.CrearMaterial("Jack_Casco", new Color(1f, 0.78f, 0.08f), 0.35f, 0f, null, null, new Color(0.5f, 0.35f, 0.02f));
        jEmblema = GeneradorRecursos.CrearMaterial("Jack_Emblema", new Color(0.2f, 1f, 0.45f), 0.3f, 0f, null, null, new Color(0.4f, 2.4f, 0.9f));

        // Rata mutante
        rCuerpo = GeneradorRecursos.CrearMaterial("Rata_Cuerpo", new Color(0.36f, 0.3f, 0.4f), 0.1f);
        rRosa = GeneradorRecursos.CrearMaterial("Rata_Rosa", new Color(0.85f, 0.5f, 0.55f), 0.1f);
        rVeta = GeneradorRecursos.CrearMaterial("Rata_Veta", new Color(0.3f, 1f, 0.2f), 0.3f, 0f, null, null, new Color(0.6f, 2.5f, 0.3f));

        pAcido = GeneradorRecursos.CrearMaterialParticula("Particula_Acido", new Color(0.4f, 1f, 0.3f, 0.8f));
        pPolvo = GeneradorRecursos.CrearMaterialParticula("Particula_Polvo", new Color(0.7f, 0.85f, 1f, 0.5f));
        pVapor = GeneradorRecursos.CrearMaterialParticula("Particula_Vapor", new Color(0.8f, 0.85f, 0.9f, 0.18f));
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------ look visual (cámara, luz, post-proceso)
    static Volume ConfigurarLookVisual(Transform luces)
    {
        // Cámara
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.05f, 0.07f, 1f);
            UniversalAdditionalCameraData datos = cam.GetUniversalAdditionalCameraData();
            datos.renderPostProcessing = true;
            datos.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            datos.antialiasingQuality = AntialiasingQuality.High;
            EditorUtility.SetDirty(datos);
            EditorUtility.SetDirty(cam);
        }

        // Luz direccional tipo luna
        Light[] todas = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (Light l in todas)
        {
            if (l.type != LightType.Directional) continue;
            l.color = new Color(0.55f, 0.78f, 1f);
            l.intensity = 0.8f;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.85f;
            l.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            l.gameObject.name = "Luz_Luna";
            l.transform.SetParent(luces, true);
            break;
        }

        // Ambiente y niebla
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.14f, 0.25f, 0.3f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.02f, 0.05f, 0.07f);
        RenderSettings.fogDensity = 0.016f;

        // Perfiles de volumen
        Directory.CreateDirectory(Path.Combine(Directory.GetParent(Application.dataPath).FullName, CarpetaPerfiles));
        VolumeProfile estilo = CrearPerfilEstilo(CarpetaPerfiles + "/Volumen_Estilo.asset");
        VolumeProfile blur = CrearPerfilDesenfoque(CarpetaPerfiles + "/Volumen_Desenfoque.asset");

        GameObject vEstilo = new GameObject("Volumen_Estilo");
        vEstilo.transform.SetParent(luces, false);
        Volume v1 = vEstilo.AddComponent<Volume>();
        v1.isGlobal = true;
        v1.priority = 5f;
        v1.sharedProfile = estilo;

        GameObject vBlur = new GameObject("Volumen_Desenfoque_Dialogo");
        vBlur.transform.SetParent(luces, false);
        Volume v2 = vBlur.AddComponent<Volume>();
        v2.isGlobal = true;
        v2.priority = 10f;
        v2.weight = 0f;
        v2.sharedProfile = blur;
        return v2;
    }

    static VolumeProfile NuevoPerfil(string ruta)
    {
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(ruta) != null) AssetDatabase.DeleteAsset(ruta);
        VolumeProfile p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, ruta);
        return p;
    }

    static T AgregarEfecto<T>(VolumeProfile p) where T : VolumeComponent
    {
        T efecto = p.Add<T>(true);
        efecto.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(efecto, p);
        return efecto;
    }

    static VolumeProfile CrearPerfilEstilo(string ruta)
    {
        VolumeProfile p = NuevoPerfil(ruta);

        Bloom bloom = AgregarEfecto<Bloom>(p);
        bloom.threshold.Override(0.85f);
        bloom.intensity.Override(1.0f);
        bloom.scatter.Override(0.7f);

        Vignette vig = AgregarEfecto<Vignette>(p);
        vig.intensity.Override(0.38f);
        vig.smoothness.Override(0.5f);

        ColorAdjustments ca = AgregarEfecto<ColorAdjustments>(p);
        ca.postExposure.Override(0.2f);
        ca.contrast.Override(18f);
        ca.saturation.Override(20f);

        Tonemapping tm = AgregarEfecto<Tonemapping>(p);
        tm.mode.Override(TonemappingMode.ACES);

        // Sombras teal y luces naranjas, como el arte de referencia
        SplitToning st = AgregarEfecto<SplitToning>(p);
        st.shadows.Override(new Color(0.2f, 0.5f, 0.6f));
        st.highlights.Override(new Color(1f, 0.7f, 0.42f));
        st.balance.Override(15f);

        FilmGrain fg = AgregarEfecto<FilmGrain>(p);
        fg.type.Override(FilmGrainLookup.Thin1);
        fg.intensity.Override(0.2f);

        ChromaticAberration ab = AgregarEfecto<ChromaticAberration>(p);
        ab.intensity.Override(0.05f);

        // Efecto "maqueta": el fondo lejano se difumina (ControladorCamara lo ajusta a Jack)
        DepthOfField dof = AgregarEfecto<DepthOfField>(p);
        dof.mode.Override(DepthOfFieldMode.Gaussian);
        dof.gaussianStart.Override(20f);
        dof.gaussianEnd.Override(45f);
        dof.gaussianMaxRadius.Override(1.5f);
        dof.highQualitySampling.Override(true);

        EditorUtility.SetDirty(p);
        AssetDatabase.SaveAssets();
        return p;
    }

    static VolumeProfile CrearPerfilDesenfoque(string ruta)
    {
        VolumeProfile p = NuevoPerfil(ruta);

        DepthOfField dof = AgregarEfecto<DepthOfField>(p);
        dof.mode.Override(DepthOfFieldMode.Gaussian);
        dof.gaussianStart.Override(0f);
        dof.gaussianEnd.Override(0.5f);
        dof.gaussianMaxRadius.Override(1.6f);
        dof.highQualitySampling.Override(true);

        ColorAdjustments ca = AgregarEfecto<ColorAdjustments>(p);
        ca.postExposure.Override(-0.5f);
        ca.saturation.Override(-18f);

        EditorUtility.SetDirty(p);
        AssetDatabase.SaveAssets();
        return p;
    }

    // ------------------------------------------------------------------ diorama
    static void ConstruirDiorama(Transform raiz)
    {
        Transform piso = Grupo("Piso_Baldosas", raiz);
        Transform isla = Grupo("Isla_Flotante", raiz);
        Transform muros = Grupo("Muros_Ladrillo", raiz);
        Transform limites = Grupo("Limites_Invisibles", raiz);
        Transform mobiliario = Grupo("Mobiliario_Urbano", raiz);
        Transform vegetacion = Grupo("Vegetacion", raiz);
        Transform detalles = Grupo("Detalles_Pared", raiz);
        Transform flotantes = Grupo("Escombros_Flotantes", raiz);

        // El plano original queda solo como colisión
        GameObject suelo = Buscar("Suelo");
        if (suelo != null)
        {
            Renderer r = suelo.GetComponent<Renderer>();
            if (r != null) r.enabled = false;
        }

        // --- Baldosas ---
        for (int x = X_MIN; x <= X_MAX; x++)
        {
            for (int z = Z_MIN; z <= Z_MAX; z++)
            {
                bool borde = x == X_MIN || x == X_MAX || z == Z_MIN || z == Z_MAX;
                Material m = borde ? mBordePiso : (((x + z) & 1) == 0 ? mBaldosaA : mBaldosaB);
                Prim(PrimitiveType.Cube, "Baldosa_" + x + "_" + z, piso, new Vector3(x, -0.1f, z), new Vector3(0.985f, 0.2f, 0.985f), m);
            }
        }

        // --- Capas de roca bajo la isla ---
        float ancho = (X_MAX - X_MIN + 1) - 0.1f;
        float largo = (Z_MAX - Z_MIN + 1) - 0.1f;
        for (int i = 0; i < 6; i++)
        {
            float k = 1f - i * 0.15f;
            Prim(PrimitiveType.Cube, "CapaRoca_" + i, isla,
                 new Vector3(0f, -0.5f - i * 0.6f, (Z_MIN + Z_MAX) * 0.5f), new Vector3(ancho * k, 0.65f, largo * k), mRoca,
                 new Vector3(0f, Random.Range(-3f, 3f), 0f));
        }
        for (int i = 0; i < 26; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float rx = Mathf.Cos(ang) * Random.Range(1.5f, 4.5f);
            float rz = Mathf.Sin(ang) * Random.Range(2.5f, 7f);
            float tam = Random.Range(0.8f, 2.2f);
            Prim(PrimitiveType.Cube, "Roca_" + i, isla,
                 new Vector3(rx, Random.Range(-4.2f, -0.8f), rz - 0.5f), new Vector3(tam, tam * Random.Range(0.7f, 1.6f), tam),
                 mRoca, new Vector3(Random.Range(0f, 60f), Random.Range(0f, 90f), Random.Range(0f, 60f)));
        }
        // Raíces colgando
        for (int i = 0; i < 16; i++)
        {
            float x = Random.Range(X_MIN - 0.3f, X_MAX + 0.3f);
            float z = Random.Range(Z_MIN - 0.3f, Z_MAX + 0.3f);
            if (Random.value < 0.5f) x = (Random.value < 0.5f) ? X_MIN - 0.45f : X_MAX + 0.45f;
            else z = (Random.value < 0.5f) ? Z_MIN - 0.45f : Z_MAX + 0.45f;
            float largoRaiz = Random.Range(1.2f, 3.2f);
            Prim(PrimitiveType.Cylinder, "Raiz_" + i, isla,
                 new Vector3(x, -0.4f - largoRaiz * 0.5f, z), new Vector3(Random.Range(0.06f, 0.14f), largoRaiz * 0.5f, Random.Range(0.06f, 0.14f)),
                 mRaiz, new Vector3(Random.Range(-14f, 14f), 0f, Random.Range(-14f, 14f)));
        }

        // --- Muros de ladrillo (fondo) ---
        // Pared este (x = 5.75) y pared norte (z = 7.75)
        for (int z = Z_MIN - 1; z <= Z_MAX + 1; z++)
            for (int h = 0; h < 3; h++)
                Prim(PrimitiveType.Cube, "Ladrillo_E_" + z + "_" + h, muros, new Vector3(X_MAX + 0.75f, 0.5f + h, z),
                     new Vector3(0.5f, 1f, 1f), ((z + h) % 3 == 0) ? mLadrilloOscuro : mLadrillo);
        for (int x = X_MIN - 1; x <= X_MAX; x++)
            for (int h = 0; h < 3; h++)
                Prim(PrimitiveType.Cube, "Ladrillo_N_" + x + "_" + h, muros, new Vector3(x, 0.5f + h, Z_MAX + 0.75f),
                     new Vector3(1f, 1f, 0.5f), ((x + h) % 3 == 1) ? mLadrilloOscuro : mLadrillo);
        // Remates de concreto
        Prim(PrimitiveType.Cube, "Remate_E", muros, new Vector3(X_MAX + 0.75f, 3.1f, (Z_MIN + Z_MAX) * 0.5f), new Vector3(0.75f, 0.2f, Z_MAX - Z_MIN + 3.2f), mConcreto);
        Prim(PrimitiveType.Cube, "Remate_N", muros, new Vector3((X_MIN + X_MAX) * 0.5f - 0.5f, 3.1f, Z_MAX + 0.75f), new Vector3(X_MAX - X_MIN + 2.2f, 0.2f, 0.75f), mConcreto);
        // Zócalos
        Prim(PrimitiveType.Cube, "Zocalo_E", muros, new Vector3(X_MAX + 0.45f, 0.12f, (Z_MIN + Z_MAX) * 0.5f), new Vector3(0.18f, 0.24f, Z_MAX - Z_MIN + 3f), mConcreto);
        Prim(PrimitiveType.Cube, "Zocalo_N", muros, new Vector3((X_MIN + X_MAX) * 0.5f - 0.5f, 0.12f, Z_MAX + 0.45f), new Vector3(X_MAX - X_MIN + 2f, 0.24f, 0.18f), mConcreto);
        // Pilares
        for (int i = 0; i < 6; i++)
        {
            float z = Z_MIN + 2f + i * 4f;
            Prim(PrimitiveType.Cube, "Pilar_E_" + i, muros, new Vector3(X_MAX + 0.45f, 1.5f, z), new Vector3(0.3f, 3f, 0.45f), mConcreto);
        }
        for (int i = 0; i < 3; i++)
        {
            float x = X_MIN + 1f + i * 4f;
            Prim(PrimitiveType.Cube, "Pilar_N_" + i, muros, new Vector3(x, 1.5f, Z_MAX + 0.45f), new Vector3(0.45f, 3f, 0.3f), mConcreto);
        }

        // --- Bordes visibles y límites invisibles de colisión ---
        float cx = (X_MIN + X_MAX) * 0.5f;
        float cz = (Z_MIN + Z_MAX) * 0.5f;
        float lx = X_MAX - X_MIN + 1f;
        float lz = Z_MAX - Z_MIN + 1f;
        Prim(PrimitiveType.Cube, "Bordillo_Frente", isla, new Vector3(cx, 0.1f, Z_MIN - 0.65f), new Vector3(lx + 1.4f, 0.4f, 0.3f), mConcreto);
        Prim(PrimitiveType.Cube, "Bordillo_Izquierda", isla, new Vector3(X_MIN - 0.65f, 0.1f, cz), new Vector3(0.3f, 0.4f, lz + 1.4f), mConcreto);

        CrearLimite(limites, "Limite_Frente", new Vector3(cx, 1f, Z_MIN - 1f), new Vector3(lx + 4f, 2f, 1f));
        CrearLimite(limites, "Limite_Izquierda", new Vector3(X_MIN - 1f, 1f, cz), new Vector3(1f, 2f, lz + 4f));
        CrearLimite(limites, "Limite_Derecha", new Vector3(X_MAX + 1f, 1f, cz), new Vector3(1f, 2f, lz + 4f));
        CrearLimite(limites, "Limite_Fondo", new Vector3(cx, 1f, Z_MAX + 1f), new Vector3(lx + 4f, 2f, 1f));

        ConstruirMobiliario(mobiliario, vegetacion, detalles);
        ConstruirEscombrosFlotantes(flotantes);
        ConstruirIslotesVoxel(flotantes);
        Brasero(mobiliario, "Brasero_1", new Vector3(-6.6f, 0f, -8.7f));
        Brasero(mobiliario, "Brasero_2", new Vector3(-6.6f, 0f, 0.5f));
        Brasero(mobiliario, "Brasero_3", new Vector3(-6.6f, 0f, 7.4f));
        Brasero(mobiliario, "Brasero_4", new Vector3(3f, 0f, -9.5f));
        Brasero(mobiliario, "Brasero_5", new Vector3(-6.6f, 0f, 14.5f));
        Brasero(mobiliario, "Brasero_6", new Vector3(-6.6f, 0f, 11f));
        Barril(mobiliario, "Barril_5", new Vector3(4.6f, 0f, 14.4f));
        Barril(mobiliario, "Barril_6", new Vector3(4.1f, 0f, 14.7f));
        Caja(mobiliario, "Caja_F", new Vector3(4.4f, 0.4f, 8.2f), 6f, 0.8f);
        Caja(mobiliario, "Caja_G", new Vector3(4.45f, 1.2f, 8.25f), -9f, 0.8f);
        LuzPuntual("Luz_Zona_Norte", mobiliario, new Vector3(0f, 4f, 11f), new Color(0.6f, 0.85f, 1f), 3f, 14f);
        LuzPuntual("Luz_Zona_Centro", mobiliario, new Vector3(0f, 4f, 3.5f), new Color(1f, 0.8f, 0.6f), 2f, 12f);
    }

    static void CrearLimite(Transform padre, string nombre, Vector3 pos, Vector3 tam)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.layer = LayerMask.NameToLayer("Obstaculo");
        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.size = tam;
    }

    static void ConstruirEscombrosFlotantes(Transform padre)
    {
        for (int i = 0; i < 22; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(11f, 21f);
            Vector3 pos = new Vector3(Mathf.Cos(ang) * dist, Random.Range(-6f, 5f), Mathf.Sin(ang) * dist + (Z_MIN + Z_MAX) * 0.5f);
            float tam = Random.Range(0.25f, 0.9f);
            GameObject g = Prim(i % 4 == 0 ? PrimitiveType.Sphere : PrimitiveType.Cube, "Escombro_" + i, padre, pos,
                                new Vector3(tam, tam * Random.Range(0.6f, 1.3f), tam), mRoca,
                                new Vector3(Random.Range(0f, 90f), Random.Range(0f, 90f), Random.Range(0f, 90f)));
            GiroSuave giro = g.AddComponent<GiroSuave>();
            giro.velocidadGrados = new Vector3(Random.Range(-12f, 12f), Random.Range(-12f, 12f), Random.Range(-12f, 12f));
        }
    }

    // ------------------------------------------------------------------ mobiliario urbano
    static void ConstruirMobiliario(Transform mob, Transform veg, Transform det)
    {
        // Contenedores grandes decorativos
        Contenedor(mob, "Contenedor_Decorativo_1", new Vector3(4.3f, 0f, 11.8f), 0f, mAzul);
        Contenedor(mob, "Contenedor_Decorativo_2", new Vector3(4.3f, 0f, 13.0f), 0f, mVerdeTacho);
        Contenedor(mob, "Contenedor_Decorativo_3", new Vector3(-4.4f, 0f, -3.4f), 90f, mNegro);

        // Pilas de cajas
        Caja(mob, "Caja_A", new Vector3(4.4f, 0.4f, -6.6f), 8f, 0.8f);
        Caja(mob, "Caja_B", new Vector3(4.45f, 1.2f, -6.55f), -6f, 0.8f);
        Caja(mob, "Caja_C", new Vector3(3.55f, 0.4f, -6.7f), -12f, 0.8f);
        Caja(mob, "Caja_D", new Vector3(-4.5f, 0.35f, 14.4f), 14f, 0.7f);
        Caja(mob, "Caja_E", new Vector3(-3.7f, 0.35f, 14.7f), -4f, 0.7f);

        // Barriles peligrosos
        Barril(mob, "Barril_1", new Vector3(4.6f, 0f, -1.2f));
        Barril(mob, "Barril_2", new Vector3(4.55f, 0f, -0.2f));
        Barril(mob, "Barril_3", new Vector3(4.1f, 0f, -0.7f));
        Barril(mob, "Barril_4", new Vector3(-4.6f, 0f, 4.7f));

        // Palés
        for (int i = 0; i < 5; i++)
            Prim(PrimitiveType.Cube, "Pale_Tabla_" + i, mob, new Vector3(-4.5f, 0.06f, 1.5f + i * 0.22f - 0.4f), new Vector3(0.9f, 0.05f, 0.16f), mMadera, new Vector3(0f, 12f, 0f));
        for (int i = 0; i < 3; i++)
            Prim(PrimitiveType.Cube, "Pale_Viga_" + i, mob, new Vector3(-4.85f + i * 0.35f, 0.02f, 1.1f), new Vector3(0.1f, 0.04f, 1.05f), mMadera, new Vector3(0f, 12f, 0f));

        // Vallas de obra
        Valla(mob, "Valla_1", new Vector3(-4.5f, 0f, -6.1f), 90f);
        Valla(mob, "Valla_2", new Vector3(3.3f, 0f, -7.5f), 0f);
        Valla(mob, "Valla_3", new Vector3(-4.5f, 0f, -5.0f), 90f);

        // Bolsas de basura
        for (int i = 0; i < 7; i++)
        {
            Vector3 b = (i < 4) ? new Vector3(4.4f + Random.Range(-0.3f, 0.3f), 0.2f, -4.8f + Random.Range(-0.5f, 0.5f))
                                : new Vector3(-4.5f + Random.Range(-0.3f, 0.3f), 0.2f, -1.6f + Random.Range(-0.6f, 0.6f));
            Prim(PrimitiveType.Sphere, "Bolsa_" + i, mob, b, new Vector3(0.45f, 0.38f, 0.45f), mBolsa, new Vector3(0f, Random.Range(0f, 90f), 0f));
        }

        // Alcantarilla con vapor
        Prim(PrimitiveType.Cylinder, "Alcantarilla_Tapa", mob, new Vector3(-3.5f, 0.012f, -4.5f), new Vector3(0.9f, 0.01f, 0.9f), mMetal);
        Prim(PrimitiveType.Cylinder, "Alcantarilla_Aro", mob, new Vector3(-3.5f, 0.008f, -4.5f), new Vector3(1.05f, 0.01f, 1.05f), mMetalClaro);
        for (int i = 0; i < 5; i++)
            Prim(PrimitiveType.Cube, "Alcantarilla_Reja_" + i, mob, new Vector3(-3.5f, 0.02f, -4.5f + (i - 2) * 0.16f), new Vector3(0.7f, 0.01f, 0.05f), mMetalClaro);

        // Cables y tuberías sobre el muro
        for (int i = 0; i < 3; i++)
            Prim(PrimitiveType.Cylinder, "Tuberia_Horizontal_" + i, det, new Vector3(X_MAX + 0.4f, 2.3f - i * 0.3f, (Z_MIN + Z_MAX) * 0.5f), new Vector3(0.09f, (Z_MAX - Z_MIN) * 0.9f, 0.09f), mMetal, new Vector3(90f, 0f, 0f));
        Prim(PrimitiveType.Cylinder, "Tuberia_Vertical_Acido", det, new Vector3(X_MAX + 0.38f, 1.4f, 9.0f), new Vector3(0.22f, 1.4f, 0.22f), mMetal);
        Prim(PrimitiveType.Cylinder, "Tuberia_Boca", det, new Vector3(X_MAX + 0.38f, 0.18f, 9.0f), new Vector3(0.3f, 0.1f, 0.3f), mMetal);
        Prim(PrimitiveType.Cube, "Chorro_Acido", det, new Vector3(X_MAX + 0.28f, 0.8f, 9.0f), new Vector3(0.1f, 1.2f, 0.1f), mAcido);
        Prim(PrimitiveType.Cylinder, "Charco_Acido_Decorativo", det, new Vector3(4.2f, 0.015f, 9.0f), new Vector3(1.7f, 0.012f, 1.2f), mAcido);
        for (int i = 0; i < 4; i++)
            Prim(PrimitiveType.Cube, "Cable_" + i, det, new Vector3(X_MAX + 0.4f, 0.05f, -6f + i * 0.6f), new Vector3(0.05f, 0.05f, 3f - i * 0.3f), mBolsa);

        // Portones metálicos al fondo (como en el arte conceptual)
        for (int p = 0; p < 2; p++)
        {
            float x = -3.2f + p * 2.2f;
            Prim(PrimitiveType.Cube, "Porton_Marco_" + p, det, new Vector3(x, 1.25f, Z_MAX + 0.45f), new Vector3(1.9f, 2.5f, 0.08f), mMetal);
            for (int r = 0; r < 12; r++)
                Prim(PrimitiveType.Cube, "Porton_Lamina_" + p + "_" + r, det, new Vector3(x, 0.12f + r * 0.2f, Z_MAX + 0.4f), new Vector3(1.8f, 0.14f, 0.05f), mMetalClaro);
            Prim(PrimitiveType.Cube, "Porton_Luz_" + p, det, new Vector3(x, 2.6f, Z_MAX + 0.38f), new Vector3(1.9f, 0.08f, 0.06f), mAmbar);
        }

        // Carteles de peligro
        Cartel(det, "Cartel_Biologico", new Vector3(X_MAX + 0.45f, 1.7f, -2.4f), "!", mAmarillo);
        Cartel(det, "Cartel_Acido", new Vector3(X_MAX + 0.45f, 1.7f, 10.2f), "!", mAmarillo);
        Cartel(det, "Cartel_Noroeste", new Vector3(-0.4f, 1.9f, Z_MAX + 0.45f), "!", mAmarillo);

        // Ventanas iluminadas en el muro
        for (int i = 0; i < 5; i++)
        {
            Prim(PrimitiveType.Cube, "Ventana_Marco_" + i, det, new Vector3(X_MAX + 0.44f, 2.2f, -5f + i * 4.6f), new Vector3(0.06f, 0.9f, 0.7f), mMetal);
            Prim(PrimitiveType.Cube, "Ventana_Luz_" + i, det, new Vector3(X_MAX + 0.41f, 2.2f, -5f + i * 4.6f), new Vector3(0.04f, 0.75f, 0.56f), mAmbar);
        }

        // Neón holográfico del juego
        Prim(PrimitiveType.Cube, "Neon_Linea_1", det, new Vector3(X_MAX + 0.44f, 2.85f, 0.5f), new Vector3(0.05f, 0.06f, 3.4f), mNeonCian);
        Texto3D("Neon_Texto", det, new Vector3(X_MAX + 0.4f, 2.55f, 0.5f), new Vector3(0f, 90f, 0f), "SORT & SOLVE", 3.2f, new Color(0.5f, 0.95f, 1f), 5f);

        // Vegetación
        Arbusto(veg, "Arbusto_1", new Vector3(-4.5f, 0f, 6.1f), 1f);
        Arbusto(veg, "Arbusto_2", new Vector3(-3.1f, 0f, 6.9f), 0.8f);
        Arbusto(veg, "Arbusto_3", new Vector3(4.55f, 0f, 1.7f), 0.9f);
        Arbusto(veg, "Arbusto_4", new Vector3(-4.6f, 0f, -0.2f), 0.9f);
        Arbusto(veg, "Arbusto_5", new Vector3(1.8f, 0f, -7.5f), 0.7f);
        Arbusto(veg, "Arbusto_6", new Vector3(-1.2f, 0f, -7.6f), 0.7f);
        Arbusto(veg, "Arbusto_7", new Vector3(-4.7f, 0f, 3.6f), 0.7f);
        // Grietas decorativas en el piso
        for (int i = 0; i < 6; i++)
        {
            Vector3 g = new Vector3(Random.Range(-4.6f, 4.6f), 0.006f, Random.Range(-7.6f, 6.6f));
            Prim(PrimitiveType.Cube, "Grieta_" + i, det, g, new Vector3(Random.Range(0.5f, 1.3f), 0.004f, 0.025f), mBache, new Vector3(0f, Random.Range(0f, 180f), 0f));
        }
        // Escombros pequeños en los márgenes
        for (int i = 0; i < 20; i++)
        {
            bool lado = Random.value < 0.5f;
            Vector3 p = lado ? new Vector3(Random.Range(4.2f, 5.2f), 0.06f, Random.Range(-7.8f, 6.8f))
                             : new Vector3(Random.Range(-5.2f, -4.2f), 0.06f, Random.Range(-7.8f, 6.8f));
            float t = Random.Range(0.08f, 0.2f);
            Prim(PrimitiveType.Cube, "Escombro_Suelo_" + i, det, p, new Vector3(t, t * 0.7f, t), (i % 3 == 0 ? mNaranjaVox : (i % 3 == 1 ? mTeal : mRoca)), new Vector3(Random.Range(0f, 40f), Random.Range(0f, 180f), Random.Range(0f, 40f)));
        }
    }

    static void Contenedor(Transform padre, string nombre, Vector3 pos, float rotY, Material color)
    {
        Transform g = Grupo(nombre, padre);
        g.localPosition = pos;
        g.localEulerAngles = new Vector3(0f, rotY, 0f);
        Prim(PrimitiveType.Cube, "Cuerpo", g, new Vector3(0f, 0.55f, 0f), new Vector3(1.6f, 1.0f, 0.9f), color);
        Prim(PrimitiveType.Cube, "Tapa", g, new Vector3(0f, 1.1f, -0.05f), new Vector3(1.66f, 0.1f, 0.98f), mMetal, new Vector3(-6f, 0f, 0f));
        Prim(PrimitiveType.Cube, "Refuerzo_1", g, new Vector3(-0.5f, 0.55f, -0.46f), new Vector3(0.06f, 0.9f, 0.04f), mMetal);
        Prim(PrimitiveType.Cube, "Refuerzo_2", g, new Vector3(0.5f, 0.55f, -0.46f), new Vector3(0.06f, 0.9f, 0.04f), mMetal);
        Prim(PrimitiveType.Cylinder, "Rueda_1", g, new Vector3(-0.65f, 0.1f, 0.35f), new Vector3(0.18f, 0.04f, 0.18f), mBolsa, new Vector3(0f, 0f, 90f));
        Prim(PrimitiveType.Cylinder, "Rueda_2", g, new Vector3(0.65f, 0.1f, 0.35f), new Vector3(0.18f, 0.04f, 0.18f), mBolsa, new Vector3(0f, 0f, 90f));
    }

    static void Caja(Transform padre, string nombre, Vector3 pos, float rotY, float tam)
    {
        GameObject c = Prim(PrimitiveType.Cube, nombre, padre, pos, Vector3.one * tam, mMadera, new Vector3(0f, rotY, 0f));
        Prim(PrimitiveType.Cube, "Listón_H", c.transform, new Vector3(0f, 0f, -0.5f), new Vector3(1.02f, 0.14f, 0.02f), mCarton);
        Prim(PrimitiveType.Cube, "Listón_V", c.transform, new Vector3(0f, 0f, -0.5f), new Vector3(0.14f, 1.02f, 0.02f), mCarton);
    }

    static void Barril(Transform padre, string nombre, Vector3 pos)
    {
        GameObject b = Prim(PrimitiveType.Cylinder, nombre, padre, pos + new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.45f, 0.6f), mAmarillo);
        Prim(PrimitiveType.Cylinder, "Aro_Sup", b.transform, new Vector3(0f, 0.55f, 0f), new Vector3(1.04f, 0.03f, 1.04f), mMetal);
        Prim(PrimitiveType.Cylinder, "Aro_Inf", b.transform, new Vector3(0f, -0.55f, 0f), new Vector3(1.04f, 0.03f, 1.04f), mMetal);
        Prim(PrimitiveType.Cylinder, "Aro_Medio", b.transform, new Vector3(0f, 0f, 0f), new Vector3(1.03f, 0.04f, 1.03f), mNegro);
    }

    static void Valla(Transform padre, string nombre, Vector3 pos, float rotY)
    {
        Transform g = Grupo(nombre, padre);
        g.localPosition = pos;
        g.localEulerAngles = new Vector3(0f, rotY, 0f);
        Prim(PrimitiveType.Cube, "Pata_1", g, new Vector3(-0.45f, 0.25f, 0f), new Vector3(0.05f, 0.5f, 0.3f), mMetal);
        Prim(PrimitiveType.Cube, "Pata_2", g, new Vector3(0.45f, 0.25f, 0f), new Vector3(0.05f, 0.5f, 0.3f), mMetal);
        for (int i = 0; i < 3; i++)
            Prim(PrimitiveType.Cube, "Franja_" + i, g, new Vector3(0f, 0.62f + i * 0.14f, 0f), new Vector3(1.0f, 0.1f, 0.04f), (i % 2 == 0) ? mNaranja : mBlanco);
        Prim(PrimitiveType.Sphere, "Luz", g, new Vector3(0f, 1.1f, 0f), new Vector3(0.14f, 0.14f, 0.14f), mAmbar);
    }

    static void Arbusto(Transform padre, string nombre, Vector3 pos, float escala)
    {
        Transform g = Grupo(nombre, padre);
        g.localPosition = pos;
        for (int i = 0; i < 5; i++)
        {
            float t = Random.Range(0.35f, 0.6f) * escala;
            Prim(PrimitiveType.Sphere, "Hojas_" + i, g, new Vector3(Random.Range(-0.3f, 0.3f) * escala, t * 0.5f + 0.05f, Random.Range(-0.3f, 0.3f) * escala),
                 new Vector3(t, t * 0.85f, t), mArbusto);
        }
    }

    static void Cartel(Transform padre, string nombre, Vector3 pos, string simbolo, Material fondo)
    {
        Transform g = Grupo(nombre, padre);
        g.localPosition = pos;
        g.localEulerAngles = new Vector3(0f, (pos.x > 0f) ? 90f : 0f, 0f);
        Prim(PrimitiveType.Cube, "Placa", g, Vector3.zero, new Vector3(0.45f, 0.45f, 0.03f), fondo, new Vector3(0f, 0f, 45f));
        Texto3D("Simbolo", g, new Vector3(0f, 0f, -0.025f), Vector3.zero, simbolo, 3.2f, new Color(0.05f, 0.05f, 0.05f), 1f);
    }

    // ------------------------------------------------------------------ iluminación local (farolas)
    static void ConstruirIluminacionLocal(Transform luces)
    {
        Transform farolas = Grupo("Farolas", luces);
        Farola(farolas, "Farola_Este_1", new Vector3(4.9f, 0f, -4.2f), new Vector3(-0.7f, 0f, 0f));
        Farola(farolas, "Farola_Este_2", new Vector3(4.9f, 0f, 1.2f), new Vector3(-0.7f, 0f, 0f));
        Farola(farolas, "Farola_Norte_1", new Vector3(-1.6f, 0f, 7.0f), new Vector3(0f, 0f, -0.7f));
        Farola(farolas, "Farola_Oeste", new Vector3(-4.9f, 0f, 5.2f), new Vector3(0.7f, 0f, 0f));

        // Luz verde del ácido y de la placa
        Light acido = LuzPuntual("Luz_Acido", luces, new Vector3(2f, 0.7f, -2f), new Color(0.35f, 1f, 0.3f), 2.8f, 4.2f);
        ParpadeoLuz pa = acido.gameObject.AddComponent<ParpadeoLuz>();
        pa.intensidadBase = 2.8f; pa.variacion = 0.7f; pa.velocidad = 2f;
        LuzPuntual("Luz_Charco_Pared", luces, new Vector3(4.3f, 0.6f, 9.0f), new Color(0.35f, 1f, 0.3f), 2f, 3.6f);
    }

    static void Farola(Transform padre, string nombre, Vector3 pos, Vector3 brazo)
    {
        Transform g = Grupo(nombre, padre);
        g.localPosition = pos;
        Prim(PrimitiveType.Cylinder, "Base", g, new Vector3(0f, 0.12f, 0f), new Vector3(0.3f, 0.12f, 0.3f), mMetal);
        Prim(PrimitiveType.Cylinder, "Poste", g, new Vector3(0f, 1.6f, 0f), new Vector3(0.1f, 1.5f, 0.1f), mMetal);
        Prim(PrimitiveType.Cube, "Brazo", g, new Vector3(brazo.x * 0.5f, 3.05f, brazo.z * 0.5f),
             new Vector3(Mathf.Abs(brazo.x) > 0.01f ? 0.8f : 0.08f, 0.08f, Mathf.Abs(brazo.z) > 0.01f ? 0.8f : 0.08f), mMetal);
        Prim(PrimitiveType.Cube, "Pantalla", g, new Vector3(brazo.x, 3.0f, brazo.z), new Vector3(0.38f, 0.1f, 0.38f), mMetalClaro);
        Prim(PrimitiveType.Sphere, "Foco", g, new Vector3(brazo.x, 2.9f, brazo.z), new Vector3(0.22f, 0.14f, 0.22f), mAmbar);
        Light l = LuzPuntual("Luz", g, new Vector3(brazo.x, 2.7f, brazo.z), new Color(1f, 0.78f, 0.45f), 4.2f, 9f);
        ParpadeoLuz p = l.gameObject.AddComponent<ParpadeoLuz>();
        p.intensidadBase = 4.2f;
        p.variacion = 0.35f;
        p.probabilidadApagon = 0.02f;
    }

    // ------------------------------------------------------------------ objetos de gameplay ya existentes
    static void MejorarObjetosDeNivel(Transform entorno)
    {
        CrearNivelAmpliado();

        // Agrupar los objetos del nivel sin cambiar sus posiciones
        GameObject nivelGO = GameObject.Find("_Nivel_Mecanicas");
        Transform nivel = nivelGO != null ? nivelGO.transform : Grupo("_Nivel_Mecanicas", null);
        string[] nombres = { "Muro", "PuertaLogica", "PlacaPresion", "Bache", "Acido", "TachoAzul", "CajaBasura", "Piedra",
                             "Rata", "RutaRata", "TabletaBase", "Player", "Suelo" };
        foreach (string n in nombres)
        {
            GameObject go = Buscar(n);
            if (go != null && go.transform.parent == null) go.transform.SetParent(nivel, true);
        }

        GameObject o;

        foreach (GameObject oo in Todos("Muro"))
        {
            o = oo;
            Asignar(o, mLadrillo);
            Prim(PrimitiveType.Cube, "dec_Remate", o.transform, new Vector3(0f, 0.53f, 0f), new Vector3(1.1f, 0.08f, 1.1f), mConcreto);
        }

        o = Buscar("PuertaLogica");
        if (o != null)
        {
            Asignar(o, mMetal);
            Prim(PrimitiveType.Cube, "dec_Franja", o.transform, new Vector3(0f, 0f, -0.52f), new Vector3(0.9f, 0.18f, 0.02f), mAmarillo);
            Prim(PrimitiveType.Cube, "dec_LuzEstado", o.transform, new Vector3(0f, 0.38f, -0.52f), new Vector3(0.5f, 0.07f, 0.02f), mOjos);
            Prim(PrimitiveType.Cube, "dec_Franja2", o.transform, new Vector3(0f, -0.3f, -0.52f), new Vector3(0.9f, 0.18f, 0.02f), mAmarillo);
        }

        o = Buscar("PlacaPresion");
        if (o != null)
        {
            Asignar(o, mPlaca);
            GameObject halo = Prim(PrimitiveType.Cylinder, "dec_Halo", o.transform.parent, o.transform.position + new Vector3(0f, -0.03f, 0f), new Vector3(1.1f, 0.01f, 1.1f), mNeonCian);
            halo.name = "dec_Halo_Placa";
        }

        foreach (GameObject oo in Todos("Bache"))
        {
            o = oo;
            Asignar(o, mBache);
            Prim(PrimitiveType.Cylinder, "dec_Aro_Bache", o.transform.parent, o.transform.position + new Vector3(0f, -0.045f, 0f), new Vector3(1.12f, 0.006f, 1.12f), mConcreto).name = "dec_Aro_Bache";
        }

        foreach (GameObject oo in Todos("Acido"))
        {
            o = oo;
            Asignar(o, mAcido);
            LuzPuntual("dec_LuzAcido", o.transform, Vector3.zero, new Color(0.35f, 1f, 0.3f), 1.2f, 3f);
        }

        foreach (GameObject oo in Todos("TachoAzul"))
        {
            o = oo;
            ContenedorReciclaje3D cont = o.GetComponent<ContenedorReciclaje3D>();
            string tag = cont != null ? cont.tagResiduoAceptado : "ResiduoPapel";
            Material mat = MaterialPorTag(tag);
            Asignar(o, mat);
            Vector3 p = o.transform.position;
            Transform pad = o.transform.parent;
            Prim(PrimitiveType.Cube, "dec_TachoTapa", pad, p + new Vector3(0f, 0.56f, 0f), new Vector3(1.0f, 0.12f, 1.0f), mMetal);
            Prim(PrimitiveType.Cylinder, "dec_TachoZona", pad, new Vector3(p.x, 0.015f, p.z), new Vector3(1.5f, 0.008f, 1.5f), ColorDeTag(tag)).name = "dec_TachoZona";
            Prim(PrimitiveType.Cylinder, "dec_Rueda_1", pad, p + new Vector3(-0.35f, -0.4f, 0.3f), new Vector3(0.16f, 0.04f, 0.16f), mBolsa, new Vector3(0f, 0f, 90f));
            Prim(PrimitiveType.Cylinder, "dec_Rueda_2", pad, p + new Vector3(0.35f, -0.4f, 0.3f), new Vector3(0.16f, 0.04f, 0.16f), mBolsa, new Vector3(0f, 0f, 90f));
            Prim(PrimitiveType.Cylinder, "dec_Emblema", pad, p + new Vector3(0f, 0.12f, -0.46f), new Vector3(0.45f, 0.01f, 0.45f), mBlanco, new Vector3(90f, 0f, 0f));
            Texto3D("dec_TachoRotulo", pad, p + new Vector3(0f, -0.2f, -0.47f), Vector3.zero, EtiquetaDeTag(tag), 2.4f, Color.white, 2f);
            LuzPuntual("dec_LuzTacho", pad, p + new Vector3(0f, 1.0f, -0.3f), ColorLuzTag(tag), 1.4f, 3.2f);
        }

        foreach (GameObject oo in Todos("CajaBasura"))
        {
            o = oo;
            Asignar(o, mCarton);
            // Etiqueta del tipo de residuo en las cuatro caras
            for (int r = 0; r < 4; r++)
            {
                Transform lado = Grupo("dec_Lado_" + r, o.transform);
                lado.localEulerAngles = new Vector3(0f, 90f * r, 0f);
                Prim(PrimitiveType.Cube, "dec_Etiqueta", lado, new Vector3(0.2f, 0.18f, -0.506f), new Vector3(0.34f, 0.26f, 0.01f), mBlanco);
                Prim(PrimitiveType.Cube, "dec_Franja", lado, new Vector3(0.2f, 0.18f, -0.512f), new Vector3(0.3f, 0.08f, 0.01f), MaterialPorTag(o.tag));
                Texto3D("dec_EtiquetaTexto", lado, new Vector3(0.2f, 0.1f, -0.52f), Vector3.zero, EtiquetaDeTag(o.tag), 0.9f, new Color(0.12f, 0.08f, 0.05f), 1f);
            }
            LuzPuntual("dec_LuzCaja", o.transform, new Vector3(0f, 0.9f, 0f), ColorLuzTag(o.tag), 0.5f, 2.2f);
        }

        foreach (GameObject oo in Todos("Piedra"))
        {
            o = oo;
            Asignar(o, mPiedra);
            Prim(PrimitiveType.Cube, "dec_Runa", o.transform, new Vector3(0f, 0.503f, 0f), new Vector3(0.3f, 0.01f, 0.3f), mNeonCian);
        }

        o = Buscar("Rata");
        if (o != null)
        {
            Renderer rr = o.GetComponent<Renderer>();
            if (rr != null) rr.enabled = false;
            o.transform.localScale = Vector3.one;
            CapsuleCollider cr = o.GetComponent<CapsuleCollider>();
            if (cr != null) { cr.radius = 0.3f; cr.height = 1f; cr.center = Vector3.zero; }
            ConstruirRata(o.transform);
        }

        o = Buscar("Player");
        if (o != null)
        {
            // El cuerpo original (cápsula) se oculta y se reemplaza por Jack hecho de voxels
            Renderer rj = o.GetComponent<Renderer>();
            if (rj != null) rj.enabled = false;
            o.transform.localScale = Vector3.one;
            CapsuleCollider cj = o.GetComponent<CapsuleCollider>();
            if (cj != null) { cj.radius = 0.4f; cj.height = 1f; cj.center = Vector3.zero; }
            ConstruirJack(o.transform);
            if (o.GetComponent<JackAnimador>() == null) o.AddComponent<JackAnimador>();
            LuzPuntual("dec_LuzJack", o.transform, new Vector3(0f, 1.6f, 0f), new Color(1f, 0.85f, 0.65f), 1.6f, 4.5f);
        }

        o = Buscar("TabletaBase");
        if (o != null)
        {
            Asignar(o, mTablet);
            Transform t = o.transform;
            Prim(PrimitiveType.Quad, "dec_Pantalla", t, new Vector3(0f, 0.505f, 0f), new Vector3(0.8f, 0.8f, 1f), mNeonCian, new Vector3(90f, 0f, 0f));
            GameObject anillo = Prim(PrimitiveType.Cylinder, "dec_AnilloHolo", t, new Vector3(0f, 0.9f, 0f), new Vector3(0.9f, 0.01f, 0.9f), mNeonCian);
            GiroSuave g1 = anillo.AddComponent<GiroSuave>();
            g1.velocidadGrados = new Vector3(0f, 90f, 0f);
            GameObject anillo2 = Prim(PrimitiveType.Cylinder, "dec_AnilloHolo_2", t, new Vector3(0f, 1.15f, 0f), new Vector3(0.6f, 0.01f, 0.6f), mNeonCian);
            GiroSuave g2 = anillo2.AddComponent<GiroSuave>();
            g2.velocidadGrados = new Vector3(0f, -140f, 0f);
            LuzPuntual("dec_LuzTableta", t, new Vector3(0f, 1.0f, 0f), new Color(0.3f, 0.9f, 1f), 2.2f, 4f);
        }
    }

    static void Asignar(GameObject go, Material m)
    {
        Renderer r = go.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = m;
    }

    static Material MaterialPorTag(string tag)
    {
        if (tag == "ResiduoGeneral") return mNegro;
        if (tag == "ResiduoPeligroso") return mRojo;
        return mAzul;
    }

    static Material ColorDeTag(string tag)
    {
        if (tag == "ResiduoPeligroso") return mOjos;
        if (tag == "ResiduoGeneral") return mMetalClaro;
        return mNeonCian;
    }

    static string EtiquetaDeTag(string tag)
    {
        if (tag == "ResiduoGeneral") return "GENERAL";
        if (tag == "ResiduoPeligroso") return "PELIGROSO";
        return "PAPEL";
    }

    static Color ColorLuzTag(string tag)
    {
        if (tag == "ResiduoPeligroso") return new Color(1f, 0.25f, 0.25f);
        if (tag == "ResiduoGeneral") return new Color(0.7f, 0.7f, 0.8f);
        return new Color(0.3f, 0.55f, 1f);
    }



    // ------------------------------------------------------------------ nivel ampliado (5 residuos)
    static List<GameObject> Todos(string baseNombre)
    {
        List<GameObject> lista = new List<GameObject>();
        Transform[] ts = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform t in ts)
        {
            if (t == null) continue;
            string n = t.name;
            if (n.StartsWith("dec_")) continue;
            if (n == baseNombre || n.StartsWith(baseNombre + "_")) lista.Add(t.gameObject);
        }
        return lista;
    }

    static void MoverObjeto(string nombre, Vector3 pos)
    {
        GameObject o = Buscar(nombre);
        if (o != null) o.transform.position = pos;
    }

    static GameObject Clonar(string origen, string nuevo, Transform padre, Vector3 pos, string tag)
    {
        GameObject o = Buscar(origen);
        if (o == null) return null;
        GameObject c = Object.Instantiate(o);
        c.name = nuevo;
        c.transform.SetParent(padre, true);
        c.transform.position = pos;
        if (!string.IsNullOrEmpty(tag)) c.tag = tag;
        return c;
    }

    // Sector ampliado: calle (zona 1) + muro con puerta + patio norte (zona 2).
    // Total: 5 residuos, 3 contenedores, 2 baches, 2 trampas de ácido, 2 piedras y 1 rata.
    static void CrearNivelAmpliado()
    {
        GameObject viejo = GameObject.Find("_Nivel_Extra");
        while (viejo != null)
        {
            Object.DestroyImmediate(viejo);
            viejo = GameObject.Find("_Nivel_Extra");
        }
        Transform extra = Grupo("_Nivel_Extra", null);

        // La puerta pasa al muro divisor; la rata patrulla un carril del lado oeste
        MoverObjeto("PuertaLogica", new Vector3(-2f, 0.5f, 6f));
        MoverObjeto("Rata", new Vector3(-3f, 0.5f, 1f));
        MoverObjeto("PuntoA", new Vector3(-3f, 0.5f, 1f));
        MoverObjeto("PuntoB", new Vector3(-3f, 0.5f, 4f));

        // Muro divisor (z = 6) con la puerta en x = -2
        for (int x = -5; x <= 5; x++)
        {
            if (x == -2) continue;
            Clonar("Muro", "Muro_Divisor_" + (x + 5), extra, new Vector3(x, 0.5f, 6f), null);
        }

        // Zona 2 (patio norte)
        Clonar("Bache", "Bache_2", extra, new Vector3(-3f, 0.05f, 11f), null);
        Clonar("Acido", "Acido_2", extra, new Vector3(3f, 0.02f, 9f), null);
        Clonar("Piedra", "Piedra_2", extra, new Vector3(-1f, 0.5f, 11f), null);

        // Residuos 2 a 5
        Clonar("CajaBasura", "CajaBasura_2", extra, new Vector3(4f, 0.5f, 4f), "ResiduoPapel");
        Clonar("CajaBasura", "CajaBasura_3", extra, new Vector3(3f, 0.5f, 8f), "ResiduoGeneral");
        Clonar("CajaBasura", "CajaBasura_4", extra, new Vector3(0f, 0.5f, 9f), "ResiduoGeneral");
        Clonar("CajaBasura", "CajaBasura_5", extra, new Vector3(-3f, 0.5f, 8f), "ResiduoPeligroso");

        // Contenedores: azul (papel, ya existe), negro (general) y rojo (peligroso)
        GameObject negro = Clonar("TachoAzul", "TachoNegro", extra, new Vector3(3f, 0.5f, 11f), null);
        if (negro != null) negro.GetComponent<ContenedorReciclaje3D>().tagResiduoAceptado = "ResiduoGeneral";
        GameObject rojo = Clonar("TachoAzul", "TachoRojo", extra, new Vector3(-3f, 0.5f, 13f), null);
        if (rojo != null) rojo.GetComponent<ContenedorReciclaje3D>().tagResiduoAceptado = "ResiduoPeligroso";
    }

    // ------------------------------------------------------------------ personajes voxel
    static void ConstruirJack(Transform jugador)
    {
        Transform raiz = Grupo("dec_JackVoxel", jugador);
        raiz.localPosition = new Vector3(0f, -0.5f, 0f);
        raiz.localScale = Vector3.one * 1.05f;

        for (int l = 0; l < 2; l++)
        {
            Transform pierna = Grupo(l == 0 ? "Pierna_I" : "Pierna_D", raiz);
            pierna.localPosition = new Vector3(l == 0 ? -0.1f : 0.1f, 0.36f, 0f);
            Prim(PrimitiveType.Cube, "Jean", pierna, new Vector3(0f, -0.17f, 0f), new Vector3(0.16f, 0.34f, 0.18f), jJean);
            Prim(PrimitiveType.Cube, "Zapato", pierna, new Vector3(0f, -0.32f, 0.03f), new Vector3(0.17f, 0.1f, 0.26f), jZapato);
        }

        Transform cuerpo = Grupo("Cuerpo", raiz);
        cuerpo.localPosition = new Vector3(0f, 0.36f, 0f);
        Prim(PrimitiveType.Cube, "Chaqueta", cuerpo, new Vector3(0f, 0.19f, 0f), new Vector3(0.44f, 0.38f, 0.26f), jChaqueta);
        Prim(PrimitiveType.Cube, "Cuello", cuerpo, new Vector3(0f, 0.38f, 0f), new Vector3(0.36f, 0.06f, 0.3f), jChaquetaOsc);
        Prim(PrimitiveType.Cube, "Camisa", cuerpo, new Vector3(0f, 0.2f, 0.135f), new Vector3(0.14f, 0.3f, 0.02f), jCamisa);
        Prim(PrimitiveType.Cube, "Cinto", cuerpo, new Vector3(0f, 0.02f, 0f), new Vector3(0.46f, 0.05f, 0.28f), jCinto);
        Prim(PrimitiveType.Cube, "Reflectante", cuerpo, new Vector3(0f, 0.1f, 0.136f), new Vector3(0.45f, 0.035f, 0.01f), jReflect);
        Prim(PrimitiveType.Cube, "Mochila", cuerpo, new Vector3(0f, 0.2f, -0.2f), new Vector3(0.3f, 0.3f, 0.14f), jMochila);
        Prim(PrimitiveType.Cube, "Emblema", cuerpo, new Vector3(0f, 0.2f, -0.275f), new Vector3(0.12f, 0.12f, 0.012f), jEmblema);

        for (int l = 0; l < 2; l++)
        {
            Transform brazo = Grupo(l == 0 ? "Brazo_I" : "Brazo_D", cuerpo);
            brazo.localPosition = new Vector3(l == 0 ? -0.29f : 0.29f, 0.36f, 0f);
            Prim(PrimitiveType.Cube, "Manga", brazo, new Vector3(0f, -0.14f, 0f), new Vector3(0.12f, 0.3f, 0.14f), jChaqueta);
            Prim(PrimitiveType.Cube, "Brazalete", brazo, new Vector3(0f, -0.1f, 0f), new Vector3(0.125f, 0.03f, 0.145f), jReflect);
            Prim(PrimitiveType.Cube, "Mano", brazo, new Vector3(0f, -0.32f, 0f), new Vector3(0.11f, 0.09f, 0.12f), jPiel);
        }

        Transform cabeza = Grupo("Cabeza", cuerpo);
        cabeza.localPosition = new Vector3(0f, 0.4f, 0f);
        Prim(PrimitiveType.Cube, "Cara", cabeza, new Vector3(0f, 0.15f, 0f), new Vector3(0.32f, 0.3f, 0.3f), jPiel);
        Prim(PrimitiveType.Cube, "PeloTop", cabeza, new Vector3(0f, 0.31f, -0.01f), new Vector3(0.34f, 0.1f, 0.32f), jPelo);
        Prim(PrimitiveType.Cube, "PeloAtras", cabeza, new Vector3(0f, 0.18f, -0.145f), new Vector3(0.34f, 0.26f, 0.06f), jPelo);
        Prim(PrimitiveType.Cube, "PatillaI", cabeza, new Vector3(-0.165f, 0.2f, -0.04f), new Vector3(0.03f, 0.16f, 0.2f), jPelo);
        Prim(PrimitiveType.Cube, "PatillaD", cabeza, new Vector3(0.165f, 0.2f, -0.04f), new Vector3(0.03f, 0.16f, 0.2f), jPelo);
        Prim(PrimitiveType.Cube, "Flequillo", cabeza, new Vector3(0f, 0.27f, 0.15f), new Vector3(0.3f, 0.07f, 0.04f), jPelo);
        Prim(PrimitiveType.Cube, "OjoI", cabeza, new Vector3(-0.08f, 0.13f, 0.152f), new Vector3(0.055f, 0.07f, 0.02f), jOjo);
        Prim(PrimitiveType.Cube, "OjoD", cabeza, new Vector3(0.08f, 0.13f, 0.152f), new Vector3(0.055f, 0.07f, 0.02f), jOjo);
        // Casco amarillo que abraza la cabeza (cubre la frente), con faro
        Prim(PrimitiveType.Cube, "Casco", cabeza, new Vector3(0f, 0.29f, -0.01f), new Vector3(0.38f, 0.2f, 0.36f), jCasco);
        Prim(PrimitiveType.Cube, "Visera", cabeza, new Vector3(0f, 0.2f, 0.19f), new Vector3(0.3f, 0.03f, 0.08f), jCasco);
        Prim(PrimitiveType.Cube, "Faro", cabeza, new Vector3(0f, 0.31f, 0.18f), new Vector3(0.08f, 0.06f, 0.03f), mNeonCian);
        // Rasgos de la cara: ojos grandes, mejillas y sonrisa
        Prim(PrimitiveType.Cube, "MejillaI", cabeza, new Vector3(-0.1f, 0.07f, 0.153f), new Vector3(0.05f, 0.04f, 0.015f), mRojo);
        Prim(PrimitiveType.Cube, "MejillaD", cabeza, new Vector3(0.1f, 0.07f, 0.153f), new Vector3(0.05f, 0.04f, 0.015f), mRojo);
        Prim(PrimitiveType.Cube, "Boca", cabeza, new Vector3(0f, 0.05f, 0.155f), new Vector3(0.1f, 0.025f, 0.015f), jChaquetaOsc);
        Prim(PrimitiveType.Cube, "Nariz", cabeza, new Vector3(0f, 0.09f, 0.16f), new Vector3(0.05f, 0.05f, 0.04f), jPiel);

        Transform coleta = Grupo("Coleta", cabeza);
        coleta.localPosition = new Vector3(0f, 0.2f, -0.18f);
        Prim(PrimitiveType.Cube, "Mechon", coleta, new Vector3(0f, -0.08f, -0.04f), new Vector3(0.08f, 0.2f, 0.08f), jPelo);
        Prim(PrimitiveType.Cube, "Liga", coleta, new Vector3(0f, 0.0f, -0.02f), new Vector3(0.1f, 0.04f, 0.1f), jReflect);
    }

    static void ConstruirRata(Transform rata)
    {
        Transform raiz = Grupo("dec_RataVisual", rata);
        raiz.localPosition = new Vector3(0f, -0.5f, 0f);

        Prim(PrimitiveType.Cube, "Cuerpo", raiz, new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.36f, 0.8f), rCuerpo);
        Prim(PrimitiveType.Cube, "VetaToxica", raiz, new Vector3(0f, 0.49f, 0f), new Vector3(0.1f, 0.03f, 0.7f), rVeta);
        Prim(PrimitiveType.Cube, "Cabeza", raiz, new Vector3(0f, 0.34f, 0.5f), new Vector3(0.34f, 0.3f, 0.34f), rCuerpo);
        Prim(PrimitiveType.Cube, "Hocico", raiz, new Vector3(0f, 0.29f, 0.7f), new Vector3(0.16f, 0.14f, 0.16f), rRosa);
        Prim(PrimitiveType.Cube, "OrejaI", raiz, new Vector3(-0.14f, 0.56f, 0.45f), new Vector3(0.12f, 0.14f, 0.04f), rRosa);
        Prim(PrimitiveType.Cube, "OrejaD", raiz, new Vector3(0.14f, 0.56f, 0.45f), new Vector3(0.12f, 0.14f, 0.04f), rRosa);
        Prim(PrimitiveType.Cube, "OjoI", raiz, new Vector3(-0.1f, 0.4f, 0.67f), new Vector3(0.07f, 0.07f, 0.04f), mOjos);
        Prim(PrimitiveType.Cube, "OjoD", raiz, new Vector3(0.1f, 0.4f, 0.67f), new Vector3(0.07f, 0.07f, 0.04f), mOjos);
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0) ? -0.2f : 0.2f;
            float z = (i < 2) ? 0.25f : -0.25f;
            Prim(PrimitiveType.Cube, "Pata_" + i, raiz, new Vector3(x, 0.08f, z), new Vector3(0.1f, 0.16f, 0.1f), rCuerpo);
        }
        for (int i = 0; i < 4; i++)
            Prim(PrimitiveType.Cube, "Cola_" + i, raiz, new Vector3(0f, 0.16f + i * 0.02f, -0.5f - 0.13f * i), new Vector3(0.07f - i * 0.01f, 0.07f, 0.14f), rRosa);
        LuzPuntual("dec_LuzOjos", rata, new Vector3(0f, 0.2f, 0.9f), new Color(1f, 0.15f, 0.15f), 0.8f, 2.2f);
    }

    // ------------------------------------------------------------------ braseros e islotes del fondo
    static void Brasero(Transform padre, string nombre, Vector3 pos)
    {
        Transform g = Grupo(nombre, padre);
        g.localPosition = pos;
        Prim(PrimitiveType.Cube, "Pilar", g, new Vector3(0f, -0.9f, 0f), new Vector3(0.7f, 2.4f, 0.7f), mRoca);
        Prim(PrimitiveType.Cube, "Base", g, new Vector3(0f, 0.35f, 0f), new Vector3(0.8f, 0.14f, 0.8f), mMetalClaro);
        Prim(PrimitiveType.Cube, "Cuenco", g, new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 0.2f, 0.6f), mMetal);
        Prim(PrimitiveType.Cube, "Brasas", g, new Vector3(0f, 0.62f, 0f), new Vector3(0.5f, 0.06f, 0.5f), mBrasa);

        Transform llama = Grupo("Llama", g);
        llama.localPosition = new Vector3(0f, 0.66f, 0f);
        for (int i = 0; i < 8; i++)
        {
            float t = Random.Range(0.1f, 0.2f);
            Prim(PrimitiveType.Cube, "V" + i, llama,
                 new Vector3(Random.Range(-0.15f, 0.15f), 0.04f + (i / 8f) * 0.2f, Random.Range(-0.15f, 0.15f)),
                 Vector3.one * t, (i % 2 == 0) ? mFuego : mFuegoClaro);
        }
        llama.gameObject.AddComponent<LlamaVoxel>();

        Light l = LuzPuntual("Luz", g, new Vector3(0f, 1.1f, 0f), new Color(1f, 0.55f, 0.2f), 5f, 9f);
        ParpadeoLuz pl = l.gameObject.AddComponent<ParpadeoLuz>();
        pl.intensidadBase = 5f;
        pl.variacion = 1.2f;
        pl.velocidad = 5f;
    }

    static void ConstruirIslotesVoxel(Transform padre)
    {
        Vector3[] centros =
        {
            new Vector3(13f, -2f, 2f), new Vector3(9f, -1f, 14f), new Vector3(-6f, -2.5f, 17f),
            new Vector3(17f, -4f, -8f), new Vector3(-15f, -3f, 7f), new Vector3(-10f, -4f, -14f)
        };
        for (int i = 0; i < centros.Length; i++)
        {
            Transform g = Grupo("Islote_" + i, padre);
            g.localPosition = centros[i];

            for (int j = 0; j < 12; j++)
            {
                float tam = Random.Range(0.9f, 2.2f);
                Prim(PrimitiveType.Cube, "Bloque_" + j, g,
                     new Vector3(Random.Range(-2.5f, 2.5f), -Random.Range(0f, 2.4f), Random.Range(-2.5f, 2.5f)),
                     new Vector3(tam, tam * Random.Range(0.8f, 1.4f), tam), mRoca, new Vector3(0f, Random.Range(0f, 90f), 0f));
            }
            for (int j = 0; j < 10; j++)
            {
                float t = Random.Range(0.15f, 0.38f);
                Material m = (j % 3 == 0) ? mNaranjaVox : ((j % 3 == 1) ? mTeal : mRoca);
                Prim(PrimitiveType.Cube, "Escombro_" + j, g,
                     new Vector3(Random.Range(-2.6f, 2.6f), Random.Range(0.4f, 1.1f), Random.Range(-2.6f, 2.6f)),
                     new Vector3(t, t, t), m, new Vector3(0f, Random.Range(0f, 90f), 0f));
            }

            if (i % 2 == 0) Brasero(g, "Brasero", new Vector3(0f, 1.0f, 0f));
            else
            {
                Prim(PrimitiveType.Cube, "Metal_1", g, new Vector3(0f, 1.2f, 0f), Vector3.one * 1.1f, mPiedra);
                Prim(PrimitiveType.Cube, "Metal_2", g, new Vector3(0.15f, 2.3f, 0.05f), Vector3.one * 1.1f, mPiedra, new Vector3(0f, 12f, 0f));
                Prim(PrimitiveType.Cube, "Metal_3", g, new Vector3(-1.0f, 1.2f, 0.5f), Vector3.one * 1.1f, mPiedra);
            }
        }
    }

    // ------------------------------------------------------------------ cámara, ruta y voz
    static void ConectarSistemas(Transform sistema)
    {
        GameObject camGO = new GameObject("ControladorCamara");
        camGO.transform.SetParent(sistema, false);
        ControladorCamara cc = camGO.AddComponent<ControladorCamara>();
        GameObject iso = Buscar("CamaraIsometrica");
        GameObject ter = Buscar("CamaraTerceraPersona");
        if (iso != null) cc.camaraJuego = iso.GetComponent<Unity.Cinemachine.CinemachineCamera>();
        if (ter != null) cc.camaraDialogo = ter.GetComponent<Unity.Cinemachine.CinemachineCamera>();
        GameObject jugador = Buscar("Player");
        if (jugador != null) cc.jugador = jugador.transform;

        GameObject ayuda = new GameObject("AyudaRuta");
        ayuda.transform.SetParent(sistema, false);
        ayuda.AddComponent<AyudaRuta>();

        TabletaInteractuable tableta = Object.FindFirstObjectByType<TabletaInteractuable>();
        if (tableta != null && tableta.GetComponent<VozHolografica>() == null)
            tableta.gameObject.AddComponent<VozHolografica>();
    }

    // ------------------------------------------------------------------ partículas
    static void ConstruirParticulas(Transform efectos)
    {
        // Polvo flotando sobre el diorama
        GameObject polvo = new GameObject("Polvo_Ambiente");
        polvo.transform.SetParent(efectos, false);
        polvo.transform.localPosition = new Vector3(0f, 2.5f, (Z_MIN + Z_MAX) * 0.5f);
        ParticleSystem psPolvo = polvo.AddComponent<ParticleSystem>();
        ConfigurarParticulas(psPolvo, pPolvo, 6f, 10f, 0.05f, 0.12f, 0.08f, 14f, new Color(0.7f, 0.85f, 1f, 0.5f), 400);
        ParticleSystem.ShapeModule sp = psPolvo.shape;
        sp.shapeType = ParticleSystemShapeType.Box;
        sp.scale = new Vector3(11f, 5f, Z_MAX - Z_MIN + 1f);

        // Burbujas de ácido en la trampa
        Vector3 posAcido = new Vector3(2f, 0.1f, -2f);
        GameObject acido = Burbujas(efectos, "Burbujas_Acido", posAcido, 0.45f);
        // Burbujas del charco decorativo
        Burbujas(efectos, "Burbujas_Charco_Pared", new Vector3(4.2f, 0.1f, 9.0f), 0.7f);

        // Vapor de la alcantarilla
        GameObject vapor = new GameObject("Vapor_Alcantarilla");
        vapor.transform.SetParent(efectos, false);
        vapor.transform.localPosition = new Vector3(-3.5f, 0.05f, -4.5f);
        vapor.transform.localEulerAngles = new Vector3(-90f, 0f, 0f);
        ParticleSystem psVapor = vapor.AddComponent<ParticleSystem>();
        ConfigurarParticulas(psVapor, pVapor, 3f, 5f, 0.5f, 1.1f, 0.5f, 6f, new Color(0.8f, 0.85f, 0.9f, 0.18f), 120);
        ParticleSystem.ShapeModule sv = psVapor.shape;
        sv.shapeType = ParticleSystemShapeType.Cone;
        sv.angle = 10f;
        sv.radius = 0.3f;
        ParticleSystem.SizeOverLifetimeModule sz = psVapor.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 1.6f)));

        // Chispas junto a la tableta
        GameObject chispas = new GameObject("Chispas_Tableta");
        chispas.transform.SetParent(efectos, false);
        chispas.transform.localPosition = new Vector3(0f, 0.6f, -6f);
        chispas.transform.localEulerAngles = new Vector3(-90f, 0f, 0f);
        ParticleSystem psCh = chispas.AddComponent<ParticleSystem>();
        ConfigurarParticulas(psCh, pPolvo, 1.5f, 2.5f, 0.04f, 0.09f, 0.5f, 10f, new Color(0.4f, 0.95f, 1f, 0.9f), 80);
        ParticleSystem.ShapeModule sc = psCh.shape;
        sc.shapeType = ParticleSystemShapeType.Cone;
        sc.angle = 18f;
        sc.radius = 0.5f;
    }

    static GameObject Burbujas(Transform padre, string nombre, Vector3 pos, float radio)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = new Vector3(-90f, 0f, 0f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ConfigurarParticulas(ps, pAcido, 1.2f, 2.2f, 0.08f, 0.2f, 0.35f, 9f, new Color(0.4f, 1f, 0.3f, 0.85f), 100);
        ParticleSystem.ShapeModule sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 8f;
        sh.radius = radio;
        return go;
    }

    static void ConfigurarParticulas(ParticleSystem ps, Material mat, float vidaMin, float vidaMax, float tamMin, float tamMax,
                                     float velocidad, float tasa, Color color, int maximo)
    {
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(vidaMin, vidaMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(velocidad * 0.5f, velocidad);
        main.startSize = new ParticleSystem.MinMaxCurve(tamMin, tamMax);
        main.startColor = color;
        main.maxParticles = maximo;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0f;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = tasa;

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        ParticleSystemRenderer rend = ps.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = mat;
        rend.renderMode = ParticleSystemRenderMode.Billboard;
    }

    // ------------------------------------------------------------------ conexión con la tableta de Leydi
    static void ConectarTableta(GameObject ui)
    {
        TabletaInteractuable tableta = Object.FindFirstObjectByType<TabletaInteractuable>();
        if (tableta == null) return;

        tableta.gestorDialogo = ConstructorUI.ObtenerDialogo(ui);
        EditorUtility.SetDirty(tableta);

        if (tableta.canvasFlotante == null) return;
        GameObject cf = tableta.canvasFlotante;

        RectTransform rt = cf.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(560f, 130f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 230f);

        TextMeshProUGUI texto = cf.GetComponentInChildren<TextMeshProUGUI>(true);
        Sprite sPanel = GeneradorRecursos.CargarSprite("UI_Panel");
        Sprite sBorde = GeneradorRecursos.CargarSprite("UI_Borde");

        GameObject fondoGO = new GameObject("dec_Fondo", typeof(RectTransform));
        fondoGO.transform.SetParent(cf.transform, false);
        fondoGO.transform.SetAsFirstSibling();
        RectTransform frt = fondoGO.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
        UnityEngine.UI.Image fi = fondoGO.AddComponent<UnityEngine.UI.Image>();
        fi.sprite = sPanel; fi.type = UnityEngine.UI.Image.Type.Sliced; fi.color = new Color(0.03f, 0.06f, 0.1f, 0.92f);

        GameObject bordeGO = new GameObject("dec_Borde", typeof(RectTransform));
        bordeGO.transform.SetParent(cf.transform, false);
        bordeGO.transform.SetSiblingIndex(1);
        RectTransform brt = bordeGO.GetComponent<RectTransform>();
        brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
        UnityEngine.UI.Image bi = bordeGO.AddComponent<UnityEngine.UI.Image>();
        bi.sprite = sBorde; bi.type = UnityEngine.UI.Image.Type.Sliced; bi.color = new Color(0.25f, 0.9f, 1f, 0.95f);

        if (texto != null)
        {
            RectTransform trt = texto.rectTransform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            trt.localScale = Vector3.one;
            texto.text = "[E]  HABLAR CON LEYDI";
            texto.fontSize = 44f;
            texto.fontStyle = FontStyles.Bold;
            texto.alignment = TextAlignmentOptions.Center;
            texto.color = Color.white;
            texto.textWrappingMode = TextWrappingModes.NoWrap;
        }

        if (cf.GetComponent<IndicadorInteraccion>() == null) cf.AddComponent<IndicadorInteraccion>();
        EditorUtility.SetDirty(cf);
    }
}

// Ejecuta el constructor una única vez, la primera vez que se abre el proyecto con estos scripts.
[InitializeOnLoad]
public static class ConstructorAuto
{
    static ConstructorAuto()
    {
        EditorApplication.delayCall += Revisar;
    }

    static void Revisar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += Revisar;
            return;
        }

        string ruta = Path.Combine(Directory.GetParent(Application.dataPath).FullName, ConstructorEscena.RutaEscena);
        if (!File.Exists(ruta)) return;
        if (File.ReadAllText(ruta).Contains(ConstructorEscena.MarcaVersion)) return;
        if (SceneManager.GetActiveScene().isDirty) return;

        // Una sola vez por sesión del editor, para no entrar en bucle si algo falla
        if (SessionState.GetBool("SortSolve_v3_intentado", false)) return;
        SessionState.SetBool("SortSolve_v3_intentado", true);

        ConstructorEscena.Construir(true);
    }
}
