using UnityEngine;

/// <summary>
/// Misión: cerrar la puerta del Laboratorio de Computación (3er piso) donde se originó el incendio.
/// La puerta empieza ABIERTA; cuando el jugador la cierra, la propagación y el humo se ralentizan.
/// </summary>
public class MisionCerrarPuertaLab : MonoBehaviour
{
    [SerializeField] Vector3 puntoReferencia = new Vector3(37.1f, 12.2f, 11.4f);
    [SerializeField] float radioBusqueda = 4.5f;
    [SerializeField] float tiempoMinimoAbierta = 1.0f;

    PuertaInteractiva puerta;
    bool completada;
    float tiempo;

    public bool Completada => completada;
    public const string Id = "cerrar_puerta_lab";

    void Start()
    {
        puerta = BuscarPuertaCercana();
        if (puerta != null)
        {
            puerta.ForzarEstado(true);
            Debug.Log($"[Misión] Puerta del laboratorio detectada: {puerta.name} (inicia abierta).");
        }
        else
        {
            Debug.LogWarning("[Misión] No se encontró la puerta del laboratorio cerca del punto de referencia.");
        }
    }

    void Update()
    {
        if (completada || puerta == null) return;
        tiempo += Time.deltaTime;
        if (tiempo < tiempoMinimoAbierta) return;

        if (!puerta.EstaAbierta)
        {
            completada = true;
            PropagadorIncendio prop = FindAnyObjectByType<PropagadorIncendio>();
            if (prop != null) prop.Ralentizar();
            GestorSimulacro.NotificarMision(Id, "Puerta del laboratorio cerrada: el fuego avanza más lento");
        }
    }

    PuertaInteractiva BuscarPuertaCercana()
    {
        PuertaInteractiva[] puertas = FindObjectsByType<PuertaInteractiva>(FindObjectsSortMode.None);
        PuertaInteractiva mejor = null;
        float mejorDist = radioBusqueda;
        foreach (PuertaInteractiva p in puertas)
        {
            if (p == null) continue;
            Vector3 c = p.CentroPuerta;
            if (Mathf.Abs(c.y - puntoReferencia.y) > 2.0f) continue;
            float d = Vector2.Distance(new Vector2(c.x, c.z), new Vector2(puntoReferencia.x, puntoReferencia.z));
            if (d < mejorDist) { mejorDist = d; mejor = p; }
        }
        return mejor;
    }
}
