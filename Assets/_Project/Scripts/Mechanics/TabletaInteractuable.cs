using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

public class TabletaInteractuable : MonoBehaviour
{
    [Header("UI Flotante y Gestor")]
    public GameObject canvasFlotante;
    public DialogoLeydi gestorDialogo;

    [Header("Diálogos de este Nivel (Editable en Inspector)")]
    public LineaDialogo[] conversacionDelNivel;

    [Header("Cámaras")]
    public CinemachineCamera camaraTerceraPersona;
    public CinemachineCamera camaraIsometrica;

    private bool jugadorEnRango = false;
    private bool interaccionCompletada = false;
    private PlayerMovement3D jackMovement;

    void Start()
    {
        jackMovement = FindFirstObjectByType<PlayerMovement3D>();
        if (canvasFlotante != null) canvasFlotante.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !interaccionCompletada)
        {
            jugadorEnRango = true;
            if (canvasFlotante != null) canvasFlotante.SetActive(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            jugadorEnRango = false;
            if (canvasFlotante != null) canvasFlotante.SetActive(false);
        }
    }

    private void Update()
    {
        // Evita abrir de nuevo si el diálogo ya está en curso
        if (jugadorEnRango && !interaccionCompletada && Keyboard.current.eKey.wasPressedThisFrame)
        {
            IniciarSecuencia();
        }
    }

    private void IniciarSecuencia()
    {
        interaccionCompletada = true;
        if (canvasFlotante != null) canvasFlotante.SetActive(false);

        if (jackMovement != null) jackMovement.enabled = false;

        gestorDialogo.IniciarConversacion(conversacionDelNivel, FinalizarDialogoYEmpezarNivel);
    }

    private void FinalizarDialogoYEmpezarNivel()
    {
        camaraTerceraPersona.Priority = 9;
        camaraIsometrica.Priority = 11;

        if (jackMovement != null) jackMovement.enabled = true;
    }
}