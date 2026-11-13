using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;

// Convierte los objetos de la escena en prefabs reutilizables (carpeta Assets/_Project/Prefabs).
// Los objetos de la escena pasan a ser instancias de cada prefab y conservan su posición,
// sus materiales y sus referencias. Se ejecuta solo la primera vez, y también desde el menú
// Sort & Solve > Crear prefabs.
public static class ConstructorPrefabs
{
    const string RutaEscena = "Assets/_Project/Scenes/SampleScene.unity";
    const string Raiz = "Assets/_Project/Prefabs";
    const string PrefabMarca = "Assets/_Project/Prefabs/Core/Player.prefab";

    static readonly List<string> creados = new List<string>();
    static readonly List<string> avisos = new List<string>();

    [MenuItem("Sort & Solve/Crear prefabs")]
    public static void Menu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Ejecutar();
    }

    public static bool YaCreados()
    {
        string completa = Path.Combine(Directory.GetParent(Application.dataPath).FullName, PrefabMarca);
        return File.Exists(completa);
    }

    // ------------------------------------------------------------------ flujo principal
    public static void Ejecutar()
    {
        creados.Clear();
        avisos.Clear();

        var escena = EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Single);

        try
        {
            Progreso("Preparando", 0.02f);
            PrepararAgrupaciones();

            // --- Core ---
            Progreso("Core", 0.10f);
            Convertir(Uno("^Player$"), "Core", "Player");
            Convertir(Uno("^GameManager$"), "Core", "GameManager");
            Convertir(Uno("^ControladorCamara$"), "Core", "ControladorCamara");
            Convertir(Uno("^AyudaRuta$"), "Core", "AyudaRuta");
            Convertir(Uno("^UI_Principal$"), "Core", "UI_Principal");
            Convertir(Uno("^GestorDeCamaras$"), "Core", "Camaras");
            Convertir(Uno("^Main Camera$"), "Core", "CamaraPrincipal");
            Convertir(Uno("^EventSystem$"), "Core", "EventSystem");
            Convertir(Uno("^Luz_Luna$"), "Core", "LuzLuna");
            Convertir(Uno("^Volumen_Estilo$"), "Core", "VolumenEstilo");
            Convertir(Uno("^Volumen_Desenfoque_Dialogo$"), "Core", "VolumenDesenfoque");

            // --- Interactables ---
            Progreso("Interactables", 0.25f);
            Convertir(Uno("^PuertaLogica$"), "Interactables", "PuertaLogica");
            Convertir(Uno("^TabletaBase$"), "Interactables", "TabletaLeydi");
            Familia("Interactables", "PlacaPresion", "^PlacaPresion(_\\d+)?$", "PlacaPresion",
                    new[] { "dec_Halo_Placa" }, 0.6f);
            Familia("Interactables", "CajaBasura", "^CajaBasura(_\\d+)?$", "CajaBasura", null, 0f);
            Familia("Interactables", "Piedra", "^Piedra(_\\d+)?$", "Piedra", null, 0f);
            FamiliaTacho();

            // --- Hazards ---
            Progreso("Hazards", 0.45f);
            Familia("Hazards", "TrampaAcido", "^Acido(_\\d+)?$", "Acido", null, 0f);
            Familia("Hazards", "Bache", "^Bache(_\\d+)?$", "Bache", new[] { "dec_Aro_Bache" }, 0.6f);
            Convertir(Uno("^RataPatrulla$"), "Hazards", "RataPatrulla");

            // --- Environment ---
            Progreso("Environment", 0.55f);
            Familia("Environment", "Muro", "^(Muro|Muro_Divisor_\\d+)$", "Muro", null, 0f);
            Familia("Environment", "Farola", "^Farola_", null, null, 0f);
            Familia("Environment", "Brasero", "^Brasero(_\\d+)?$", null, null, 0f);
            Familia("Environment", "ContenedorDecorativo", "^Contenedor_Decorativo_\\d+$", null, null, 0f);
            Familia("Environment", "CajaDecorativa", "^Caja_[A-Z]$", null, null, 0f);
            Familia("Environment", "Barril", "^Barril_\\d+$", null, null, 0f);
            Familia("Environment", "Valla", "^Valla_\\d+$", null, null, 0f);
            Familia("Environment", "Arbusto", "^Arbusto_\\d+$", null, null, 0f);
            Familia("Environment", "BolsaBasura", "^Bolsa_\\d+$", null, null, 0f);
            Familia("Environment", "Burbujas", "^Burbujas_", null, null, 0f);
            Convertir(Uno("^Polvo_Ambiente$"), "Environment", "PolvoAmbiente");
            Convertir(Uno("^Vapor_Alcantarilla$"), "Environment", "VaporAlcantarilla");
            Convertir(Uno("^Chispas_Tableta$"), "Environment", "ChispasTableta");
            Convertir(Uno("^Suelo$"), "Environment", "Suelo");
            Progreso("Baldosas y ladrillos", 0.75f);
            Familia("Environment", "Baldosa", "^Baldosa_-?\\d+_-?\\d+$", null, null, 0f);
            Familia("Environment", "BloqueLadrillo", "^Ladrillo_[EN]_-?\\d+_\\d+$", null, null, 0f);

            Progreso("Guardando", 0.95f);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            AssetDatabase.Refresh();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        Debug.Log("[Prefabs] Creados " + creados.Count + ": " + string.Join(", ", creados));
        foreach (string a in avisos) Debug.LogWarning("[Prefabs] " + a);
    }

    static void Progreso(string texto, float valor)
    {
        EditorUtility.DisplayProgressBar("Creando prefabs", texto, valor);
    }

    // ------------------------------------------------------------------ búsqueda
    static List<GameObject> Buscar(string patron)
    {
        Regex re = new Regex(patron);
        List<GameObject> res = new List<GameObject>();
        Transform[] todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform t in todos)
        {
            GameObject g = t.gameObject;
            if (!g.scene.IsValid() || EditorUtility.IsPersistent(g)) continue;
            if (!re.IsMatch(g.name)) continue;
            if (PrefabUtility.IsPartOfAnyPrefab(g)) continue;
            res.Add(g);
        }
        res.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return res;
    }

    static GameObject Uno(string patron)
    {
        List<GameObject> l = Buscar(patron);
        if (l.Count == 0) { avisos.Add("No se encontró: " + patron); return null; }
        return l[0];
    }

    // ------------------------------------------------------------------ agrupaciones previas
    static void PrepararAgrupaciones()
    {
        // La rata y su ruta de patrulla forman un solo prefab
        GameObject rata = Uno("^Rata$");
        GameObject ruta = Uno("^RutaRata$");
        if (rata != null && ruta != null && GameObject.Find("RataPatrulla") == null)
        {
            GameObject grupo = new GameObject("RataPatrulla");
            grupo.transform.SetParent(rata.transform.parent, false);
            grupo.transform.localPosition = Vector3.zero;
            grupo.transform.localRotation = Quaternion.identity;
            grupo.transform.localScale = Vector3.one;
            rata.transform.SetParent(grupo.transform, true);
            ruta.transform.SetParent(grupo.transform, true);
        }
    }

    // Adopta como hijos los objetos "dec_" sueltos que quedaron junto a su dueño
    static void Adoptar(GameObject duenio, string[] nombres, float radio)
    {
        if (duenio == null || nombres == null) return;
        Transform padre = duenio.transform.parent;
        if (padre == null) return;
        Vector2 pos = new Vector2(duenio.transform.position.x, duenio.transform.position.z);

        List<Transform> candidatos = new List<Transform>();
        for (int i = 0; i < padre.childCount; i++) candidatos.Add(padre.GetChild(i));

        foreach (Transform t in candidatos)
        {
            if (t == duenio.transform) continue;
            if (System.Array.IndexOf(nombres, t.name) < 0) continue;
            Vector2 p = new Vector2(t.position.x, t.position.z);
            if (Vector2.Distance(p, pos) > radio) continue;
            t.SetParent(duenio.transform, true);
        }
    }

    // ------------------------------------------------------------------ crear prefab
    static void AsegurarCarpeta(string carpeta)
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs"))
            AssetDatabase.CreateFolder("Assets/_Project", "Prefabs");
        if (!AssetDatabase.IsValidFolder(Raiz + "/" + carpeta))
            AssetDatabase.CreateFolder(Raiz, carpeta);
    }

    // Convierte el objeto en prefab (queda como instancia conectada) y devuelve el asset
    static GameObject Convertir(GameObject go, string carpeta, string nombre)
    {
        if (go == null) return null;
        if (PrefabUtility.IsPartOfAnyPrefab(go))
        {
            avisos.Add(go.name + " ya era un prefab.");
            return null;
        }

        AsegurarCarpeta(carpeta);
        string ruta = Raiz + "/" + carpeta + "/" + nombre + ".prefab";
        string nombreOriginal = go.name;

        List<RefExterna> refs = CapturarRefsExternas(go);
        GameObject asset = PrefabUtility.SaveAsPrefabAssetAndConnect(go, ruta, InteractionMode.AutomatedAction);
        if (asset == null)
        {
            avisos.Add("No se pudo crear el prefab de " + nombreOriginal);
            return null;
        }

        go.name = nombreOriginal;
        RestaurarRefs(refs);
        creados.Add(carpeta + "/" + nombre);
        return asset;
    }

    // Convierte el primero en prefab y cambia los demás por instancias de ese prefab
    static void Familia(string carpeta, string nombrePrefab, string patron, string fuente, string[] adoptar, float radio)
    {
        List<GameObject> lista = Buscar(patron);
        if (lista.Count == 0) { avisos.Add("Sin objetos para " + nombrePrefab); return; }

        GameObject origen = lista[0];
        if (fuente != null)
        {
            GameObject f = lista.Find(g => g.name == fuente);
            if (f != null) origen = f;
        }

        if (adoptar != null)
            foreach (GameObject g in lista) Adoptar(g, adoptar, radio);

        GameObject asset = Convertir(origen, carpeta, nombrePrefab);
        if (asset == null) return;

        foreach (GameObject g in lista)
        {
            if (g == origen) continue;
            Reemplazar(g, asset);
        }
    }

    // ------------------------------------------------------------------ reemplazo por instancias
    static GameObject Reemplazar(GameObject orig, GameObject prefab)
    {
        Transform padre = orig.transform.parent;
        int indice = orig.transform.GetSiblingIndex();
        string nombre = orig.name;

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, orig.scene);
        inst.transform.SetParent(padre, false);
        inst.name = nombre;

        if (MismaEstructura(orig.transform, inst.transform)) CopiarNodo(orig.transform, inst.transform);
        else
        {
            avisos.Add(nombre + ": estructura distinta, solo se copió la posición.");
            CopiarTransform(orig.transform, inst.transform);
            inst.tag = orig.tag;
            inst.layer = orig.layer;
        }

        Object.DestroyImmediate(orig);
        inst.transform.SetSiblingIndex(indice);
        return inst;
    }

    static bool MismaEstructura(Transform a, Transform b)
    {
        if (a.childCount != b.childCount) return false;
        for (int i = 0; i < a.childCount; i++)
        {
            Transform ca = a.GetChild(i);
            Transform cb = b.GetChild(i);
            if (ca.name != cb.name) return false;
            if (!MismaEstructura(ca, cb)) return false;
        }
        return true;
    }

    static void CopiarTransform(Transform a, Transform b)
    {
        b.localPosition = a.localPosition;
        b.localRotation = a.localRotation;
        b.localScale = a.localScale;
        PrefabUtility.RecordPrefabInstancePropertyModifications(b);
    }

    // Copia posición, materiales y valores de componentes de un objeto a su instancia
    static void CopiarNodo(Transform a, Transform b)
    {
        CopiarTransform(a, b);

        RectTransform ra = a as RectTransform;
        RectTransform rb = b as RectTransform;
        if (ra != null && rb != null)
        {
            rb.sizeDelta = ra.sizeDelta;
            rb.pivot = ra.pivot;
            PrefabUtility.RecordPrefabInstancePropertyModifications(rb);
        }

        GameObject ga = a.gameObject;
        GameObject gb = b.gameObject;
        if (gb.layer != ga.layer) gb.layer = ga.layer;
        if (!gb.CompareTag(ga.tag)) gb.tag = ga.tag;
        if (gb.activeSelf != ga.activeSelf) gb.SetActive(ga.activeSelf);
        PrefabUtility.RecordPrefabInstancePropertyModifications(gb);

        Component[] ca = ga.GetComponents<Component>();
        Component[] cb = gb.GetComponents<Component>();
        bool esTexto = gb.GetComponent<TMP_Text>() != null;
        if (ca.Length == cb.Length)
        {
            for (int i = 0; i < ca.Length; i++)
            {
                if (ca[i] == null || cb[i] == null) continue;
                if (ca[i] is Transform) continue;
                if (ca[i].GetType() != cb[i].GetType()) continue;

                // Los textos 3D de TextMeshPro guardan referencias internas a su propio
                // renderer y malla, así que se copian por valor y no con CopySerialized.
                if (ca[i] is TMP_Text)
                {
                    CopiarTexto((TMP_Text)ca[i], (TMP_Text)cb[i]);
                    continue;
                }
                if (esTexto && (ca[i] is MeshFilter || ca[i] is MeshRenderer || ca[i] is CanvasRenderer)) continue;

                EditorUtility.CopySerialized(ca[i], cb[i]);
                PrefabUtility.RecordPrefabInstancePropertyModifications(cb[i]);
            }
        }

        for (int i = 0; i < a.childCount; i++) CopiarNodo(a.GetChild(i), b.GetChild(i));
    }

    static void CopiarTexto(TMP_Text a, TMP_Text b)
    {
        b.text = a.text;
        b.color = a.color;
        b.fontSize = a.fontSize;
        b.fontStyle = a.fontStyle;
        b.alignment = a.alignment;
        b.enableAutoSizing = a.enableAutoSizing;
        PrefabUtility.RecordPrefabInstancePropertyModifications(b);
    }

    // ------------------------------------------------------------------ tachos de reciclaje
    static readonly string[] decorTacho =
    {
        "dec_TachoTapa", "dec_TachoZona", "dec_Rueda_1", "dec_Rueda_2",
        "dec_Emblema", "dec_TachoRotulo", "dec_LuzTacho"
    };

    static void FamiliaTacho()
    {
        List<GameObject> lista = Buscar("^Tacho(Azul|Negro|Rojo)$");
        if (lista.Count == 0) { avisos.Add("No hay tachos."); return; }

        GameObject origen = lista.Find(g => g.name == "TachoAzul");
        if (origen == null) origen = lista[0];

        Adoptar(origen, decorTacho, 1.2f);
        GameObject asset = Convertir(origen, "Interactables", "Tacho");
        if (asset == null) return;

        foreach (GameObject g in lista)
        {
            if (g == origen) continue;
            ReemplazarTacho(g, asset);
        }
    }

    static void ReemplazarTacho(GameObject orig, GameObject prefab)
    {
        Transform padre = orig.transform.parent;
        int indice = orig.transform.GetSiblingIndex();
        string nombre = orig.name;

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, orig.scene);
        inst.transform.SetParent(padre, false);
        inst.name = nombre;
        CopiarTransform(orig.transform, inst.transform);
        inst.tag = orig.tag;
        inst.layer = orig.layer;

        CopiarComponente<MeshRenderer>(orig, inst);
        CopiarComponente<BoxCollider>(orig, inst);
        CopiarComponente<ContenedorReciclaje3D>(orig, inst);

        ContenedorReciclaje3D cont = inst.GetComponent<ContenedorReciclaje3D>();
        string tagAceptado = cont != null ? cont.tagResiduoAceptado : "ResiduoPapel";
        AjustarDecorTacho(inst, tagAceptado);

        Object.DestroyImmediate(orig);
        inst.transform.SetSiblingIndex(indice);
    }

    static void CopiarComponente<T>(GameObject origen, GameObject destino) where T : Component
    {
        T a = origen.GetComponent<T>();
        T b = destino.GetComponent<T>();
        if (a == null || b == null) return;
        EditorUtility.CopySerialized(a, b);
        PrefabUtility.RecordPrefabInstancePropertyModifications(b);
    }

    static void AjustarDecorTacho(GameObject inst, string tag)
    {
        string texto = "PAPEL";
        Color luz = new Color(0.3f, 0.55f, 1f);
        string matZona = "Neon_Cian";
        if (tag == "ResiduoGeneral") { texto = "GENERAL"; luz = new Color(0.7f, 0.7f, 0.8f); matZona = "Metal_Claro"; }
        else if (tag == "ResiduoPeligroso") { texto = "PELIGROSO"; luz = new Color(1f, 0.25f, 0.25f); matZona = "Ojos_Rojos"; }

        Transform rotulo = inst.transform.Find("dec_TachoRotulo");
        if (rotulo != null)
        {
            TextMeshPro tmp = rotulo.GetComponent<TextMeshPro>();
            if (tmp != null)
            {
                tmp.text = texto;
                PrefabUtility.RecordPrefabInstancePropertyModifications(tmp);
            }
        }

        Transform luzT = inst.transform.Find("dec_LuzTacho");
        if (luzT != null)
        {
            Light l = luzT.GetComponent<Light>();
            if (l != null)
            {
                l.color = luz;
                PrefabUtility.RecordPrefabInstancePropertyModifications(l);
            }
        }

        Transform zona = inst.transform.Find("dec_TachoZona");
        if (zona != null)
        {
            Renderer r = zona.GetComponent<Renderer>();
            Material m = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Diorama/" + matZona + ".mat");
            if (r != null && m != null)
            {
                r.sharedMaterial = m;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
        }
    }

    // ------------------------------------------------------------------ referencias hacia fuera del prefab
    class RefExterna
    {
        public Component comp;
        public string ruta;
        public Object valor;
    }

    static Transform TransformDe(Object o)
    {
        GameObject g = o as GameObject;
        if (g != null) return g.transform;
        Component c = o as Component;
        if (c != null) return c.transform;
        return null;
    }

    // Guarda las referencias a objetos de la escena que quedan fuera del prefab
    // (por ejemplo, la tableta apunta a la interfaz y a las cámaras)
    static List<RefExterna> CapturarRefsExternas(GameObject raiz)
    {
        List<RefExterna> lista = new List<RefExterna>();
        Component[] comps = raiz.GetComponentsInChildren<Component>(true);
        foreach (Component c in comps)
        {
            if (c == null || c is Transform) continue;
            SerializedObject so = new SerializedObject(c);
            SerializedProperty it = so.GetIterator();
            while (it.NextVisible(true))
            {
                if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                Object v = it.objectReferenceValue;
                if (v == null || EditorUtility.IsPersistent(v)) continue;
                Transform t = TransformDe(v);
                if (t == null) continue;
                if (t.IsChildOf(raiz.transform)) continue;
                lista.Add(new RefExterna { comp = c, ruta = it.propertyPath, valor = v });
            }
        }
        return lista;
    }

    static void RestaurarRefs(List<RefExterna> refs)
    {
        foreach (RefExterna r in refs)
        {
            if (r.comp == null || r.valor == null) continue;
            SerializedObject so = new SerializedObject(r.comp);
            SerializedProperty p = so.FindProperty(r.ruta);
            if (p == null) continue;
            if (p.objectReferenceValue == r.valor) continue;
            p.objectReferenceValue = r.valor;
            so.ApplyModifiedProperties();
        }
    }
}

// Ejecuta la creación de prefabs una única vez al abrir el proyecto.
[InitializeOnLoad]
public static class ConstructorPrefabsAuto
{
    static ConstructorPrefabsAuto()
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
        if (ConstructorPrefabs.YaCreados()) return;
        if (SessionState.GetBool("PrefabsAutoIntentado", false)) return;
        SessionState.SetBool("PrefabsAutoIntentado", true);
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) return;
        ConstructorPrefabs.Ejecutar();
    }
}
