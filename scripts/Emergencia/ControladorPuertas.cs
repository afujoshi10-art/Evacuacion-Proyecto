using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Permite al jugador abrir y cerrar cualquier PuertaInteractiva mirando hacia ella
/// y pulsando [E] (si no está recogiendo un extintor) o [Click Derecho].
/// </summary>
public class ControladorPuertas : MonoBehaviour
{
    [SerializeField] float alcancePuerta = 3.2f;

    ControladorPrimeraPersona controlador;
    ControladorExtintor extintor;
    Transform camara;
    TextMeshProUGUI textoPuerta;
    PuertaInteractiva puertaActual;

    // Frame en el que otro sistema (misiones FICCT) ya usó la tecla E. Así la puerta no reacciona dos veces.
    public static int FrameEConsumida = -1;
    public static void ConsumirE() { FrameEConsumida = Time.frameCount; }
    public static bool EConsumidaEsteFrame => FrameEConsumida == Time.frameCount;

    void Start()
    {
        controlador = GetComponent<ControladorPrimeraPersona>();
        extintor = GetComponent<ControladorExtintor>();
        camara = controlador != null && controlador.Camara != null
            ? controlador.Camara
            : (Camera.main != null ? Camera.main.transform : null);
        CrearTextoHUD();
    }

    void Update()
    {
        if (camara == null)
        {
            camara = controlador != null && controlador.Camara != null
                ? controlador.Camara
                : (Camera.main != null ? Camera.main.transform : null);
            if (camara == null) return;
        }

        puertaActual = DetectarPuerta();

        if (puertaActual == null)
        {
            if (textoPuerta != null && textoPuerta.text.Length > 0) textoPuerta.text = "";
            return;
        }

        if (puertaActual.EstaBloqueada)
        {
            bool tieneLlave = GestorPartidaFICCT.Instancia != null && GestorPartidaFICCT.Instancia.TieneLlave;
            if (textoPuerta != null && !EConsumidaEsteFrame)
                textoPuerta.text = tieneLlave ? "[E] Abrir" : "Puerta CERRADA CON LLAVE";

            bool intentarAbrir = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && !EConsumidaEsteFrame;
            if (intentarAbrir && tieneLlave && GestorPartidaFICCT.Instancia.AbrirPuertaConLlave(puertaActual))
                ConsumirE();
            return;
        }

        if (textoPuerta != null)
        {
            textoPuerta.text = puertaActual.EstaAbierta
                ? "Puerta: Pulsa [Click Der] o [E] para CERRAR"
                : "Puerta: Pulsa [Click Der] o [E] para ABRIR";
        }

        bool clickDer = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        bool teclaE = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && !EConsumidaEsteFrame;

        // Evita conflicto si en este instante el jugador está recogiendo un extintor con E
        bool recogiendoExtintor = teclaE && extintor != null && !extintor.TieneExtintor && HayExtintorMuyCerca();
        // El rescate de personas tiene prioridad sobre la puerta al pulsar E
        bool rescatando = teclaE && ControladorRescate.HayPersonaRescatableCerca;
        if (clickDer || (teclaE && !recogiendoExtintor && !rescatando))
        {
            puertaActual.Alternar();
        }
    }

    PuertaInteractiva DetectarPuerta()
    {
        Ray rayo = new Ray(camara.position, camara.forward);
        if (Physics.Raycast(rayo, out RaycastHit hit, alcancePuerta, ~0, QueryTriggerInteraction.Ignore))
        {
            PuertaInteractiva p = hit.collider.GetComponentInParent<PuertaInteractiva>();
            if (p != null) return p;
        }

        // Respaldo por proximidad al frente (útil cuando la puerta está muy abierta)
        PuertaInteractiva[] puertas = FindObjectsByType<PuertaInteractiva>(FindObjectsSortMode.None);
        PuertaInteractiva mejor = null;
        float mejorDist = 2.4f;
        for (int i = 0; i < puertas.Length; i++)
        {
            PuertaInteractiva p = puertas[i];
            if (p == null) continue;
            float dy = Mathf.Abs(p.CentroPuerta.y - camara.position.y);
            if (dy > 2.0f) continue;

            float d = Vector3.Distance(camara.position, p.CentroPuerta);
            if (d <= mejorDist)
            {
                Vector3 dir = (p.CentroPuerta - camara.position).normalized;
                if (Vector3.Dot(camara.forward, dir) > 0.35f)
                {
                    mejorDist = d;
                    mejor = p;
                }
            }
        }
        return mejor;
    }

    bool HayExtintorMuyCerca()
    {
        ExtintorRecogible[] exts = FindObjectsByType<ExtintorRecogible>(FindObjectsSortMode.None);
        for (int i = 0; i < exts.Length; i++)
        {
            if (exts[i] != null && exts[i].EstaDisponible
                && Vector3.Distance(transform.position, exts[i].transform.position) <= 3.2f)
            {
                return true;
            }
        }
        return false;
    }

    void CrearTextoHUD()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        GameObject go = new GameObject("AvisoPuertaHUD");
        go.transform.SetParent(canvas.transform, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 84f);
        rt.sizeDelta = new Vector2(820f, 38f);

        textoPuerta = go.AddComponent<TextMeshProUGUI>();
        textoPuerta.alignment = TextAlignmentOptions.Center;
        textoPuerta.fontSize = 21f;
        textoPuerta.fontStyle = FontStyles.Bold;
        textoPuerta.color = new Color(1f, 0.96f, 0.72f);
        textoPuerta.text = "";
    }
}
