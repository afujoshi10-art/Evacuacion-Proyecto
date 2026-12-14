using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Modo de juego FICCT no destructivo: crea solo UI y marcadores en tiempo de ejecución.
public class GestorPartidaFICCT : MonoBehaviour
{
    public static bool Activo { get; private set; }
    public static GestorPartidaFICCT Instancia { get; private set; }

    [Header("Reglas")]
    [SerializeField] float limiteSegundos = 300f;
    [SerializeField] float distanciaActivacionAuditorio = 6.8f;
    [SerializeField] int misionesParaGanar = 3;

    Transform jugador;
    ControladorPrimeraPersona controlador;
    InventarioFICCT inventario;
    SaludJugador salud;
    GestorEmergencia emergencia;
    bool iniciado, pausado, terminado, puertaAuditorioCruzada;
    float tiempo;
    int misionActual = -1;
    readonly bool[] completadas = new bool[5];
    readonly bool[] fallidas = new bool[5];
    readonly List<MisionFICCT> misiones = new List<MisionFICCT>();
    readonly List<FuegoFICCT> fuegos = new List<FuegoFICCT>();

    Canvas canvas;
    GameObject pantallaInicio, pantallaPausa, pantallaFinal;
    TextMeshProUGUI textoTimer, textoMision, textoPuntos, textoInventario, textoEstado;
    Slider barraVida, barraAccion;
    Button botonPausa;
    Color rojo = new Color(0.85f, 0.06f, 0.035f);
    Vector3 origenAuditorio = new Vector3(12f, 14.85f, 10.5f);
    Vector3 puntoEncuentro = new Vector3(38f, 0f, -6.5f);
    public bool TieneLlave => inventario != null && inventario.tieneLlave;
    public bool MisionLlaveActiva => misionActual == 3 && misiones.Count > 3 && misiones[3].Activa;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CrearAutomaticamente()
    {
        if (FindAnyObjectByType<GestorPartidaFICCT>() != null) return;
        if (FindAnyObjectByType<ControladorPrimeraPersona>() == null) return;
        new GameObject("GestorPartidaFICCT").AddComponent<GestorPartidaFICCT>();
    }

    void Awake()
    {
        Instancia = this;
        Activo = true;
        Time.timeScale = 1f;
        PersonaEvacuando.ModoPanico = false;
    }

    void OnDestroy()
    {
        PersonaEvacuando.ModoPanico = false;
        if (Instancia == this) { Instancia = null; Activo = false; }
    }

    void Start()
    {
        controlador = FindAnyObjectByType<ControladorPrimeraPersona>();
        if (controlador == null) { enabled = false; return; }
        jugador = controlador.transform;
        salud = jugador.GetComponent<SaludJugador>();
        inventario = jugador.GetComponent<InventarioFICCT>();
        if (inventario == null) inventario = jugador.gameObject.AddComponent<InventarioFICCT>();

        // Evita dos sistemas de extintor intentando responder a la misma tecla.
        ControladorExtintor antiguo = jugador.GetComponent<ControladorExtintor>();
        if (antiguo != null) antiguo.enabled = false;

        emergencia = FindAnyObjectByType<GestorEmergencia>();
        ConstruirHUD();
        CrearMarcadoresMisiones();
        ConfigurarPersonasDelEdificio();
        QuitarBarandasDescansos();
        CrearCartelesAscensor();
        MostrarInicio();
    }

    void Update()
    {
        if (terminado) return;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) AlternarPausa();
        if (!iniciado && Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
        {
            IniciarPartida();
            return;
        }
        if (pausado || !iniciado) return;

        tiempo += Time.deltaTime;
        ActualizarHUD();
        AvisarAscensorSiCerca();
        // Con extintor en mano la tecla C rocía, así que no debe agachar.
        ControladorPrimeraPersona.BloquearTeclaAgachar = inventario != null && (inventario.Rociando || (inventario.tieneExtintor && inventario.cargaExtintor > 0f));

        if (!puertaAuditorioCruzada && EstaEnZonaAuditorioPuerta())
        {
            puertaAuditorioCruzada = true;
            ActivarMision(0);
        }

        if (misionActual >= 0 && misionActual < misiones.Count)
            misiones[misionActual].Tick(this, jugador, inventario);

        if (tiempo >= limiteSegundos) Terminar(false, "Se agotaron los 5 minutos dentro del edificio.");
        else if (jugador.position.y <= 1.15f && !EstaDentroEdificio() && puertaAuditorioCruzada)
            Terminar(ContarCompletadas() >= misionesParaGanar, "Llegaste a la planta baja.");
    }

    void MostrarInicio()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }
        pantallaInicio.SetActive(true);
        if (controlador != null) controlador.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        textoTimer.text = "03:00";
        textoMision.text = "";
        textoEstado.text = "Pulsa COMENZAR (o Enter) para iniciar el simulacro.";
    }

    bool EstaEnZonaAuditorioPuerta()
    {
        return jugador.position.y > 13f && jugador.position.x > 18.8f && jugador.position.z > 6f && jugador.position.z < 14f;
    }

    bool EstaDentroEdificio() => jugador.position.z > -0.05f;

    public bool Cerca(Vector3 p, float r = 2.2f)
    {
        Vector3 d = jugador.position - p; d.y = 0f;
        return d.magnitude <= r && Mathf.Abs(jugador.position.y - p.y) < 2.2f;
    }

    public void ActivarMision(int indice)
    {
        if (terminado || indice < 0 || indice >= misiones.Count || completadas[indice] || fallidas[indice]) return;
        misionActual = indice;
        barraAccion.gameObject.SetActive(false);
        MisionFICCT m = misiones[indice];
        m.Activar(this);
        textoMision.text = $"MISIÓN {indice + 1}/5\n{m.Titulo}";
        textoEstado.text = m.Instruccion;
    }

    public void CompletarMision(int indice, string texto = "Misión completada")
    {
        if (indice < 0 || indice >= 5 || completadas[indice] || fallidas[indice]) return;
        completadas[indice] = true;
        textoEstado.text = "✓ " + texto;
        textoMision.text = $"MISIÓN {indice + 1}/5  ✓";
        if (misionActual == indice) Invoke(nameof(ActivarSiguiente), 0.8f);
    }

    public void FallarMision(int indice, string texto)
    {
        if (indice < 0 || indice >= 5 || completadas[indice] || fallidas[indice]) return;
        fallidas[indice] = true;
        textoEstado.text = "✗ " + texto;
        textoMision.text = $"MISIÓN {indice + 1}/5  ✗";
        if (misionActual == indice) Invoke(nameof(ActivarSiguiente), 1.2f);
    }

    void ActivarSiguiente()
    {
        for (int i = misionActual + 1; i < 5; i++)
            if (!completadas[i] && !fallidas[i]) { ActivarMision(i); return; }
        misionActual = -1;
        textoMision.text = "Todas las misiones fueron intentadas";
    }

    int ContarCompletadas()
    {
        int c = 0; foreach (bool b in completadas) if (b) c++; return c;
    }

    public void ActualizarBarra(float valor, bool visible = true)
    {
        barraAccion.gameObject.SetActive(visible);
        barraAccion.value = Mathf.Clamp01(valor);
    }

    public void MostrarEstadoMision(string texto)
    {
        if (iniciado && !terminado) textoEstado.text = texto;
    }

    public bool AbrirPuertaConLlave(PuertaInteractiva puerta)
    {
        if (puerta == null || !TieneLlave || !MisionLlaveActiva) return false;
        MisionLlave mision = misiones[3] as MisionLlave;
        if (mision == null || !mision.AbrirPuerta(this, inventario, puerta)) return false;
        inventario.tieneLlave = false;
        ControladorPuertas.ConsumirE();
        return true;
    }

    public void IniciarPartida()
    {
        if (iniciado) return;
        iniciado = true;
        pantallaInicio.SetActive(false);
        if (controlador != null) controlador.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        IniciarEmergenciaRoja();
        PersonaEvacuando.ModoPanico = true; // antes de la alarma: Evacuar() lo consulta
        if (emergencia != null) emergencia.IniciarEmergencia();
        EvacuarPersonasEdificio(); // no depende de que el UnityEvent esté conectado en la escena
        // El fuego comienza en el último laboratorio del cuarto piso.
        CrearFuego(new Vector3(70.5f, 14.85f, 16.2f), 1.6f);
        CrearFuego(new Vector3(73.5f, 14.85f, 18.3f), 1.0f);
        Invoke(nameof(ExpandirFuego), 18f);
        textoEstado.text = "La alarma comenzó. Cruza la puerta del auditorio para recibir la misión 1.";
    }

    // Al pulsar COMENZAR todas las personas del edificio (Personas_Edificio) evacúan:
    // corren por el NavMesh hacia las escaleras, bajan a planta baja y van al punto de encuentro.
    void EvacuarPersonasEdificio()
    {
        Transform punto = BuscarPuntoEncuentro();
        int total = 0, sinRuta = 0;
        foreach (PersonaEvacuando p in FindObjectsByType<PersonaEvacuando>(FindObjectsSortMode.None))
        {
            if (p == null || !p.isActiveAndEnabled) continue;
            p.AsignarPuntoEncuentroSiFalta(punto, jugador);
            if (!TieneRutaCompleta(p)) sinRuta++;
            p.Evacuar();
            total++;
        }
        Debug.Log("[FICCT] Evacuación iniciada: " + total + " personas corren hacia las escaleras.");
        if (sinRuta > 0)
            Debug.LogWarning("[FICCT] " + sinRuta + " personas no tienen ruta completa por NavMesh hasta el punto de encuentro. " +
                             "Vuelve a hornear el NavMesh incluyendo las escaleras (Evacuaciones > Poblar Personas en Edificio_4Pisos Actual).");
    }

    Transform BuscarPuntoEncuentro()
    {
        GameObject go = GameObject.Find("PuntoEncuentro");
        if (go != null) return go.transform;
        go = new GameObject("PuntoEncuentro_FICCT");
        go.transform.position = puntoEncuentro;
        return go.transform;
    }

    static bool TieneRutaCompleta(PersonaEvacuando p)
    {
        if (p.PuntoEncuentro == null) return false;
        if (!UnityEngine.AI.NavMesh.SamplePosition(p.transform.position, out UnityEngine.AI.NavMeshHit origen, 3f, UnityEngine.AI.NavMesh.AllAreas)) return false;
        if (!UnityEngine.AI.NavMesh.SamplePosition(p.PuntoEncuentro.position, out UnityEngine.AI.NavMeshHit destino, 4f, UnityEngine.AI.NavMesh.AllAreas)) return false;
        UnityEngine.AI.NavMeshPath ruta = new UnityEngine.AI.NavMeshPath();
        return UnityEngine.AI.NavMesh.CalculatePath(origen.position, destino.position, UnityEngine.AI.NavMesh.AllAreas, ruta)
               && ruta.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
    }

    void ExpandirFuego()
    {
        if (!iniciado || terminado) return;
        CrearFuego(new Vector3(62f, 14.85f, 16.5f), 1.2f);
        Invoke(nameof(ExpandirFuego), 16f);
    }

    public FuegoFICCT CrearFuego(Vector3 p, float intensidad)
    {
        FuegoFICCT f = FuegoFICCT.Crear(p); f.intensidad = intensidad; fuegos.Add(f); return f;
    }

    void IniciarEmergenciaRoja()
    {
        RenderSettings.ambientLight = new Color(0.22f, 0.025f, 0.02f);
        RenderSettings.ambientIntensity = 0.16f;
        LucesAlarma luces = FindAnyObjectByType<LucesAlarma>();
        if (luces != null) luces.Activar();
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l == null) continue;
            l.color = rojo;
            l.intensity = Mathf.Max(l.intensity, 1.25f);
            l.enabled = true;
        }
    }

    public void AlternarPausa()
    {
        if (!iniciado || terminado) return;
        pausado = !pausado;
        Time.timeScale = pausado ? 0f : 1f;
        pantallaPausa.SetActive(pausado);
        Cursor.visible = pausado; Cursor.lockState = pausado ? CursorLockMode.None : CursorLockMode.Locked;
    }

    public void Reiniciar()
    {
        Time.timeScale = 1f;
        Scene s = SceneManager.GetActiveScene();
        if (s.buildIndex >= 0) SceneManager.LoadScene(s.buildIndex);
        else SceneManager.LoadScene(s.name);
    }

    public void Terminar(bool gano, string motivo)
    {
        if (terminado) return;
        terminado = true; Time.timeScale = 0f;
        pantallaFinal.SetActive(true);
        textoEstado.text = motivo;
        textoMision.text = (gano ? "SIMULACRO SUPERADO" : "SIMULACRO FALLIDO") + $"\nMisiones completadas: {ContarCompletadas()}/5";
        textoTimer.text = $"Tiempo: {Mathf.FloorToInt(tiempo / 60f):00}:{Mathf.FloorToInt(tiempo % 60f):00}";
        Cursor.visible = true; Cursor.lockState = CursorLockMode.None;
    }

    void ActualizarHUD()
    {
        float restante = Mathf.Max(0f, limiteSegundos - tiempo);
        textoTimer.text = $"{Mathf.FloorToInt(restante / 60f):00}:{Mathf.FloorToInt(restante % 60f):00}";
        string puntos = "";
        for (int i = 0; i < 5; i++) puntos += completadas[i] ? "<color=#55ff77>●</color> " : fallidas[i] ? "<color=#ff4444>●</color> " : "<color=#aaaaaa>●</color> ";
        textoPuntos.text = puntos;
        textoInventario.text = inventario != null ? inventario.Resumen() : "";
        if (salud != null) barraVida.value = SaludJugador.VidaMax > 0f ? SaludJugador.VidaActual / SaludJugador.VidaMax : 1f;
        if (inventario != null && inventario.Pista.Length > 0) textoEstado.text = inventario.Pista;
    }

    void CrearMarcadoresMisiones()
    {
        misiones.Clear();
        // Sara dentro del 2.º cubículo del baño de mujeres del 4.º piso; el fuego está frente al cubículo.
        misiones.Add(new MisionSara(0, new Vector3(76.95f, 14.8f, 3.05f), new Vector3(78.0f, 14.85f, 3.05f)));
        misiones.Add(new MisionMochila(1, new Vector3(12f, 14.8f, 10.5f)));
        // El elevador del tercer piso corresponde al bloque P3, cabina 1.
        misiones.Add(new MisionElevador(2, new Vector3(29.5f, 11.1f, 5.5f)));
        misiones.Add(new MisionLlave(3));
        misiones.Add(new MisionColgando(4, new Vector3(22f, 3.7f, 14f)));
        foreach (MisionFICCT m in misiones) m.CrearVisual();
    }

    void ConfigurarPersonasDelEdificio()
    {
        PersonaEvacuando persona = EncontrarPersonaEdificio("Persona_10_P2_Aula201_202");
        if (persona == null) return;
        BloquearAccesoAula1();
    }

    PersonaEvacuando EncontrarPersonaEdificio(string nombreExacto)
    {
        foreach (PersonaEvacuando p in FindObjectsByType<PersonaEvacuando>(FindObjectsSortMode.None))
            if (p != null && p.name == nombreExacto) return p;
        return null;
    }

    void BloquearAccesoAula1()
    {
        foreach (PuertaInteractiva puerta in FindObjectsByType<PuertaInteractiva>(FindObjectsSortMode.None))
            if (puerta != null && puerta.name == "Muro_Aula1_Sur_PuertaPivote")
                puerta.ForzarEstado(false, true);
    }

    // Los barandales centrales de los tramos P1→P4 bloqueaban la bajada: se ocultan sin tocar la escena guardada.
    void QuitarBarandasDescansos()
    {
        string[] tramos = { "_P1_P2", "_P2_P3", "_P3_P4" };
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t == null) continue;
            // Barandal del borde del hueco del 4.º piso: se elimina por completo (con postes y pasamanos).
            if (t.name == "Barandal_P4_BordeHueco") { Destroy(t.gameObject); continue; }
            if (!t.name.StartsWith("Barandal_T")) continue;
            foreach (string s in tramos)
            {
                if (t.name.EndsWith(s)) { t.gameObject.SetActive(false); break; }
            }
        }
    }

    // Cartel rojo sobre las puertas de los ascensores en los 5 niveles (puertas en Z = 7.4 mirando a +Z).
    void CrearCartelesAscensor()
    {
        for (int i = 0; i < 5; i++)
        {
            float y = i * UtilFICCT.AlturaPiso;
            GameObject placa = UtilFICCT.Primitiva(PrimitiveType.Cube, $"Cartel_NoUsarAscensor_{i}", new Vector3(29.5f, y + 2.62f, 7.47f),
                new Vector3(3.4f, 0.5f, 0.03f), new Color(0.75f, 0.05f, 0.03f), false, new Color(0.6f, 0.03f, 0.02f));
            GameObject go = new GameObject("Texto");
            go.transform.SetParent(placa.transform.parent, false);
            go.transform.position = new Vector3(29.5f, y + 2.62f, 7.5f);
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // legible desde las escaleras
            TextMeshPro t = go.AddComponent<TextMeshPro>();
            t.text = "NO USAR EL ASCENSOR\nEN CASO DE INCENDIO";
            t.fontSize = 2.2f;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.color = Color.white;
            t.rectTransform.sizeDelta = new Vector2(3.3f, 0.5f);
        }
    }

    bool jugadorJuntoAscensor;
    void AvisarAscensorSiCerca()
    {
        Vector3 p = jugador.position;
        bool cerca = p.x > 25.2f && p.x < 33.8f && p.z > 7.4f && p.z < 9.8f;
        if (cerca && !jugadorJuntoAscensor && misionActual != 2)
            textoEstado.text = "<color=#ff5544>El ascensor NO funciona durante un incendio.</color> Baja por las escaleras.";
        jugadorJuntoAscensor = cerca;
    }

    void ConstruirHUD()
    {
        GameObject go = new GameObject("Canvas_PartidaFICCT");
        canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
        CanvasScaler cs = go.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080);
        go.AddComponent<GraphicRaycaster>(); // necesario para que los botones reciban clics
        GameObject top = Panel(go.transform, "HUD_Superior", new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(1500f, 150f), new Color(0f, 0f, 0f, 0.45f));
        textoTimer = Texto(top.transform, "Cronometro", new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(300f, 50f), 36);
        textoPuntos = Texto(top.transform, "PuntosMisiones", new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(400f, 36f), 28); textoPuntos.text = "● ● ● ● ●";
        barraVida = Barra(top.transform, "Vida", new Vector2(0.05f, 0.5f), new Vector2(220f, 22f), Color.red);
        textoInventario = Texto(top.transform, "Inventario", new Vector2(1f, 1f), new Vector2(-20f, -12f), new Vector2(250f, 90f), 18); textoInventario.alignment = TextAlignmentOptions.TopRight;
        botonPausa = Boton(top.transform, "PAUSA", new Vector2(1f, 0f), new Vector2(-25f, 20f), new Vector2(130f, 42f), AlternarPausa);
        textoMision = Texto(go.transform, "Mision", new Vector2(0.5f, 1f), new Vector2(0f, -175f), new Vector2(1200f, 70f), 27);
        textoEstado = Texto(go.transform, "Estado", new Vector2(0.5f, 0f), new Vector2(0f, 94f), new Vector2(1300f, 48f), 22); textoEstado.color = Color.yellow;
        barraAccion = Barra(go.transform, "Accion", new Vector2(0.5f, 0f), new Vector2(420f, 24f), Color.yellow); barraAccion.gameObject.SetActive(false);

        pantallaInicio = Panel(go.transform, "PantallaInicio", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 460f), new Color(0.04f, 0.04f, 0.06f, 0.97f));
        Texto(pantallaInicio.transform, "Titulo", new Vector2(0.5f, 0.8f), Vector2.zero, new Vector2(740f, 100f), 42).text = "SIMULACRO DE INCENDIO FICCT";
        Texto(pantallaInicio.transform, "Subtitulo", new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(700f, 70f), 23).text = "5 misiones · 5 minutos · evacúa desde el auditorio · [C] o clic: extintor";
        Boton(pantallaInicio.transform, "COMENZAR", new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(270f, 68f), IniciarPartida);
        pantallaPausa = Panel(go.transform, "PantallaPausa", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 260f), new Color(0f, 0f, 0f, 0.9f));
        Texto(pantallaPausa.transform, "Pausa", new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(450f, 60f), 38).text = "PAUSA";
        Boton(pantallaPausa.transform, "Continuar", new Vector2(0.5f, 0.3f), Vector2.zero, new Vector2(220f, 55f), AlternarPausa);
        pantallaPausa.SetActive(false);
        pantallaFinal = Panel(go.transform, "PantallaFinal", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(850f, 500f), new Color(0.03f, 0.03f, 0.04f, 0.96f));
        Texto(pantallaFinal.transform, "Final", new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(780f, 250f), 30);
        Boton(pantallaFinal.transform, "REINICIAR", new Vector2(0.5f, 0.15f), Vector2.zero, new Vector2(230f, 58f), Reiniciar);
        pantallaFinal.SetActive(false);
    }

    GameObject Panel(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam, Color color)
    {
        GameObject go = new GameObject(nombre); go.transform.SetParent(padre, false); RectTransform rt = go.AddComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = ancla; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = tam; go.AddComponent<Image>().color = color; return go;
    }

    TextMeshProUGUI Texto(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam, float tamFuente)
    {
        GameObject go = new GameObject(nombre); go.transform.SetParent(padre, false); RectTransform rt = go.AddComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = ancla; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = tam; TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>(); t.fontSize = tamFuente; t.alignment = TextAlignmentOptions.Center; t.fontStyle = FontStyles.Bold; t.color = Color.white; t.raycastTarget = false; return t;
    }

    Slider Barra(Transform padre, string nombre, Vector2 ancla, Vector2 tam, Color color)
    {
        GameObject go = new GameObject(nombre); go.transform.SetParent(padre, false); RectTransform rt = go.AddComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = ancla; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = Vector2.zero; rt.sizeDelta = tam; Image bg = go.AddComponent<Image>(); bg.color = new Color(0.1f, 0.1f, 0.1f, 0.9f); Slider s = go.AddComponent<Slider>(); s.minValue = 0f; s.maxValue = 1f; s.value = 1f; GameObject fill = new GameObject("Fill"); fill.transform.SetParent(go.transform, false); RectTransform fr = fill.AddComponent<RectTransform>(); fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero; fill.AddComponent<Image>().color = color; s.fillRect = fr; return s;
    }

    Button Boton(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam, UnityEngine.Events.UnityAction accion)
    {
        GameObject go = new GameObject(nombre); go.transform.SetParent(padre, false); RectTransform rt = go.AddComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = ancla; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = tam; Image img = go.AddComponent<Image>(); img.color = rojo; Button b = go.AddComponent<Button>(); b.targetGraphic = img; b.onClick.AddListener(accion); Texto(go.transform, "Texto", new Vector2(0.5f, 0.5f), Vector2.zero, tam, 22).text = nombre; return b;
    }
}

public abstract class MisionFICCT
{
    public readonly int Id; public readonly string Titulo; public readonly string Instruccion; protected bool activa;
    public bool Activa => activa;
    protected MisionFICCT(int id, string titulo, string instruccion) { Id = id; Titulo = titulo; Instruccion = instruccion; }
    public virtual void CrearVisual() { }
    public virtual void Activar(GestorPartidaFICCT g) { activa = true; }
    public virtual void Tick(GestorPartidaFICCT g, Transform jugador, InventarioFICCT inventario) { }
}

public class MisionSara : MisionFICCT
{
    readonly Vector3 sara, fuegoCubiculo; float tiempo, intensidadInicial; bool resuelta; PersonaFICCT persona;
    readonly List<FuegoFICCT> fuegosBano = new List<FuegoFICCT>();
    public MisionSara(int id, Vector3 s, Vector3 f) : base(id, "Rescatar a Sara", "Sara está atrapada en un cubículo en llamas del baño de mujeres (4.º piso). Toma un extintor [E] y apaga el fuego con [C].") { sara = s; fuegoCubiculo = f; }
    public override void Activar(GestorPartidaFICCT g)
    {
        base.Activar(g);
        persona = PersonaFICCT.Crear("Sara", sara, new Color(0.85f, 0.35f, 0.6f));
        fuegosBano.Add(g.CrearFuego(fuegoCubiculo, 1.4f));                                  // frente al cubículo
        fuegosBano.Add(g.CrearFuego(fuegoCubiculo + new Vector3(0.9f, 0f, 3.3f), 1.0f));     // junto a la puerta del baño
        intensidadInicial = 0f;
        foreach (FuegoFICCT f in fuegosBano) if (f != null) intensidadInicial += f.intensidad;
    }
    public override void Tick(GestorPartidaFICCT g, Transform jugador, InventarioFICCT inv)
    {
        if (resuelta) return;
        tiempo += Time.deltaTime;
        float restante = 0f;
        foreach (FuegoFICCT f in fuegosBano) if (f != null && !f.Apagado) restante += f.intensidad;
        if (restante <= 0f)
        {
            resuelta = true;
            g.ActualizarBarra(0f, false);
            if (persona != null)
            {
                persona.tiempoMaximo = 120f; // tiempo suficiente para bajar 4 pisos (por defecto desaparecía a los 8 s)
                persona.Evacuar(new Vector3(38f, 0f, -6.5f));
            }
            g.CompletarMision(Id, "Apagaste el fuego: Sara salió del cubículo y corre hacia la salida.");
            return;
        }
        if (tiempo > 150f)
        {
            resuelta = true;
            g.ActualizarBarra(0f, false);
            if (persona != null) Object.Destroy(persona.gameObject);
            g.FallarMision(Id, "El humo del baño alcanzó a Sara.");
            return;
        }
        if (g.Cerca(fuegoCubiculo + new Vector3(0.5f, 0f, 1.6f), 6f) && intensidadInicial > 0f)
            g.ActualizarBarra(1f - restante / intensidadInicial);
    }
}

public class MisionMochila : MisionFICCT
{
    readonly Vector3 pos; ObjetoRecogibleFICCT mochila;
    public MisionMochila(int id, Vector3 p) : base(id, "Olvidaste tu mochila", "Regresa al auditorio y pulsa [E] junto a tu mochila.") { pos = p; }
    public override void Activar(GestorPartidaFICCT g) { base.Activar(g); mochila = ObjetoRecogibleFICCT.Crear(TipoObjetoFICCT.Mochila, pos); }
    public override void Tick(GestorPartidaFICCT g, Transform j, InventarioFICCT inv) { if (inv.tieneMochila) g.CompletarMision(Id, "Mochila equipada en la espalda."); }
}

public class MisionElevador : MisionFICCT
{
    readonly Vector3 pos;
    readonly Vector3 puertaPos = new Vector3(29.5f, 11.1f, 7.36f);
    int q; float tiempo; bool resuelta; PuertaInteractiva puerta;
    readonly List<PersonaFICCT> personas = new List<PersonaFICCT>();
    public MisionElevador(int id, Vector3 p) : base(id, "Gente atrapada en el elevador", "Busca el elevador 1 del 3.er piso y pulsa [Q] siete veces para abrirlo.") { pos = p; }

    public override void Activar(GestorPartidaFICCT g)
    {
        base.Activar(g);
        string[] nombres = { "Alumna_Elevador_1", "Alumna_Elevador_2", "Alumna_Elevador_3" };
        for (int i = 0; i < nombres.Length; i++)
        {
            Vector3 dentroCabina = pos + new Vector3((i - 1) * 0.48f, 0f, -0.9f);
            PersonaFICCT p = PersonaFICCT.Crear(nombres[i], dentroCabina, new Color(0.88f, 0.58f, 0.72f), 1.65f);
            p.MostrarEtiqueta("¡Atrapada!", new Color(1f, 0.75f, 0.8f));
            personas.Add(p);
        }
        foreach (PuertaInteractiva p in Object.FindObjectsByType<PuertaInteractiva>(FindObjectsSortMode.None))
            if (p != null && p.name == "PuertaAscensorRescate_P3") { puerta = p; break; }
        if (puerta == null)
        {
            GameObject porton = UtilFICCT.Primitiva(PrimitiveType.Cube, "PuertaAscensorRescate_P3",
                puertaPos, new Vector3(1.6f, 2.3f, 0.12f), new Color(0.68f, 0.72f, 0.78f));
            puerta = porton.AddComponent<PuertaInteractiva>();
        }
        puerta.ForzarEstado(false, true);
    }

    public override void Tick(GestorPartidaFICCT g, Transform j, InventarioFICCT inv)
    {
        if (resuelta) return;
        tiempo += Time.deltaTime;
        if (tiempo > 90f) { resuelta = true; g.FallarMision(Id, "El humo alcanzó a las alumnas del ascensor."); return; }
        if (!g.Cerca(pos, 3f)) return;
        g.ActualizarBarra(q / 7f);
        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame) q++;
        if (q < 7) return;

        resuelta = true;
        g.ActualizarBarra(0f, false);
        if (puerta != null) puerta.DesbloquearYAbrir();
        for (int i = 0; i < personas.Count; i++)
        {
            PersonaFICCT p = personas[i];
            if (p == null) continue;
            p.Decir("¡Gracias!", new Color(0.35f, 1f, 0.55f), 2.7f);
            // Cruzan la puerta y salen de la cabina; luego evacúan cada una hacia la escalera.
            Vector3 salida = new Vector3(29.5f + (i - 1) * 0.65f, 11.1f, 8.15f);
            Vector3 pasillo = new Vector3(28.2f + i * 0.3f, 11.1f, 9.4f);
            p.SalirPorRuta(new[] { salida, pasillo }, new Vector3(38f, 0f, -6.5f), 1.8f, i * 0.35f);
        }
        g.CompletarMision(Id, "Abriste el ascensor: tres alumnas salieron y evacúan el edificio.");
    }
}

public class MisionLlave : MisionFICCT
{
    const string NombrePuerta = "Muro_Aula1_Sur_PuertaPivote";
    readonly Vector3 llavePos = new Vector3(14.15f, 7.4f + 0.76f + 0.08f, 3.7f);
    readonly Vector3 puertaPos = new Vector3(40.9f, 7.4f, 11.4f);
    readonly Vector3 destinoEvacuacion = new Vector3(38f, 0f, -6.5f);
    ObjetoRecogibleFICCT llave;
    PuertaInteractiva puerta;
    PersonaEvacuando persona;
    bool abierta;
    bool llaveTomada;

    public MisionLlave(int id) : base(id, "Puerta cerrada en el Aula 1", "Ve por la llave que está sobre la mesa del Vicedecanato (P2). Llévala a la puerta cerrada del Aula 1 y pulsa [E] para abrirla.") { }

    public override void Activar(GestorPartidaFICCT g)
    {
        base.Activar(g);
        GameObject mesa = GameObject.Find("Mesa_Reunion_Vicedecanato_P2");
        Vector3 encimaMesa = mesa != null ? mesa.transform.position + Vector3.up * (mesa.transform.localScale.y * 0.5f + 0.12f) : llavePos;
        llave = ObjetoRecogibleFICCT.Crear(TipoObjetoFICCT.Llave, encimaMesa);
        puerta = BuscarPuerta();
        if (puerta != null) puerta.ForzarEstado(false, true);
        persona = EncontrarPersona();
        if (persona != null)
        {
            persona.Encerrar();
            persona.AsignarPuntoEncuentroSiFalta(null, null);
        }
    }

    public override void Tick(GestorPartidaFICCT g, Transform j, InventarioFICCT inv)
    {
        if (abierta) return;
        if (inv.tieneLlave) llaveTomada = true;
        bool cercaPuerta = g.Cerca(puertaPos, 3.2f);
        if (llaveTomada && cercaPuerta)
        {
            g.MostrarEstadoMision("[E] Abrir");
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && puerta != null)
                g.AbrirPuertaConLlave(puerta);
        }
        else if (llaveTomada && g.Cerca(puertaPos, 5.5f))
            g.MostrarEstadoMision("Acércate a Muro_Aula1_Sur_HojaMadera y pulsa [E] para abrir.");
    }

    public bool AbrirPuerta(GestorPartidaFICCT g, InventarioFICCT inv, PuertaInteractiva puertaSolicitada)
    {
        if (abierta || !llaveTomada || puerta == null || puertaSolicitada != puerta) return false;
        abierta = true;
        puerta.DesbloquearYAbrir();
        if (llave != null) Object.Destroy(llave.gameObject);
        if (persona != null)
        {
            persona.MostrarEtiqueta("¡Gracias!", new Color(0.3f, 1f, 0.5f));
            persona.AsignarPuntoEncuentroSiFalta(GameObject.Find("PuntoEncuentro")?.transform, g.transform);
            persona.LiberarYEvacuar();
        }
        g.CompletarMision(Id, "Abriste la puerta del Aula 1 y Persona_10 salió para evacuar.");
        return true;
    }

    PuertaInteractiva BuscarPuerta()
    {
        foreach (PuertaInteractiva p in Object.FindObjectsByType<PuertaInteractiva>(FindObjectsSortMode.None))
            if (p != null && p.name == NombrePuerta) return p;
        return null;
    }

    PersonaEvacuando EncontrarPersona()
    {
        foreach (PersonaEvacuando p in Object.FindObjectsByType<PersonaEvacuando>(FindObjectsSortMode.None))
            if (p != null && p.name == "Persona_10_P2_Aula201_202") return p;
        return null;
    }
}


public class MisionColgando : MisionFICCT
{
    readonly Vector3 pos; int x; float tiempo; PersonaFICCT persona;
    public MisionColgando(int id, Vector3 p) : base(id, "Persona colgando en el 1.er piso", "Pulsa [X] repetidamente en menos de 5 segundos para subirla.") { pos = p; }
    public override void Activar(GestorPartidaFICCT g) { base.Activar(g); persona = PersonaFICCT.Crear("Persona_Colgando", pos + Vector3.down * 0.4f, new Color(0.8f, 0.25f, 0.2f)); }
    public override void Tick(GestorPartidaFICCT g, Transform j, InventarioFICCT inv)
    {
        if (!g.Cerca(pos, 3f)) return;
        tiempo += Time.deltaTime;
        g.ActualizarBarra(x / 10f);
        if (Keyboard.current != null && Keyboard.current.xKey.wasPressedThisFrame) x++;
        if (x >= 10) { if (persona != null) persona.Evacuar(new Vector3(38f, 0f, -6.5f)); g.CompletarMision(Id, "La persona fue subida y rescatada."); }
        else if (tiempo > 5f) { if (persona != null) Object.Destroy(persona.gameObject); g.FallarMision(Id, "La persona cayó desde la azotea."); }
    }
}
