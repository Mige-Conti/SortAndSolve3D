using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement3D : MonoBehaviour
{
    [Header("Configuración de Movimiento")]
    public float moveSpeed = 6f;
    public InputAction moveAction;

    [Header("Capas de Detección (Raycast 3D)")]
    public LayerMask capaObstaculo; // Muros, bordes
    public LayerMask capaBasura;    // Cajas empujables

    [Header("Configuración de Daño (Knockback)")]
    public float fuerzaEmpuje = 6f;
    public float tiempoEmpuje = 0.2f;
    private bool estaSiendoEmpujado = false;

    private Animator animator; // Opcional durante el Greyboxing
    private bool isMoving = false;

    void Start()
    {
        // Si aún usamos un cilindro sin Animator, no dará error
        animator = GetComponent<Animator>();
    }

    void OnEnable() { moveAction.Enable(); }
    void OnDisable() { moveAction.Disable(); }

    void Update()
    {
        if (isMoving || estaSiendoEmpujado) return;

        Vector2 rawInput = moveAction.ReadValue<Vector2>();
        Vector3 direction = Vector3.zero;

        // Bloqueo estricto de 4 direcciones traducido a Ejes X y Z
        if (Mathf.Abs(rawInput.x) > 0.1f)
            direction = new Vector3(Mathf.Sign(rawInput.x), 0f, 0f);
        else if (Mathf.Abs(rawInput.y) > 0.1f)
            direction = new Vector3(0f, 0f, Mathf.Sign(rawInput.y));

        if (direction != Vector3.zero)
        {
            IntentarMover(direction);
        }
        else
        {
            ActualizarAnimador(0f, false);
        }
    }

    private void IntentarMover(Vector3 direction)
    {
        // 1. Girar a Jack instantáneamente
        transform.forward = direction;

        // 2. RADAR 1: ¿Hay un muro justo frente a Jack?
        if (Physics.Raycast(transform.position, direction, 1f, capaObstaculo))
        {
            ActualizarAnimador(0f, false);
            return;
        }

        // 3. RADAR 2: ¿Hay una caja de basura o piedra frente a Jack?
        if (Physics.Raycast(transform.position, direction, out RaycastHit hitBasura, 1f, capaBasura))
        {
            Transform caja = hitBasura.transform;

            // RADAR SECUNDARIO: ¿Hay un muro o caja bloqueando detrás?
            LayerMask capasBloqueantes = capaObstaculo | capaBasura;
            if (Physics.Raycast(caja.position, direction, 1f, capasBloqueantes))
            {
                ActualizarAnimador(0f, false);
                return;
            }

            // RADAR TERCIARIO (NUEVO): Prevenir que la Piedra entre a los Contenedores
            if (caja.CompareTag("Piedra"))
            {
                // Lanzamos un rayo que detecta Triggers (como los tachos)
                if (Physics.Raycast(caja.position, direction, out RaycastHit hitTrigger, 1f, Physics.AllLayers, QueryTriggerInteraction.Collide))
                {
                    if (hitTrigger.transform.GetComponent<ContenedorReciclaje3D>() != null)
                    {
                        // Es un tacho y estamos empujando una piedra. Bloqueamos el paso.
                        ActualizarAnimador(0f, false);
                        return;
                    }
                }
            }

            // 4. Camino despejado: Empujamos caja y movemos a Jack
            ActualizarAnimador(1f, true);
            StartCoroutine(MoveToGridPosition(direction, caja));
            return;
        }

        // 5. Camino totalmente despejado sin cajas: Jack camina normal
        ActualizarAnimador(1f, false);
        StartCoroutine(MoveToGridPosition(direction, null));
    }

    private IEnumerator MoveToGridPosition(Vector3 direction, Transform cajaAEmpujar)
    {
        isMoving = true;

        Vector3 startPos = transform.position;
        Vector3 targetPos = startPos + direction;

        Vector3 cajaStartPos = Vector3.zero;
        Vector3 cajaTargetPos = Vector3.zero;

        if (cajaAEmpujar != null)
        {
            cajaStartPos = cajaAEmpujar.position;
            cajaTargetPos = cajaStartPos + direction;
        }

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * moveSpeed;
            transform.position = Vector3.Lerp(startPos, targetPos, t);

            if (cajaAEmpujar != null)
            {
                cajaAEmpujar.position = Vector3.Lerp(cajaStartPos, cajaTargetPos, t);
            }

            yield return null;
        }

        // Asegurar coordenadas exactas al terminar el paso
        transform.position = targetPos;
        if (cajaAEmpujar != null)
        {
            cajaAEmpujar.position = cajaTargetPos;
        }

        isMoving = false;
    }

    private void ActualizarAnimador(float speed, bool isPushing)
    {
        if (animator == null) return;
        animator.SetFloat("Speed", speed);
        animator.SetBool("IsPushing", isPushing);
    }

    // --- SISTEMA DE RETROCESO (KNOCKBACK 3D) ---
    public void AplicarEmpuje(Vector3 posicionAmenaza)
    {
        StopAllCoroutines();
        isMoving = false;
        StartCoroutine(RutinaEmpuje(posicionAmenaza));
    }

    private IEnumerator RutinaEmpuje(Vector3 posicionAmenaza)
    {
        estaSiendoEmpujado = true;

        // Dirección contraria únicamente en el plano horizontal (X, Z)
        Vector3 diferencia = transform.position - posicionAmenaza;
        diferencia.y = 0f;
        Vector3 direccionEmpuje = diferencia.normalized;

        float tiempoPasado = 0f;
        while (tiempoPasado < tiempoEmpuje)
        {
            // Si hay un muro detrás durante el vuelo, frenamos para no atravesarlo
            if (!Physics.Raycast(transform.position, direccionEmpuje, 0.6f, capaObstaculo))
            {
                transform.position += direccionEmpuje * fuerzaEmpuje * Time.deltaTime;
            }
            tiempoPasado += Time.deltaTime;
            yield return null;
        }

        // Auto-alineación a la cuadrícula 3D (Redondear X y Z, mantener Y intacto)
        Vector3 posFinal = transform.position;
        posFinal.x = Mathf.Round(posFinal.x);
        posFinal.z = Mathf.Round(posFinal.z);
        transform.position = posFinal;

        estaSiendoEmpujado = false;
    }
}