using System.Collections;
using UnityEngine;

// Un foco de fuego. Está apagado hasta que empieza la emergencia o se propaga.
// Crece con el tiempo mediante corrutina. Los fuegos pequeños pueden apagarse con extintor;
// los fuegos grandes (esFuegoGrande = true) no se pueden apagar y obligan a evacuar.
public class Fuego : MonoBehaviour
{
    [Header("Partes del fuego")]
    [SerializeField] ParticleSystem llamas;
    [SerializeField] ParticleSystem humo;
    [SerializeField] Light luz;
    [SerializeField] AudioSource sonido;

    [Header("Luz")]
    [SerializeField] float intensidadLuz = 3f;
    [SerializeField] float velocidadParpadeo = 8f;

    [Header("Tipo y tamaño del fuego")]
    [SerializeField] bool esFuegoGrande = false;
    [SerializeField] float resistenciaApagado = 2.0f;

    [Header("Crecimiento con el tiempo")]
    [SerializeField] bool creceConElTiempo = true;
    [SerializeField] float escalaInicial = 0.75f;
    [SerializeField] float escalaMaxima = 1.65f;
    [SerializeField] float duracionCrecimiento = 35f;

    bool encendido;
    bool apagado;
    float vidaFuegoActual;
    float intensidadLuzBase;
    Vector3 escalaOriginal;
    Collider colisionador;
    Coroutine corrutinaCrecimiento;
    SaludJugador jugadorDentro;

    public bool EstaEncendido => encendido && !apagado;
    public bool EstaApagado => apagado;
    public bool EsFuegoGrande => esFuegoGrande;
    public float ProgresoApagado => resistenciaApagado > 0f
        ? 1f - Mathf.Clamp01(vidaFuegoActual / resistenciaApagado)
        : 1f;

    void Awake()
    {
        escalaOriginal = transform.localScale;
        intensidadLuzBase = intensidadLuz;
        colisionador = GetComponent<Collider>();
        vidaFuegoActual = resistenciaApagado;
        if (luz != null) luz.enabled = false;
    }

    // La llama el evento "Al Iniciar Emergencia" del GestorEmergencia o PropagadorIncendio.
    public void Encender()
    {
        if (encendido || apagado) return;

        encendido = true;
        vidaFuegoActual = resistenciaApagado;

        if (esFuegoGrande)
        {
            float esc = Mathf.Max(escalaInicial, 1.35f);
            transform.localScale = escalaOriginal * esc;
            intensidadLuz = intensidadLuzBase * 1.4f;
        }
        else
        {
            transform.localScale = escalaOriginal * escalaInicial;
        }

        if (colisionador != null) colisionador.enabled = true;
        if (llamas != null) llamas.Play();
        if (humo != null) humo.Play();
        if (luz != null) luz.enabled = true;
        if (sonido != null) sonido.Play();

        if (creceConElTiempo && gameObject.activeInHierarchy)
        {
            if (corrutinaCrecimiento != null) StopCoroutine(corrutinaCrecimiento);
            corrutinaCrecimiento = StartCoroutine(CrecerConElTiempo());
        }
    }

    IEnumerator CrecerConElTiempo()
    {
        float t = 0f;
        float inicio = esFuegoGrande ? Mathf.Max(escalaInicial, 1.35f) : escalaInicial;
        float fin = esFuegoGrande ? Mathf.Max(escalaMaxima, 2.2f) : escalaMaxima;
        float dur = Mathf.Max(1f, duracionCrecimiento);

        while (encendido && !apagado && t < dur)
        {
            t += Time.deltaTime;
            float factor = Mathf.Clamp01(t / dur);
            float factorSalud = esFuegoGrande ? 1f : Mathf.Clamp01(vidaFuegoActual / Mathf.Max(0.1f, resistenciaApagado));
            float escalaActual = Mathf.Lerp(inicio, fin, factor) * Mathf.Lerp(0.3f, 1f, factorSalud);
            transform.localScale = escalaOriginal * escalaActual;
            intensidadLuz = intensidadLuzBase * Mathf.Lerp(1f, esFuegoGrande ? 2.1f : 1.55f, factor) * factorSalud;
            yield return null;
        }
    }

    /// <summary>
    /// Intenta apagar este fuego con el chorro del extintor.
    /// Devuelve true si el fuego es pequeño y está siendo sofocado/apagado;
    /// devuelve false si es fuego grande (no se puede apagar) o ya no está encendido.
    /// </summary>
    public bool IntentarApagar(float deltaPotencia)
    {
        if (!encendido || apagado) return false;
        if (esFuegoGrande) return false;

        vidaFuegoActual -= deltaPotencia;
        float fraccion = Mathf.Clamp01(vidaFuegoActual / Mathf.Max(0.1f, resistenciaApagado));
        transform.localScale = escalaOriginal * Mathf.Lerp(0.22f, escalaInicial, fraccion);
        intensidadLuz = intensidadLuzBase * fraccion;

        if (vidaFuegoActual <= 0f)
        {
            ApagarCompletamente();
        }
        return true;
    }

    void ApagarCompletamente()
    {
        apagado = true;
        encendido = false;
        jugadorDentro = null;

        if (corrutinaCrecimiento != null)
        {
            StopCoroutine(corrutinaCrecimiento);
            corrutinaCrecimiento = null;
        }

        if (llamas != null) llamas.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (humo != null) humo.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (luz != null) luz.enabled = false;
        if (sonido != null) sonido.Stop();
        if (colisionador != null) colisionador.enabled = false;

        Debug.Log($"[Extintor] Fuego pequeño apagado: {name}");
    }

    void Update()
    {
        if (!encendido || apagado)
        {
            return;
        }

        if (luz != null)
        {
            float ruido = Mathf.PerlinNoise(Time.time * velocidadParpadeo, transform.position.x * 0.37f);
            luz.intensity = intensidadLuz * (0.6f + 0.4f * ruido);
        }

        if (jugadorDentro != null)
        {
            jugadorDentro.Prender();
        }
    }

    void OnTriggerEnter(Collider otro)
    {
        if (!encendido || apagado) return;
        SaludJugador salud = otro.GetComponent<SaludJugador>();
        if (salud != null)
        {
            jugadorDentro = salud;
        }
    }

    void OnTriggerExit(Collider otro)
    {
        if (otro.GetComponent<SaludJugador>() != null)
        {
            jugadorDentro = null;
        }
    }
}
