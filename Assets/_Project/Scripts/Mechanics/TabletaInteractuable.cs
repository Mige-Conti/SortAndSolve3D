using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine; // NUEVO NAMESPACE EN UNITY 6

public class TabletaInteractuable : MonoBehaviour
{
    [Header("UI Flotante")]
    public GameObject canvasFlotante;

    [Header("Cámaras")]
    public CinemachineCamera camaraTerceraPersona; // NUEVO TIPO DE COMPONENTE
    public CinemachineCamera camaraIsometrica;

    private bool jugadorEnRango = false;
    private bool interaccionCompletada = false;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !interaccionCompletada)
        {
            jugadorEnRango = true;
            canvasFlotante.SetActive(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            jugadorEnRango = false;
            canvasFlotante.SetActive(false);
        }
    }

    private void Update()
    {
        if (jugadorEnRango && !interaccionCompletada && Keyboard.current.eKey.wasPressedThisFrame)
        {
            IniciarDialogoLeydi();
        }
    }

    private void IniciarDialogoLeydi()
    {
        interaccionCompletada = true;
        canvasFlotante.SetActive(false);

        Debug.Log("Iniciando Interfaz de Leydi... (Próxima Fase)");
        FinalizarDialogoYEmpezarNivel();
    }

    private void FinalizarDialogoYEmpezarNivel()
    {
        camaraTerceraPersona.Priority = 9;
        camaraIsometrica.Priority = 11;
    }
}