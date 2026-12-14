using UnityEngine;
using UnityEngine.InputSystem;

// Mueve al jugador en primera persona con CharacterController e Input Actions.
// Si alguna InputActionReference está rota (acción inexistente), usa ratón/teclado directo (WASD, Shift).
// Soporta agacharse con [C] (alternar) o manteniendo [Ctrl Izq] para reducir el daño del humo.
[RequireComponent(typeof(CharacterController))]
public class ControladorPrimeraPersona : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform camara;
    [SerializeField] InputActionReference accionMover;
    [SerializeField] InputActionReference accionMirar;
    [SerializeField] InputActionReference accionCorrer;

    [Header("Velocidades (m/s)")]
    [SerializeField] float velocidadCaminar = 3.2f;
    [SerializeField] float velocidadCorrer = 5.4f;
    [SerializeField] float velocidadAgachado = 2.0f;
    [SerializeField] float gravedad = -20f;

    [Header("Agacharse")]
    [SerializeField] float alturaAgachado = 1.1f;
    [SerializeField] float alturaCamaraAgachado = 0.85f;
    [SerializeField] float suavizadoAgacharse = 10f;

    [Header("Mirada")]
    [SerializeField] float sensibilidad = 0.12f;
    [SerializeField] float limiteVertical = 85f;

    CharacterController controlador;
    float velocidadVertical;
    float giroVertical;
    float alturaPie;
    float centroYPie;
    float alturaCamaraPie;
    bool agachadoAlternado;
    bool agachado;

    public bool EstaAgachado => agachado;
    public Transform Camara => camara;

    // Mientras el jugador sostiene un extintor, [C] se usa para rociar y no alterna el agachado.
    public static bool BloquearTeclaAgachar;

    static InputAction Accion(InputActionReference r) => r != null ? r.action : null;

    void Awake()
    {
        controlador = GetComponent<CharacterController>();
        if (camara == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) camara = cam.transform;
        }
        alturaPie = controlador.height;
        centroYPie = controlador.center.y;
        alturaCamaraPie = camara != null ? camara.localPosition.y : 1.6f;
    }

    void OnEnable()
    {
        Accion(accionMover)?.Enable();
        Accion(accionMirar)?.Enable();
        Accion(accionCorrer)?.Enable();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        ActualizarAgachado();
        Mirar();
        Mover();
    }

    void ActualizarAgachado()
    {
        if (Keyboard.current != null)
        {
            if (BloquearTeclaAgachar) agachadoAlternado = false;
            else if (Keyboard.current.cKey.wasPressedThisFrame) agachadoAlternado = !agachadoAlternado;
            bool ctrl = Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed;
            agachado = agachadoAlternado || ctrl;
        }

        float objetivoAltura = agachado ? alturaAgachado : alturaPie;
        float objetivoCentroY = agachado ? alturaAgachado * 0.5f : centroYPie;
        float objetivoCamY = agachado ? alturaCamaraAgachado : alturaCamaraPie;

        float k = Mathf.Clamp01(Time.deltaTime * suavizadoAgacharse);
        controlador.height = Mathf.Lerp(controlador.height, objetivoAltura, k);
        Vector3 c = controlador.center;
        c.y = Mathf.Lerp(c.y, objetivoCentroY, k);
        controlador.center = c;

        if (camara != null)
        {
            Vector3 p = camara.localPosition;
            p.y = Mathf.Lerp(p.y, objetivoCamY, k);
            camara.localPosition = p;
        }
    }

    Vector2 LeerMirada()
    {
        InputAction a = Accion(accionMirar);
        if (a != null) return a.ReadValue<Vector2>();
        return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
    }

    Vector2 LeerMovimiento()
    {
        InputAction a = Accion(accionMover);
        if (a != null) return a.ReadValue<Vector2>();
        if (Keyboard.current == null) return Vector2.zero;
        Vector2 v = Vector2.zero;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) v.y += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) v.y -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) v.x += 1f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) v.x -= 1f;
        return Vector2.ClampMagnitude(v, 1f);
    }

    bool LeerCorrer()
    {
        InputAction a = Accion(accionCorrer);
        if (a != null) return a.IsPressed();
        return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
    }

    void Mirar()
    {
        if (camara == null || Time.timeScale <= 0f) return;
        Vector2 raton = LeerMirada() * sensibilidad;
        transform.Rotate(0f, raton.x, 0f);
        giroVertical = Mathf.Clamp(giroVertical - raton.y, -limiteVertical, limiteVertical);
        camara.localRotation = Quaternion.Euler(giroVertical, 0f, 0f);
    }

    void Mover()
    {
        if (!controlador.enabled) return;
        Vector2 entrada = LeerMovimiento();
        float velocidad = agachado ? velocidadAgachado : (LeerCorrer() ? velocidadCorrer : velocidadCaminar);

        Vector3 movimiento = (transform.right * entrada.x + transform.forward * entrada.y) * velocidad;
        if (controlador.isGrounded && velocidadVertical < 0f) velocidadVertical = -2f;
        velocidadVertical += gravedad * Time.deltaTime;
        movimiento.y = velocidadVertical;
        controlador.Move(movimiento * Time.deltaTime);
    }

    // CharacterController impide mover al jugador directamente: se apaga, se mueve y se enciende.
    public void Teletransportar(Vector3 posicion)
    {
        controlador.enabled = false;
        transform.position = posicion;
        controlador.enabled = true;
        velocidadVertical = 0f;
    }
}
