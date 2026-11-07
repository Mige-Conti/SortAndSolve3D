using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;

// Cámara cinematográfica que SIGUE A JACK EN TODO MOMENTO (desde el primer segundo).
//  - Perspectiva con poco FOV: look "diorama" con profundidad de campo tipo tilt-shift.
//  - Adelanta un poco la mirada hacia donde camina Jack.
//  - Zoom con la rueda del raton, golpes de cámara al chocar / recibir daño.
//  - Plano cerrado de la tableta durante el diálogo con Leydi y plano de victoria.
public class ControladorCamara : MonoBehaviour
{
    public static ControladorCamara Instancia { get; private set; }

    [Header("Cámaras (se buscan solas si están vacías)")]
    public CinemachineCamera camaraJuego;
    public CinemachineCamera camaraDialogo;
    public Transform jugador;

    [Header("Cámara de juego")]
    public float fov = 30f;
    public Vector3 desplazamiento = new Vector3(-4.8f, 14f, -4.8f);
    public float anticipacion = 0.7f;
    public float suavizadoFoco = 0.22f;
    public float amortiguacion = 0.15f;
    public Vector2 limitesZoom = new Vector2(0.6f, 1.4f);

    [Header("Plano de la tableta (diálogo)")]
    public float fovDialogo = 34f;
    public Vector3 desplazamientoDialogo = new Vector3(-2.2f, 2.0f, -3.3f);

    [Header("Profundidad de campo")]
    public bool desenfoqueAutomatico = true;
    public float inicioDesenfoque = 6.5f;
    public float finDesenfoque = 22f;

    private Transform foco;
    private Vector3 velocidadFoco;
    private CinemachineFollow seguir;
    private CinemachineFollow seguirDialogo;
    private DepthOfField dof;
    private Transform camTransform;
    private PlayerMovement3D mov;
    private Vector3 mirando = Vector3.forward;
    private float zoom = 1f, zoomObjetivo = 1f;
    private float energia;
    private float fovExtra;
    private bool victoria;
    private bool enDialogo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCrear()
    {
        if (FindFirstObjectByType<PlayerMovement3D>() == null) return;
        if (FindFirstObjectByType<ControladorCamara>() != null) return;
        new GameObject("ControladorCamara").AddComponent<ControladorCamara>();
    }

    void Awake()
    {
        Instancia = this;
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
        if (GameManager.Instance != null) GameManager.Instance.OnFinDeNivel -= AlTerminar;
    }

    void Start()
    {
        BuscarReferencias();
        Configurar();

        if (GameManager.Instance != null) GameManager.Instance.OnFinDeNivel += AlTerminar;
    }

    private void BuscarReferencias()
    {
        if (jugador == null)
        {
            mov = FindFirstObjectByType<PlayerMovement3D>();
            if (mov != null) jugador = mov.transform;
        }
        else mov = jugador.GetComponent<PlayerMovement3D>();

        if (camaraJuego == null || camaraDialogo == null)
        {
            CinemachineCamera[] todas = FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None);
            foreach (CinemachineCamera c in todas)
            {
                string n = c.gameObject.name;
                if (camaraJuego == null && n.Contains("Isom")) camaraJuego = c;
                else if (camaraDialogo == null && n.Contains("Tercera")) camaraDialogo = c;
            }
            if (camaraJuego == null && todas.Length > 0) camaraJuego = todas[0];
        }

        if (Camera.main != null) camTransform = Camera.main.transform;

        Volume[] volumenes = FindObjectsByType<Volume>(FindObjectsSortMode.None);
        foreach (Volume v in volumenes)
        {
            if (!v.gameObject.name.Contains("Estilo")) continue;
            VolumeProfile p = v.profile;
            if (p != null) p.TryGet(out dof);
            break;
        }
    }

    private void Configurar()
    {
        if (jugador == null || camaraJuego == null) return;

        // Foco suave que persigue a Jack (la cámara mira a este foco)
        GameObject f = new GameObject("FocoCamara");
        f.transform.position = jugador.position;
        foco = f.transform;

        // Mismo mundo para todas las cámaras de Cinemachine
        CinemachineBrain brain = null;
        if (Camera.main != null) brain = Camera.main.GetComponent<CinemachineBrain>();
        if (brain != null)
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.1f);

        // --- cámara de juego
        camaraJuego.Follow = foco;
        camaraJuego.LookAt = foco;
        camaraJuego.Priority = 11;

        seguir = camaraJuego.GetComponent<CinemachineFollow>();
        if (seguir == null) seguir = camaraJuego.gameObject.AddComponent<CinemachineFollow>();
        var ajustes = seguir.TrackerSettings;
        ajustes.PositionDamping = new Vector3(amortiguacion, amortiguacion, amortiguacion);
        seguir.TrackerSettings = ajustes;
        seguir.FollowOffset = desplazamiento;

        CinemachineHardLookAt mirar = camaraJuego.GetComponent<CinemachineHardLookAt>();
        if (mirar == null) mirar = camaraJuego.gameObject.AddComponent<CinemachineHardLookAt>();
        mirar.LookAtOffset = new Vector3(0f, 0.3f, 0f);

        LensSettings lente = camaraJuego.Lens;
        lente.ModeOverride = LensSettings.OverrideModes.Perspective;
        lente.FieldOfView = fov;
        lente.NearClipPlane = 0.3f;
        lente.FarClipPlane = 250f;
        camaraJuego.Lens = lente;

        // --- cámara de diálogo (plano cerrado de la tableta)
        if (camaraDialogo != null)
        {
            camaraDialogo.Priority = 9;
            seguirDialogo = camaraDialogo.GetComponent<CinemachineFollow>();
            if (seguirDialogo != null) seguirDialogo.FollowOffset = desplazamientoDialogo;
            if (camaraDialogo.GetComponent<CinemachineHardLookAt>() == null)
                camaraDialogo.gameObject.AddComponent<CinemachineHardLookAt>();

            LensSettings ld = camaraDialogo.Lens;
            ld.ModeOverride = LensSettings.OverrideModes.Perspective;
            ld.FieldOfView = fovDialogo;
            ld.NearClipPlane = 0.3f;
            ld.FarClipPlane = 250f;
            camaraDialogo.Lens = ld;
        }
    }

    // ---------------------------------------------------------------- API
    public void EntrarDialogo(Transform objetivo)
    {
        if (camaraDialogo == null) return;
        enDialogo = true;
        camaraDialogo.Follow = objetivo;
        camaraDialogo.LookAt = objetivo;
        camaraDialogo.Priority = 20;
    }

    public void SalirDialogo()
    {
        enDialogo = false;
        if (camaraDialogo != null) camaraDialogo.Priority = 9;
    }

    // Golpe de cámara: 0.1 = empujón suave, 1 = golpe fuerte
    public void Impacto(float fuerza)
    {
        energia = Mathf.Max(energia, Mathf.Clamp01(fuerza));
    }

    private void AlTerminar(bool gano, string motivo)
    {
        victoria = gano;
        if (gano) zoomObjetivo = limitesZoom.x + 0.05f;
        else Impacto(0.8f);
    }

    // ---------------------------------------------------------------- bucle
    void Update()
    {
        if (jugador == null || foco == null) return;

        // Dirección de la mirada (último movimiento de Jack)
        if (mov != null && mov.Direccion != Vector3.zero) mirando = mov.Direccion;

        Vector3 meta = jugador.position + mirando * anticipacion;
        foco.position = Vector3.SmoothDamp(foco.position, meta, ref velocidadFoco, suavizadoFoco);

        // Zoom con la rueda del raton
        Mouse raton = Mouse.current;
        if (raton != null && !enDialogo && !victoria)
        {
            float rueda = raton.scroll.ReadValue().y;
            if (Mathf.Abs(rueda) > 0.01f)
                zoomObjetivo = Mathf.Clamp(zoomObjetivo - Mathf.Sign(rueda) * 0.08f, limitesZoom.x, limitesZoom.y);
        }
        zoom = Mathf.Lerp(zoom, zoomObjetivo, Time.unscaledDeltaTime * 4f);

        energia = Mathf.MoveTowards(energia, 0f, Time.unscaledDeltaTime * 2.4f);
        float temblor = energia * energia;

        if (seguir != null)
        {
            Vector3 sacudida = new Vector3(
                (Mathf.PerlinNoise(Time.unscaledTime * 40f, 0f) - 0.5f),
                (Mathf.PerlinNoise(0f, Time.unscaledTime * 40f) - 0.5f),
                0f) * temblor * 0.6f;
            seguir.FollowOffset = desplazamiento * zoom + sacudida;
        }

        if (camaraJuego != null)
        {
            LensSettings l = camaraJuego.Lens;
            l.FieldOfView = fov - temblor * 2.5f;
            l.Dutch = (Mathf.PerlinNoise(Time.unscaledTime * 35f, 7f) - 0.5f) * 2f * temblor * 3f;
            camaraJuego.Lens = l;
        }
    }

    void LateUpdate()
    {
        // Profundidad de campo: Jack siempre nítido, el fondo lejano se difumina
        if (!desenfoqueAutomatico || dof == null || jugador == null) return;
        if (camTransform == null && Camera.main != null) camTransform = Camera.main.transform;
        if (camTransform == null) return;

        float d = Vector3.Distance(camTransform.position, jugador.position);
        dof.gaussianStart.value = d + inicioDesenfoque;
        dof.gaussianEnd.value = d + finDesenfoque;
    }
}
