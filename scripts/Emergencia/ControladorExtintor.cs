using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Permite al jugador recoger un ExtintorRecogible con [E] y usarlo con Click Izquierdo (o [F])
/// disparando partículas de espuma + Raycast para apagar fuegos pequeños.
/// Los fuegos grandes no se apagan y avisan que se debe evacuar.
/// </summary>
public class ControladorExtintor : MonoBehaviour
{
    [Header("Configuración")]
    [SerializeField] float distanciaRecoger = 3.2f;
    [SerializeField] float alcanceChorro = 6.5f;
    [SerializeField] float potenciaApagado = 1.15f;

    ControladorPrimeraPersona controlador;
    Transform camara;
    bool tieneExtintor;
    GameObject modeloEnMano;
    ParticleSystem chorroEspuma;
    TextMeshProUGUI textoFeedback;
    float tiempoMensajeFijo;

    public bool TieneExtintor => tieneExtintor;

    void Start()
    {
        controlador = GetComponent<ControladorPrimeraPersona>();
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

        if (tiempoMensajeFijo > 0f)
        {
            tiempoMensajeFijo -= Time.deltaTime;
        }

        if (!tieneExtintor)
        {
            BuscarYRecogerExtintor();
            return;
        }

        bool disparando = (Mouse.current != null && Mouse.current.leftButton.isPressed)
                       || (Keyboard.current != null && Keyboard.current.fKey.isPressed);

        if (chorroEspuma != null)
        {
            if (disparando && !chorroEspuma.isPlaying) chorroEspuma.Play();
            else if (!disparando && chorroEspuma.isPlaying) chorroEspuma.Stop();
        }

        if (disparando)
        {
            DispararRaycastExtintor();
        }
        else if (tiempoMensajeFijo <= 0f)
        {
            ActualizarTexto("Extintor listo: Mantén [Click Izq] o [F] para apagar fuegos pequeños", new Color(0.88f, 0.96f, 1f));
        }
    }

    void BuscarYRecogerExtintor()
    {
        ExtintorRecogible[] extintores = FindObjectsByType<ExtintorRecogible>(FindObjectsSortMode.None);
        ExtintorRecogible masCercano = null;
        float mejorDist = distanciaRecoger;

        foreach (ExtintorRecogible ext in extintores)
        {
            if (ext == null || !ext.EstaDisponible) continue;
            float d = Vector3.Distance(transform.position, ext.transform.position);
            if (d <= mejorDist)
            {
                mejorDist = d;
                masCercano = ext;
            }
        }

        if (masCercano != null)
        {
            ActualizarTexto("Pulsa [E] para recoger el Extintor", new Color(1f, 0.92f, 0.45f));
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                masCercano.Recoger();
                EquiparExtintor();
            }
        }
        else if (tiempoMensajeFijo <= 0f)
        {
            ActualizarTexto("", Color.white);
        }
    }

    void EquiparExtintor()
    {
        tieneExtintor = true;
        CrearModeloEnMano();
        MostrarMensajeTemporal("¡Extintor recogido! Apunta a fuegos pequeños y mantén [Click Izq]", new Color(0.45f, 1f, 0.55f), 3.0f);
    }

    void DispararRaycastExtintor()
    {
        Ray rayo = new Ray(camara.position, camara.forward);
        RaycastHit[] impactos = Physics.RaycastAll(rayo, alcanceChorro, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(impactos, (a, b) => a.distance.CompareTo(b.distance));

        for (int i = 0; i < impactos.Length; i++)
        {
            Collider col = impactos[i].collider;
            if (col == null) continue;
            if (col.transform.IsChildOf(transform)) continue;

            Fuego fuego = col.GetComponentInParent<Fuego>();
            if (fuego != null && fuego.EstaEncendido)
            {
                if (fuego.EsFuegoGrande)
                {
                    MostrarMensajeTemporal("¡FUEGO DEMASIADO GRANDE! El extintor no puede apagarlo — ¡EVACÚA!", new Color(1f, 0.3f, 0.25f), 1.4f);
                }
                else
                {
                    fuego.IntentarApagar(potenciaApagado * Time.deltaTime);
                    if (fuego.EstaApagado)
                    {
                        MostrarMensajeTemporal("¡Fuego pequeño apagado!", new Color(0.35f, 1f, 0.45f), 2.2f);
                    }
                    else
                    {
                        int pct = Mathf.RoundToInt(fuego.ProgresoApagado * 100f);
                        ActualizarTexto($"Apagando fuego pequeño... {pct}%", new Color(0.55f, 0.95f, 1f));
                    }
                }
                return;
            }

            // Si choca con una pared/objeto sólido antes de llegar al fuego, se detiene el chorro.
            if (!col.isTrigger)
            {
                break;
            }
        }
    }

    void CrearModeloEnMano()
    {
        if (modeloEnMano != null || camara == null) return;

        modeloEnMano = new GameObject("Extintor_EnMano");
        modeloEnMano.transform.SetParent(camara, false);
        modeloEnMano.transform.localPosition = new Vector3(0.36f, -0.30f, 0.58f);
        modeloEnMano.transform.localRotation = Quaternion.Euler(8f, -12f, 0f);

        Material matRojo = CrearMaterialRapido(new Color(0.84f, 0.10f, 0.08f));
        Material matNegro = CrearMaterialRapido(new Color(0.12f, 0.12f, 0.14f));
        Material matMetal = CrearMaterialRapido(new Color(0.75f, 0.78f, 0.80f));

        GameObject cuerpo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cuerpo.name = "Tanque";
        cuerpo.transform.SetParent(modeloEnMano.transform, false);
        cuerpo.transform.localPosition = new Vector3(0f, -0.10f, 0f);
        cuerpo.transform.localScale = new Vector3(0.14f, 0.22f, 0.14f);
        Destroy(cuerpo.GetComponent<Collider>());
        cuerpo.GetComponent<Renderer>().sharedMaterial = matRojo;

        GameObject valvula = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        valvula.name = "Valvula";
        valvula.transform.SetParent(modeloEnMano.transform, false);
        valvula.transform.localPosition = new Vector3(0f, 0.14f, 0f);
        valvula.transform.localScale = new Vector3(0.055f, 0.045f, 0.055f);
        Destroy(valvula.GetComponent<Collider>());
        valvula.GetComponent<Renderer>().sharedMaterial = matMetal;

        GameObject boquilla = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        boquilla.name = "Boquilla";
        boquilla.transform.SetParent(modeloEnMano.transform, false);
        boquilla.transform.localPosition = new Vector3(-0.04f, 0.12f, 0.16f);
        boquilla.transform.localRotation = Quaternion.Euler(90f, -8f, 0f);
        boquilla.transform.localScale = new Vector3(0.045f, 0.12f, 0.045f);
        Destroy(boquilla.GetComponent<Collider>());
        boquilla.GetComponent<Renderer>().sharedMaterial = matNegro;

        GameObject psGo = new GameObject("ChorroEspuma");
        psGo.transform.SetParent(modeloEnMano.transform, false);
        psGo.transform.localPosition = new Vector3(-0.06f, 0.12f, 0.30f);
        psGo.transform.localRotation = Quaternion.Euler(-2f, -6f, 0f);

        chorroEspuma = psGo.AddComponent<ParticleSystem>();
        var main = chorroEspuma.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.72f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(8.5f, 11.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.36f);
        main.startColor = new Color(0.95f, 0.98f, 1f, 0.85f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = chorroEspuma.emission;
        emission.rateOverTime = 85f;

        var shape = chorroEspuma.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 7f;
        shape.radius = 0.03f;

        var sizeOverLifetime = chorroEspuma.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curva = new AnimationCurve();
        curva.AddKey(0f, 0.5f);
        curva.AddKey(1f, 2.2f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curva);

        var rend = psGo.GetComponent<ParticleSystemRenderer>();
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
        if (sh != null)
        {
            Material matPart = new Material(sh);
            matPart.color = new Color(0.95f, 0.98f, 1f, 0.8f);
            rend.sharedMaterial = matPart;
        }
        chorroEspuma.Stop();
    }

    static Material CrearMaterialRapido(Color c)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material m = new Material(sh);
        m.color = c;
        return m;
    }

    void MostrarMensajeTemporal(string msg, Color color, float duracion)
    {
        tiempoMensajeFijo = duracion;
        ActualizarTexto(msg, color);
    }

    void ActualizarTexto(string msg, Color color)
    {
        if (textoFeedback == null) return;
        textoFeedback.text = msg;
        textoFeedback.color = color;
    }

    void CrearTextoHUD()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        GameObject go = new GameObject("AvisoExtintorHUD");
        go.transform.SetParent(canvas.transform, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 38f);
        rt.sizeDelta = new Vector2(960f, 44f);

        textoFeedback = go.AddComponent<TextMeshProUGUI>();
        textoFeedback.alignment = TextAlignmentOptions.Center;
        textoFeedback.fontSize = 22f;
        textoFeedback.fontStyle = FontStyles.Bold;
        textoFeedback.text = "";
    }
}
