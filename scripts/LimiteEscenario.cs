using UnityEngine;

// Red de seguridad: si el jugador cae o sale del escenario, vuelve al punto de inicio.
// Los límites y el punto de inicio se calculan en tiempo de ejecución a partir del edificio y del jugador.
public class LimiteEscenario : MonoBehaviour
{
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] string nombreEdificio = "Edificio_4Pisos";
    [SerializeField] float margenHorizontal = 15f;
    [SerializeField] float alturaMinima = -10f;
    [SerializeField] float alturaMaxima = 40f;
    [SerializeField] Bounds limitesRespaldo = new Bounds(new Vector3(9f, 5f, 3f), new Vector3(30f, 20f, 20f));

    Bounds limites;
    Vector3 puntoInicio;

    void Start()
    {
        if (controlador == null)
            controlador = FindObjectOfType<ControladorPrimeraPersona>();

        if (controlador != null)
            puntoInicio = controlador.transform.position;

        limites = CalcularLimites();
    }

    void Update()
    {
        if (controlador == null) return;

        if (!limites.Contains(controlador.transform.position))
        {
            controlador.Teletransportar(puntoInicio);
            Debug.Log("El jugador volvió al punto de inicio.");
        }
    }

    Bounds CalcularLimites()
    {
        Bounds baseBounds = limitesRespaldo;

        GameObject edificio = GameObject.Find(nombreEdificio);
        if (edificio != null)
        {
            Renderer[] rends = edificio.GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                baseBounds = rends[0].bounds;
                foreach (Renderer r in rends)
                    baseBounds.Encapsulate(r.bounds);
            }
        }

        Vector3 margen = new Vector3(margenHorizontal, 0f, margenHorizontal);
        Vector3 min = baseBounds.min - margen;
        Vector3 max = baseBounds.max + margen;
        min.y = alturaMinima;
        max.y = alturaMaxima;

        Bounds resultado = new Bounds();
        resultado.SetMinMax(min, max);
        resultado.Encapsulate(puntoInicio);
        return resultado;
    }

    // Dibuja los límites en la vista Scene cuando el objeto está seleccionado.
    void OnDrawGizmosSelected()
    {
        Bounds b = Application.isPlaying ? limites : CalcularLimites();
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
        Gizmos.DrawWireCube(b.center, b.size);
    }
}
