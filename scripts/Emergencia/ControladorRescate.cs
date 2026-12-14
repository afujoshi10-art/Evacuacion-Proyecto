using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// En el jugador: detecta personas atrapadas/heridas cercanas y las rescata con [E].
/// Tiene prioridad sobre ControladorPuertas para la tecla E.
/// </summary>
public class ControladorRescate : MonoBehaviour
{
    [SerializeField] float alcance = 2.8f;

    static ControladorRescate instancia;
    PersonaEvacuando cercana;
    int frameUltimoRescate = -1;
    TextMeshProUGUI texto;
    float proximaBusqueda;

    public static bool HayPersonaRescatableCerca =>
        instancia != null && (instancia.cercana != null || instancia.frameUltimoRescate == Time.frameCount);

    void Awake() { instancia = this; }
    void OnDestroy() { if (instancia == this) instancia = null; }

    void Start() { CrearTexto(); }

    void Update()
    {
        if (Time.time >= proximaBusqueda)
        {
            proximaBusqueda = Time.time + 0.1f;
            cercana = Buscar();
        }
        else if (cercana != null && !cercana.PuedeSerRescatado)
        {
            cercana = null;
        }

        if (texto != null)
            texto.text = cercana != null
                ? (cercana.EsHerido ? "Persona HERIDA: pulsa [E] para ayudarla" : "Persona ATRAPADA: pulsa [E] para liberarla")
                : "";

        if (cercana != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (cercana.Rescatar())
            {
                frameUltimoRescate = Time.frameCount;
                Debug.Log($"[Rescate] El jugador ayuda a {cercana.name}");
            }
            cercana = null;
        }
    }

    PersonaEvacuando Buscar()
    {
        PersonaEvacuando[] personas = FindObjectsByType<PersonaEvacuando>(FindObjectsSortMode.None);
        PersonaEvacuando mejor = null;
        float mejorDist = alcance;
        foreach (PersonaEvacuando p in personas)
        {
            if (p == null || !p.PuedeSerRescatado) continue;
            Vector3 d = p.transform.position - transform.position;
            if (Mathf.Abs(d.y) > 2.2f) continue;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist <= mejorDist) { mejorDist = dist; mejor = p; }
        }
        return mejor;
    }

    void CrearTexto()
    {
        Canvas canvas = GestorSimulacro.CanvasHUD != null ? GestorSimulacro.CanvasHUD : FindAnyObjectByType<Canvas>();
        if (canvas == null) return;
        GameObject go = new GameObject("AvisoRescateHUD");
        go.transform.SetParent(canvas.transform, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 126f);
        rt.sizeDelta = new Vector2(820f, 38f);
        texto = go.AddComponent<TextMeshProUGUI>();
        texto.alignment = TextAlignmentOptions.Center;
        texto.fontSize = 23f;
        texto.fontStyle = FontStyles.Bold;
        texto.color = new Color(1f, 0.55f, 0.45f);
        texto.text = "";
    }
}
