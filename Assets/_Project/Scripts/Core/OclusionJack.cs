using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Si una caja o piedra queda entre la cámara y Jack, se vuelve semitransparente
// para que su cara y sus brazos siempre se vean. Se crea sola en la escena.
public class OclusionJack : MonoBehaviour
{
    [Range(0.1f, 0.9f)] public float opacidad = 0.28f;
    public float radio = 0.32f;
    public float alturaCabeza = 0.45f;

    private Transform jugador;
    private Camera cam;
    private int mascara;
    private readonly Dictionary<Material, Material> fantasmas = new Dictionary<Material, Material>();
    private readonly Dictionary<Renderer, Material[]> originales = new Dictionary<Renderer, Material[]>();
    private readonly HashSet<Renderer> actuales = new HashSet<Renderer>();
    private readonly List<Renderer> aRestaurar = new List<Renderer>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCrear()
    {
        if (FindFirstObjectByType<PlayerMovement3D>() == null) return;
        if (FindFirstObjectByType<OclusionJack>() != null) return;
        new GameObject("OclusionJack").AddComponent<OclusionJack>();
    }

    void Start()
    {
        PlayerMovement3D p = FindFirstObjectByType<PlayerMovement3D>();
        if (p != null) jugador = p.transform;
        int capa = LayerMask.NameToLayer("Basura");
        mascara = capa >= 0 ? (1 << capa) : 0;
    }

    void LateUpdate()
    {
        if (jugador == null || mascara == 0) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        actuales.Clear();

        Vector3 cabeza = jugador.position + Vector3.up * alturaCabeza;
        Vector3 origen = cam.transform.position;
        Vector3 dir = cabeza - origen;
        float dist = dir.magnitude;
        if (dist > 0.5f)
        {
            RaycastHit[] golpes = Physics.SphereCastAll(origen, radio, dir / dist, dist - 0.15f, mascara, QueryTriggerInteraction.Collide);
            for (int i = 0; i < golpes.Length; i++)
            {
                Renderer[] rs = golpes[i].collider.GetComponentsInChildren<Renderer>();
                for (int k = 0; k < rs.Length; k++)
                    if (rs[k] is MeshRenderer) actuales.Add(rs[k]);
            }
        }

        // Volver opacos los que ya no estorban
        aRestaurar.Clear();
        foreach (KeyValuePair<Renderer, Material[]> par in originales)
            if (par.Key == null || !actuales.Contains(par.Key)) aRestaurar.Add(par.Key);
        for (int i = 0; i < aRestaurar.Count; i++)
        {
            Renderer r = aRestaurar[i];
            if (r != null) r.sharedMaterials = originales[r];
            originales.Remove(r);
        }

        // Volver fantasma los que tapan a Jack
        foreach (Renderer r in actuales)
        {
            if (r == null || originales.ContainsKey(r)) continue;
            Material[] orig = r.sharedMaterials;
            originales[r] = orig;
            Material[] g = new Material[orig.Length];
            for (int i = 0; i < orig.Length; i++) g[i] = Fantasma(orig[i]);
            r.sharedMaterials = g;
        }
    }

    private Material Fantasma(Material orig)
    {
        if (orig == null) return null;
        Material g;
        if (fantasmas.TryGetValue(orig, out g)) return g;

        g = new Material(orig);
        g.name = orig.name + "_transparente";
        if (g.HasProperty("_Surface")) g.SetFloat("_Surface", 1f);
        if (g.HasProperty("_Blend")) g.SetFloat("_Blend", 0f);
        g.SetOverrideTag("RenderType", "Transparent");
        g.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        g.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        g.SetInt("_ZWrite", 0);
        g.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        g.renderQueue = (int)RenderQueue.Transparent;
        if (g.HasProperty("_BaseColor"))
        {
            Color c = g.GetColor("_BaseColor");
            c.a = opacidad;
            g.SetColor("_BaseColor", c);
        }
        fantasmas[orig] = g;
        return g;
    }

    void OnDisable()
    {
        foreach (KeyValuePair<Renderer, Material[]> par in originales)
            if (par.Key != null) par.Key.sharedMaterials = par.Value;
        originales.Clear();
    }
}
