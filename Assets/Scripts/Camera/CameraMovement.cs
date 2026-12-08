
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class CameraMovement : MonoBehaviour
{
    [Header("Referencias")]
    public Transform puntoCamara;
    public PlanetGravity planetGravity;

    [Header("Configuracion de camara")]
    public float separacionCamara = 5f;
    public float radioColision = 0.3f;
    public float margenColision = 0.1f;
    public LayerMask capasObstaculos = ~0;

    [Header("Suavizado")]
    public float suavizadoGravedad = 8f;
    public float suavizadoDistancia = 8f;

    [Header("Zoom")]
    public float sensibilidadZoom = 0.0015f;
    public float distanciaMinima = 0.8f;
    public float distanciaMaxima = 60f;

    [Header("Movimiento del raton")]
    public float sensibilidadRaton = 0.15f;
    public float anguloMinimo = -65f;
    public float anguloMaximo = 75f;
    public float anguloInicial = 20f;

    private InputSystem_Actions acciones;
    private Camera camara;

    private Vector3 cameraUp;
    private Vector3 direccionHorizontal;
    private Vector3 posicionCamara;

    private float rotacionVertical;
    private float distanciaObjetivo;
    private float distanciaActual;

    private bool cursorBloqueado = true;

    void Awake()
    {
        acciones = new InputSystem_Actions();
        camara = GetComponent<Camera>();
    }

    void OnEnable()
    {
        acciones.Enable();
        BloquearCursor();
    }

    void Start()
    {
        if (puntoCamara == null)
        {
            Debug.LogError(
                "No has asignado el puntoCamara."
            );

            enabled = false;
            return;
        }

        if (planetGravity == null)
        {
            planetGravity =
                puntoCamara.GetComponentInParent<PlanetGravity>();
        }

        if (planetGravity == null)
        {
            Debug.LogError(
                "No se ha encontrado PlanetGravity."
            );

            enabled = false;
            return;
        }

        cameraUp = planetGravity.GravityUp.normalized;

        // Orientacion inicial independiente del modelo.
        direccionHorizontal = Vector3.ProjectOnPlane(
            transform.forward,
            cameraUp
        );

        if (direccionHorizontal.sqrMagnitude < 0.001f)
        {
            direccionHorizontal = Vector3.ProjectOnPlane(
                puntoCamara.forward,
                cameraUp
            );
        }

        if (direccionHorizontal.sqrMagnitude < 0.001f)
        {
            direccionHorizontal = Vector3.Cross(
                cameraUp,
                Mathf.Abs(
                    Vector3.Dot(cameraUp, Vector3.right)
                ) < 0.9f
                    ? Vector3.right
                    : Vector3.forward
            );
        }

        direccionHorizontal.Normalize();

        rotacionVertical = Mathf.Clamp(
            anguloInicial,
            anguloMinimo,
            anguloMaximo
        );

        distanciaObjetivo = Mathf.Clamp(
            separacionCamara,
            distanciaMinima,
            distanciaMaxima
        );

        distanciaActual = distanciaObjetivo;
    }

    void Update()
    {
        GestionarCursor();

        if (!cursorBloqueado)
            return;

        GestionarZoom();
        GestionarRaton();
    }

    void LateUpdate()
    {
        if (puntoCamara == null || planetGravity == null)
            return;

        ActualizarGravedad();
        ActualizarCamara();
    }

    // ========================================
    // GRAVEDAD
    // ========================================

    void ActualizarGravedad()
    {
        Vector3 targetUp =
            planetGravity.GravityUp.normalized;

        Quaternion cambioGravedad;

        // Controlar inversiones de 180 grados.
        if (Vector3.Dot(cameraUp, targetUp) < -0.999f)
        {
            cambioGravedad = Quaternion.AngleAxis(
                180f,
                direccionHorizontal
            );
        }
        else
        {
            cambioGravedad = Quaternion.FromToRotation(
                cameraUp,
                targetUp
            );
        }

        Quaternion cambioSuave = Quaternion.Slerp(
            Quaternion.identity,
            cambioGravedad,
            1f - Mathf.Exp(
                -suavizadoGravedad * Time.deltaTime
            )
        );

        cameraUp =
            (cambioSuave * cameraUp).normalized;

        // Conservar la orientacion al recorrer el planeta.
        direccionHorizontal =
            cambioSuave * direccionHorizontal;

        direccionHorizontal = Vector3.ProjectOnPlane(
            direccionHorizontal,
            cameraUp
        ).normalized;
    }

    // ========================================
    // MOVIMIENTO DEL RATON
    // ========================================

    void GestionarRaton()
    {
        Vector2 movimientoRaton =
            acciones.Player.Look.ReadValue<Vector2>();

        float movimientoHorizontal =
            movimientoRaton.x * sensibilidadRaton;

        Quaternion giroHorizontal = Quaternion.AngleAxis(
            movimientoHorizontal,
            cameraUp
        );

        direccionHorizontal =
            (giroHorizontal * direccionHorizontal).normalized;

        rotacionVertical -=
            movimientoRaton.y * sensibilidadRaton;

        rotacionVertical = Mathf.Clamp(
            rotacionVertical,
            anguloMinimo,
            anguloMaximo
        );
    }

    // ========================================
    // ZOOM PROGRESIVO
    // ========================================

    void GestionarZoom()
    {
        if (Mouse.current == null)
            return;

        float scroll =
            Mouse.current.scroll.ReadValue().y;

        if (Mathf.Abs(scroll) < 0.01f)
            return;

        // Cerca del personaje, el zoom es preciso.
        // Lejos del personaje, el zoom es mas rapido.
        distanciaObjetivo *= Mathf.Exp(
            -scroll * sensibilidadZoom
        );

        distanciaObjetivo = Mathf.Clamp(
            distanciaObjetivo,
            distanciaMinima,
            distanciaMaxima
        );
    }

    // ========================================
    // POSICION Y ROTACION DE LA CAMARA
    // ========================================

    void ActualizarCamara()
    {
        Vector3 punto = puntoCamara.position;

        // Eje lateral relativo a la gravedad.
        Vector3 right = Vector3.Cross(
            cameraUp,
            direccionHorizontal
        ).normalized;

        // Inclinacion vertical.
        Quaternion giroVertical = Quaternion.AngleAxis(
            rotacionVertical,
            right
        );

        Vector3 forward =
            giroVertical * direccionHorizontal;

        Vector3 direccionCamara = -forward.normalized;

        // Comprobar obstaculos.
        float distanciaSegura = CalcularColision(
            punto,
            direccionCamara,
            Mathf.Max(distanciaActual, distanciaObjetivo)
        );

        // Suavizar tanto el acercamiento como el alejamiento.
        float distanciaSuavizada = Mathf.Lerp(
            distanciaActual,
            distanciaObjetivo,
            1f - Mathf.Exp(
                -suavizadoDistancia * Time.deltaTime
            )
        );

        // Si hay un obstaculo, acercarse inmediatamente.
        distanciaActual = Mathf.Min(
            distanciaSuavizada,
            distanciaSegura
        );

        posicionCamara =
            punto + direccionCamara * distanciaActual;

        Quaternion rotacionCamara =
            Quaternion.LookRotation(
                forward,
                cameraUp
            );

        transform.SetPositionAndRotation(
            posicionCamara,
            rotacionCamara
        );
    }

    // ========================================
    // COLISIONES
    // ========================================

    float CalcularColision(
        Vector3 origen,
        Vector3 direccion,
        float distanciaComprobacion)
    {
        float distanciaSegura = distanciaComprobacion;

        // Tener en cuenta el plano cercano de la camara.
        float near = camara.nearClipPlane;

        float altura = near * Mathf.Tan(
            camara.fieldOfView * 0.5f * Mathf.Deg2Rad
        );

        float anchura = altura * camara.aspect;

        float radioMinimo = Mathf.Sqrt(
            near * near +
            altura * altura +
            anchura * anchura
        );

        float radio = Mathf.Max(
            radioColision,
            radioMinimo
        );

        RaycastHit impacto;

        if (Physics.SphereCast(
            origen,
            radio,
            direccion,
            out impacto,
            distanciaComprobacion,
            capasObstaculos,
            QueryTriggerInteraction.Ignore))
        {
            distanciaSegura = Mathf.Max(
                0.05f,
                impacto.distance - margenColision
            );
        }

        return distanciaSegura;
    }

    // ========================================
    // CURSOR
    // ========================================

    void GestionarCursor()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (cursorBloqueado)
                DesbloquearCursor();
            else
                BloquearCursor();
        }
    }

    void BloquearCursor()
    {
        cursorBloqueado = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void DesbloquearCursor()
    {
        cursorBloqueado = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // ========================================
    // LIMPIEZA
    // ========================================

    void OnDisable()
    {
        if (acciones != null)
            acciones.Disable();

        DesbloquearCursor();
    }

    void OnDestroy()
    {
        if (acciones != null)
        {
            acciones.Disable();
            acciones.Dispose();
        }
    }

    // ========================================
    // GIZMOS
    // ========================================

    void OnDrawGizmosSelected()
    {
        if (puntoCamara == null)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawSphere(
            puntoCamara.position,
            0.1f
        );

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(
            transform.position,
            radioColision
        );

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(
            puntoCamara.position,
            transform.position
        );
    }
}
