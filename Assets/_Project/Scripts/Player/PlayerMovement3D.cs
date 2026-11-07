using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement3D : MonoBehaviour
{
    [Header("Configuración de Movimiento")]
    public float moveSpeed = 7f;
    public InputAction moveAction;

    [Header("Capas de Detección (Raycast 3D)")]
    public LayerMask capaObstaculo; // Muros, bordes
    public LayerMask capaBasura;    // Cajas empujables

    [Header("Configuración de Daño (Knockback)")]
    public float fuerzaEmpuje = 6f;
    public float tiempoEmpuje = 0.2f;
    private bool estaSiendoEmpujado = false;

    // ---- Información pública para animación, ayuda de ruta y cámara
    public event System.Action<Vector3, bool> OnPasoIniciado;   // (dirección, ¿empuja caja?)
    public event System.Action OnPasoTerminado;
    public bool EstaMoviendose { get { return isMoving || estaSiendoEmpujado; } }
    public bool EstaEmpujando { get; private set; }
    public Vector3 Direccion { get; private set; } = Vector3.forward;

    private Animator animator; // Opcional
    private bool isMoving = false;

    // Memoria de una pulsación hecha mientras Jack aún camina (se siente más ágil)
    private Vector3 bufferDir = Vector3.zero;
    private float bufferTiempo;
    private Vector3 lecturaPrevia = Vector3.zero;

    private Transform cajaActual;
    private Vector3 cajaDestino;

    void Start()
    {
        animator = GetComponent<Animator>();
    }

    void OnEnable() { moveAction.Enable(); }
    void OnDisable() { moveAction.Disable(); }

    private Vector3 LeerDireccion()
    {
        Vector2 rawInput = moveAction.ReadValue<Vector2>();
        // Bloqueo estricto de 4 direcciones traducido a Ejes X y Z
        if (Mathf.Abs(rawInput.x) > 0.1f) return new Vector3(Mathf.Sign(rawInput.x), 0f, 0f);
        if (Mathf.Abs(rawInput.y) > 0.1f) return new Vector3(0f, 0f, Mathf.Sign(rawInput.y));
        return Vector3.zero;
    }

    void Update()
    {
        if (estaSiendoEmpujado) return;

        Vector3 direction = LeerDireccion();

        if (isMoving)
        {
            // Pulsación NUEVA durante el paso: se guarda un instante
            if (direction != Vector3.zero && direction != lecturaPrevia)
            {
                bufferDir = direction;
                bufferTiempo = Time.time;
            }
            lecturaPrevia = direction;
            return;
        }

        lecturaPrevia = direction;

        if (direction == Vector3.zero && bufferDir != Vector3.zero && Time.time - bufferTiempo < 0.25f)
            direction = bufferDir;
        bufferDir = Vector3.zero;

        if (direction != Vector3.zero) IntentarMover(direction);
        else ActualizarAnimador(0f, false);
    }

    private void IntentarMover(Vector3 direction)
    {
        // 1. Girar a Jack instantáneamente
        transform.forward = direction;
        Direccion = direction;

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

            // RADAR TERCIARIO: Prevenir que la Piedra entre a los Contenedores
            if (caja.CompareTag("Piedra"))
            {
                if (Physics.Raycast(caja.position, direction, out RaycastHit hitTrigger, 1f, Physics.AllLayers, QueryTriggerInteraction.Collide))
                {
                    if (hitTrigger.transform.GetComponent<ContenedorReciclaje3D>() != null)
                    {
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
        EstaEmpujando = cajaAEmpujar != null;
        if (GameManager.Instance != null) GameManager.Instance.RegistrarPaso();
        if (OnPasoIniciado != null) OnPasoIniciado(direction, EstaEmpujando);

        Vector3 startPos = transform.position;
        Vector3 targetPos = startPos + direction;

        Vector3 cajaStartPos = Vector3.zero;
        Vector3 cajaTargetPos = Vector3.zero;

        cajaActual = cajaAEmpujar;
        if (cajaAEmpujar != null)
        {
            cajaStartPos = cajaAEmpujar.position;
            cajaTargetPos = cajaStartPos + direction;
            cajaDestino = cajaTargetPos;
            AudioFX.ReproducirEn(Sonido.Empujar, cajaStartPos, 0.8f);
        }

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * moveSpeed;
            float k = Mathf.Clamp01(t);
            transform.position = Vector3.Lerp(startPos, targetPos, k);

            // La caja puede haber sido destruida (por ejemplo, el ácido)
            if (cajaAEmpujar != null)
                cajaAEmpujar.position = Vector3.Lerp(cajaStartPos, cajaTargetPos, k);

            yield return null;
        }

        // Asegurar coordenadas exactas al terminar el paso
        transform.position = targetPos;
        if (cajaAEmpujar != null) cajaAEmpujar.position = cajaTargetPos;

        // Sonido, polvo y empujón de cámara al terminar cada paso
        Vector3 pies = targetPos + Vector3.down * 0.45f;
        if (cajaAEmpujar != null)
        {
            EfectosJuego.Polvo(pies);
            if (ControladorCamara.Instancia != null) ControladorCamara.Instancia.Impacto(0.12f);
        }
        else AudioFX.ReproducirEn(Sonido.Paso, targetPos, 0.5f, 0.12f);

        cajaActual = null;
        EstaEmpujando = false;
        isMoving = false;
        if (OnPasoTerminado != null) OnPasoTerminado();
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

        // Si el golpe llegó empujando una caja, la caja termina de deslizarse a su casilla
        if (cajaActual != null)
        {
            cajaActual.position = cajaDestino;
            cajaActual = null;
        }

        isMoving = false;
        EstaEmpujando = false;
        bufferDir = Vector3.zero;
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
        if (OnPasoTerminado != null) OnPasoTerminado();
    }
}
