using UnityEngine;

public class LucesAlarma : MonoBehaviour
{
    [Header("Luces de emergencia (se encienden en alarma)")]
    [SerializeField] Light[] luces;

    [Header("Luces normales del edificio (se cortan al empezar la emergencia)")]
    [SerializeField] Light[] lucesNormales;

    [Header("Entorno")]
    [SerializeField] Light sol;
    [SerializeField] float intensidadMaxima = 4f;
    [SerializeField] float velocidad = 2f;
    [SerializeField] float intendidadSolEmergencia = 0.2f;
    [SerializeField] float intensidadCieloEmergencia = 0.18f;

    bool activas;

    void Awake()
    {
        if (luces != null)
        {
            foreach (Light luz in luces)
            {
                if (luz != null) luz.enabled = false;
            }
        }
    }

    public void Activar()
    {
        activas = true;

        // Corta toda la iluminación normal del edificio al comenzar la emergencia.
        if (lucesNormales != null)
        {
            foreach (Light luzNormal in lucesNormales)
            {
                if (luzNormal != null) luzNormal.enabled = false;
            }
        }

        if (sol != null) sol.intensity = intendidadSolEmergencia;

        RenderSettings.ambientIntensity = intensidadCieloEmergencia;
        DynamicGI.UpdateEnvironment();

        if (luces != null)
        {
            foreach (Light luz in luces)
            {
                if (luz != null) luz.enabled = true;
            }
        }
    }

    void Update()
    {
        if (!activas || luces == null)
        {
            return;
        }

        float latido = Mathf.PingPong(Time.time * velocidad, 1f);
        foreach (Light luz in luces)
        {
            if (luz != null)
            {
                luz.intensity = latido * intensidadMaxima;
            }
        }
    }
}
