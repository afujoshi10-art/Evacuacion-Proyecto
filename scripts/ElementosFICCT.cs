using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using System.Collections;
using TMPro;

// Utilidades compartidas del modo juego FICCT: materiales, fuego, objetos recogibles, inventario y personas.
public static class UtilFICCT
{
    public const float AlturaPiso = 3.7f;
    static Texture2D texturaSuave;

    public static int PisoDe(float y) => Mathf.Max(0, Mathf.RoundToInt(y / AlturaPiso));

    public static Material Material(Color color, Color? emision = null)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        Material m = new Material(s);
        m.color = color;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (emision.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emision.Value);
        }
        return m;
    }

    static Texture2D TexturaSuave()
    {
        if (texturaSuave != null) return texturaSuave;
        const int n = 64;
        texturaSuave = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01(1f - d);
                texturaSuave.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        texturaSuave.Apply();
        return texturaSuave;
    }

    public static Material MaterialParticula(bool aditivo)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (s == null) s = Shader.Find("Sprites/Default");
        Material m = new Material(s);
        m.mainTexture = TexturaSuave();
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", TexturaSuave());
        if (m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", aditivo ? 2f : 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)(aditivo ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
        }
        return m;
    }

    public static Vector3 AlSuelo(Vector3 p)
    {
        if (NavMesh.SamplePosition(p, out NavMeshHit h, 2.5f, NavMesh.AllAreas)) return h.position;
        if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out RaycastHit r, 4f, ~0, QueryTriggerInteraction.Ignore)) return r.point;
        return p;
    }

    public static GameObject Primitiva(PrimitiveType tipo, string nombre, Vector3 pos, Vector3 escala, Color color, bool conCollider = true, Color? emision = null)
    {
        GameObject go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        go.transform.position = pos;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = Material(color, emision);
        if (!conCollider) Object.Destroy(go.GetComponent<Collider>());
        return go;
    }
}

// Foco de fuego: llamas, humo y luz. Daña al jugador cercano (lo gestiona SaludJugador por proximidad) y se apaga con el extintor.
public class FuegoFICCT : MonoBehaviour
{
    public static readonly System.Collections.Generic.List<FuegoFICCT> Todos = new System.Collections.Generic.List<FuegoFICCT>();
    public float intensidad = 1f;
    ParticleSystem llamas, humo;
    Light luz;

    public bool Apagado => intensidad <= 0f;

    public static FuegoFICCT Crear(Vector3 pos)
    {
        GameObject go = new GameObject("FuegoFICCT");
        go.transform.position = pos;
        return go.AddComponent<FuegoFICCT>();
    }

    void Awake()
    {
        llamas = CrearSistema("Llamas", true, new Color(1f, 0.55f, 0.1f), 1.0f, 0.6f, 40f, 2.2f);
        humo = CrearSistema("Humo", false, new Color(0.15f, 0.15f, 0.15f, 0.6f), 3.5f, 1.6f, 12f, 1.2f);
        humo.transform.localPosition = Vector3.up * 1.2f;
        GameObject l = new GameObject("Luz");
        l.transform.SetParent(transform, false);
        l.transform.localPosition = Vector3.up * 0.8f;
        luz = l.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = new Color(1f, 0.5f, 0.15f);
        luz.range = 6f;
        Todos.Add(this);
    }

    void OnDestroy() => Todos.Remove(this);

    ParticleSystem CrearSistema(string nombre, bool aditivo, Color color, float vida, float tam, float tasa, float vel)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(transform, false);
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.startLifetime = vida;
        main.startSize = tam;
        main.startSpeed = vel;
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission;
        em.rateOverTime = tasa;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 12f;
        sh.radius = 0.4f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, aditivo ? 1f : 0.5f, 1f, aditivo ? 0.3f : 1.6f));
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = UtilFICCT.MaterialParticula(aditivo);
        ps.Play();
        return ps;
    }

    public void Apagar(float cantidad)
    {
        intensidad -= cantidad;
        if (intensidad <= 0f) { Destroy(gameObject); return; }
        transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, intensidad);
    }

    void Update()
    {
        if (luz != null) luz.intensity = (2.2f + Mathf.PerlinNoise(Time.time * 6f, transform.position.x) * 1.5f) * intensidad;
    }
}

public enum TipoObjetoFICCT { Extintor, Llave, Mochila }

// Objeto recogible del modo juego.
public class ObjetoRecogibleFICCT : MonoBehaviour
{
    public static readonly System.Collections.Generic.List<ObjetoRecogibleFICCT> Todos = new System.Collections.Generic.List<ObjetoRecogibleFICCT>();
    public TipoObjetoFICCT tipo;

    public static ObjetoRecogibleFICCT Crear(TipoObjetoFICCT tipo, Vector3 pos)
    {
        GameObject go;
        switch (tipo)
        {
            case TipoObjetoFICCT.Extintor:
                go = UtilFICCT.Primitiva(PrimitiveType.Cylinder, "Extintor", pos + Vector3.up * 0.35f, new Vector3(0.22f, 0.35f, 0.22f), new Color(0.8f, 0.05f, 0.05f), false);
                break;
            case TipoObjetoFICCT.Llave:
                go = UtilFICCT.Primitiva(PrimitiveType.Cube, "Llave", pos + Vector3.up * 0.1f, new Vector3(0.25f, 0.05f, 0.08f), new Color(1f, 0.85f, 0.2f), false, new Color(0.6f, 0.5f, 0.1f));
                break;
            default:
                go = UtilFICCT.Primitiva(PrimitiveType.Cube, "Mochila", pos + Vector3.up * 0.25f, new Vector3(0.4f, 0.5f, 0.25f), new Color(0.1f, 0.3f, 0.7f), false);
                break;
        }
        ObjetoRecogibleFICCT o = go.AddComponent<ObjetoRecogibleFICCT>();
        o.tipo = tipo;
        return o;
    }

    void OnEnable() => Todos.Add(this);
    void OnDisable() => Todos.Remove(this);
    void Update() => transform.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
}

// Inventario del jugador: [E] recoger, mantener clic izquierdo o [C] para usar el extintor.
public class InventarioFICCT : MonoBehaviour
{
    public bool tieneExtintor, tieneLlave, tieneMochila;
    public float cargaExtintor;
    public const float CargaMaxima = 12f;
    public string Pista { get; private set; } = "";
    public bool Rociando { get; private set; }
    Transform camara;
    ParticleSystem chorro;
    // Extintores y fuegos colocados en la escena por el constructor del edificio (sistema clásico).
    ExtintorRecogible[] extintoresEscena = new ExtintorRecogible[0];
    Fuego[] fuegosEscena = new Fuego[0];
    const float DistanciaRecogerEscena = 2.6f;
    const float PotenciaFuegoEscena = 1.15f;

    void Start()
    {
        Camera c = GetComponentInChildren<Camera>();
        camara = c != null ? c.transform : (Camera.main != null ? Camera.main.transform : transform);
        GameObject go = new GameObject("ChorroExtintor");
        go.transform.SetParent(camara, false);
        go.transform.localPosition = new Vector3(0.25f, -0.3f, 0.5f);
        chorro = go.AddComponent<ParticleSystem>();
        chorro.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = chorro.main;
        main.startLifetime = 0.6f; main.startSpeed = 9f; main.startSize = 0.35f;
        main.startColor = new Color(0.95f, 0.95f, 1f, 0.7f);
        var sh = chorro.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 10f; sh.radius = 0.05f;
        var em = chorro.emission; em.rateOverTime = 80f;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = UtilFICCT.MaterialParticula(false);

        extintoresEscena = FindObjectsByType<ExtintorRecogible>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        fuegosEscena = FindObjectsByType<Fuego>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    }

    ExtintorRecogible ExtintorEscenaCercano()
    {
        ExtintorRecogible mejor = null;
        float mejorDist = DistanciaRecogerEscena;
        for (int i = 0; i < extintoresEscena.Length; i++)
        {
            ExtintorRecogible e = extintoresEscena[i];
            if (e == null || !e.EstaDisponible) continue;
            Vector3 p = e.transform.position;
            if (Mathf.Abs(p.y - transform.position.y) > 2f) continue; // solo del mismo piso
            float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(transform.position.x, transform.position.z));
            if (d < mejorDist) { mejorDist = d; mejor = e; }
        }
        return mejor;
    }

    void Update()
    {
        Pista = "";
        if (Time.timeScale <= 0f) { DetenerChorro(); return; }
        ObjetoRecogibleFICCT cercano = null;
        float mejor = 2f;
        foreach (var o in ObjetoRecogibleFICCT.Todos)
        {
            float d = Vector3.Distance(o.transform.position, transform.position);
            if (d < mejor) { mejor = d; cercano = o; }
        }
        Keyboard kb = Keyboard.current;
        bool teclaE = kb != null && kb.eKey.wasPressedThisFrame && !ControladorPuertas.EConsumidaEsteFrame;
        if (cercano != null)
        {
            Pista = "[E] Recoger " + cercano.tipo;
            if (teclaE) { ControladorPuertas.ConsumirE(); Recoger(cercano); }
        }
        else if (!tieneExtintor || cargaExtintor < CargaMaxima * 0.5f)
        {
            // Extintores de pared de la escena: también se recogen con [E] en el modo juego.
            ExtintorRecogible ext = ExtintorEscenaCercano();
            if (ext != null)
            {
                Pista = tieneExtintor ? "[E] Cambiar por un extintor lleno" : "[E] Recoger Extintor";
                if (teclaE)
                {
                    ControladorPuertas.ConsumirE();
                    ext.Recoger();
                    tieneExtintor = true;
                    cargaExtintor = CargaMaxima;
                }
            }
        }

        Mouse ms = Mouse.current;
        bool pulsado = (ms != null && ms.leftButton.isPressed) || (kb != null && kb.cKey.isPressed);
        bool usar = tieneExtintor && cargaExtintor > 0f && pulsado;
        if (usar)
        {
            cargaExtintor = Mathf.Max(0f, cargaExtintor - Time.deltaTime);
            if (!chorro.isPlaying) chorro.Play();
            Rociando = true;
            for (int i = FuegoFICCT.Todos.Count - 1; i >= 0; i--)
            {
                FuegoFICCT f = FuegoFICCT.Todos[i];
                Vector3 dir = f.transform.position + Vector3.up * 0.5f - camara.position;
                if (dir.magnitude < 5f && Vector3.Angle(camara.forward, dir) < 25f) f.Apagar(Time.deltaTime * 0.5f);
            }
            // Fuegos de la escena (sistema clásico): los pequeños se apagan, los grandes obligan a evacuar.
            for (int i = 0; i < fuegosEscena.Length; i++)
            {
                Fuego fe = fuegosEscena[i];
                if (fe == null || !fe.EstaEncendido) continue;
                Vector3 dir = fe.transform.position + Vector3.up * 0.5f - camara.position;
                if (dir.magnitude >= 5f || Vector3.Angle(camara.forward, dir) >= 25f) continue;
                if (fe.EsFuegoGrande) Pista = "¡FUEGO DEMASIADO GRANDE! El extintor no puede apagarlo — ¡EVACÚA!";
                else fe.IntentarApagar(PotenciaFuegoEscena * Time.deltaTime);
            }
            if (cargaExtintor <= 0f) tieneExtintor = false;
        }
        else DetenerChorro();
    }

    void DetenerChorro()
    {
        Rociando = false;
        if (chorro != null && chorro.isPlaying) chorro.Stop();
    }

    void Recoger(ObjetoRecogibleFICCT o)
    {
        switch (o.tipo)
        {
            case TipoObjetoFICCT.Extintor: tieneExtintor = true; cargaExtintor = CargaMaxima; break;
            case TipoObjetoFICCT.Llave: tieneLlave = true; break;
            case TipoObjetoFICCT.Mochila: tieneMochila = true; break;
        }
        Destroy(o.gameObject);
    }

    public string Resumen()
    {
        string s = "INVENTARIO\n";
        s += tieneMochila ? "- Mochila\n" : "";
        s += tieneLlave ? "- Llave oficina\n" : "";
        s += tieneExtintor ? $"- Extintor {Mathf.CeilToInt(cargaExtintor / CargaMaxima * 100f)}%\n" : "";
        return s;
    }
}

// Persona rescatada que camina hacia el punto de encuentro y desaparece al llegar o tras un tiempo.
// Admite escala (personas mas grandes), etiqueta flotante con texto fijo o dialogos temporales,
// y una ruta previa (p. ej. salir de la cabina del ascensor) antes de evacuar por NavMesh.
public class PersonaFICCT : MonoBehaviour
{
    public Vector3 destino;
    public bool caminando;
    public bool siguiendoRuta;
    public float tiempoMaximo = 120f; // tiempo suficiente para bajar los pisos hasta el punto de encuentro
    public float altura = 0.9f;       // media altura de la capsula (centro sobre el piso)
    public float escala = 1f;
    NavMeshAgent agente;
    float t;

    // Etiqueta flotante: objeto independiente (no hijo) para que la escala no deforme el texto.
    TextMeshPro etiqueta;
    string textoFijo;
    Color colorFijo = Color.white;
    float finDialogo;

    public static PersonaFICCT Crear(string nombre, Vector3 pos, Color color)
    {
        return Crear(nombre, pos, color, 1f);
    }

    // pos = punto del piso donde se apoya la persona.
    public static PersonaFICCT Crear(string nombre, Vector3 pos, Color color, float escala)
    {
        escala = Mathf.Max(0.3f, escala);
        Vector3 s = new Vector3(0.5f, 0.9f, 0.5f) * escala;
        GameObject go = UtilFICCT.Primitiva(PrimitiveType.Capsule, nombre, pos + Vector3.up * s.y, s, color);
        PersonaFICCT p = go.AddComponent<PersonaFICCT>();
        p.altura = s.y;
        p.escala = escala;
        return p;
    }

    // ---------- Etiqueta y dialogos ----------
    public void MostrarEtiqueta(string texto, Color color)
    {
        textoFijo = texto;
        colorFijo = color;
        AsegurarEtiqueta();
        if (Time.time >= finDialogo) AplicarTexto(textoFijo, colorFijo);
    }

    public void OcultarEtiqueta()
    {
        textoFijo = null;
        if (etiqueta != null && Time.time >= finDialogo) etiqueta.gameObject.SetActive(false);
    }

    public void Decir(string texto, float duracion = 2.5f)
    {
        Decir(texto, new Color(1f, 0.95f, 0.6f), duracion);
    }

    public void Decir(string texto, Color color, float duracion)
    {
        AsegurarEtiqueta();
        finDialogo = Time.time + duracion;
        AplicarTexto(texto, color);
    }

    void AsegurarEtiqueta()
    {
        if (etiqueta != null) return;
        GameObject go = new GameObject(name + "_Etiqueta");
        etiqueta = go.AddComponent<TextMeshPro>();
        etiqueta.alignment = TextAlignmentOptions.Center;
        etiqueta.fontSize = 2.6f;
        etiqueta.fontStyle = FontStyles.Bold;
        etiqueta.rectTransform.sizeDelta = new Vector2(4f, 1f);
        ActualizarPosicionEtiqueta();
    }

    void AplicarTexto(string texto, Color color)
    {
        if (etiqueta == null) return;
        etiqueta.gameObject.SetActive(!string.IsNullOrEmpty(texto));
        etiqueta.text = texto ?? "";
        etiqueta.color = color;
    }

    void ActualizarPosicionEtiqueta()
    {
        if (etiqueta == null) return;
        Transform et = etiqueta.transform;
        et.position = transform.position + Vector3.up * (altura + 0.45f);
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 dir = et.position - cam.transform.position;
            if (dir.sqrMagnitude > 0.0001f) et.rotation = Quaternion.LookRotation(dir);
        }
    }

    void LateUpdate()
    {
        if (etiqueta == null) return;
        if (finDialogo > 0f && Time.time >= finDialogo)
        {
            finDialogo = 0f;
            if (!string.IsNullOrEmpty(textoFijo)) AplicarTexto(textoFijo, colorFijo);
            else etiqueta.gameObject.SetActive(false);
        }
        ActualizarPosicionEtiqueta();
    }

    void OnDestroy()
    {
        if (etiqueta != null) Destroy(etiqueta.gameObject);
    }

    // ---------- Movimiento ----------
    // Recorre puntos (a nivel de piso) moviendo el transform y luego evacua por NavMesh.
    public void SalirPorRuta(Vector3[] ruta, Vector3 destinoFinal, float velocidad = 1.6f, float esperaInicial = 0f)
    {
        StopAllCoroutines();
        StartCoroutine(RutaYEvacuar(ruta, destinoFinal, velocidad, esperaInicial));
    }

    IEnumerator RutaYEvacuar(Vector3[] ruta, Vector3 destinoFinal, float velocidad, float esperaInicial)
    {
        siguiendoRuta = true;
        if (esperaInicial > 0f) yield return new WaitForSeconds(esperaInicial);
        if (ruta != null)
        {
            foreach (Vector3 p in ruta)
            {
                Vector3 objetivo = new Vector3(p.x, p.y + altura, p.z);
                while (true)
                {
                    Vector3 d = objetivo - transform.position;
                    Vector3 dh = new Vector3(d.x, 0f, d.z);
                    if (dh.sqrMagnitude < 0.0064f && Mathf.Abs(d.y) < 0.05f) break;
                    transform.position = Vector3.MoveTowards(transform.position, objetivo, velocidad * Time.deltaTime);
                    if (dh.sqrMagnitude > 0.0001f)
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dh), 10f * Time.deltaTime);
                    yield return null;
                }
            }
        }
        siguiendoRuta = false;
        Evacuar(destinoFinal);
    }

    public void Evacuar(Vector3 haciaDonde)
    {
        destino = haciaDonde;
        caminando = true;
        t = 0f;
        if (agente != null)
        {
            if (agente.isOnNavMesh) agente.SetDestination(destino);
            return;
        }
        float radioBusqueda = Mathf.Max(2f, altura * 2.2f);
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit h, radioBusqueda, NavMesh.AllAreas))
        {
            Collider c = GetComponent<Collider>();
            if (c != null) Destroy(c);
            agente = gameObject.AddComponent<NavMeshAgent>();
            agente.radius = 0.25f * escala;
            agente.height = altura * 2f;
            agente.baseOffset = altura;
            agente.speed = 3f;
            agente.Warp(h.position);
            agente.SetDestination(destino);
        }
    }

    void Update()
    {
        if (!caminando) return;
        t += Time.deltaTime;
        if (agente == null)
        {
            Vector3 d = destino - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.position += d.normalized * 2.5f * Time.deltaTime;
        }
        float dist = Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z), new Vector3(destino.x, 0f, destino.z));
        if (t > tiempoMaximo || dist < 1.5f) Destroy(gameObject);
    }
}
