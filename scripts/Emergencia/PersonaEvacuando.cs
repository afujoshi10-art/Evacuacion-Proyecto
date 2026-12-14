using TMPro;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Controla el movimiento con NavMesh de cada persona antes y durante la emergencia:
/// - Antes de la alarma: patrulla aulas, pasillos y zonas comunes con pausas y velocidades variadas.
/// - Al sonar la alarma: evacúa al punto de encuentro de forma directa, por ruta alterna,
///   o queda desorientada / quieta esperando a que el jugador se acerque y la guíe hacia la salida.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class PersonaEvacuando : MonoBehaviour
{
    public enum ComportamientoAlarma
    {
        EvacuacionDirecta,
        RutaAlterna,
        DesorientadaHastaGuia,
        QuietaHastaGuia
    }

    enum EstadoPersona
    {
        RutinaPreAlarma,
        EvacuandoRutaAlterna,
        EvacuandoAPunto,
        EsperandoGuia,
        SiguiendoJugador,
        IntentandoAscensor,
        Encerrada,
        Llegado
    }

    [Header("Referencias")]
    [SerializeField] Transform puntoEncuentro;
    [SerializeField] Transform cuerpo;
    [SerializeField] Transform jugador;

    [Header("Animación de caminata")]
    [SerializeField] float alturaRebote = 0.12f;
    [SerializeField] float pasosPorSegundo = 3f;

    [Header("Actividad antes de la alarma")]
    [SerializeField] float velocidadRutina = 2.1f;
    [SerializeField] float tiempoEsperaMin = 0.8f;
    [SerializeField] float tiempoEsperaMax = 2.4f;
    [SerializeField] Vector3[] puntosRutina;

    [Header("Sentado rindiendo examen (auditorio)")]
    [SerializeField] bool sentadoExamen = false;
    [SerializeField] float rumboSentado = 180f;      // mirando al escenario (-Z)
    [SerializeField] float bajadaSentado = 0.42f;    // cuánto baja el cuerpo al sentarse
    [SerializeField] Vector2 demoraLevantarse = new Vector2(0.3f, 1.6f);

    bool estaSentado;
    Vector3 posicionCuerpoDePie;
    AnimacionMinecraft animacion;

    [Header("Comportamiento en alarma")]
    [SerializeField] ComportamientoAlarma comportamientoAlarma = ComportamientoAlarma.EvacuacionDirecta;
    [SerializeField] float velocidadEvacuacion = 4.5f;
    [SerializeField] Vector3[] puntosEvacuacionIntermedios;
    [SerializeField] Vector3 offsetEncuentro;
    [SerializeField] float distanciaGuia = 3.5f;

    [Header("Rescate (misiones)")]
    [SerializeField] bool requiereRescate = false;
    [SerializeField] bool herido = false;
    [SerializeField] float velocidadHerido = 2.8f;

    [Header("Apariencia")]
    [SerializeField] bool usarColorPersonalizado = false;
    [SerializeField] Color colorPersona = new Color(0.22f, 0.45f, 0.80f);

    NavMeshAgent agente;
    Vector3 posicionCuerpoBase;
    EstadoPersona estado = EstadoPersona.RutinaPreAlarma;
    int indiceRutina;
    int indiceRutaAlterna;
    float temporizadorEspera;
    float temporizadorDesorientado;
    float temporizadorSeguir;
    float temporizadorRecalculo;
    Vector3 centroDesorientado;
    TextMeshPro etiquetaEstado;
    Transform camaraPrincipal;

    static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");

    public Transform PuntoEncuentro => puntoEncuentro;
    public bool RequiereRescate => requiereRescate;
    public bool EsHerido => herido;
    public bool PuedeSerRescatado => requiereRescate && estado == EstadoPersona.EsperandoGuia;
    public bool EstaASalvo => estado == EstadoPersona.Llegado;
    public bool EstaEvacuando => estado == EstadoPersona.EvacuandoAPunto || estado == EstadoPersona.EvacuandoRutaAlterna;
    public bool EstaEncerrada => estado == EstadoPersona.Encerrada;

    // Modo pánico del juego FICCT: todos (salvo misiones de rescate) corren directo a la salida.
    public static bool ModoPanico;
    const float VelocidadPanico = 6.2f;
    const float ProbabilidadAscensor = 0.3f;
    bool intentoAscensorHecho;
    bool avisoAscensorVisto;
    float temporizadorAscensor;
    float temporizadorAtasco;

    // Llamado por GestorSimulacro: convierte a esta persona en una misión de rescate con [E].
    public void ConfigurarRescate(bool esHerido)
    {
        requiereRescate = true;
        herido = esHerido;
        comportamientoAlarma = ComportamientoAlarma.QuietaHastaGuia;
        if (herido)
        {
            // Postura inclinada (lesionado) sobre el modelo visual
            foreach (Transform hijo in transform)
            {
                if (hijo == cuerpo || hijo.name.Contains("Modelo") || hijo.name.Contains("Minecraft"))
                    hijo.localRotation = Quaternion.Euler(0f, 0f, 12f) * hijo.localRotation;
            }
        }
    }

    public void LiberarYEvacuar()
    {
        if (estado != EstadoPersona.Encerrada) return;
        intentoAscensorHecho = true;
        if (agente != null && !agente.enabled) agente.enabled = true;
        AsegurarEnNavMesh();
        if (!agente.isOnNavMesh) return;
        IniciarEvacuacionDirecta();
    }

    public void Encerrar()
    {
        CancelInvoke();
        StopAllCoroutines();
        estaSentado = false;
        estado = EstadoPersona.Encerrada;
        agente.enabled = false;
        MostrarEtiqueta("¡Estoy encerrada!", new Color(1f, 0.65f, 0.15f));
    }

    // Llamado por ControladorRescate cuando el jugador pulsa [E] junto a la persona.
    // Una vez liberada (atrapada o herida) ya no sigue al jugador: evacúa sola como los demás,
    // baja por las escaleras hasta planta baja y va al punto de encuentro.
    public bool Rescatar()
    {
        if (!PuedeSerRescatado) return false;
        MostrarEtiqueta(herido ? "¡Gracias! Bajo como pueda..." : "¡Gracias! Voy a la salida", new Color(0.3f, 1f, 0.45f));
        intentoAscensorHecho = true; // rescatados: directo a las escaleras, sin pasar por el ascensor
        IniciarEvacuacionDirecta();
        return true;
    }

    // Llamado por GestorPartidaFICCT al pulsar COMENZAR: completa referencias que falten en la escena.
    public void AsignarPuntoEncuentroSiFalta(Transform punto, Transform jugadorEscena)
    {
        if (puntoEncuentro == null && punto != null) puntoEncuentro = punto;
        if (jugador == null && jugadorEscena != null) jugador = jugadorEscena;
    }

    void EmpezarASeguirJugador()
    {
        estado = EstadoPersona.SiguiendoJugador;
        ConfigurarVelocidad(herido ? velocidadHerido : Mathf.Max(velocidadEvacuacion, 4.8f), true);
        agente.stoppingDistance = 1.9f;
        temporizadorSeguir = 0f;
        MostrarEtiqueta(herido ? "Herido: te sigo despacio..." : "¡Gracias! Siguiéndote...", new Color(0.25f, 0.9f, 1f));
    }

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        if (cuerpo != null)
        {
            posicionCuerpoBase = cuerpo.localPosition;
            AplicarColor();
        }
    }

    void Start()
    {
        if (jugador == null)
        {
            ControladorPrimeraPersona controlador = FindAnyObjectByType<ControladorPrimeraPersona>();
            if (controlador != null) jugador = controlador.transform;
        }

        if (Camera.main != null) camaraPrincipal = Camera.main.transform;

        if (sentadoExamen)
        {
            Sentarse();
            return;
        }

        AsegurarEnNavMesh();
        if (estado == EstadoPersona.Encerrada)
        {
            if (agente != null && agente.isOnNavMesh) agente.ResetPath();
            return;
        }
        ConfigurarVelocidad(velocidadRutina, true);

        if (puntosRutina != null && puntosRutina.Length > 0)
        {
            indiceRutina = Random.Range(0, puntosRutina.Length);
            MoverHacia(puntosRutina[indiceRutina]);
        }
    }

    // Invocado por el UnityEvent alIniciarEmergencia del GestorEmergencia.
    public void Evacuar()
    {
        if (estado != EstadoPersona.RutinaPreAlarma) return;

        if (estaSentado)
        {
            // Reacción humana: cada alumno tarda un poco distinto en levantarse
            if (!IsInvoking(nameof(LevantarseYEvacuar)))
                Invoke(nameof(LevantarseYEvacuar), ModoPanico
                    ? Random.Range(0.1f, 0.6f)
                    : Random.Range(demoraLevantarse.x, demoraLevantarse.y));
            return;
        }

        EjecutarComportamientoAlarma();
    }

    void Sentarse()
    {
        estaSentado = true;
        if (agente != null) agente.enabled = false;
        transform.rotation = Quaternion.Euler(0f, rumboSentado, 0f);
        if (cuerpo != null)
        {
            posicionCuerpoDePie = posicionCuerpoBase;
            posicionCuerpoBase = posicionCuerpoDePie + Vector3.down * bajadaSentado;
            cuerpo.localPosition = posicionCuerpoBase;
        }
        animacion = GetComponentInChildren<AnimacionMinecraft>();
        if (animacion != null) animacion.Sentado = true;
    }

    void LevantarseYEvacuar()
    {
        if (!estaSentado) return;
        estaSentado = false;
        if (cuerpo != null)
        {
            posicionCuerpoBase = posicionCuerpoDePie;
            cuerpo.localPosition = posicionCuerpoBase;
        }
        if (animacion != null) animacion.Sentado = false;

        if (agente != null)
        {
            Vector3 destino = transform.position;
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
                destino = hit.position;
            transform.position = destino;
            agente.enabled = true;
            if (agente.isOnNavMesh) agente.Warp(destino);
        }
        AsegurarEnNavMesh();
        EjecutarComportamientoAlarma();
    }

    void EjecutarComportamientoAlarma()
    {
        if (ModoPanico && !requiereRescate)
        {
            IniciarEvacuacionDirecta();
            return;
        }

        switch (comportamientoAlarma)
        {
            case ComportamientoAlarma.EvacuacionDirecta:
                IniciarEvacuacionDirecta();
                break;

            case ComportamientoAlarma.RutaAlterna:
                if (puntosEvacuacionIntermedios != null && puntosEvacuacionIntermedios.Length > 0)
                {
                    estado = EstadoPersona.EvacuandoRutaAlterna;
                    indiceRutaAlterna = 0;
                    ConfigurarVelocidad(velocidadEvacuacion, false);
                    MoverHacia(puntosEvacuacionIntermedios[0]);
                }
                else
                {
                    IniciarEvacuacionDirecta();
                }
                break;

            case ComportamientoAlarma.DesorientadaHastaGuia:
            case ComportamientoAlarma.QuietaHastaGuia:
                estado = EstadoPersona.EsperandoGuia;
                centroDesorientado = transform.position;
                temporizadorDesorientado = 0.2f;
                if (comportamientoAlarma == ComportamientoAlarma.QuietaHastaGuia && agente.isOnNavMesh)
                {
                    agente.ResetPath();
                }
                ConfigurarVelocidad(1.5f, true);
                if (requiereRescate)
                {
                    MostrarEtiqueta(herido ? "¡HERIDO!\nPulsa [E] para ayudar" : "¡ATRAPADO!\nPulsa [E] para ayudar",
                        new Color(1f, 0.3f, 0.25f));
                }
                else
                {
                    MostrarEtiqueta(
                        comportamientoAlarma == ComportamientoAlarma.QuietaHastaGuia
                            ? "¡ASUSTADO!\nAcércate para guiar"
                            : "¡DESORIENTADO!\nAcércate para guiar",
                        new Color(1f, 0.65f, 0.1f));
                }
                break;
        }
    }

    void Update()
    {
        ActualizarEstado();
        ActualizarAnimacionRebote();
        ActualizarEtiquetaMirandoCamara();
    }

    void ActualizarEstado()
    {
        if (agente == null || !agente.isOnNavMesh) return;

        if (EstaEvacuando || estado == EstadoPersona.IntentandoAscensor) VerificarAtasco();

        switch (estado)
        {
            case EstadoPersona.IntentandoAscensor:
                temporizadorAscensor += Time.deltaTime;
                if (!avisoAscensorVisto && (HaLlegadoADestino() || temporizadorAscensor > 10f))
                {
                    avisoAscensorVisto = true;
                    temporizadorAscensor = 0f;
                    agente.ResetPath();
                    MostrarEtiqueta("¡El ascensor no funciona! A las escaleras", new Color(1f, 0.35f, 0.25f));
                }
                else if (avisoAscensorVisto && temporizadorAscensor > 1.2f)
                {
                    IniciarEvacuacionDirecta();
                }
                break;

            case EstadoPersona.RutinaPreAlarma:
                ActualizarPatrulla();
                break;

            case EstadoPersona.EvacuandoRutaAlterna:
                VerificarRecalculoPorObstaculo(puntosEvacuacionIntermedios[indiceRutaAlterna]);
                if (HaLlegadoADestino())
                {
                    indiceRutaAlterna++;
                    if (indiceRutaAlterna < puntosEvacuacionIntermedios.Length)
                    {
                        MoverHacia(puntosEvacuacionIntermedios[indiceRutaAlterna]);
                    }
                    else
                    {
                        IniciarEvacuacionDirecta();
                    }
                }
                break;

            case EstadoPersona.EvacuandoAPunto:
                if (puntoEncuentro != null)
                {
                    VerificarRecalculoPorObstaculo(puntoEncuentro.position + offsetEncuentro);
                }
                if (HaLlegadoADestino())
                {
                    estado = EstadoPersona.Llegado;
                    if (etiquetaEstado != null) etiquetaEstado.gameObject.SetActive(false);
                    GestorSimulacro.NotificarPersonaASalvo(this);
                }
                break;

            case EstadoPersona.EsperandoGuia:
                if (comportamientoAlarma == ComportamientoAlarma.DesorientadaHastaGuia)
                {
                    temporizadorDesorientado -= Time.deltaTime;
                    if (temporizadorDesorientado <= 0f || HaLlegadoADestino())
                    {
                        Vector2 azar = Random.insideUnitCircle * 2.0f;
                        Vector3 puntoConfuso = centroDesorientado + new Vector3(azar.x, 0f, azar.y);
                        MoverHacia(puntoConfuso, 2.5f);
                        temporizadorDesorientado = Random.Range(1.2f, 2.2f);
                    }
                }
                else
                {
                    // Persona quieta mirando nerviosa alrededor
                    transform.Rotate(0f, Mathf.Sin(Time.time * 2.4f) * 35f * Time.deltaTime, 0f);
                }

                // Las personas de misión solo siguen al jugador tras pulsar [E]
                if (!requiereRescate && JugadorCercaParaGuiar())
                {
                    EmpezarASeguirJugador();
                }
                break;

            case EstadoPersona.SiguiendoJugador:
                if (jugador != null)
                {
                    temporizadorSeguir -= Time.deltaTime;
                    if (temporizadorSeguir <= 0f)
                    {
                        MoverHacia(jugador.position, 4.0f);
                        temporizadorSeguir = 0.25f;
                    }
                }

                // Cuando ya salió a la zona segura de Planta Baja o está cerca del punto de encuentro, termina solo
                bool enExteriorPlantaBaja = transform.position.y < 1.2f && transform.position.z < 1.2f;
                bool cercaEncuentro = puntoEncuentro != null && Vector3.Distance(transform.position, puntoEncuentro.position) < 14.0f;
                if (enExteriorPlantaBaja || cercaEncuentro)
                {
                    MostrarEtiqueta("¡A salvo!", new Color(0.3f, 1f, 0.45f));
                    IniciarEvacuacionDirecta();
                }
                break;
        }
    }

    void ActualizarPatrulla()
    {
        if (estaSentado) return;
        if (puntosRutina == null || puntosRutina.Length == 0) return;

        if (temporizadorEspera > 0f)
        {
            temporizadorEspera -= Time.deltaTime;
            if (temporizadorEspera <= 0f)
            {
                indiceRutina = (indiceRutina + 1) % puntosRutina.Length;
                MoverHacia(puntosRutina[indiceRutina]);
            }
            return;
        }

        if (HaLlegadoADestino())
        {
            temporizadorEspera = Random.Range(tiempoEsperaMin, tiempoEsperaMax);
        }
    }

    void IniciarEvacuacionDirecta()
    {
        if (IntentarIrAlAscensor()) return;
        estado = EstadoPersona.EvacuandoAPunto;
        ConfigurarVelocidad(herido ? velocidadHerido : velocidadEvacuacion, true);
        agente.stoppingDistance = 0.8f;
        agente.autoBraking = true;
        if (ModoPanico && !herido)
        {
            // Corren en pánico y se abren paso entre la multitud
            agente.speed = Mathf.Max(agente.speed, VelocidadPanico);
            agente.acceleration = Mathf.Max(agente.acceleration, 14f);
            agente.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            agente.avoidancePriority = Random.Range(20, 80); // prioridades distintas: se empujan sin bloquearse

        }

        if (puntoEncuentro != null)
        {
            MoverHacia(puntoEncuentro.position + offsetEncuentro, 4.0f);
        }
    }

    // Invocado cuando un NavMeshObstacle con carve bloquea una salida/pasillo durante la emergencia.
    public void RecalcularRutaEvacuacion()
    {
        if (agente == null || !agente.isOnNavMesh) return;

        if (estado == EstadoPersona.EvacuandoAPunto && puntoEncuentro != null)
        {
            MoverHacia(puntoEncuentro.position + offsetEncuentro, 4.0f);
        }
        else if (estado == EstadoPersona.EvacuandoRutaAlterna)
        {
            // Si el punto intermedio quedó bloqueado, pasa directo a recalcular hacia el punto de encuentro.
            IniciarEvacuacionDirecta();
        }
    }

    void VerificarRecalculoPorObstaculo(Vector3 destinoActual)
    {
        temporizadorRecalculo -= Time.deltaTime;
        if (temporizadorRecalculo > 0f) return;
        temporizadorRecalculo = 1.0f;

        if (!agente.pathPending && (!agente.hasPath || agente.pathStatus != NavMeshPathStatus.PathComplete))
        {
            if (estado == EstadoPersona.EvacuandoRutaAlterna && puntoEncuentro != null)
            {
                IniciarEvacuacionDirecta();
            }
            else
            {
                MoverHacia(destinoActual, 4.0f);
            }
        }
    }

    // En pánico, ~30% de quienes están en pisos altos corren primero al ascensor y luego corrigen.
    bool IntentarIrAlAscensor()
    {
        if (intentoAscensorHecho) return false;
        intentoAscensorHecho = true;
        if (!ModoPanico || requiereRescate || herido || agente == null || !agente.isOnNavMesh) return false;
        if (transform.position.y < 2f || Random.value > ProbabilidadAscensor) return false;

        float yPiso = Mathf.Round(transform.position.y / 3.7f) * 3.7f;
        estado = EstadoPersona.IntentandoAscensor;
        ConfigurarVelocidad(VelocidadPanico, true);
        agente.stoppingDistance = 0.9f;
        temporizadorAscensor = 0f;
        avisoAscensorVisto = false;
        MoverHacia(new Vector3(29.5f + Random.Range(-2.5f, 2.5f), yPiso, 8.3f), 3.0f);
        MostrarEtiqueta("¡Al ascensor!", new Color(1f, 0.8f, 0.2f));
        return true;
    }

    // Si lleva 2.5 s casi quieta lejos de su destino, se corre un poco y recalcula la ruta.
    void VerificarAtasco()
    {
        if (agente.pathPending || !agente.hasPath || agente.remainingDistance <= agente.stoppingDistance + 0.5f) { temporizadorAtasco = 0f; return; }
        if (agente.velocity.sqrMagnitude > 0.09f) { temporizadorAtasco = 0f; return; }
        temporizadorAtasco += Time.deltaTime;
        if (temporizadorAtasco < 2.5f) return;
        temporizadorAtasco = 0f;

        Vector3 destino = agente.destination;
        Vector2 azar = Random.insideUnitCircle.normalized * 0.6f;
        Vector3 candidato = transform.position + new Vector3(azar.x, 0f, azar.y);
        if (NavMesh.SamplePosition(candidato, out NavMeshHit hit, 1.0f, NavMesh.AllAreas)
            && !NavMesh.Raycast(transform.position, hit.position, out _, NavMesh.AllAreas))
        {
            agente.Warp(hit.position);
        }
        agente.ResetPath();
        MoverHacia(destino, 4.0f);
    }

    bool JugadorCercaParaGuiar()
    {
        if (jugador == null) return false;
        float dy = Mathf.Abs(transform.position.y - jugador.position.y);
        if (dy > 2.4f) return false;
        return Vector3.Distance(transform.position, jugador.position) <= distanciaGuia;
    }

    bool HaLlegadoADestino()
    {
        if (agente.pathPending) return false;
        if (!agente.hasPath) return true;
        return agente.remainingDistance <= agente.stoppingDistance + 0.15f;
    }

    void ConfigurarVelocidad(float vel, bool autoBraking)
    {
        agente.speed = vel;
        agente.acceleration = Mathf.Max(8f, vel * 2.8f);
        agente.autoBraking = autoBraking;
    }

    void AsegurarEnNavMesh()
    {
        if (agente.isOnNavMesh) return;
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3.0f, NavMesh.AllAreas))
        {
            agente.Warp(hit.position);
        }
    }

    void MoverHacia(Vector3 destino, float radioMuestreo = 2.0f)
    {
        if (!agente.isOnNavMesh) return;
        if (NavMesh.SamplePosition(destino, out NavMeshHit hit, radioMuestreo, NavMesh.AllAreas))
        {
            agente.SetDestination(hit.position);
        }
        else
        {
            agente.SetDestination(destino);
        }
    }

    void ActualizarAnimacionRebote()
    {
        if (cuerpo == null || agente == null || estaSentado || !agente.enabled) return;
        float velMax = Mathf.Max(0.1f, agente.speed);
        float rapidez = Mathf.Clamp01(agente.velocity.magnitude / velMax);
        float rebote = Mathf.Abs(Mathf.Sin(Time.time * pasosPorSegundo * Mathf.PI)) * alturaRebote * rapidez;
        cuerpo.localPosition = posicionCuerpoBase + Vector3.up * rebote;
    }

    public void MostrarEtiqueta(string texto, Color color)
    {
        if (etiquetaEstado == null)
        {
            GameObject go = new GameObject("IndicadorEstado");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            etiquetaEstado = go.AddComponent<TextMeshPro>();
            etiquetaEstado.alignment = TextAlignmentOptions.Center;
            etiquetaEstado.fontSize = 2.6f;
            etiquetaEstado.rectTransform.sizeDelta = new Vector2(4.5f, 1.4f);
        }

        etiquetaEstado.gameObject.SetActive(true);
        etiquetaEstado.text = texto;
        etiquetaEstado.color = color;
    }

    void ActualizarEtiquetaMirandoCamara()
    {
        if (etiquetaEstado == null || !etiquetaEstado.gameObject.activeSelf) return;
        if (camaraPrincipal == null && Camera.main != null) camaraPrincipal = Camera.main.transform;
        if (camaraPrincipal != null)
        {
            etiquetaEstado.transform.rotation = Quaternion.LookRotation(etiquetaEstado.transform.position - camaraPrincipal.position);
        }
    }

    void AplicarColor()
    {
        if (!usarColorPersonalizado || cuerpo == null) return;
        Renderer r = cuerpo.GetComponent<Renderer>();
        if (r == null) return;
        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        r.GetPropertyBlock(mpb);
        mpb.SetColor(PropBaseColor, colorPersona);
        r.SetPropertyBlock(mpb);
    }
}
