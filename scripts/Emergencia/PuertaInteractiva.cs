using UnityEngine;

/// <summary>
/// Permite abrir y cerrar puertas (giratorias de bisagra o corredizas).
/// Conserva su collider físico para el jugador y se abre automáticamente si un NPC con NavMesh necesita cruzar.
/// </summary>
public class PuertaInteractiva : MonoBehaviour
{
    public enum TipoMovimiento
    {
        Giratoria,
        Corrediza
    }

    [Header("Configuración")]
    [SerializeField] TipoMovimiento tipo = TipoMovimiento.Giratoria;
    [SerializeField] bool abiertaAlInicio = false;
    [SerializeField] float velocidad = 260f;

    [Header("Giratoria")]
    [SerializeField] float anguloCerrada = 0f;
    [SerializeField] float anguloAbierta = -85f;
    [Tooltip("Pivote que gira. Si está vacío, gira este mismo transform.")]
    [SerializeField] Transform pivoteGiro;
    [Tooltip("Segunda hoja (puerta doble). Gira en sentido contrario con su propio ángulo.")]
    [SerializeField] Transform pivoteSecundario;
    [SerializeField] float anguloAbiertaSecundaria = 85f;

    [Header("Corrediza (dos hojas opcionales)")]
    [SerializeField] Transform hojaPrimaria;
    [SerializeField] Transform hojaSecundaria;
    [SerializeField] Vector3 posCerradaA;
    [SerializeField] Vector3 posAbiertaA;
    [SerializeField] Vector3 posCerradaB;
    [SerializeField] Vector3 posAbiertaB;

    [Header("Paso automático para personas NavMesh")]
    [SerializeField] float radioDeteccionNpc = 1.65f;
    [SerializeField] float tiempoAutoCierreNpc = 2.0f;

    bool estaAbierta;
    bool bloqueada;
    float anguloActual;
    float progresoCorrediza;
    float temporizadorNpc;
    float proximoChequeoNpc;
    Vector3 puntoCentroPuerta;
    PuertaInteractiva[] todas;

    public bool EstaAbierta => estaAbierta;
    public bool EstaBloqueada => bloqueada;
    public Vector3 CentroPuerta => puntoCentroPuerta;
    public void ForzarEstado(bool abierta, bool bloqueada = false)
    {
        this.bloqueada = bloqueada;
        estaAbierta = abierta;
        anguloActual = abierta ? anguloAbierta : anguloCerrada;
        progresoCorrediza = abierta ? 1f : 0f;
        AplicarTransform();
    }

    // Bloquea/desbloquea la puerta (misión de la llave). Bloqueada: ni el jugador ni los NPC la abren.
    public void Bloquear(bool valor)
    {
        bloqueada = valor;
        if (valor) Cerrar();
    }

    public void DesbloquearYAbrir()
    {
        bloqueada = false;
        Abrir();
    }

    void Awake()
    {
        estaAbierta = abiertaAlInicio;
        anguloActual = estaAbierta ? anguloAbierta : anguloCerrada;
        progresoCorrediza = estaAbierta ? 1f : 0f;
        AplicarTransform();

        Renderer[] rs = GetComponentsInChildren<Renderer>();
        if (rs != null && rs.Length > 0)
        {
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++)
                if (rs[i] != null) b.Encapsulate(rs[i].bounds);
            puntoCentroPuerta = b.center;
        }
        else
        {
            puntoCentroPuerta = transform.position + Vector3.up * 1.1f;
        }
    }

    void Start()
    {
        proximoChequeoNpc = Random.Range(0.05f, 0.25f);
    }

    public void Alternar()
    {
        if (bloqueada) return;
        estaAbierta = !estaAbierta;
        temporizadorNpc = 0f;
    }

    public void Abrir()
    {
        if (bloqueada) return;
        estaAbierta = true;
    }

    public void Cerrar()
    {
        estaAbierta = false;
        temporizadorNpc = 0f;
    }

    void Update()
    {
        ActualizarPasoNpc();

        if (tipo == TipoMovimiento.Giratoria)
        {
            float objetivo = estaAbierta ? anguloAbierta : anguloCerrada;
            if (!Mathf.Approximately(anguloActual, objetivo))
            {
                anguloActual = Mathf.MoveTowards(anguloActual, objetivo, velocidad * Time.deltaTime);
                AplicarTransform();
            }
        }
        else
        {
            float objetivo = estaAbierta ? 1f : 0f;
            if (!Mathf.Approximately(progresoCorrediza, objetivo))
            {
                progresoCorrediza = Mathf.MoveTowards(progresoCorrediza, objetivo, (velocidad / 120f) * Time.deltaTime);
                AplicarTransform();
            }
        }
    }

    void ActualizarPasoNpc()
    {
        if (temporizadorNpc > 0f)
        {
            temporizadorNpc -= Time.deltaTime;
        }

        if (bloqueada) return;
        if (Time.time < proximoChequeoNpc) return;
        proximoChequeoNpc = Time.time + 0.22f;

        if (!estaAbierta)
        {
            PersonaEvacuando[] personas = FindObjectsByType<PersonaEvacuando>(FindObjectsSortMode.None);
            float rSq = radioDeteccionNpc * radioDeteccionNpc;
            for (int i = 0; i < personas.Length; i++)
            {
                PersonaEvacuando p = personas[i];
                if (p == null) continue;
                Vector3 diff = p.transform.position - puntoCentroPuerta;
                if (Mathf.Abs(diff.y) > 2.2f) continue;
                diff.y = 0f;
                if (diff.sqrMagnitude <= rSq)
                {
                    estaAbierta = true;
                    temporizadorNpc = tiempoAutoCierreNpc;
                    break;
                }
            }
        }
    }

    void AplicarTransform()
    {
        if (tipo == TipoMovimiento.Giratoria)
        {
            Transform piv = pivoteGiro != null ? pivoteGiro : transform;
            Vector3 euler = piv.localEulerAngles;
            euler.y = anguloActual;
            piv.localEulerAngles = euler;

            if (pivoteSecundario != null)
            {
                float rango = anguloAbierta - anguloCerrada;
                float t = Mathf.Approximately(rango, 0f) ? 0f : (anguloActual - anguloCerrada) / rango;
                Vector3 e2 = pivoteSecundario.localEulerAngles;
                e2.y = Mathf.Lerp(anguloCerrada, anguloAbiertaSecundaria, t);
                pivoteSecundario.localEulerAngles = e2;
            }
        }
        else
        {
            Transform a = hojaPrimaria != null ? hojaPrimaria : transform;
            a.localPosition = Vector3.Lerp(posCerradaA, posAbiertaA, progresoCorrediza);
            if (hojaSecundaria != null)
            {
                hojaSecundaria.localPosition = Vector3.Lerp(posCerradaB, posAbiertaB, progresoCorrediza);
            }
        }
    }
}
