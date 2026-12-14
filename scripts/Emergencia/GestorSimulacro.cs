using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Reglas del simulacro de incendio FICCT:
/// cronómetro, misiones, rescates, condición de victoria (llegar al punto de encuentro)
/// y derrota (tiempo agotado: el fuego/humo bloquea la salida). Muestra la pantalla de resultados.
/// Se crea solo al cargar una escena que tenga personas evacuando.
/// </summary>
public class GestorSimulacro : MonoBehaviour
{
    [Header("Reglas")]
    [SerializeField] float tiempoLimite = 300f;
    [SerializeField] float radioPuntoEncuentro = 9f;

    [Header("Misiones de rescate (nombres de las personas)")]
    [SerializeField] string[] personasAtrapadas =
    {
        "Persona_22_P4_DesorientadaAuditorio",
        "Persona_19_P3_Banos",
        "Persona_13_P2_QuietaPasillo"
    };
    [SerializeField] bool[] atrapadaHerida = { false, true, true };

    static GestorSimulacro instancia;
    static bool registrado;
    public static Canvas CanvasHUD { get; private set; }

    readonly List<string> idsMisiones = new List<string>();
    readonly List<string> textosMisiones = new List<string>();
    readonly HashSet<PersonaEvacuando> aSalvo = new HashSet<PersonaEvacuando>();
    readonly List<PersonaEvacuando> atrapadas = new List<PersonaEvacuando>();

    Transform jugador;
    Transform puntoEncuentro;
    bool emergenciaActiva;
    bool terminado;
    float tiempo;
    int totalPersonas;
    TextMeshProUGUI hud;
    TextMeshProUGUI aviso;
    float tAviso;

    // ------------------------------------------------------------------ creación automática
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCrear()
    {
        CrearSiHaceFalta();
        if (!registrado)
        {
            registrado = true;
            SceneManager.sceneLoaded += (s, m) => CrearSiHaceFalta();
        }
    }

    static void CrearSiHaceFalta()
    {
        if (FindAnyObjectByType<GestorSimulacro>() != null) return;
        if (FindAnyObjectByType<PersonaEvacuando>() == null) return;
        new GameObject("GestorSimulacro").AddComponent<GestorSimulacro>();
    }

    void Awake()
    {
        instancia = this;
        Time.timeScale = 1f;
        CrearHUD();
    }

    void OnEnable() { GestorEmergencia.AlIniciar += AlIniciarEmergencia; }
    void OnDisable() { GestorEmergencia.AlIniciar -= AlIniciarEmergencia; }
    void OnDestroy() { if (instancia == this) { instancia = null; CanvasHUD = null; } }

    void Start()
    {
        ControladorPrimeraPersona ctrl = FindAnyObjectByType<ControladorPrimeraPersona>();
        if (ctrl != null)
        {
            jugador = ctrl.transform;
            if (ctrl.GetComponent<ControladorRescate>() == null) ctrl.gameObject.AddComponent<ControladorRescate>();
        }

        PersonaEvacuando[] personas = FindObjectsByType<PersonaEvacuando>(FindObjectsSortMode.None);
        totalPersonas = personas.Length;
        foreach (PersonaEvacuando p in personas)
        {
            if (puntoEncuentro == null) puntoEncuentro = p.PuntoEncuentro;
            int idx = Array.IndexOf(personasAtrapadas, p.name);
            if (idx >= 0)
            {
                p.ConfigurarRescate(idx < atrapadaHerida.Length && atrapadaHerida[idx]);
                atrapadas.Add(p);
            }
        }

        if (GestorEmergencia.EmergenciaIniciada) AlIniciarEmergencia();
    }

    void AlIniciarEmergencia()
    {
        if (emergenciaActiva) return;
        emergenciaActiva = true;
        MostrarAviso("¡ALARMA DE INCENDIO! Evacúa la FICCT y ayuda a quien lo necesite", 5f);
    }

    // ------------------------------------------------------------------ API estática
    public static void NotificarMision(string id, string texto)
    {
        if (instancia == null || instancia.terminado || instancia.idsMisiones.Contains(id)) return;
        instancia.idsMisiones.Add(id);
        instancia.textosMisiones.Add(texto);
        instancia.MostrarAviso("MISIÓN COMPLETADA: " + texto, 4f);
    }

    public static void NotificarPersonaASalvo(PersonaEvacuando p)
    {
        if (instancia == null || p == null || !instancia.aSalvo.Add(p)) return;
        if (instancia.atrapadas.Contains(p))
            NotificarMision("rescate_" + p.name, $"Rescataste a {NombreCorto(p.name)}{(p.EsHerido ? " (herido)" : "")}");
    }

    static string NombreCorto(string n)
    {
        string[] partes = n.Split('_');
        return partes.Length >= 3 ? string.Join(" ", partes, 2, partes.Length - 2) : n;
    }

    int Rescatados
    {
        get { int c = 0; foreach (var p in atrapadas) if (aSalvo.Contains(p)) c++; return c; }
    }

    // ------------------------------------------------------------------ bucle
    void Update()
    {
        // El modo juego FICCT tiene su propio HUD, cronómetro y pantalla final.
        if (GestorPartidaFICCT.Activo)
        {
            if (CanvasHUD != null && CanvasHUD.enabled) CanvasHUD.enabled = false;
            return;
        }

        if (terminado)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) Reiniciar();
            return;
        }

        if (aviso != null && tAviso > 0f)
        {
            tAviso -= Time.deltaTime;
            if (tAviso <= 0f) aviso.text = "";
        }

        if (!emergenciaActiva)
        {
            hud.text = "Simulacro FICCT · Examen en el Auditorio (4° piso)";
            return;
        }

        tiempo += Time.deltaTime;
        float restante = Mathf.Max(0f, tiempoLimite - tiempo);
        hud.text = $"<b>{(int)restante / 60}:{(int)restante % 60:00}</b>   Rescates {Rescatados}/{atrapadas.Count}   Misiones {idsMisiones.Count}\n" +
                   "<size=70%>Objetivo: evacúa el edificio y llega al PUNTO DE ENCUENTRO</size>";
        hud.color = restante < 30f ? new Color(1f, 0.35f, 0.3f) : Color.white;

        if (JugadorEnPuntoEncuentro())
            Terminar(true, "Llegaste al punto de encuentro a tiempo.");
        else if (restante <= 0f)
            Terminar(false, "El fuego y el humo bloquearon las salidas.");
    }

    bool JugadorEnPuntoEncuentro()
    {
        if (jugador == null || puntoEncuentro == null) return false;
        if (jugador.position.y > 1.6f) return false;
        Vector3 d = jugador.position - puntoEncuentro.position;
        d.y = 0f;
        return d.magnitude <= radioPuntoEncuentro;
    }

    // ------------------------------------------------------------------ resultados
    void Terminar(bool exito, string motivo)
    {
        terminado = true;

        int rescatados = Rescatados;
        int puntaje = 0;
        if (exito)
        {
            puntaje = 40 + rescatados * 15 + Mathf.Min(idsMisiones.Count - rescatados, 3) * 5;
            puntaje += Mathf.RoundToInt(Mathf.Clamp01(1f - tiempo / tiempoLimite) * 15f);
        }
        puntaje = Mathf.Clamp(puntaje, 0, 100);
        string nota = !exito ? "REPROBADO" : puntaje >= 85 ? "EXCELENTE" : puntaje >= 65 ? "BUENO" : "SUFICIENTE";

        var sb = new StringBuilder();
        sb.AppendLine(exito ? "<color=#5CFF7A><size=140%>SIMULACRO SUPERADO</size></color>" : "<color=#FF5A4A><size=140%>SIMULACRO FALLIDO</size></color>");
        sb.AppendLine(motivo).AppendLine();
        sb.AppendLine($"Tiempo: {(int)tiempo / 60}:{(int)tiempo % 60:00}  (límite {(int)tiempoLimite / 60}:{(int)tiempoLimite % 60:00})");
        sb.AppendLine($"Personas rescatadas: {rescatados}/{atrapadas.Count}");
        sb.AppendLine($"Personas a salvo en el punto de encuentro: {aSalvo.Count}/{totalPersonas}").AppendLine();
        sb.AppendLine("<b>Misiones completadas</b>");
        if (textosMisiones.Count == 0) sb.AppendLine("  (ninguna)");
        foreach (string t in textosMisiones) sb.AppendLine("  ✔ " + t);
        sb.AppendLine().AppendLine($"<size=120%>Puntaje: {puntaje}/100 · {nota}</size>").AppendLine();
        sb.Append("<size=80%>Pulsa [R] para reiniciar</size>");
        MostrarPanelResultados(sb.ToString());

        ControladorPrimeraPersona ctrl = jugador != null ? jugador.GetComponent<ControladorPrimeraPersona>() : null;
        if (ctrl != null) ctrl.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
        Debug.Log($"[Simulacro] Fin: exito={exito}, puntaje={puntaje}, rescatados={rescatados}");
    }

    void Reiniciar()
    {
        Time.timeScale = 1f;
        Scene s = SceneManager.GetActiveScene();
        if (s.buildIndex >= 0) SceneManager.LoadScene(s.buildIndex);
        else SceneManager.LoadScene(s.name);
    }

    // ------------------------------------------------------------------ UI
    void CrearHUD()
    {
        GameObject goCanvas = new GameObject("Canvas_Simulacro");
        goCanvas.transform.SetParent(transform, false);
        Canvas c = goCanvas.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 50;
        CanvasScaler scaler = goCanvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        CanvasHUD = c;

        hud = CrearTexto("HUD_Cronometro", goCanvas.transform, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(1100f, 90f), 30f);
        aviso = CrearTexto("HUD_AvisoMision", goCanvas.transform, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(1300f, 50f), 26f);
        aviso.color = new Color(1f, 0.85f, 0.3f);
        aviso.text = "";
    }

    TextMeshProUGUI CrearTexto(string nombre, Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, float fuente)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = ancla;
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.alignment = TextAlignmentOptions.Center;
        t.fontSize = fuente;
        t.fontStyle = FontStyles.Bold;
        t.outlineWidth = 0.18f;
        t.outlineColor = Color.black;
        return t;
    }

    void MostrarAviso(string texto, float duracion)
    {
        if (aviso == null) return;
        aviso.text = texto;
        tAviso = duracion;
    }

    void MostrarPanelResultados(string texto)
    {
        if (CanvasHUD == null) return;
        GameObject panel = new GameObject("Panel_Resultados");
        panel.transform.SetParent(CanvasHUD.transform, false);
        RectTransform rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        Image fondo = panel.AddComponent<Image>();
        fondo.color = new Color(0.03f, 0.03f, 0.05f, 0.86f);

        TextMeshProUGUI t = CrearTexto("Texto_Resultados", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(1200f, 700f), 32f);
        t.fontStyle = FontStyles.Normal;
        t.text = texto;
        if (hud != null) hud.text = "";
        if (aviso != null) aviso.text = "";
    }
}
