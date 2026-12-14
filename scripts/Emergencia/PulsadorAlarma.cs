using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Pulsador manual de alarma de incendio (hall del 4° piso).
/// El jugador lo mira de cerca y pulsa [E]: el botón se hunde, la luz parpadea en rojo,
/// se inicia la emergencia si aún no había empezado y se completa la misión.
/// </summary>
public class PulsadorAlarma : MonoBehaviour
{
    public const string Id = "pulsador_alarma";

    [SerializeField] Transform boton;
    [SerializeField] float distanciaInteraccion = 2.6f;
    [SerializeField] float profundidadPulsado = 0.025f;
    [SerializeField] Vector3 direccionPulsado = Vector3.right; // hacia la pared (mundo)
    [SerializeField] Color colorLuz = new Color(1f, 0.1f, 0.05f);

    bool activado;
    bool mirando;
    Light luz;
    Renderer rendBoton;
    Material matBoton;
    TextMeshProUGUI texto;

    public bool Activado => activado;

    void Start()
    {
        if (boton == null) boton = transform;
        rendBoton = boton.GetComponent<Renderer>();
        if (rendBoton != null)
        {
            matBoton = rendBoton.material; // instancia propia para la emisión
            matBoton.EnableKeyword("_EMISSION");
        }

        GameObject goLuz = new GameObject("Luz_Pulsador");
        goLuz.transform.SetParent(transform, false);
        goLuz.transform.localPosition = new Vector3(0f, 0.25f, 0f);
        luz = goLuz.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = colorLuz;
        luz.range = 3.5f;
        luz.intensity = 0f;

        CrearTexto();
    }

    void Update()
    {
        if (activado)
        {
            float s = Mathf.PingPong(Time.time * 4f, 1f);
            if (luz != null) luz.intensity = Mathf.Lerp(0.3f, 2.5f, s);
            if (matBoton != null) matBoton.SetColor("_EmissionColor", colorLuz * Mathf.Lerp(0.5f, 3f, s));
            return;
        }

        mirando = EstaMirando();
        if (texto != null) texto.text = mirando ? "Pulsador de ALARMA: pulsa [E] para activarlo" : "";

        if (mirando && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            Activar();
    }

    bool EstaMirando()
    {
        Camera cam = Camera.main;
        if (cam == null) return false;
        if (!Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, distanciaInteraccion,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            return false;
        return hit.collider.GetComponentInParent<PulsadorAlarma>() == this;
    }

    void Activar()
    {
        activado = true;
        if (texto != null) texto.text = "";
        if (boton != null && boton != transform) boton.position += direccionPulsado.normalized * profundidadPulsado;

        GestorEmergencia gestor = FindAnyObjectByType<GestorEmergencia>();
        bool yaSonaba = GestorEmergencia.EmergenciaIniciada;
        if (gestor != null) gestor.IniciarEmergencia();

        Debug.Log("[Misión] Pulsador de alarma activado por el jugador.");
        GestorSimulacro.NotificarMision(Id, yaSonaba
            ? "Activaste el pulsador de alarma: aviso confirmado a bomberos"
            : "Diste la alarma a tiempo con el pulsador");
    }

    void CrearTexto()
    {
        Canvas canvas = GestorSimulacro.CanvasHUD != null ? GestorSimulacro.CanvasHUD : FindAnyObjectByType<Canvas>();
        if (canvas == null) return;
        GameObject go = new GameObject("AvisoPulsadorHUD");
        go.transform.SetParent(canvas.transform, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 210f);
        rt.sizeDelta = new Vector2(1100f, 50f);
        texto = go.AddComponent<TextMeshProUGUI>();
        texto.alignment = TextAlignmentOptions.Center;
        texto.fontSize = 28f;
        texto.color = new Color(1f, 0.85f, 0.3f);
        texto.text = "";
    }
}
