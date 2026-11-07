using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

// La tableta de Leydi: al acercarte aparece "[E] HABLAR". Leydi habla (la voz sale de la tableta),
// la cámara hace un plano cerrado de la tableta y, al terminar, se activa la RUTA de flechas.
public class TabletaInteractuable : MonoBehaviour
{
    [Header("UI Flotante y Gestor")]
    public GameObject canvasFlotante;
    public DialogoLeydi gestorDialogo;

    [Header("Diálogos de este Nivel (Editable en Inspector)")]
    public LineaDialogo[] conversacionDelNivel;

    [Header("Cámaras (las controla ControladorCamara)")]
    public CinemachineCamera camaraTerceraPersona;
    public CinemachineCamera camaraIsometrica;

    private bool jugadorEnRango = false;
    private bool interaccionCompletada = false;
    private PlayerMovement3D jackMovement;

    public bool InteraccionCompletada { get { return interaccionCompletada; } }

    void Start()
    {
        jackMovement = FindFirstObjectByType<PlayerMovement3D>();
        if (canvasFlotante != null) canvasFlotante.SetActive(false);

        // La voz sale de la tableta
        if (GetComponent<VozHolografica>() == null) gameObject.AddComponent<VozHolografica>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        jugadorEnRango = true;
        if (canvasFlotante != null) canvasFlotante.SetActive(true);
        AudioFX.ReproducirEn(Sonido.Placa, transform.position, 0.6f);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        jugadorEnRango = false;
        if (canvasFlotante != null) canvasFlotante.SetActive(false);
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !jugadorEnRango || !kb.eKey.wasPressedThisFrame) return;

        // No abrir de nuevo si hay un diálogo en curso
        if (GameManager.Instance != null && GameManager.Instance.estado == EstadoJuego.Dialogo) return;

        if (!interaccionCompletada) IniciarSecuencia();
        else
        {
            // Ya habló contigo: la tableta vuelve a mostrar la ruta actualizada
            if (AyudaRuta.Instancia != null) AyudaRuta.Instancia.ActivarSolucion();
        }
    }

    private void IniciarSecuencia()
    {
        interaccionCompletada = true;
        if (canvasFlotante != null) canvasFlotante.SetActive(false);
        if (jackMovement != null) jackMovement.enabled = false;

        // Plano cerrado de la tableta mientras habla Leydi
        if (ControladorCamara.Instancia != null) ControladorCamara.Instancia.EntrarDialogo(transform);

        gestorDialogo.IniciarConversacion(conversacionDelNivel, FinalizarDialogoYEmpezarNivel);
    }

    private void FinalizarDialogoYEmpezarNivel()
    {
        // La cámara vuelve a seguir a Jack
        if (ControladorCamara.Instancia != null) ControladorCamara.Instancia.SalirDialogo();

        if (jackMovement != null) jackMovement.enabled = true;

        // Leydi cumple lo que prometió: muestra la ruta más segura
        if (AyudaRuta.Instancia != null) AyudaRuta.Instancia.ActivarSolucion();
    }
}
